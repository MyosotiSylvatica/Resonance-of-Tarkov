// Resonance of Tarkov | Original author: Echo
// Copyright (c) 2026 Echo
// SPDX-License-Identifier: MIT
// https://github.com/MyosotiSylvatica/Resonance-of-Tarkov
using System;
using System.Reflection;
using EFT;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;
using Map = JsonType.LocationSettings.Location;
using Response = Il2CppSystem.Threading.Tasks.Task<JsonType.LocalSettings>;
using Waves = Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<BossLocationSpawn>;

namespace Echo;

// Change only the local game instance. The menu holds a shared map for future raids.
internal static class RaidMapAudit
{
    static TarkovApplication app;
    static LocalRaidSettings request;
    static Response pending;
    static Map received;
    static int remaining;
    static int errors;

    static void Note(string text) => Debug.Log("[MapAudit] " + text);

    static void Fault(Exception e)
    {
        if (errors++ < 6)
            Debug.LogWarning("[MapAudit] " + e.GetType().Name + " " + e.Message);
    }

    public static void Clear()
    {
        RaidZombiePool.Stop();
        app = null;
        request = null;
        pending = null;
        received = null;
        remaining = 0;
        errors = 0;
    }

    static string Counts(Waves rows)
    {
        if (rows == null)
            return "null";
        int inf = 0,
            active = 0;
        foreach (var row in rows)
        {
            if (row?.BossName?.StartsWith("infected", StringComparison.OrdinalIgnoreCase) != true)
                continue;
            inf++;
            if (row.BossChance > 0)
                active++;
        }
        return $"{active}/{inf}/{rows.Length}";
    }

    static void Snapshot(string stage, Map m)
    {
        if (m == null)
        {
            Note(stage + " map=null");
            return;
        }
        var h = m.Events?.Halloween2024;
        Note(
            $"{stage} map={m.Id} sameResponse={(received == null ? "unknown" : (received.Pointer == m.Pointer).ToString())} halloween={h != null} pct={h?.InfectionPercentage} max={m.BotMax} newSpawn={m.NewSpawn} activeInfected/infected/all={Counts(m.BossLocationSpawn)}"
        );
    }

    public static void Poll()
    {
        RaidZombiePool.Tick();
        if (pending == null)
            return;
        try
        {
            if (!pending.IsCompleted)
            {
                if (--remaining <= 0)
                {
                    pending = null;
                    Note("start response timeout");
                }
                return;
            }
            var task = pending;
            pending = null;
            if (!task.IsCompletedSuccessfully)
            {
                Note("start response failed or canceled");
                return;
            }
            received = task.Result?.locationLoot;
            Snapshot("start.response", received);
            // Fika builds its own game and bypasses LocalGame.Create. Use the
            // returned raid map only for assets, leaving Fika in charge of waves.
            if (EventHud.UsesFika)
                PreparePool(received);
        }
        catch (Exception e)
        {
            pending = null;
            Fault(e);
        }
    }

    static Map SoloMap(Map original)
    {
        Poll();
        if (
            !app
            || EventHud.UsesFika
            || received == null
            || original == null
            || request == null
            || original.Pointer == received.Pointer
            || string.IsNullOrEmpty(received.Id)
            || !string.Equals(received.Id, original.Id, StringComparison.OrdinalIgnoreCase)
            || !string.Equals(
                received.Id,
                app.CurrentRaidSettings?.SelectedLocation?.Id,
                StringComparison.OrdinalIgnoreCase
            )
            || original.Events?.Halloween2024?.InfectionPercentage > 0
            || received.BossLocationSpawn == null
        )
            return null;
        if (!(received.Events?.Halloween2024?.InfectionPercentage > 0))
        {
            foreach (var wave in received.BossLocationSpawn)
            {
                // The regular Lab has no matching original row to compare against.
                if (
                    string.Equals(received.Id, "laboratory", StringComparison.OrdinalIgnoreCase)
                    && wave?.BossName == "bossWedgeLab"
                    && wave.BossEscortType == "followerWedgeLab"
                    && wave.BossChance == 100
                    && wave.ForceSpawn
                )
                {
                    Note("Black Fox wave selected before scenario creation");
                    return received;
                }
                if (
                    wave == null
                    || !wave.ForceSpawn
                    || wave.BossChance != 100
                    || Hunt.Name(wave.BossName) == ""
                    || original.BossLocationSpawn == null
                )
                    continue;
                foreach (var prior in original.BossLocationSpawn)
                    if (
                        prior != null
                        && prior.BossName == wave.BossName
                        && (
                            !prior.ForceSpawn
                            || prior.BossChance < 100
                            || prior.Time != wave.Time
                            || prior.Delay != wave.Delay
                            || prior.IgnoreMaxBots != wave.IgnoreMaxBots
                        )
                    )
                    {
                        Note("forced boss wave " + wave.BossName);
                        return received;
                    }
            }
            return null;
        }
        foreach (var wave in received.BossLocationSpawn)
            if (
                wave?.BossName?.StartsWith("infected", StringComparison.OrdinalIgnoreCase) == true
                && wave.BossChance > 0
            )
                return received;
        return null;
    }

    static bool SameRaid(LocalRaidSettings settings) =>
        settings != null
        && request != null
        && (
            settings.Pointer == request.Pointer
            || (!string.IsNullOrEmpty(request.serverId) && request.serverId == settings.serverId)
        );

    sealed class CreateGame(MethodBase target) : Hook(target)
    {
        // LocalGame.Create receives the location by value. Redirect this invocation only,
        // before the game snapshots its scenarios. Never write through the menu reference.
        [PatchPrefix]
        static void Prefix(ref Map __6, LocalRaidSettings __17)
        {
            try
            {
                Poll();
                var same = SameRaid(__17);
                Note($"create sameRaid={same} pending={pending != null}");
                if (same && SoloMap(__6) is { } map)
                {
                    __6 = map;
                    Note("create solo location replaced before wave setup");
                }
                if (same && !EventHud.UsesFika)
                    PreparePool(__6);
                Snapshot("create.input", __6);
            }
            catch (Exception e)
            {
                Fault(e);
            }
        }
    }

    static void PreparePool(Map map)
    {
        if (received == null || map?.Pointer != received.Pointer)
            return;
        if (
            received.Events?.Halloween2024?.InfectionPercentage > 0
            && received.BossLocationSpawn != null
        )
            foreach (var wave in received.BossLocationSpawn)
                if (
                    wave?.BossName?.StartsWith("infected", StringComparison.OrdinalIgnoreCase)
                        == true
                    && wave.BossChance > 0
                )
                {
                    RaidZombiePool.Start();
                    return;
                }
        RaidZombiePool.Forget();
    }

    static void Inspect(string phase, LocalGame game = null)
    {
        Poll();
        try
        {
            if (
                game
                && request?.selectedLocation?.Pointer == received?.Pointer
                && SoloMap(game.Location) is { } map
            )
            {
                game.Location = map;
                if (phase == "local.init")
                    PreparePool(map);
                Note(phase + " late fallback: location replaced after create");
            }
            Snapshot(phase + ".request", request?.selectedLocation);
            if (app)
                Snapshot(phase + ".menu", app.CurrentRaidSettings?.SelectedLocation);
            if (game)
                Snapshot(phase + ".game", game.Location);
        }
        catch (Exception e)
        {
            Fault(e);
        }
    }

    public static void Events(Map.BotLocationEvents ev)
    {
        try
        {
            Poll();
            var h = ev?.Halloween2024;
            var from = received?.Events?.Halloween2024;
            Note(
                $"BotsController.Init events={ev != null} halloween={h != null} pct={h?.InfectionPercentage} sharesResponseConfig={h != null && from != null && h.Pointer == from.Pointer}"
            );
            Inspect("bots");
        }
        catch (Exception e)
        {
            Fault(e);
        }
    }

    abstract class Hook(MethodBase target) : ModulePatch
    {
        protected override MethodBase GetTargetMethod() => target;
    }

    sealed class Begin(MethodBase target) : Hook(target)
    {
        [PatchPrefix]
        static void Prefix(TarkovApplication __instance)
        {
            try
            {
                Clear();
                prefabChecks = 0;
                app = __instance;
                Snapshot("before.start", app.CurrentRaidSettings?.SelectedLocation);
            }
            catch (Exception e)
            {
                Fault(e);
            }
        }
    }

    sealed class Start(MethodBase target) : Hook(target)
    {
        [PatchPostfix]
        static void Postfix(LocalRaidSettings __0, Response __result)
        {
            try
            {
                request = __0;
                pending = __result;
                received = null;
                remaining = 360;
                Snapshot("start.request", request?.selectedLocation);
                Poll();
            }
            catch (Exception e)
            {
                Fault(e);
            }
        }
    }

    sealed class Init(MethodBase target) : Hook(target)
    {
        [PatchPrefix]
        static void Prefix(LocalGame __instance) => Inspect("local.init", __instance);
    }

    sealed class Profiles(MethodBase target) : Hook(target)
    {
        [PatchPostfix]
        static void Postfix(ref Il2CppSystem.Threading.Tasks.Task __result)
        {
            // The response can arrive between menu ticks and the first bot load.
            Poll();
            RaidZombiePool.Join(ref __result);
        }
    }

    sealed class Registration(MethodBase target) : Hook(target)
    {
        [PatchPostfix]
        static void Postfix(
            ObjectsFactory __instance,
            ObjectsFactory.PoolsCategory __0,
            ObjectsFactory.AssemblyType __3,
            Diz.Jobs.YieldDelegate __5,
            Il2CppSystem.Threading.Tasks.Task __result
        )
        {
            if (__0 == ObjectsFactory.PoolsCategory.Raid)
                RaidZombiePool.Register(__instance, __3, __5, __result);
        }
    }

    sealed class Spawn(MethodBase target) : Hook(target)
    {
        [PatchPrefix]
        static void Prefix(LocalGame __instance) => Inspect("local.spawn", __instance);
    }

    sealed class Modify(MethodBase target) : Hook(target)
    {
        [PatchPrefix]
        static void Prefix(Waves __2)
        {
            try
            {
                Note("wave.before=" + Counts(__2));
            }
            catch (Exception e)
            {
                Fault(e);
            }
        }

        [PatchPostfix]
        static void Postfix(Waves __result)
        {
            try
            {
                Note("wave.after=" + Counts(__result));
            }
            catch (Exception e)
            {
                Fault(e);
            }
        }
    }

    static void Attach(Type t, string name, Func<MethodBase, ModulePatch> make)
    {
        try
        {
            var m = AccessTools.DeclaredMethod(t, name);
            if (m == null)
            {
                Note("not found " + name);
                return;
            }
            make(m).Enable();
            Note("attached " + t.Name + "." + name);
        }
        catch (Exception e)
        {
            Fault(e);
        }
    }

    static int prefabChecks;

    sealed class PrefabAudit(MethodBase target) : ModulePatch
    {
        protected override MethodBase GetTargetMethod() => target;

        [PatchPostfix]
        static void Postfix(ObjectsFactory __instance, EFT.ResourceKey __0, GameObject __result)
        {
            try
            {
                if (!__result || prefabChecks >= 48)
                    return;
                prefabChecks++;
                Debug.Log(
                    $"[PrefabAudit] path={__0.path} object={__result.GetInstanceID()} name={__result.name} zombiePool={__instance.GetPools(ObjectsFactory.PoolsCategory.Raid)?.PlayerZombieAssetPool?.ResourceKey?.path}"
                );
            }
            catch (Exception e)
            {
                Fault(e);
            }
        }
    }

    public static void Install()
    {
        Attach(typeof(BotProfileClient), "TryLoadBotsProfilesOnStart", m => new Profiles(m));
        Attach(
            typeof(ObjectsFactory),
            "RegisterLoadBundlesAndCreatePools",
            m => new Registration(m)
        );
        try
        {
            new PrefabAudit(
                AccessTools.DeclaredMethod(
                    typeof(EFT.ObjectsFactory),
                    "CreatePlayerObject",
                    new[] { typeof(EFT.ResourceKey) }
                )
            ).Enable();
        }
        catch (Exception e)
        {
            Fault(e);
        }
        Attach(typeof(TarkovApplication), "LocalGameCreate", m => new Begin(m));
        Attach(typeof(EftClientBackendSession), "LocalRaidStarted", m => new Start(m));
        Attach(typeof(LocalGame), "Create", m => new CreateGame(m));
        Attach(typeof(LocalGame), "LocalBotsControllerInitialization", m => new Init(m));
        Attach(typeof(LocalGame), "LocalBotsSpawnInitialization", m => new Spawn(m));
        Attach(typeof(LocalGame), "ModifyBossWaveSettings", m => new Modify(m));
    }
}
