// Resonance of Tarkov | Original author: Echo
// Copyright (c) 2026 Echo
// SPDX-License-Identifier: MIT
// https://github.com/MyosotiSylvatica/Resonance-of-Tarkov
using System;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Comfort.Common;
using EFT.Communications;
using EFT.Weather;
using SPTushonka.Common.Http;
using UnityEngine;
using PointArray = Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<EFT.Game.Spawning.ISpawnPoint>;
using RaidSpawnPoint = EFT.Game.Spawning.ISpawnPoint;

namespace Echo;

internal static class EventHud
{
    public static int Finished;
    static PropertyInfo host,
        code,
        scav;
    static MethodInfo findCoop;
    static PropertyInfo serverFlag;

    // World list entries may be base IL2CPP wrappers. Read the managed Fika
    // objects instead, then match by native pointer for this scan only.
    internal static System.Collections.Generic.Dictionary<IntPtr, EFT.Player> ObservedBots()
    {
        if (!hooked || findCoop == null)
            return null;
        try
        {
            if (serverFlag?.GetValue(null) is not false)
                return null;
            object[] args = { null };
            if (findCoop.Invoke(null, args) is not true)
                return null;
            var handler = args[0];
            var assembly = findCoop.DeclaringType.Assembly;
            var observed = assembly.GetType("Fika.Core.Main.Players.ObservedPlayer");
            var flag = assembly
                .GetType("Fika.Core.Main.Players.FikaPlayer")
                ?.GetField("IsObservedAI");
            if (
                observed == null
                || flag == null
                || handler.GetType().GetProperty("Players")?.GetValue(handler)
                    is not System.Collections.IDictionary players
            )
                return null;
            var bots = new System.Collections.Generic.Dictionary<IntPtr, EFT.Player>();
            foreach (var item in players.Values)
                if (
                    item is EFT.Player p
                    && p
                    && observed.IsInstanceOfType(item)
                    && flag.GetValue(item) is true
                )
                    bots[p.Pointer] = p;
            return bots;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Resonance] UAV Fika fallback: " + e.GetType().Name);
            return null;
        }
    }

    internal static class Horde
    {
        static string token = "";
        static float nextWalk;
        static int cursor;

        // Diagnostics only. Let the game's zombie brain choose targets and paths.
        static void SampleMovement(float now)
        {
            if (now < nextWalk || RigPlugin.SampleComplete)
                return;
            // Pure observation also covers native event maps without a pass ticket.
            if (token == "" && !RigPlugin.NativeAudit)
                return;
            nextWalk = now + .25f;
            try
            {
                var world = Singleton<EFT.GameWorld>.Instance;
                if (!world)
                    return;
                var players = world.AllAlivePlayersList;
                int count = players.Count;
                for (int i = 0; i < Math.Min(count, 4); i++)
                {
                    if (cursor >= count)
                        cursor = 0;
                    var p = players[cursor++];
                    if (p && p.IsAI)
                        RigPlugin.Sample(p, now);
                }
            }
            catch (Exception)
            {
                nextWalk = now + 5;
            }
        }

        static float poll;
        static int goal,
            total,
            shown;
        static bool authority,
            heavy,
            uav;
        internal static bool Heavy => heavy;
        internal static string Counter => goal > 0 ? $"{total} / {goal}" : "";
        static IWeatherDebug fog;
        static bool enabledBefore;
        static float fogBefore,
            nextFog;

        static void RestoreWeather()
        {
            try
            {
                if (fog != null)
                {
                    fog.Fog = fogBefore;
                    fog.Enabled = enabledBefore;
                }
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogWarning("[Resonance] fog cleanup " + e.Message);
            }
            fog = null;
        }

        static void HeavyMap(float now)
        {
            if (token == "" || now < nextFog)
                return;
            nextFog = now + 4;
            try
            {
                if (!heavy)
                    return;
                var weather = WeatherController.Instance;
                var debug = weather?.WeatherDebug;
                if (debug == null)
                    return;
                if (fog == null || fog.Pointer != debug.Pointer)
                {
                    RestoreWeather();
                    fog = debug;
                    enabledBefore = debug.Enabled;
                    fogBefore = debug.Fog;
                    if (!enabledBefore)
                        debug.CopyParams(weather.WeatherCurve);
                }
                debug.Fog = EFogType.Fog.ToValue();
                debug.Enabled = true;
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogWarning("[Resonance] heavy fog " + e.Message);
            }
        }

        static Task<string> request;

        public static void Reset()
        {
            RigPlugin.ResetProbe();
            Pulse.Reset();
            RestoreWeather();
            authority = heavy = uav = false;
            token = "";
            request = null;
            goal = total = shown = 0;
        }

        public static void Begin(string id, float now, bool severe, JsonElement data)
        {
            uav = data.TryGetProperty("uav", out var paid) && paid.ValueKind == JsonValueKind.True;
            if (string.IsNullOrEmpty(id))
                return;
            cursor = 0;
            nextWalk = now + 2;
            heavy = severe;
            nextFog = 0;
            token = id;
            poll = now + 2;
            goal = Humans() > 1 ? (heavy ? 60 : 30) : (heavy ? 30 : 10);
            authority = hooked ? serverFlag?.GetValue(null) is true : !UsesFika;
            if (
                data.TryGetProperty("managedInfection", out var managed)
                && managed.ValueKind == JsonValueKind.False
            )
                authority = false;
            if (authority)
                RigPlugin.ArmNative(now);
            UnityEngine.Debug.Log(
                $"[Resonance] infection scheduler authority={authority} spawn=Halloween-native pursuit=native"
            );
        }

        static async Task<string> Progress(string room, int kills)
        {
            try
            {
                return await Task.Run(() =>
                        RequestHandler.PostJsonAsync(
                            "/echo/v17/pass",
                            JsonSerializer.Serialize(
                                new
                                {
                                    Action = "infectionProgress",
                                    Room = room,
                                    Level = kills,
                                }
                            )
                        )
                    )
                    .ConfigureAwait(false);
            }
            catch
            {
                return "";
            }
        }

        public static void Tick(float now)
        {
            if (token != "" && now >= nextFog)
            {
                if (Singleton<EFT.GameWorld>.Instance)
                    HeavyMap(now);
                else
                {
                    RestoreWeather();
                    nextFog = now + 3;
                }
            }
            if (token != "" || RaidPerks.Recon || Pulse.Visible)
                Pulse.Tick(now, uav && token != "");
            if (authority && token != "")
            {
                RigPlugin.NativeStep(now, heavy ? 10 : 1, authority, token);
                RigPlugin.AuditCrowd(now, heavy ? 10 : 1);
            }
            SampleMovement(now);
            if (token == "" || now < poll)
                return;
            var w = Singleton<EFT.GameWorld>.Instance;
            if (!w)
            {
                RestoreWeather();
                poll = now + 3;
                return;
            }
            if (now >= poll)
            {
                poll = now + 8;
                try
                {
                    if (request?.IsCompleted == true)
                    {
                        string body = request.GetAwaiter().GetResult();
                        request = null;
                        if (!string.IsNullOrEmpty(body))
                        {
                            var response = JsonSerializer.Deserialize<JsonElement>(body);
                            if (response.ValueKind == JsonValueKind.String)
                                response = JsonSerializer.Deserialize<JsonElement>(
                                    response.GetString()
                                );
                            if (
                                response.TryGetProperty("target", out var target)
                                && target.GetInt32() > 0
                            )
                            {
                                goal = target.GetInt32();
                                total = response.GetProperty("count").GetInt32();
                                if (total != shown && (shown < goal || total < goal))
                                {
                                    shown = total;
                                    NotificationManager.DisplayMessageNotification(
                                        heavy
                                            ? (
                                                Language.Russian ? "Заражение · Оценка "
                                                : Language.English ? "Heavy infection · Est. "
                                                : "重度感染区 · 预计 "
                                            )
                                                + Math.Min(goal, total)
                                                + " / "
                                                + goal
                                                + "  ·  "
                                                + Math.Min(120, total * (goal == 30 ? 4 : 2))
                                                + " TC"
                                            : (
                                                Language.Russian ? "Заражение · Убийства группы "
                                                : Language.English ? "Infection · Squad kills  "
                                                : "感染区 · 清剿感染者  "
                                            )
                                                + Math.Min(goal, total)
                                                + " / "
                                                + goal,
                                        ENotificationDurationType.Default,
                                        ENotificationIconType.Note
                                    );
                                }
                            }
                        }
                    }
                    if (request == null && w.MainPlayer)
                    {
                        var victims = w.MainPlayer.Profile.EftStats.Victims;
                        int kills = 0;
                        for (int i = 0; i < victims.Count; i++)
                            if (
                                victims[i]
                                    .Role.ToString()
                                    .StartsWith("infected", StringComparison.OrdinalIgnoreCase)
                            )
                                kills++;
                        request = Progress(token, kills);
                    }
                }
                catch (Exception e)
                {
                    UnityEngine.Debug.LogWarning("[Resonance] infection progress " + e.Message);
                }
            }
        }
    }

    static int Humans()
    {
        try
        {
            object[] args = { null };
            if (findCoop?.Invoke(null, args) is true)
                return (int)args[0].GetType().GetProperty("AmountOfHumans").GetValue(args[0]);
        }
        catch { }
        return 0;
    }

    static string aidToken = "",
        near = "";
    static float hp = -1,
        restored;
    static Task<string> treatment;
    static int tries;

    static void Medical()
    {
        if (aidToken == "" || tries >= 3)
            return;
        if (treatment != null)
        {
            if (!treatment.IsCompleted)
                return;
            var reply = treatment.GetAwaiter().GetResult();
            treatment = null;
            if (reply != null && reply.Contains("true"))
            {
                aidToken = "";
                return;
            }
        }
        var world = Singleton<EFT.GameWorld>.Instance;
        var me = world ? world.MainPlayer : null;
        if (!me || me.HealthController == null || !me.HealthController.IsAlive)
            return;
        float value = me.HealthController.GetBodyPartHealth(EBodyPart.Common, false).Current;
        if (hp >= 0 && value > hp)
        {
            string partner = "solo";
            var list = world.AllAlivePlayersList;
            for (int i = 0; i < list.Count; i++)
            {
                var p = list[i];
                if (p && p != me && !p.IsAI && (p.Position - me.Position).sqrMagnitude <= 64)
                {
                    partner = p.ProfileId;
                    break;
                }
            }
            if (partner != near)
            {
                near = partner;
                restored = 0;
            }
            restored += value - hp;
            if (restored >= 5 && (partner != "solo" || Humans() <= 1))
            {
                treatment = Send("aid", partner, aidToken);
                tries++;
                restored = 0;
            }
        }
        hp = value;
    }

    static bool hooked;
    static int signal;
    static readonly SyncWindow sync = new();
    static string reason = "pending";
    static float sentAt;

    static void Fail(string why)
    {
        sync.Stop();
        result = null;
        Notify(9);
        UnityEngine.Debug.LogWarning(
            "[Resonance] event sync stopped: " + why + " requests=" + sync.Sent
        );
    }

    static float next,
        search;
    static string lastRoom = "";

    // Fika can fail during Load on a vanilla SPT backend. Its assembly, event
    // dispatcher and Instance still exist even though it never patched LocalGameCreate.
    static bool? runtimeFika;
    internal static bool UsesFika => hooked || runtimeFika != false;
    internal static bool? LobbyRequired => runtimeFika;

    static bool? DetectRuntime(Assembly a)
    {
        if (a == null)
            return false;
        var creator = a.GetType(
            "Fika.Core.Main.Patches.LocalGame.TarkovApplication_LocalGameCreator_Patch"
        );
        var target = typeof(EFT.TarkovApplication).GetMethod("LocalGameCreate");
        if (creator == null || target == null)
            return null;
        var patches = HarmonyLib.Harmony.GetPatchInfo(target);
        if (patches?.Prefixes.Any(p => p.PatchMethod?.DeclaringType == creator) == true)
            return true;
        // An unfamiliar patch layout must not silently turn a co-op raid into a solo charge.
        var type = a.GetType("Fika.Core.FikaPlugin");
        var instance = type
            ?.GetProperty(
                "Instance",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static
            )
            ?.GetValue(null);
        var ready = type?.GetProperty(
            "BotDifficulties",
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance
        );
        if (ready == null)
            return null;
        return instance != null && ready.GetValue(instance) != null;
    }

    static float refreshRoom;
    static Task<string> result;
    static Task<string> loadout;
    static readonly SyncWindow loadoutSync = new();

    static void PollLoadout(float now)
    {
        if (!loadoutSync.Active)
            return;
        if (!RaidPerks.Ready && loadout?.IsCompleted == true)
        {
            var text = loadout.GetAwaiter().GetResult();
            loadout = null;
            try
            {
                var data = JsonSerializer.Deserialize<JsonElement>(text);
                if (data.ValueKind == JsonValueKind.String)
                    data = JsonSerializer.Deserialize<JsonElement>(data.GetString());
                if (data.TryGetProperty("s", out var s))
                    RaidPerks.BeginRaid(s);
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogWarning("[Resonance] loadout: " + e.GetType().Name);
            }
        }
        if (RaidPerks.Ready || loadoutSync.Expired(now))
        {
            if (!RaidPerks.Ready)
                UnityEngine.Debug.LogWarning("[Resonance] No PMC loadout received");
            loadoutSync.Stop();
            loadout = null;
            return;
        }
        if (loadoutSync.StartRequest(now, loadout != null))
            loadout = Send("raidLoadout", "", "");
    }

    static EFT.GameWorld previous;

    static void OnEvent(object value)
    {
        switch (value.GetType().Name)
        {
            case "FikaRaidStartedEvent":
                Interlocked.Exchange(ref signal, 1);
                break;
            case "FikaGameEndedEvent":
                Interlocked.Increment(ref Finished);
                Interlocked.Exchange(ref signal, 2);
                break;
        }
    }

    static void Hook()
    {
        var a = AppDomain
            .CurrentDomain.GetAssemblies()
            .FirstOrDefault(x => x.GetName().Name == "Fika.Core");
        var detected = DetectRuntime(a);
        if (runtimeFika != detected)
            UnityEngine.Debug.Log(
                $"[Resonance] lobby required={detected} Fika assembly={a != null}"
            );
        runtimeFika = detected;
        if (detected == false)
            return;
        if (a == null)
            return;
        var utils = a.GetType("Fika.Core.Main.Utils.FikaBackendUtils");
        var evt = a.GetType("Fika.Core.Modding.FikaEventDispatcher")?.GetEvent("OnFikaEvent");
        if (evt == null || utils == null)
            return;
        findCoop = a.GetType("Fika.Core.Main.Components.CoopHandler")
            ?.GetMethod("TryGetCoopHandler");
        serverFlag = utils.GetProperty("IsServer");
        host = utils.GetProperty("GroupId");
        code = utils.GetProperty("RaidCode");
        scav = utils.GetProperty("IsScav");
        evt.AddEventHandler(
            null,
            Delegate.CreateDelegate(
                evt.EventHandlerType,
                typeof(EventHud).GetMethod(
                    nameof(OnEvent),
                    BindingFlags.Static | BindingFlags.NonPublic
                )
            )
        );
        hooked = true;
    }

    static async Task<string> Send(string action, string h, string c)
    {
        int humans = action == "event" ? Humans() : 0;
        try
        {
            return await Task.Run(() =>
                    RequestHandler.PostJsonAsync(
                        "/echo/v17/pass",
                        JsonSerializer.Serialize(
                            new
                            {
                                Action = action,
                                Host = h,
                                Room = c,
                                Humans = humans,
                                SupportV1 = true,
                                FoxSupport = true,
                            }
                        )
                    )
                )
                .ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            return "error:" + ex.GetType().Name;
        }
    }

    static float auditAt;
    static int samples;

    static void Audit(float now)
    {
        if (samples <= 0 || now < auditAt)
            return;
        auditAt = now + 45;
        samples--;
        try
        {
            var world = Singleton<EFT.GameWorld>.Instance;
            if (!world)
                return;
            var players = world.AllAlivePlayersList;
            int bots = 0,
                zombies = 0;
            for (int i = 0; i < players.Count; i++)
            {
                var p = players[i];
                if (!p || !p.IsAI)
                    continue;
                bots++;
                if (
                    p.Profile?.Info?.Settings?.Role.ToString()
                        .StartsWith("infected", StringComparison.OrdinalIgnoreCase) == true
                )
                {
                    zombies++;
                    RigPlugin.Sample(p, now);
                }
            }
            UnityEngine.Debug.Log(
                $"[Resonance] infection sample={4 - samples} observedAI={bots} infectedAlive={zombies}"
            );
        }
        catch (Exception e)
        {
            UnityEngine.Debug.LogWarning("[Resonance] infection sample failed: " + e.Message);
        }
    }

    static int current,
        amount,
        required;
    static string mark = "",
        team = "",
        description = "";
    static float started,
        checkAt;
    static bool seen,
        pinned;
    static Task<string> objective;

    static void Reset()
    {
        foxPaid = false;
        current = amount = required = 0;
        team = mark = description = "";
        objective = null;
        seen = pinned = false;
        checkAt = 0;
        RaidPerks.EndRaid();
        Horde.Reset();
        samples = 0;
        aidToken = near = "";
        hp = -1;
        restored = tries = 0;
        treatment = null;
        sync.Stop();
        reason = "pending";
        result = null;
    }

    static string Local(string zh, string en, string ru) =>
        Language.Russian ? ru
        : Language.English ? en
        : zh;

    static async Task<string> Estimate(string id, int n, bool observed)
    {
        try
        {
            return await Task.Run(() =>
                    RequestHandler.PostJsonAsync(
                        "/echo/v17/pass",
                        JsonSerializer.Serialize(
                            new
                            {
                                Action = "objective",
                                Room = id,
                                Level = n,
                                Choice = observed ? 1 : 0,
                            }
                        )
                    )
                )
                .ConfigureAwait(false);
        }
        catch
        {
            return "";
        }
    }

    static void Track(float now)
    {
        if (current is not (3 or 4 or 7) || team == "" || now < checkAt)
            return;
        checkAt = now + 1;
        var world = Singleton<EFT.GameWorld>.Instance;
        if (!world || !world.MainPlayer)
            return;
        if (objective != null)
        {
            if (!objective.IsCompleted)
                return;
            string raw = objective.GetAwaiter().GetResult();
            objective = null;
            try
            {
                var data = JsonSerializer.Deserialize<JsonElement>(raw);
                if (data.ValueKind == JsonValueKind.String)
                    data = JsonSerializer.Deserialize<JsonElement>(data.GetString());
                if (
                    data.ValueKind == JsonValueKind.Object
                    && data.TryGetProperty("target", out var t)
                    && t.GetInt32() > 0
                )
                {
                    required = t.GetInt32();
                    amount = data.GetProperty("count").GetInt32();
                    seen |= data.GetProperty("seen").GetBoolean();
                }
            }
            catch (JsonException) { }
            checkAt = now + 4;
            return;
        }
        if (current == 4 && !seen && (hooked ? serverFlag?.GetValue(null) is true : !UsesFika))
        {
            var all = world.AllAlivePlayersList;
            for (int i = 0; i < all.Count; i++)
            {
                var p = all[i];
                if (
                    p
                    && p.IsAI
                    && Hunt.Member(mark, p.Profile?.Info?.Settings?.Role.ToString()) != 0
                )
                {
                    seen = true;
                    Debug.Log("[Resonance] target observed " + mark);
                    break;
                }
            }
        }
        int n = 0;
        if (current == 7)
            n = (int)Math.Max(0, Time.time - started);
        else
        {
            var victims = world.MainPlayer.Profile.EftStats.Victims;
            for (int i = 0; i < victims.Count; i++)
            {
                string role = victims[i].Role.ToString();
                if (current == 4)
                    n |= Hunt.Member(mark, role);
                else if (!role.StartsWith("infected", StringComparison.OrdinalIgnoreCase))
                    n++;
            }
        }
        objective = Estimate(team, n, seen);
    }

    public static void DrawObjective()
    {
        if (current == 0 || !pinned || Event.current.type != EventType.Repaint)
            return;
        var w = Singleton<EFT.GameWorld>.Instance;
        if (!w || !w.MainPlayer)
            return;
        var matrix = GUI.matrix;
        var color = GUI.color;
        var depth = GUI.depth;
        try
        {
            float scale = Math.Min(Screen.width / 1440f, Screen.height / 810f);
            GUI.matrix = Matrix4x4.TRS(
                new Vector3(24 * scale, Screen.height * .26f, 0),
                Quaternion.identity,
                new Vector3(scale, scale, 1)
            );
            GUI.color = Color.white;
            GUI.depth = -800;
            string progress = current switch
            {
                1 or 10 => Horde.Counter,
                4 => amount > 0 ? $"✓ {amount} / {required}"
                : seen ? Local("已确认目标", "Target spotted", "Цель обнаружена")
                : Local("等待确认", "Unconfirmed", "Нет данных"),
                6 => aidToken == "" ? "✓" : $"{(int)restored} / 5 HP",
                3 or 7 when required > 0 => $"{amount} / {required}" + (current == 7 ? " s" : ""),
                _ => "",
            };
            UI.Fill(0, 0, 406, 78, 0x0a1418, .88f);
            UI.Fill(0, 0, 3, 78, UI.Accent);
            UI.Label(
                15,
                5,
                225,
                21,
                CycleUI.Code + "   /   F8    " + Local("战局事件", "Raid event", "Событие"),
                14,
                UI.Accent
            );
            UI.Label(236, 5, 156, 21, progress, 14, 0xf2cd85, 2, true);
            UI.Label(15, 27, 376, 45, description, 15, 0xf4f5ed, 0, false, true);
        }
        finally
        {
            GUI.matrix = matrix;
            GUI.color = color;
            GUI.depth = depth;
        }
    }

    public static void Tick()
    {
        float now = Time.unscaledTime;
        if (current != 0 && Input.GetKeyDown(KeyCode.F8))
            pinned = !pinned;
        if (now < next)
            return;
        next = now + .25f;
        RaidMapAudit.Poll();
        try
        {
            if (!hooked && now >= search)
            {
                search = now + 10;
                Hook();
            }
            int change = Interlocked.Exchange(ref signal, 0);
            if (!hooked)
            {
                var world = Singleton<EFT.GameWorld>.Instance;
                if (world && world.MainPlayer && world != previous)
                {
                    previous = world;
                    change = 1;
                }
                else if (!world && previous != null)
                {
                    previous = null;
                    change = 2;
                }
            }
            if (change == 2)
            {
                RigPlugin.ForgetMap();
                loadoutSync.Stop();
                loadout = null;
                Reset();
                lastRoom = "";
                _ = Send("lobby", "", "");
                return;
            }
            string h = host?.GetValue(null) as string ?? "",
                c = code?.GetValue(null) as string ?? "";
            if (
                change == 0
                && lastRoom != ""
                && (h.Length != 24 || c.Length != 6)
                && !Singleton<EFT.GameWorld>.Instance
            )
            {
                lastRoom = "";
                _ = Send("lobby", "", "");
            }
            if (
                h.Length == 24
                && c.Length == 6
                && (lastRoom != h + c || now >= refreshRoom && !Singleton<EFT.GameWorld>.Instance)
                && change != 1
            )
            {
                lastRoom = h + c;
                refreshRoom = now + 60;
                _ = Send("lobby", h, c);
            }
            if (change == 1)
            {
                UnityEngine.Debug.Log("[Resonance] Local raid detected");
                loadoutSync.Stop();
                loadout = null;
                Reset();
                lastRoom = h + c;
                if (scav?.GetValue(null) is true)
                    return;
                loadoutSync.Begin(now);
                sync.Begin(now);
            }
            PollLoadout(now);
            if (!sync.Active)
            {
                Audit(now);
                Horde.Tick(now);
                if (current == 12)
                    Pulse.TrackBlackFox(now, foxPaid);
                Medical();
                Track(now);
                return;
            }
            if (sync.Expired(now) && result?.IsCompleted != true)
            {
                Fail(result == null ? reason : "timeout");
                return;
            }
            if (result != null && result.IsCompleted)
            {
                var body = result.GetAwaiter().GetResult() ?? "";
                result = null;
                reason = body?.StartsWith("error:") == true ? body : "invalid-response";
                try
                {
                    var data = JsonSerializer.Deserialize<JsonElement>(body);
                    if (data.ValueKind == JsonValueKind.String)
                        data = JsonSerializer.Deserialize<JsonElement>(data.GetString());

                    if (data.TryGetProperty("s", out var selection))
                        RaidPerks.BeginRaid(selection);
                    int value = data.GetProperty("kind").GetInt32();
                    if (value is >= 0 and <= 8 or 10 or 11 or 12)
                    {
                        if (sync.Sent > 1 || now - sentAt > 2)
                            UnityEngine.Debug.Log(
                                "[Resonance] event sync recovered requests="
                                    + sync.Sent
                                    + " lastSeconds="
                                    + (now - sentAt).ToString("0.0")
                            );

                        if (value == 6)
                            aidToken = data.GetProperty("token").GetString();
                        if (value is 1 or 10)
                        {
                            Horde.Begin(
                                data.GetProperty("token").GetString(),
                                now,
                                value == 10,
                                data
                            );
                            samples = 3;
                            auditAt = now + 30;
                        }
                        foxPaid =
                            value == 12
                            && data.TryGetProperty("uav", out var enhanced)
                            && enhanced.ValueKind == JsonValueKind.True;
                        current = value;
                        started = Time.time;
                        team = data.TryGetProperty("token", out var group)
                            ? group.GetString() ?? ""
                            : "";
                        mark = data.TryGetProperty("mark", out var role)
                            ? role.GetString() ?? ""
                            : "";
                        Debug.Log($"[Resonance] event ready kind={value} mark={mark}");
                        sync.Stop();
                        Notify(value);
                        return;
                    }
                    reason = data.TryGetProperty("reason", out var detail)
                        ? detail.GetString()
                        : "room-pending";
                }
                catch (JsonException) { }
                catch (InvalidOperationException) { }
                catch (System.Collections.Generic.KeyNotFoundException) { }
            }
            if (result != null)
                return;
            if (sync.Sent >= 5 || sync.Expired(now))
            {
                Fail(reason);
                return;
            }
            if (sync.StartRequest(now, result != null))
            {
                sentAt = now;
                result = Send("event", h, c);
            }
        }
        catch (Exception e)
        {
            Console.WriteLine("[Resonance] HUD " + e.Message);
            next = now + 3;
        }
    }

    static bool foxPaid;

    static void Notify(int kind)
    {
        string text = Language.English
            ? kind switch
            {
                1 => "Infection · 30 infected as a squad / 10 solo · 30 TC",
                11 => "Double skill XP · Bonus applied at raid end",
                2 => "Double pass XP · Mission rewards excluded",
                3 => "Sweep · 10 AI kills as a squad / 4 solo · 10 TC",
                4 => "Decapitation · Eliminate the designated target · 25 TC",
                5 => "All out · Everyone must survive and extract · 20 TC",
                6 => "Field care · Recover 5 HP within 8 m of a teammate or alone if solo · 10 TC",
                7 => "Hold out · 30 combined minutes / 10 solo · 500 pass XP",
                8 => "Logistics · Survive and extract for a random crate",
                10 =>
                    "Heavy infection · +50% XP · Solo 4 / Squad 2 TC per kill (120 max, half on death) · Extract +15 TC",
                9 => "Raid event unavailable · You can keep playing",
                _ => "Standard raid · No special event",
            }
            : kind switch
            {
                1 => "感染区 · 全队击杀 30 名感染者，单人 10 名 · 30 TC",
                11 => "双倍技能经验 · 结算时额外获得一份本局基础技能经验",
                2 => "双倍通行证经验 · 任务奖励不翻倍",
                3 => "联合清剿 · 全队击杀 10 名 AI，单人 4 名 · 10 TC",
                4 => "斩首行动 · 任意队员击杀指定目标 · 25 TC",
                5 => "全员撤离 · 全员成功撤离 · 20 TC",
                6 => "战地救援 · 队友 8 米内恢复 5 点生命，单排自疗 · 10 TC",
                7 => "坚守阵地 · 全队累计生存 30 分钟，单人 10 分钟 · 500 XP",
                8 => "后勤补给 · 成功撤离，每人一份随机物资箱",
                10 =>
                    "重度感染区 · 经验 +50% · 单人每只 4 TC / 组队 2 TC，最高 120，阵亡减半，撤离 +15 TC",
                9 => "事件信息暂不可用，可继续游戏",
                _ => "普通战局 · 本局无特殊事件",
            };
        if (kind == 4 && Hunt.Name(mark) != "")
        {
            text =
                Hunt.Name(mark)
                + " · "
                + (
                    Hunt.Trio(mark)
                        ? Local(
                            "任杀一人 25 TC，额外每人 +10 TC",
                            "Any one 25 TC, +10 TC per extra",
                            "Любой 25 TC, далее +10 TC"
                        )
                        : Local("斩首 25 TC", "Eliminate 25 TC", "Ликвидация 25 TC")
                            + (
                                Hunt.GuardCap(mark) > 0
                                    ? Local(
                                        " · 护卫 +3 TC/人",
                                        " · +3 TC per guard",
                                        " · +3 TC за охранника"
                                    )
                                    : ""
                            )
                );
        }
        description =
            kind == 12
                ? Local(
                    "黑狐猎杀 · 击杀 Wedge 60 TC，清除全部 3 名护卫再得 40 TC · 每 30 秒标记 5 秒",
                    "Black Fox Hunt · Wedge 60 TC, all 3 guards +40 TC · Marked 5s every 30s",
                    "Охота на лиса · Wedge 60 TC, все 3 охранника +40 TC · Метки на 5 с каждые 30 с"
                )
                : Language.Local(text);
        if (kind == 12 && foxPaid)
        {
            var timing = ScanPolicy.FoxTiming(true, RaidPerks.Recon);
            description =
                Local(
                    "黑狐猎杀 · Wedge 60 TC，清除全部护卫 +40 TC · 强化 UAV",
                    "Black Fox Hunt · Wedge 60 TC, all guards +40 TC · Enhanced UAV",
                    "Охота на лиса · Wedge 60 TC, охрана +40 TC · БПЛА+"
                ) + $" {timing.Duration}s / {timing.Interval}s";
        }
        try
        {
            NotificationManager.DisplayMessageNotification(
                CycleUI.Code + "  /  " + description,
                kind == 0 ? ENotificationDurationType.Default : ENotificationDurationType.Long,
                kind switch
                {
                    1 or 9 or 10 => ENotificationIconType.Alert,
                    2 or 11 => ENotificationIconType.Achievement,
                    _ => ENotificationIconType.Note,
                }
            );
        }
        catch (Exception e)
        {
            UnityEngine.Debug.LogWarning("[Resonance] native notification: " + e.Message);
        }
    }
}
