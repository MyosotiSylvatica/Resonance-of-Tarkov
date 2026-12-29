// Resonance of Tarkov | Original author: Echo
// Copyright (c) 2026 Echo
// SPDX-License-Identifier: MIT
// https://github.com/MyosotiSylvatica/Resonance-of-Tarkov
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using Diz.Skinning;
using EFT;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace Echo;

internal static class RigPlugin
{
    sealed class MapHook(MethodBase target) : ModulePatch
    {
        protected override MethodBase GetTargetMethod() => target;

        [PatchPrefix]
        static void Prefix(
            BotsController __instance,
            JsonType.LocationSettings.Location.BotLocationEvents __12
        )
        {
            RaidMapAudit.Events(__12);
            try
            {
                mapOwner = __instance.Pointer;
                mapConfig = __12?.Halloween2024;
                spawnOwner = IntPtr.Zero;
            }
            catch (Exception e)
            {
                mapConfig = null;
                ProbeError(e);
            }
        }
    }

    static IntPtr mapOwner,
        spawnOwner;
    static JsonType.LocationSettings.Location.BotHalloween2024 mapConfig;

    sealed class SpawnHook(MethodBase target) : ModulePatch
    {
        protected override MethodBase GetTargetMethod() => target;

        [PatchPrefix]
        static void Prefix(BotHalloweenWithZombies __instance)
        {
            try
            {
                spawnOwner = __instance.Pointer;
                if (nativeCalls++ < 8)
                    Debug.Log("[RigProbe] native SpawnAction entered");
            }
            catch (Exception e)
            {
                ProbeError(e);
            }
        }
    }

    public static void ForgetMap()
    {
        RaidZombiePool.Forget();
        RaidMapAudit.Clear();
        auditOwner = IntPtr.Zero;
        mapConfig = null;
        mapOwner = spawnOwner = IntPtr.Zero;
    }

    static CrowdClock clock = new();

    static void InspectClock(BotHalloweenCrowdSpawn c, Player player, int infected)
    {
        var timer = c._spawnerPeriodicAction;
        if (timer == null)
        {
            if (Time.time < nextWarning)
                return;
            nextWarning = Time.time + 30;
            Debug.LogWarning("[CrowdClock] missing timer");
            return;
        }
        float before = timer._nextAction;
        bool due = clock.Due(before, Time.time);
        if (clock.kicks < 3 && (due || Time.time >= nextWarning))
        {
            nextWarning = Time.time + 30;
            Debug.Log(
                $"[CrowdClock] next={before:F2} period={timer._preiod:F2} callback={timer._callback != null} overdueUnchanged={due} now={Time.time:F2}"
            );
        }
        if (
            !due
            || timer._callback == null
            || player.HealthController?.IsAlive != true
            || c._playersInfo == null
        )
            return;

        int start = checks;
        try
        {
            c.ManualUpdate();
        }
        finally
        {
            clock.Result(timer._nextAction, Time.time);
        }
        if (clock.kicks <= 3 || clock.kicks % 12 == 0)
            Debug.Log(
                $"[CrowdClock] update next={timer._nextAction:F2} checksDelta={checks - start} tracked={c._playersInfo.Count}"
            );
        if (
            crowdCalls != 0
            || infected > 1
            || c._playersInfo.Count != 0
            || c.CalcBotsCanSpawnedPerCrowd() <= 0
        )
            return;
        if (
            checks == start
            && timer._nextAction == before
            && !clock.checkedOnce
            && crowdCalls == 0
            && c._playersInfo.Count == 0
        )
        {
            clock.checkedOnce = true;
            c.CheckSpawn();
            Debug.Log(
                $"[CrowdClock] single check tracked={c._playersInfo.Count} calls={crowdCalls}"
            );
        }
        if (clock.registered || crowdCalls != 0 || c._playersInfo.Count != 0 || clock.kicks < 2)
            return;
        clock.registered = true;
        var info = c.GetPlayerCrowdSpawnInfo(player.Cast<IPlayer>());
        Debug.Log(
            $"[CrowdClock] native player lookup tracked={c._playersInfo.Count} pending={info?.spawnsRemains} next={info?.nextSpawnsTime}"
        );
    }

    static float nextAudit,
        nextTick,
        nextWarning;
    static int lastInfected;
    static int checks,
        crowdCalls;

    sealed class CrowdProbe(MethodBase target) : ModulePatch
    {
        protected override MethodBase GetTargetMethod() => target;

        [PatchPrefix]
        static void Prefix(BotHalloweenCrowdSpawn __instance)
        {
            if (__instance.Pointer == auditOwner)
                checks++;
        }
    }

    static IntPtr auditOwner;

    public static void AuditCrowd(float now, int kind)
    {
        if (now < nextTick)
            return;
        nextTick = now + 1;
        try
        {
            var w = Comfort.Common.Singleton<GameWorld>.Instance;
            var z = Comfort
                .Common
                .Singleton<IBotGame>
                .Instance
                ?.BotsController
                ?.EventsController
                ?.BotHalloweenWithZombies;
            var c = z?._crowdSpawn;
            if (!w || !w.MainPlayer || c == null)
                return;
            var cfg = c._halloweenConfig;
            if (
                !z._isInited
                || cfg == null
                || cfg.InfectionPercentage <= 0
                || kind is not (1 or 10)
            )
                return;
            if (auditOwner != IntPtr.Zero && auditOwner != c.Pointer)
                return;
            auditOwner = c.Pointer;
            if (now < nextAudit)
            {
                InspectClock(c, w.MainPlayer, lastInfected);
                return;
            }
            nextAudit = now + 15;
            var key = w.MainPlayer.ProfileId;
            var info =
                c._playersInfo != null && c._playersInfo.ContainsKey(key)
                    ? c._playersInfo[key]
                    : null;
            var players = w.AllAlivePlayersList;
            int scav = 0,
                infected = 0,
                other = 0;
            for (int i = 0; i < players.Count; i++)
            {
                var p = players[i];
                if (!p || !p.IsAI)
                    continue;
                var role = p.Profile?.Info?.Settings?.Role;
                if (role == WildSpawnType.assault)
                    scav++;
                else if (
                    role?.ToString().StartsWith("infected", StringComparison.OrdinalIgnoreCase)
                    == true
                )
                    infected++;
                else
                    other++;
            }

            lastInfected = infected;
            InspectClock(c, w.MainPlayer, infected);
            Debug.Log(
                $"[CrowdProbe] kind={kind} infected={infected} assault={scav} otherAI={other} checks={checks} doSpawn={crowdCalls} pursuits={c._activePursuits?.Count} capacity={c.CalcBotsCanSpawnedPerCrowd()} tracked={c._playersInfo?.Count} pending={info?.spawnsRemains} next={info?.nextSpawnsTime} gameTime={Time.time:F1} cooldown={cfg.CrowdCooldownPerPlayerSec} blockRadius={cfg.CrowdAttackBlockRadius} limit={cfg.CrowdsLimit} mid={z._midSessionSpawned}"
            );
        }
        catch (Exception e)
        {
            ProbeError(e);
        }
    }

    static bool tried,
        done;
    static float nextCheck,
        deadline;

    public static void ArmNative(float now)
    {
        clock = new();
        auditOwner = IntPtr.Zero;
        checks = crowdCalls = 0;
        lastInfected = 0;
        nextWarning = 0;
        nextTick = nextAudit = now + 6;
        tried = done = false;
        nextCheck = now + 3;
        deadline = now + 30;
    }

    public static void NativeStep(float now, int kind, bool owner, string ticket)
    {
        if (done || now < nextCheck)
            return;
        nextCheck = now + 1;
        if (now > deadline)
        {
            done = true;
            Debug.LogWarning("[Resonance] Halloween controller unavailable");
            return;
        }
        try
        {
            var world = Comfort.Common.Singleton<GameWorld>.Instance;
            if (!world || !world.MainPlayer || world.MainPlayer.HealthController?.IsAlive != true)
                return;
            var bots = Comfort.Common.Singleton<IBotGame>.Instance?.BotsController;
            var events = bots?.EventsController;
            if (events == null || bots.BotSpawner == null || bots.Bots == null)
                return;
            var z = events.BotHalloweenWithZombies;
            var config =
                bots.Pointer == mapOwner && mapConfig != null ? mapConfig : z?._halloweenConfig;
            Debug.Log(
                $"[MapAudit] activation kind={kind} authority={owner} ticket={!string.IsNullOrWhiteSpace(ticket)} ownerMatches={bots.Pointer == mapOwner} captured={mapConfig?.InfectionPercentage} controller={z?._halloweenConfig?.InfectionPercentage} selected={config?.InfectionPercentage}"
            );
            if (
                config == null
                || !NativeRaidPolicy.Eligible(kind, owner, ticket, config.InfectionPercentage)
            )
            {
                done = true;
                Debug.LogWarning("[Resonance] Halloween missing positive map config, skipped");
                return;
            }
            if (!tried)
            {
                tried = true;
                bool attach = z == null;
                if (attach)
                {
                    z = new BotHalloweenWithZombies(events, bots.Bots, bots.BotSpawner, config);
                    events._BotHalloweenWithZombies_k__BackingField = z;
                }
                Debug.Log(
                    $"[Resonance] Halloween raid-only attached={attach} intensity={config.InfectionPercentage} initialized={z._isInited}"
                );
                if (!z._isInited)
                    z.Activate();
                nextCheck = now + 5;
                return;
            }
            if (z == null || !z._isInited || z._crowdSpawn == null)
            {
                done = true;
                Debug.LogWarning("[Resonance] Halloween not ready after activation");
                return;
            }
            // A full infection event has its own opening and timed waves.
            if (kind == 10 && config.InfectionPercentage >= 100)
            {
                done = true;
                Debug.Log("[Resonance] native heavy timeline, no forced SpawnAction");
                return;
            }
            if (!NativeRaidPolicy.Request(done, spawnOwner == z.Pointer, false))
            {
                done = true;
                Debug.Log("[Resonance] Halloween already spawning");
                return;
            }
            var players = world.AllAlivePlayersList;
            for (int i = 0; i < players.Count; i++)
            {
                var p = players[i];
                if (
                    p
                    && p.IsAI
                    && p.Profile?.Info?.Settings?.Role
                        is WildSpawnType.infectedAssault
                            or WildSpawnType.infectedCivil
                            or WildSpawnType.infectedLaborant
                            or WildSpawnType.infectedPmc
                )
                {
                    done = true;
                    Debug.Log("[Resonance] Halloween ordinary infected already present");
                    return;
                }
            }
            done = true;
            Debug.Log("[Resonance] Halloween requesting one native SpawnAction");
            z.SpawnAction();
        }
        catch (Exception e)
        {
            done = true;
            Debug.LogWarning("[Resonance] Halloween activation failed " + e.Message);
        }
    }

    sealed class AmbientHook(System.Reflection.MethodBase target) : ModulePatch
    {
        protected override System.Reflection.MethodBase GetTargetMethod() => target;

        [PatchPrefix]
        private static void Prefix()
        {
            crowdCalls++;
            if (nativeCalls++ < 8)
                Debug.Log("[RigProbe] native crowd DoSpawn");
        }
    }

    sealed class OverlayHook(System.Reflection.MethodBase target) : ModulePatch
    {
        protected override System.Reflection.MethodBase GetTargetMethod() => target;

        [PatchPrefix]
        private static void Prefix(ref float __0)
        {
            try
            {
                LimitVision(ref __0);
            }
            catch (System.Exception ex)
            {
                HookErrors.Report(nameof(OverlayHook), ex);
            }
        }
    }

    sealed class SkinApplyHook(System.Reflection.MethodBase target) : ModulePatch
    {
        protected override System.Reflection.MethodBase GetTargetMethod() => target;

        [PatchPrefix]
        private static void Prefix(Skin __instance, out Transform __state)
        {
            try
            {
                Check(__instance, out __state);
            }
            catch (System.Exception ex)
            {
                __state = null;
                HookErrors.Report(nameof(SkinApplyHook), ex);
            }
        }
    }

    sealed class ReceiveHook(System.Reflection.MethodBase target) : ModulePatch
    {
        protected override System.Reflection.MethodBase GetTargetMethod() => target;

        [PatchPrefix]
        private static void Prefix(Profile profile, bool isAI, ref bool isZombie)
        {
            try
            {
                Received(profile, isAI, ref isZombie);
            }
            catch (System.Exception ex)
            {
                HookErrors.Report(nameof(ReceiveHook), ex);
            }
        }
    }

    static int created,
        queued,
        probeErrors;

    sealed class HostProbe(MethodBase target) : ModulePatch
    {
        protected override MethodBase GetTargetMethod() => target;

        [PatchPrefix]
        private static void Prefix(Profile profile)
        {
            try
            {
                var s = profile?.Info?.Settings;
                if (s != null && IsInfected(s.Role) && created++ < 24)
                    Debug.Log(
                        $"[RigProbe] host before create role={s.Role} simple={s.UseSimpleAnimator}"
                    );
            }
            catch (Exception e)
            {
                ProbeError(e);
            }
        }
    }

    static void ProbeError(Exception e)
    {
        if (probeErrors++ < 3)
            Debug.LogWarning("[RigProbe] " + e.Message);
    }

    static float nextSample,
        until,
        previousTime;
    static int samples,
        attempts;
    static Player focus;
    static Vector3 previousPos;
    static readonly Dictionary<int, int> bursts = new();
    static readonly string[] names =
    {
        "Pelvis",
        "Spine2",
        "Spine3",
        "Neck",
        "Head",
        "LCollarbone",
        "RCollarbone",
        "LUpperarm",
        "RUpperarm",
        "LForearm1",
        "RForearm1",
        "LForearm2",
        "RForearm2",
        "LPalm",
        "RPalm",
        "LThigh1",
        "RThigh1",
        "LCalf",
        "RCalf",
        "LFoot",
        "RFoot",
        "LDigit11",
        "LDigit12",
        "LDigit13",
        "LDigit21",
        "LDigit22",
        "LDigit23",
        "LDigit41",
        "LDigit42",
        "LDigit43",
        "RDigit11",
        "RDigit12",
        "RDigit13",
        "RDigit21",
        "RDigit22",
        "RDigit23",
        "RDigit41",
        "RDigit42",
        "RDigit43",
    };
    static readonly (SkinnedMeshRenderer mesh, Transform bone, string joint)[] joints = new (
        SkinnedMeshRenderer,
        Transform,
        string
    )[names.Length];
    static readonly Quaternion[] previous = new Quaternion[names.Length],
        relative = new Quaternion[names.Length];
    static readonly bool[] valid = new bool[names.Length];
    static readonly int[] quotas =  { 24, 72, 48 },
        used = new int[3];
    static int skinAudits,
        initAudits;
    static int lastGrip,
        gripPlayer;
    static Vector3 lastOffset;
    static Quaternion lastRotation;
    public static bool NativeAudit => mapConfig?.InfectionPercentage > 0;
    public static bool SampleComplete => samples >= 144 || (!focus && attempts >= 90);

    static void ReleaseFocus()
    {
        focus = null;
        lastGrip = gripPlayer = 0;
        Array.Clear(joints, 0, joints.Length);
        Array.Clear(valid, 0, valid.Length);
    }

    public static void ResetProbe()
    {
        ReleaseFocus();
        bursts.Clear();
        Array.Clear(used, 0, used.Length);
        initAudits =
            skinAudits =
            nativeCalls =
            created =
            queued =
            samples =
            attempts =
            probeErrors =
                0;
        nextSample = 0;
    }

    static string Chain(Transform t)
    {
        var path = "";
        for (int depth = 0; t && depth < 18; depth++, t = t.parent)
        {
            var n = t.name;
            path = n.Replace("Base Human", "") + (path == "" ? "" : "/" + path);
            if (n == "Root_Joint")
                return t.GetInstanceID() + ":" + path;
        }
        return "?:" + path;
    }

    // Observe the hierarchy before Player.Init and again after rendering.
    // Neither probe modifies transforms, items or the animation controller.
    sealed class InitAudit(MethodBase target) : ModulePatch
    {
        protected override MethodBase GetTargetMethod() => target;

        [PatchPrefix]
        static void Prefix(Player __instance, Profile __4)
        {
            try
            {
                var s = __4?.Info?.Settings;
                if (!__instance || s == null || !IsInfected(s.Role) || initAudits++ >= 32)
                    return;
                var chains = new List<string>();
                foreach (var t in __instance.GetComponentsInChildren<Transform>(true))
                {
                    if (t && t.name is "Base HumanRUpperarm" or "Base HumanRCalf")
                        chains.Add(
                            (t.gameObject.activeInHierarchy ? "active=" : "inactive=") + Chain(t)
                        );
                }
                Debug.Log(
                    $"[InitAudit] id={__instance.GetInstanceID()} object={__instance.gameObject.GetInstanceID()} type={__instance.GetIl2CppType().Name} role={s.Role} requested={s.UseSimpleAnimator} actual={__instance.UsedSimplifiedSkeleton} paths={string.Join(";", chains)}"
                );
            }
            catch (Exception e)
            {
                ProbeError(e);
            }
        }
    }

    static void Grip(Player p)
    {
        try
        {
            var hands = p.HandsController;
            var bones = p.PlayerBones;
            var palm = bones?.RightPalm;
            var tool = hands?.HandsHierarchy?.Self;
            if (!palm || !tool)
            {
                lastGrip = 0;
                return;
            }
            int key = tool.GetInstanceID(),
                id = p.GetInstanceID();
            bool changed = lastGrip == 0 || lastGrip != key || gripPlayer != id;
            var inv = Quaternion.Inverse(palm.rotation);
            var offset = inv * (tool.position - palm.position);
            var rotation = inv * tool.rotation;
            if (changed)
            {
                var mount = bones.WeaponMeleeRoot;
                var mesh = joints[14].bone;
                Debug.Log(
                    $"[GripAudit] id={id} hand={hands.GetIl2CppType().Name} item={hands.Item?.StringTemplateId} playerPalm={palm.GetInstanceID()} meshPalm={(mesh ? mesh.GetInstanceID() : 0)} palmPath={Chain(palm)} meleePath={Chain(mount)} toolPath={Chain(tool)} animator={p.EnabledAnimators}"
                );
            }
            else
            {
                Debug.Log(
                    $"[GripDelta] id={id} state={p.CurrentStateName} tool={key} dist={offset.magnitude:F3} shift={Vector3.Distance(offset, lastOffset):F3} angle={Quaternion.Angle(rotation, lastRotation):F2}"
                );
            }
            lastGrip = key;
            gripPlayer = id;
            lastOffset = offset;
            lastRotation = rotation;
        }
        catch (Exception e)
        {
            lastGrip = 0;
            ProbeError(e);
        }
    }

    static void BindVisible(Player p)
    {
        var conflicts = 0;
        var meshes = new List<string>();
        foreach (var mesh in p.GetComponentsInChildren<SkinnedMeshRenderer>(false))
        {
            if (!mesh || !mesh.enabled || !mesh.isVisible)
                continue;
            var label = mesh.name;
            if (
                !InfectedMesh(label)
                && label.IndexOf("Civilian", StringComparison.OrdinalIgnoreCase) < 0
            )
                continue;
            var bones = mesh.bones;
            if (bones == null)
                continue;
            meshes.Add(label);
            foreach (var bone in bones)
            {
                if (!bone)
                    continue;
                var name = bone.name;
                if (!name.StartsWith("Base Human", StringComparison.Ordinal))
                    continue;
                int index = Array.IndexOf(names, name.Substring(10));
                if (index < 0)
                    continue;
                if (!joints[index].bone)
                    joints[index] = (mesh, bone, names[index]);
                else if (joints[index].bone != bone)
                    conflicts++;
            }
        }
        if (meshes.Count == 0)
            return;
        var paths = new List<string>();
        foreach (int j in new[] { 4, 7, 8, 13, 14, 19, 20 })
        {
            var t = joints[j].bone;
            if (t)
                paths.Add(Chain(t));
        }
        Debug.Log(
            $"[BodyAudit] id={p.GetInstanceID()} type={p.GetIl2CppType().Name} requested={p.Profile.Info.Settings.UseSimpleAnimator} actual={p.UsedSimplifiedSkeleton} object={p.gameObject.name} conflicts={conflicts} meshes={string.Join(",", meshes)} chains={string.Join(";", paths)}"
        );
    }

    static int Bucket(Player p)
    {
        var state = p.CurrentStateName.ToString();
        if (state.IndexOf("Idle", StringComparison.OrdinalIgnoreCase) >= 0)
            return 0;
        if (
            state.IndexOf("Move", StringComparison.OrdinalIgnoreCase) >= 0
            || state.IndexOf("Run", StringComparison.OrdinalIgnoreCase) >= 0
            || state.IndexOf("Sprint", StringComparison.OrdinalIgnoreCase) >= 0
        )
            return 1;
        return 2;
    }

    static string Decision(Player p)
    {
        try
        {
            var brain = p.AIData?.BotOwner?.Brain?.BaseBrain;
            return brain?.TryCast<InfectedLayersStrategy>()?.CurrentZombieMode.ToString()
                ?? brain?.TryCast<InfectedScreamerLayersStrategy>()?.CurrentZombieMode.ToString()
                ?? "n/a";
        }
        catch
        {
            return "n/a";
        }
    }

    static string Phase(Player p)
    {
        try
        {
            var animator = p.BodyAnimatorCommon;
            if (animator == null || animator.layerCount < 1)
                return "n/a";
            var state = animator.GetCurrentAnimatorStateInfo(0);
            return $"{animator.enabled}/{state.fullPathHash}/{state.normalizedTime:F3}";
        }
        catch
        {
            return "n/a";
        }
    }

    public static void Sample(Player candidate, float now)
    {
        if (SampleComplete || now < nextSample)
            return;
        try
        {
            if (focus && (now >= until || focus.HealthController?.IsAlive != true))
                ReleaseFocus();
            if (!focus)
            {
                if (
                    !candidate
                    || candidate.Profile?.Info?.Settings is not { } settings
                    || !IsInfected(settings.Role)
                )
                    return;
                var world = Comfort.Common.Singleton<GameWorld>.Instance;
                if (
                    !world
                    || !world.MainPlayer
                    || (candidate.Position - world.MainPlayer.Position).sqrMagnitude > 45 * 45
                )
                    return;
                int bucket = Bucket(candidate);
                if (used[bucket] >= quotas[bucket])
                    return;
                int key = candidate.GetInstanceID();
                int burstKey = unchecked(key * 3 + bucket);
                if (bursts.TryGetValue(burstKey, out int n) && n >= 4)
                    return;
                attempts++;
                nextSample = now + .5f;
                ReleaseFocus();
                BindVisible(candidate);
                if (!joints.Any(x => x.bone != null))
                    return;
                bursts[burstKey] = n + 1;
                focus = candidate;
                until = now + 2.1f;
                previousPos = candidate.Position;
                previousTime = now;
                var upper = focus.PlayerBones?.Upperarms;
                var links = joints.Select(x =>
                    !x.bone ? "-" : $"{x.mesh.name}/{x.joint}/{x.bone.GetInstanceID()}"
                );
                Debug.Log(
                    $"[MotionStudy] id={key} visible={string.Join(";", links)} playerUpper={(upper?.Length > 0 ? upper[0]?.GetInstanceID() : null)}/{(upper?.Length > 1 ? upper[1]?.GetInstanceID() : null)}"
                );
            }
            var p = focus;
            nextSample = now + .17f;
            var s = p.Profile.Info.Settings;
            var dt = now - previousTime;
            var pos = p.Position;
            string speed = dt > 0 ? (Vector3.Distance(pos, previousPos) / dt).ToString("F2") : "-";
            previousTime = now;
            previousPos = pos;
            if (dt < 0)
                return;
            int category = Bucket(p);
            if (used[category] >= quotas[category])
            {
                ReleaseFocus();
                return;
            }
            var basis = Quaternion.Inverse(p.transform.rotation);
            string[] angles = new string[names.Length];
            int paired = 0;
            for (int i = 0; i < names.Length; i++)
            {
                var pair = joints[i];
                angles[i] = "-";
                if (!pair.mesh || !pair.mesh.enabled || !pair.mesh.isVisible || !pair.bone)
                {
                    valid[i] = false;
                    continue;
                }
                var q = pair.bone.localRotation;
                var r = basis * pair.bone.rotation;
                if (valid[i] && dt > 0)
                {
                    paired++;
                    angles[i] =
                        Quaternion.Angle(previous[i], q).ToString("F2")
                        + "/"
                        + Quaternion.Angle(relative[i], r).ToString("F2");
                }
                relative[i] = r;
                previous[i] = q;
                valid[i] = true;
            }
            if (paired == 0)
                return;
            used[category]++;
            var hands = p.HandsController;
            Grip(p);
            Debug.Log(
                $"[MotionStudy] id={p.GetInstanceID()} role={s.Role} difficulty={s.BotDifficulty} mode={Decision(p)} hands={hands?.GetIl2CppType()?.Name} item={hands?.Item?.StringTemplateId ?? "-"} state={p.CurrentStateName} body={Phase(p)} dt={dt:F2} mps={speed} localAndRelative={string.Join(",", angles)}"
            );
            if (++samples >= 144 || used[category] >= quotas[category])
                ReleaseFocus();
        }
        catch (Exception e)
        {
            ReleaseFocus();
            nextSample = now + 5;
            ProbeError(e);
        }
    }

    static int count,
        logged,
        seen,
        failures;
    static int nativeCalls;

    public static void Install(Client client)
    {
        RaidMapAudit.Install();

        try
        {
            var init = typeof(Player)
                .GetMethods(AccessTools.all)
                .Single(x =>
                    x.Name == "Init"
                    && x.DeclaringType == typeof(Player)
                    && x.GetParameters().Length == 18
                    && x.GetParameters()[4].ParameterType == typeof(Profile)
                );
            new InitAudit(init).Enable();
        }
        catch (Exception e)
        {
            ProbeError(e);
        }
        Debug.Log("[BodyAudit] local/relative degrees, order=" + string.Join(",", names));
        try
        {
            new CrowdProbe(
                AccessTools.DeclaredMethod(typeof(BotHalloweenCrowdSpawn), "CheckSpawn")
            ).Enable();
        }
        catch (Exception e)
        {
            ProbeError(e);
        }
        try
        {
            new MapHook(AccessTools.DeclaredMethod(typeof(BotsController), "Init")).Enable();
        }
        catch (Exception e)
        {
            Debug.LogWarning("[RigProbe] map hook " + e.Message);
        }
        try
        {
            new SpawnHook(
                AccessTools.DeclaredMethod(typeof(BotHalloweenWithZombies), "SpawnAction")
            ).Enable();
        }
        catch (Exception e)
        {
            Debug.LogWarning("[RigProbe] spawn hook " + e.Message);
        }
        foreach (var pair in new[] { (typeof(BotHalloweenCrowdSpawn), "DoSpawn") })
        {
            try
            {
                new AmbientHook(AccessTools.DeclaredMethod(pair.Item1, pair.Item2)).Enable();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[Resonance] ambient spawn hook " + pair.Item2 + " " + ex.Message);
            }
        }
        try
        {
            new OverlayHook(
                AccessTools.PropertySetter(typeof(InfectionEffect), "EffectValue")
            ).Enable();
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Rig] infection overlay " + e.Message);
        }
        if (
            BepInEx.Unity.IL2CPP.IL2CPPChainloader.Instance.Plugins.ContainsKey(
                "sptecho.infectedrig"
            )
        )
        {
            Debug.LogWarning("[Rig] standalone installed, using external rig");
            return;
        }
        try
        {
            new SkinApplyHook(
                AccessTools.DeclaredMethod(typeof(Skin), "ApplySkin", Type.EmptyTypes)
            ).Enable();
            Debug.Log("[Rig] missing path fallback attached");
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Rig] ApplySkin unavailable " + e.Message);
        }
        client.AddComponent<WaitFika>();
    }

    static void LimitVision(ref float __0)
    {
        if (EventHud.Horde.Heavy && __0 > 0.22f)
            __0 = 0.22f;
    }

    public class WaitFika(IntPtr ptr) : MonoBehaviour(ptr)
    {
        float next;
        int tries;
        bool received;

        public void Update()
        {
            if (Time.realtimeSinceStartup < next)
                return;
            next = Time.realtimeSinceStartup + 2;
            try
            {
                var t = AppDomain
                    .CurrentDomain.GetAssemblies()
                    .FirstOrDefault(x => x.GetName().Name == "Fika.Core")
                    ?.GetType("Fika.Core.Main.GameMode.HostGameController");
                if (t != null && !received)
                {
                    received = true;
                    try
                    {
                        var bot = t.Assembly.GetType("Fika.Core.Main.Players.FikaBot", true);
                        var method = bot.GetMethods(AccessTools.all)
                            .Single(x =>
                                x.Name == "CreateBot"
                                && x.GetParameters().Any(p => p.Name == "profile")
                            );
                        new HostProbe(method).Enable();
                        Debug.Log("[RigProbe] host attached");
                    }
                    catch (Exception e)
                    {
                        ProbeError(e);
                    }
                    try
                    {
                        var reader = t.Assembly.GetType(
                            "Fika.Core.Main.Components.CoopHandler",
                            true
                        );
                        var queue = reader
                            .GetMethods(AccessTools.all)
                            .Single(x =>
                                x.Name == "QueueProfile"
                                && x.GetParameters()
                                    .Any(p =>
                                        p.Name == "isZombie" && p.ParameterType == typeof(bool)
                                    )
                            );
                        new ReceiveHook(queue).Enable();
                        Debug.Log("[Rig] Fika receive attached");
                    }
                    catch (Exception e)
                    {
                        Debug.LogWarning("[Rig] receive " + e.Message);
                    }
                }
                if (received || ++tries >= 30)
                    enabled = false;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Rig] " + e.Message);
                enabled = false;
            }
        }
    }

    static void Received(Profile profile, bool isAI, ref bool isZombie)
    {
        try
        {
            if (!isAI || profile == null)
                return;
            var s = profile.Info?.Settings;
            if (s == null || !IsInfected(s.Role))
                return;
            if (queued++ < 24)
                Debug.Log(
                    $"[RigProbe] receive role={s.Role} simple={s.UseSimpleAnimator} incoming={isZombie}"
                );
            if (!isZombie && count++ < 20)
                Debug.Log("[Rig] corrected Fika IsZombie for " + s.Role);
            isZombie = true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Rig] queue " + e.Message);
        }
    }

    static bool IsInfected(WildSpawnType role) =>
        role
            is WildSpawnType.infectedAssault
                or WildSpawnType.infectedScreamer
                or WildSpawnType.infectedCivil
                or WildSpawnType.infectedPmc
                or WildSpawnType.infectedLaborant;

    // A pooled body may not have its Player or animation hierarchy during ApplySkin.
    static bool InfectedMesh(string label) =>
        !string.IsNullOrEmpty(label)
        && (
            label.Contains("zombie", StringComparison.OrdinalIgnoreCase)
            || label.Contains("infected", StringComparison.OrdinalIgnoreCase)
        );

    static void Warn(string text)
    {
        if (failures++ < 24)
            Debug.LogWarning("[Rig] " + text);
    }

    static Transform Resolve(Transform root, string path)
    {
        if (string.IsNullOrEmpty(path))
            return null;
        if (path == "Root_Joint")
            return root;
        return path.StartsWith("Root_Joint/", StringComparison.Ordinal)
            ? root.Find(path.Substring(11))
            : null;
    }

    // Keep every renderer on the same hierarchy, including the pelvis and root.
    static bool Exact(Skin skin, SkinnedMeshRenderer mesh, out Transform resolved)
    {
        resolved = null;
        var paths = skin._bonePaths;
        var skeleton = skin._skeleton;
        if (paths == null || paths.Length == 0 || !skeleton || skeleton.Bones == null)
            return false;
        var owner = skeleton.GetComponentInParent<Player>();
        if (!owner)
            return false;
        Transform chosen = null;
        foreach (var root in owner.GetComponentsInChildren<Transform>(true))
        {
            if (!root || root.name != "Root_Joint" || !root.gameObject.activeInHierarchy)
                continue;
            if (
                !root.Find(
                    "Base HumanPelvis/Base HumanSpine2/Base HumanSpine3/Base HumanLCollarbone"
                )
                || !root.Find(
                    "Base HumanPelvis/Base HumanSpine2/Base HumanSpine3/Base HumanRCollarbone"
                )
            )
                continue;
            if (!string.IsNullOrEmpty(skin._rootBonePath) && !Resolve(root, skin._rootBonePath))
                continue;
            bool complete = true;
            for (int i = 0; i < paths.Length; i++)
                if (!Resolve(root, paths[i]))
                {
                    complete = false;
                    break;
                }
            if (!complete)
                continue;
            if (chosen && chosen != root)
            {
                Warn("multiple complete zombie hierarchies: " + mesh.name);
                return false;
            }
            chosen = root;
        }
        if (!chosen)
            return false;
        var bones = skeleton.Bones;
        // Do not overwrite shared keys used by unrelated skins.
        for (int i = -1; i < paths.Length; i++)
        {
            var path = i < 0 ? skin._rootBonePath : paths[i];
            if (!string.IsNullOrEmpty(path) && (!bones.ContainsKey(path) || !bones[path]))
                bones[path] = Resolve(chosen, path);
        }
        resolved = chosen;
        return true;
    }

    static void Check(Skin __instance, out Transform __state)
    {
        __state = null;
        try
        {
            var mesh = __instance._skinnedMeshRenderer;
            if (!mesh)
                return;
            var label = mesh.name;
            if (!InfectedMesh(label))
            {
                label = mesh.sharedMesh?.name;
                if (string.IsNullOrEmpty(label) || !InfectedMesh(label))
                    return;
            }
            var bones = __instance._skeleton?.Bones;
            var paths = __instance._bonePaths;
            if (bones == null || paths == null)
                return;
            if (skinAudits++ < 30)
            {
                try
                {
                    var missing = 0;
                    string example = "";
                    foreach (var path in paths)
                        if (
                            !string.IsNullOrEmpty(path)
                            && (!bones.ContainsKey(path) || !bones[path])
                        )
                        {
                            missing++;
                            if (example == "")
                                example = path;
                        }
                    Debug.Log(
                        $"[BodyAudit] beforeAlias={label} absent={missing}/{paths.Length} example={example}"
                    );
                }
                catch (Exception ex)
                {
                    ProbeError(ex);
                }
            }
            try
            {
                if (Exact(__instance, mesh, out __state))
                    return;
            }
            catch (Exception ex)
            {
                Warn("hierarchy lookup " + ex.Message);
            }
            if (seen++ < 8)
                Debug.Log($"[Rig] binding {label} paths={paths.Length} bones={bones.Count}");
            Dictionary<string, Transform> aliases = null;
            for (int i = -1; i < paths.Length; i++)
            {
                string path = i < 0 ? __instance._rootBonePath : paths[i];
                if (string.IsNullOrEmpty(path) || bones.ContainsKey(path) && bones[path])
                    continue;
                string leaf = path.Split('/').Last();
                if (leaf.Length < 3)
                    return;
                Transform found = null;
                var it = bones.GetEnumerator();
                while (it.MoveNext())
                {
                    var entry = it.Current;
                    if (!entry.Value || entry.Value.name != leaf)
                        continue;
                    if (found && found != entry.Value)
                    {
                        if (failures++ < 24)
                            Debug.LogWarning("[Rig] ambiguous " + path);
                        return;
                    }
                    found = entry.Value;
                }
                if (!found)
                {
                    if (failures++ < 24)
                    {
                        var audit = bones.GetEnumerator();
                        var spine = new List<string>();
                        while (audit.MoveNext() && spine.Count < 6)
                            if (
                                audit.Current.Key.EndsWith("Spine3")
                                || audit.Current.Key.EndsWith("Spine2")
                                || audit.Current.Key.EndsWith("Pelvis")
                            )
                                spine.Add(audit.Current.Key);
                        Debug.LogWarning(
                            "[Rig] missing "
                                + path
                                + " on "
                                + label
                                + " skeleton="
                                + bones.Count
                                + " spine="
                                + string.Join(" | ", spine)
                        );
                    }
                    return;
                }
                (aliases ??= new())[path] = found;
            }
            if (aliases == null)
                return;
            foreach (var kv in aliases)
                bones[kv.Key] = kv.Value;
            if (logged++ < 12)
                Debug.Log("[Rig] " + mesh.name + " matched original bone names: " + aliases.Count);
        }
        catch (Exception e)
        {
            if (failures++ < 24)
                Debug.LogWarning("[Rig] " + e.Message);
        }
    }
}
