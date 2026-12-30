// Resonance of Tarkov | Original author: Echo
// Copyright (c) 2026 Echo
// SPDX-License-Identifier: MIT
// https://github.com/MyosotiSylvatica/Resonance-of-Tarkov
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Match;
using SPTarkov.Server.Core.Models.Spt.Config;

namespace Echo;

public sealed class EventOdds
{
    public bool EnableInfectedZone { get; set; } = true;
    public bool EnableHeavyInfectedZone { get; set; } = true;
    public bool AllowBlackFoxSelection { get; set; } = true;
    public bool AllowHeavySelection { get; set; } = true;
    public bool RandomHeavy { get; set; } = false;
    public int SoloInfectedLimit { get; set; } = 10;
    public int SquadInfectedLimit { get; set; } = 16;
    public int HeavySoloLimit { get; set; } = 14;
    public int HeavySquadLimit { get; set; } = 18;
    public int HeavyInfectionPercent { get; set; } = 5;
    public int InfectionPercent { get; set; } = 15;
    public int BlackFoxPercent { get; set; } = 15;
    public int DoubleXpPercent { get; set; } = 20;
    public int SkillXpSharePercent { get; set; } = 50;
    public int InfectionIntensity { get; set; } = 30;
    public int InfectionCap { get; set; } = 30;
    public int SpecialWaveLimit { get; set; } = 2;
    public int CoopPercent { get; set; } = 40;
    public bool EventProtection { get; set; } = true;

    // Optional additions keyed by location ID. Never change global Scav or boss data.
    public Dictionary<string, string[]> InfectedZoneBlacklist { get; set; } =
        new()
        {
            ["sandbox"] = [],
            ["sandbox_high"] = [],
            ["bigmap"] = [],
            ["woods"] = [],
            ["shoreline"] = [],
            ["lighthouse"] = [],
            ["tarkovstreets"] = [],
            ["interchange"] = [],
            ["rezervbase"] = [],
        };

    public void Validate()
    {
        if (
            new[] { SoloInfectedLimit, SquadInfectedLimit, HeavySoloLimit, HeavySquadLimit }.Any(
                n => n is < 1 or > 18
            )
        )
            throw new InvalidDataException("Infected limits must be 1–18");
        if (
            SkillXpSharePercent is < 0 or > 100
            || HeavyInfectionPercent is < 0 or > 100
            || InfectionCap is < 1 or > 100
            || SpecialWaveLimit is < 1 or > 8
            || CoopPercent is < 0 or > 100
            || InfectionPercent is < 0 or > 100
            || BlackFoxPercent is < 0 or > 100
            || DoubleXpPercent is < 0 or > 100
            || DoubleXpPercent + InfectionPercent > 100
            || InfectionIntensity is < 1 or > 100
        )
            throw new InvalidDataException("Invalid raid event configuration");
    }

    public int Filter(int kind) =>
        kind switch
        {
            1 when !EnableInfectedZone => 0,
            10 when !EnableHeavyInfectedZone => 0,
            _ => kind,
        };

    public int Pick(int roll, bool supported, bool outdoor = true)
    {
        if (roll < DoubleXpPercent)
            return roll < (DoubleXpPercent * SkillXpSharePercent + 50) / 100 ? 11 : 2;
        roll -= DoubleXpPercent;
        if (roll < InfectionPercent)
            return supported && outdoor ? Filter(1) : 0;
        roll -= InfectionPercent;
        if (roll < CoopPercent)
            return CoopPercent == 40
                ? roll switch
                {
                    < 8 => 3,
                    < 16 => 4,
                    < 22 => 5,
                    < 28 => 6,
                    < 34 => 7,
                    _ => 8,
                }
                : 3 + roll % 6;
        return RandomHeavy && supported && outdoor && roll - CoopPercent < HeavyInfectionPercent
            ? Filter(10)
            : 0;
    }

    public static EventOdds Load(string file)
    {
        lock (typeof(EventOdds))
            return ReadSettings(file);
    }

    static EventOdds ReadSettings(string file)
    {
        try
        {
            if (!File.Exists(file))
                File.WriteAllText(
                    file,
                    JsonSerializer.Serialize(
                        new EventOdds(),
                        new JsonSerializerOptions { WriteIndented = true }
                    )
                );
            var raw = File.ReadAllText(file);
            var settings = JsonSerializer.Deserialize<EventOdds>(raw);
            settings.Validate();
            var doc = System.Text.Json.Nodes.JsonNode.Parse(raw).AsObject();
            bool changed = false;
            if (
                !doc.ContainsKey("EventProtection")
                && settings.CoopPercent == 30
                && settings.InfectionPercent == 15
                && settings.DoubleXpPercent == 20
                && !settings.RandomHeavy
            )
            {
                settings.CoopPercent = 40;
                doc["CoopPercent"] = 40;
                changed = true;
            }
            // Only migrate the previous shipped pair. Respect custom intensity or cap.
            if (settings.InfectionIntensity == 35 && settings.InfectionCap == 22)
            {
                settings.InfectionIntensity = settings.InfectionCap = 30;
                doc["InfectionIntensity"] = 30;
                doc["InfectionCap"] = 30;
                changed = true;
            }
            foreach (var entry in JsonSerializer.SerializeToElement(settings).EnumerateObject())
                if (!doc.ContainsKey(entry.Name))
                {
                    doc[entry.Name] = System.Text.Json.Nodes.JsonNode.Parse(
                        entry.Value.GetRawText()
                    );
                    changed = true;
                }
            if (changed)
            {
                try
                {
                    File.WriteAllText(
                        file + ".upgrade",
                        doc.ToJsonString(new JsonSerializerOptions { WriteIndented = true })
                    );
                    File.Move(file + ".upgrade", file, true);
                }
                catch (IOException e)
                {
                    Console.Error.WriteLine(
                        "[Resonance] Could not update events.json: " + e.Message
                    );
                }
                catch (UnauthorizedAccessException e)
                {
                    Console.Error.WriteLine("[Resonance] Read-only events.json: " + e.Message);
                }
            }
            return settings;
        }
        catch (Exception e)
        {
            Console.Error.WriteLine("[Resonance] events disabled: " + e.Message);
            return new()
            {
                EnableInfectedZone = false,
                EnableHeavyInfectedZone = false,
                AllowHeavySelection = false,
                BlackFoxPercent = 0,
                AllowBlackFoxSelection = false,
                HeavyInfectionPercent = 0,
                InfectionPercent = 0,
                DoubleXpPercent = 0,
                CoopPercent = 0,
            };
        }
    }
}

public sealed class RaidEvents(
    EventOdds odds,
    SeasonalEventConfig config,
    string file = null,
    LocationBase factory = null,
    LocationBase laboratory = null,
    LocationBase laboratoryDark = null
)
{
    sealed class Ticket(string raid, string map, string profile, int kind)
    {
        public Ticket()
            : this("", "", "", 0) { }

        public string Raid = raid,
            Map = map,
            Profile = profile;
        public int Kind = kind;
        public string Room = "";
        public DateTime Time = DateTime.UtcNow;
        public bool Bound,
            Grouped,
            Finished,
            ManagedInfection;
        public Squad Squad = new();
        public string Aid = "";
    }

    sealed class Squad
    {
        public string Mark = "";
        public bool Observed;
        public string Id = Guid.NewGuid().ToString("N");
        public HashSet<string> Profiles = new();
        public Dictionary<string, int> Progress = new();
        public int Expected = 1;
    }

    static void Join(Ticket member, Ticket leader)
    {
        leader.Squad.Profiles.UnionWith(member.Squad.Profiles);
        leader.Squad.Expected = Math.Max(member.Squad.Expected, leader.Squad.Expected);
        member.Squad = leader.Squad;
        member.Grouped = leader.Grouped = true;
    }

    readonly object gate = new();

    sealed class Rooms
    {
        public Dictionary<string, History> Recent = new();
        public Dictionary<string, Ticket> Current = new(),
            Groups = new();
        public Dictionary<string, Lobby> Waiting = new();
    }

    public sealed class History
    {
        public int Last = -1,
            Streak;

        public void Record(int kind)
        {
            Streak = Last == kind ? Math.Min(2, Streak + 1) : 1;
            Last = kind;
        }
    }

    public int Draw(
        History history,
        bool supported,
        bool outdoor,
        bool boss,
        bool heavy,
        int? seed = null
    )
    {
        int Pick(int n) => odds.Pick(n, supported, outdoor);
        bool Valid(int k) => !(k == 4 && !boss || k == 10 && !heavy);
        int value = Pick(seed ?? Random.Shared.Next(100));
        bool protect = odds.EventProtection && history.Streak >= 2;
        bool pity = protect && history.Last == 0;
        if (
            Valid(value)
            && (!protect || history.Last != value || !pity && Random.Shared.Next(4) == 0)
        )
            return value;
        var pool = Enumerable
            .Range(0, 100)
            .Select(Pick)
            .Where(k => k != 0 && Valid(k) && (!protect || k != history.Last))
            .ToArray();
        return pool.Length > 0 ? pool[Random.Shared.Next(pool.Length)]
            : Valid(value) ? value
            : 0;
    }

    public static BossLocationSpawn Target(LocationBase loc, string map, string bound = "")
    {
        string[] roles = map switch
        {
            "bigmap" => ["bossBully", "bossKnight"],
            "woods" => ["bossKojaniy", "bossKnight"],
            "interchange" => ["bossKilla"],
            "factory4_day" or "factory4_night" => ["bossTagilla"],
            "rezervbase" => ["bossGluhar"],
            "shoreline" => ["bossSanitar", "bossKnight"],
            "lighthouse" => ["bossKnight"],
            "tarkovstreets" => ["bossBoar", "bossKolontay"],
            _ => [],
        };
        var candidates = loc
            .BossLocationSpawn?.Where(b =>
                b != null
                && roles.Contains(b.BossName, StringComparer.OrdinalIgnoreCase)
                && (
                    string.IsNullOrEmpty(bound)
                    || string.Equals(bound, b.BossName, StringComparison.OrdinalIgnoreCase)
                )
                && b.BossChance > 0
                && b.Time is -1 or 0
                && string.IsNullOrEmpty(b.TriggerName)
                && string.IsNullOrEmpty(b.TriggerId)
                && HuntZones(loc, b).Any()
            )
            .ToArray();
        return candidates?.Length > 0 ? candidates[Random.Shared.Next(candidates.Length)] : null;
    }

    static IEnumerable<string> HuntZones(LocationBase location, BossLocationSpawn row) =>
        (row.BossZone ?? "")
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Where(zone =>
                location.SpawnPointParams == null
                || location.SpawnPointParams.Any(p =>
                    string.Equals(p?.BotZoneName, zone, StringComparison.OrdinalIgnoreCase)
                )
            );

    public static LocationBase ForceHuntTarget(LocationBase location, BossLocationSpawn target)
    {
        // Request a start wave using the native squad and its available zones only.
        var rows = location.BossLocationSpawn.ToList();
        int index = rows.FindIndex(row => ReferenceEquals(row, target));
        if (index < 0 || target == null)
            return location;
        rows[index] = target with
        {
            BossZone = string.Join(",", HuntZones(location, target)),
            BossChance = 100,
            ForceSpawn = true,
            IsRandomTimeSpawn = false,
            Time = -1,
            Delay = 0,
            IgnoreMaxBots = true,
        };
        return location with { BossLocationSpawn = rows };
    }

    sealed class Lobby
    {
        public string Room;
        public DateTime Time;
    }

    static readonly JsonSerializerOptions codec = new()
    {
        IncludeFields = true,
        ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.Preserve,
    };

    static Rooms Load(string path)
    {
        if (path != null && File.Exists(path))
            try
            {
                return JsonSerializer.Deserialize<Rooms>(File.ReadAllText(path), codec) ?? new();
            }
            catch (Exception e)
            {
                Console.Error.WriteLine("[Resonance] room recovery: " + e.Message);
            }
        return new();
    }

    readonly Rooms rooms = Load(file);
    Dictionary<string, Ticket> current => rooms.Current;
    Dictionary<string, Ticket> groups => rooms.Groups;
    Dictionary<string, Lobby> waiting => rooms.Waiting;

    void Save()
    {
        if (file == null)
            return;
        try
        {
            File.WriteAllText(file + ".tmp", JsonSerializer.Serialize(rooms, codec));
            File.Move(file + ".tmp", file, true);
        }
        catch (Exception e)
        {
            Console.Error.WriteLine("[Resonance] room save: " + e.Message);
        }
    }

    void Clean()
    {
        var now = DateTime.UtcNow;
        foreach (var d in new[] { current, groups })
        foreach (
            var k in d.Where(p => p.Value.Time < now.AddHours(-4)).Select(p => p.Key).ToArray()
        )
            d.Remove(k);
        foreach (
            var k in waiting
                .Where(p => p.Value.Time < now.AddMinutes(-5))
                .Select(p => p.Key)
                .ToArray()
        )
            waiting.Remove(k);
    }

    public void Prune()
    {
        lock (gate)
        {
            Clean();
            Save();
        }
    }

    // Server process-local evidence only. Never clear SPT's global InRaid flag.
    readonly Dictionary<string, long> boot = new();
    readonly Dictionary<string, string> interrupted = new();

    public void GameStarted(string user, long stamp, bool inRaid)
    {
        lock (gate)
        {
            if (stamp <= 0 || boot.TryGetValue(user, out var old) && stamp <= old)
                return;
            boot[user] = stamp;
            interrupted.Remove(user);
            if (inRaid && current.TryGetValue(user, out var t) && Standalone(t))
                interrupted[user] = t.Raid;
        }
    }

    static bool Standalone(Ticket t) =>
        !t.Finished
        && !t.Grouped
        && t.Room == ""
        && t.Squad.Expected == 1
        && t.Squad.Profiles.Count == 1;

    public void ResetRecovery(string user)
    {
        lock (gate)
            interrupted.Remove(user);
    }

    public bool RecoverBooking(string user, bool atMenu, bool? fika, string action)
    {
        lock (gate)
            return atMenu
                && fika == false
                && action is "operation" or "uav" or "foxUav"
                && interrupted.TryGetValue(user, out var raid)
                && current.TryGetValue(user, out var t)
                && t.Raid == raid
                && Standalone(t)
                && !waiting.ContainsKey(user);
    }

    static string Room(string host, string code) =>
        host?.Length == 24 && code?.Length == 6 && code.All(char.IsLetterOrDigit)
            ? host + "/" + code
            : "";

    public string PendingReason(string user)
    {
        lock (gate)
            return !current.TryGetValue(user, out var t) ? "no-raid-ticket"
                : t.Finished ? "raid-finished"
                : "waiting-host";
    }

    public int Preview(
        string user,
        string raid,
        bool coop,
        string host,
        string code,
        out string mark
    )
    {
        lock (gate)
        {
            mark = "";
            if (
                string.IsNullOrEmpty(raid)
                || !current.TryGetValue(user, out var t)
                || t.Finished
                || t.Raid != raid
            )
                return -1;
            if (coop || t.Room != "")
            {
                var room = Room(host, code);
                if (
                    room == ""
                    || room != t.Room
                    || !groups.TryGetValue(room + "/" + t.Map, out var owner)
                    || owner.Finished
                    || owner.Squad.Id != t.Squad.Id
                )
                    return -1;
                t = owner;
            }
            mark = t.Squad.Mark;
            return odds.Filter(t.Kind);
        }
    }

    public int Sync(string user, string host, string code, bool prepare)
    {
        lock (gate)
        {
            Clean();
            string room = Room(host, code);
            if (prepare)
            {
                if (room != "")
                    waiting[user] = new Lobby { Room = room, Time = DateTime.UtcNow };
                else
                    waiting.Remove(user);
                Save();
                return -1;
            }
            if (!current.TryGetValue(user, out var ticket) || ticket.Finished)
                return -1;
            if (ticket.Bound && (ticket.Room != "" || room == ""))
                return odds.Filter(ticket.Kind);
            if (room == "" && ticket.Room != "")
            {
                room = ticket.Room;
                host = room.Split('/')[0];
            }
            waiting.Remove(user);
            if (room != "")
            {
                string key = room + "/" + ticket.Map;
                if (host != ticket.Profile && host != user)
                {
                    if (
                        groups.TryGetValue(key, out var shared)
                        && (
                            !shared.Squad.Profiles.Contains(ticket.Profile)
                            || shared.Squad.Id == ticket.Squad.Id
                        )
                    )
                    {
                        Join(ticket, shared);
                        ticket.Kind = odds.Filter(shared.Kind);
                        ticket.Room = room;
                        ticket.Bound = true;
                        Save();
                        return odds.Filter(ticket.Kind);
                    }
                    var owner = current
                        .FirstOrDefault(p => p.Key == host || p.Value.Profile == host)
                        .Value;
                    if (
                        owner == null
                        || owner.Finished
                        || owner.Squad.Profiles.Contains(ticket.Profile)
                            && owner.Squad.Id != ticket.Squad.Id
                        || owner.Map != ticket.Map
                        || Math.Abs((owner.Time - ticket.Time).TotalMinutes) > 15
                        || owner.Room != "" && owner.Room != room
                    )
                        return -1;
                    Join(ticket, owner);
                    ticket.Kind = odds.Filter(owner.Kind);
                    owner.Room = room;
                }
                groups[key] = ticket;
                ticket.Room = room;
            }
            ticket.Bound = true;
            Save();
            return odds.Filter(ticket.Kind);
        }
    }

    public bool Solo(string user, string raid)
    {
        lock (gate)
        {
            if (!current.TryGetValue(user, out var t) || !t.Bound || t.Raid != raid || t.Grouped)
                return false;
            if (t.Room == "")
                return true;
            return (t.Room.StartsWith(t.Profile + "/") || t.Room.StartsWith(user + "/"))
                && !current.Values.Any(x => x != t && x.Room == t.Room && x.Map == t.Map);
        }
    }

    public void Count(string user, int humans)
    {
        lock (gate)
            if (
                current.TryGetValue(user, out var t)
                && humans is > 1 and <= 16
                && humans > t.Squad.Expected
            )
            {
                t.Squad.Expected = humans;
                Save();
            }
    }

    public bool AllowsUav => odds.EnableInfectedZone || odds.EnableHeavyInfectedZone;

    public int Limit(bool heavy, bool squad) =>
        heavy
            ? (squad ? odds.HeavySquadLimit : odds.HeavySoloLimit)
            : (squad ? odds.SquadInfectedLimit : odds.SoloInfectedLimit);

    public string BoundRaid(string user, int kind)
    {
        lock (gate)
            return current.TryGetValue(user, out var t) && t.Bound && !t.Finished && t.Kind == kind
                ? t.Raid
                : "";
    }

    public void FinishRaid(string user, string raid)
    {
        lock (gate)
            if (current.TryGetValue(user, out var t) && t.Raid == raid)
            {
                t.Finished = true;
                Save();
            }
    }

    public string Token(string user)
    {
        lock (gate)
            return current.TryGetValue(user, out var t) ? t.Squad.Id : "";
    }

    public string Mark(string user, string raid = null)
    {
        lock (gate)
            return
                current.TryGetValue(user, out var t)
                && t.Kind is 4 or BlackFox.Event
                && (raid == null || t.Raid == raid)
                ? t.Squad.Mark
                : "";
    }

    public (int Count, int Target, bool Seen) Objective(
        string user,
        string token,
        int amount,
        bool seen
    )
    {
        lock (gate)
        {
            if (
                !current.TryGetValue(user, out var t)
                || !t.Bound
                || t.Finished
                || t.Squad.Id != token
                || t.Kind is not (3 or 4 or 7)
                || amount < 0
            )
                return default;
            var team = t.Squad;
            bool solo = Math.Max(team.Expected, team.Profiles.Count) == 1;
            int goal = t.Kind switch
            {
                3 => solo ? 4 : 10,
                7 => solo ? 600 : 1800,
                _ => Hunt.Trio(team.Mark) ? 3 : 1,
            };
            if (
                seen
                && t.Kind == 4
                && !team.Observed
                && (
                    t.Room == ""
                    || t.Room.StartsWith(user + "/")
                    || t.Room.StartsWith(t.Profile + "/")
                )
            )
            {
                team.Observed = true;
                Console.WriteLine($"[Resonance] target observed map={t.Map} role={team.Mark}");
            }
            // This estimate is for display only. Awards use the end-of-raid victim list.
            if (t.Kind == 4)
            {
                team.Progress[t.Profile] =
                    team.Progress.GetValueOrDefault(t.Profile) | (amount & (goal == 3 ? 7 : 1));
                return (
                    Hunt.Members(team.Progress.Values.Aggregate(0, (a, b) => a | b)),
                    goal,
                    team.Observed
                );
            }
            team.Progress[t.Profile] = Math.Min(
                goal,
                Math.Max(amount, team.Progress.GetValueOrDefault(t.Profile))
            );
            return (Math.Min(goal, team.Progress.Values.Sum()), goal, team.Observed);
        }
    }

    public (int Count, int Target) InfectionProgress(string user, string token, int kills)
    {
        lock (gate)
        {
            if (
                !current.TryGetValue(user, out var t)
                || t.Kind is not (1 or 10)
                || !t.Bound
                || t.Squad.Id != token
                || kills < 0
                || kills > 10000
            )
                return (0, 0);
            var progress = t.Squad.Progress;
            progress[t.Profile] = Math.Max(kills, progress.GetValueOrDefault(t.Profile));
            return (
                progress.Values.Sum(),
                Math.Max(t.Squad.Expected, t.Squad.Profiles.Count) > 1
                    ? (t.Kind == 10 ? 60 : 30)
                    : (t.Kind == 10 ? 30 : 10)
            );
        }
    }

    public bool Aid(string user, string token, string peer)
    {
        lock (gate)
        {
            if (
                !current.TryGetValue(user, out var t)
                || t.Kind != 6
                || t.Squad.Id != token
                || !t.Bound
            )
                return false;
            if (peer == "solo" && t.Squad.Expected == 1 && t.Squad.Profiles.Count == 1)
            {
                t.Aid = t.Profile;
                Save();
                return true;
            }
            if (peer == t.Profile || !t.Squad.Profiles.Contains(peer))
                return false;
            t.Aid = peer;
            Save();
            return true;
        }
    }

    public SquadResult Snapshot(string user, Raid r, int applied, long now)
    {
        lock (gate)
        {
            if (!current.TryGetValue(user, out var t) || t.Raid != r.Id)
                return null;
            if (t.Kind is 1 or 10)
                t.Squad.Progress[t.Profile] = r.Infected;
            var size = Math.Max(t.Squad.Expected, t.Squad.Profiles.Count);
            int bosses = t.Kind == 4 ? (t.Squad.Mark != "" && r.HuntMask != 0 ? 1 : 0) : r.Boss;
            return new(
                t.Squad.Id,
                size,
                t.Kind,
                r.Result,
                r.Kills,
                bosses,
                r.Infected,
                r.Seconds,
                t.Kind == 6 && (size == 1 ? t.Aid == t.Profile : t.Aid != "" && t.Aid != t.Profile),
                applied,
                now
            )
            {
                Mark = t.Kind is 4 or BlackFox.Event ? t.Squad.Mark : "",
                HuntMask = r.HuntMask,
                Guards = r.Guards ?? [],
            };
        }
    }

    public string PmcMap(string user, string raid)
    {
        if (string.IsNullOrWhiteSpace(raid))
            return null;
        // Only PMC starts create tickets. A modded server ID need not encode the side.
        lock (gate)
            if (current.TryGetValue(user, out var t) && t.Raid == raid)
                return t.Map;
        var parts = raid.Split('.');
        return
            parts.Length >= 2
            && !string.IsNullOrWhiteSpace(parts[0])
            && !parts[0].Equals("sandbox_start", StringComparison.OrdinalIgnoreCase)
            && parts[1].Contains("pmc", StringComparison.OrdinalIgnoreCase)
            ? parts[0].ToLowerInvariant()
            : null;
    }

    public bool SkillEvent(string user, string raid)
    {
        lock (gate)
            return current.TryGetValue(user, out var t)
                && t.Raid == raid
                && !t.Finished
                && t.Kind == 11;
    }

    public static double SkillExtra(double before, double after, double rate, bool training)
    {
        if (!double.IsFinite(before) || !double.IsFinite(after) || before < 0 || after <= before)
            return 0;
        double gain = after - before,
            bonus = gain * rate;
        // Only the event portion is capped. Never reduce an existing mod's progress.
        return bonus + (training ? Math.Clamp(5100 - after - bonus, 0, gain) : 0);
    }

    public int Lookup(string user, string raid)
    {
        lock (gate)
            return current.TryGetValue(user, out var ticket) && ticket.Raid == raid
                ? ticket.Kind
                : 0;
    }

    public bool ManagedInfection(string user)
    {
        lock (gate)
            return current.TryGetValue(user, out var t) && t.ManagedInfection && t.Kind is 1 or 10;
    }

    public bool FoxAvailable =>
        odds.BlackFoxPercent > 0
        && laboratoryDark?.BossLocationSpawn?.Any(b => BlackFox.IsLeader(b?.BossName)) == true;
    public bool AllowFoxSelection => odds.AllowBlackFoxSelection && FoxAvailable;
    public bool AllowSelection => odds.EnableHeavyInfectedZone && odds.AllowHeavySelection;

    public bool LobbyReady(string user)
    {
        lock (gate)
            return waiting.TryGetValue(user, out var entry)
                && entry.Time > DateTime.UtcNow.AddMinutes(-5);
    }

    // Read SPT event maps as templates. Never mutate LocationTable or SeasonalEventConfig.
    // Temporary workaround for Civilian_* skins on simplified zombie skeletons.
    static string SafeRole(string role) =>
        string.Equals(role, "infectedCivil", StringComparison.OrdinalIgnoreCase)
            ? "infectedAssault"
            : role;

    static BossLocationSpawn SafeWave(BossLocationSpawn row)
    {
        if (
            SafeRole(row.BossName) == row.BossName
            && SafeRole(row.BossEscortType) == row.BossEscortType
            && row.Supports?.Any(x => SafeRole(x.BossEscortType) != x.BossEscortType) != true
        )
            return row;
        return row with
        {
            BossName = SafeRole(row.BossName),
            BossEscortType = SafeRole(row.BossEscortType),
            Supports = row
                .Supports?.Select(x => x with { BossEscortType = SafeRole(x.BossEscortType) })
                .ToList(),
        };
    }

    static bool CrowdRole(string role) =>
        role is "infectedAssault" or "infectedCivil" or "infectedLaborant" or "infectedPmc";

    static BossLocationSpawn[] Timeline(LocationBase source) =>
        source
            ?.BossLocationSpawn?.Where(x =>
                CrowdRole(x.BossName)
                && CrowdRole(x.BossEscortType)
                && x.BossChance > 0
                && x.Time >= -1
                && x.Time < 86400
                && string.IsNullOrEmpty(x.TriggerName)
                && (x.Supports == null || x.Supports.All(y => CrowdRole(y.BossEscortType)))
            )
            .OrderBy(x => x.Time)
            .ToArray()
        ?? [];

    static bool Complete(BossLocationSpawn[] rows) =>
        rows.Any(x => x.Time == -1) && rows.Any(x => x.Time >= 30);

    static string[] ZoneNames(string value) =>
        (value ?? "").Split(
            ',',
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries
        );

    HashSet<string> BlockedZones(string map, LocationBase loc)
    {
        var blocked = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        // Keep known marksman-only zones even if a spawn mod removed the original waves.
        if (map == "woods")
            blocked.Add("ZoneHighRocks");
        if (loc.Waves != null)
            foreach (var wave in loc.Waves)
                if (wave.WildSpawnType == WildSpawnType.marksman)
                    blocked.UnionWith(ZoneNames(wave.SpawnPoints));
        if (odds.InfectedZoneBlacklist != null)
            foreach (var pair in odds.InfectedZoneBlacklist)
                if (
                    string.Equals(pair.Key, map, StringComparison.OrdinalIgnoreCase)
                    && pair.Value != null
                )
                    foreach (var entry in pair.Value)
                        blocked.UnionWith(ZoneNames(entry));
        foreach (
            var name in ZoneNames(loc.OpenZones)
                .Concat(loc.SpawnPointParams?.Select(x => x.BotZoneName) ?? [])
        )
            if (SniperName(name))
                blocked.Add(name.Trim());
        return blocked;
    }

    static bool SniperName(string name) =>
        name != null
        && (
            name.Contains("snip", StringComparison.OrdinalIgnoreCase)
            || name.Contains("marksman", StringComparison.OrdinalIgnoreCase)
            || name.Contains("snaip", StringComparison.OrdinalIgnoreCase)
        );

    static string[] BotZones(LocationBase loc, HashSet<string> blocked)
    {
        var open = (loc.OpenZones ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        return loc.SpawnPointParams?.Where(p =>
                    !string.IsNullOrWhiteSpace(p.BotZoneName)
                    && p.Categories?.Contains("Bot") == true
                    && !blocked.Contains(p.BotZoneName.Trim())
                    && (open.Count == 0 || open.Contains(p.BotZoneName))
                )
                .Select(p => p.BotZoneName)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(x => x, StringComparer.Ordinal)
                .ToArray()
            ?? [];
    }

    static BossLocationSpawn RestrictInfected(
        BossLocationSpawn row,
        HashSet<string> blocked,
        string[] zones,
        int index
    )
    {
        if (row.BossName?.StartsWith("infected", StringComparison.OrdinalIgnoreCase) != true)
            return row;
        var names = ZoneNames(row.BossZone);
        var keep = names.Where(n => !blocked.Contains(n) && !SniperName(n)).ToArray();
        if (keep.Length == names.Length && (keep.Length != 0 || blocked.Count == 0))
            return row;
        // Blank means unrestricted in EFT. Always redirect a fully excluded wave.
        if (keep.Length == 0)
            keep = ZoneNames(ZoneGroup(zones, index));
        return row with { BossZone = string.Join(",", keep) };
    }

    static string ZoneGroup(string[] zones, int index) =>
        string.Join(
            ",",
            Enumerable
                .Range(0, Math.Min(3, zones.Length))
                .Select(i => zones[(index * 3 + i) % zones.Length])
        );

    static List<BossLocationSpawn> Schedule(
        BossLocationSpawn[] native,
        string[] zones,
        double minutes,
        int limit,
        bool squad
    )
    {
        var result = new List<BossLocationSpawn>();
        double end = Math.Clamp(minutes, 1, 360) * 60;
        void Add(BossLocationSpawn row, double time)
        {
            // Let the game's zone picker choose between local, open bot zones.
            string zone = ZoneGroup(zones, result.Count);
            result.Add(
                row with
                {
                    BossZone = zone,
                    Time = time,
                    IgnoreMaxBots = false,
                    ForceSpawn = false,
                    Supports = row.Supports?.Select(x => x with { }).ToList(),
                }
            );
        }
        // Native groups request a leader and 3-5 escorts. Dynamic crowds are separate.
        int budget = squad ? 25 : 15;
        foreach (var row in native.Where(x => x.Time == -1).Take(Math.Max(1, limit / 6)))
            Add(row, -1);
        var timed = native.Where(x => x.Time > 0).ToArray();
        double last = end - 90;
        int slots = Math.Min(budget - result.Count, (int)(last / 30));
        if (slots <= 0 || timed.Length == 0)
            return result;
        // Keep the template's bursts and pauses. A larger squad budget replays
        // the timed sequence only, never the opening groups.
        int Row(int i) =>
            slots >= timed.Length || slots == 1
                ? i % timed.Length
                : (int)Math.Round((double)i * (timed.Length - 1) / (slots - 1));
        double Stamp(int i) =>
            (i / timed.Length) * Convert.ToDouble(timed[^1].Time)
            + Convert.ToDouble(timed[Row(i)].Time);
        double scale = last / Stamp(slots - 1);
        for (int i = 0; i < slots; i++)
            Add(timed[Row(i)], Math.Floor(Stamp(i) * scale + 1e-7));
        return result;
    }

    public void Start(
        string user,
        string profile,
        StartLocalRaidRequestData request,
        StartLocalRaidResponseData response,
        bool enabled,
        Func<bool, bool> activate = null,
        Func<bool, bool> activateFox = null
    )
    {
        lock (gate)
        {
            interrupted.Remove(user);
            Clean();
            string map = request.Location?.ToLowerInvariant();
            if (
                !enabled
                || string.IsNullOrEmpty(map)
                || map == "sandbox_start"
                || !string.Equals(request.PlayerSide, "pmc", StringComparison.OrdinalIgnoreCase)
                || response?.LocationLoot == null
                || string.IsNullOrEmpty(response.ServerId)
            )
            {
                if (string.Equals(request.PlayerSide, "pmc", StringComparison.OrdinalIgnoreCase))
                    Console.Error.WriteLine(
                        $"[Resonance] raid registration skipped active={enabled} map={map} location={response?.LocationLoot != null} hasId={!string.IsNullOrEmpty(response?.ServerId)}"
                    );
                current.Remove(user);
                waiting.Remove(user);
                Save();
                return;
            }
            var loc = response.LocationLoot;
            var halloween = loc.Events?.Halloween2024;
            List<BossLocationSpawn> waves = null;
            if (config?.EventBossSpawns?.TryGetValue("halloweenzombies", out var maps) == true)
                maps.TryGetValue(map, out waves);
            bool supported = halloween != null && waves?.Count > 0;
            bool infected = halloween?.InfectionPercentage > 0;
            string room = waiting.Remove(user, out var lobby) ? lobby.Room : "",
                key = room + "/" + map;
            // A lobby code may be reused. Retire its lookup, keeping old tickets for late settlements.
            if (
                room != ""
                && groups.TryGetValue(key, out var oldGroup)
                && oldGroup.Squad.Profiles.Contains(profile)
                && (
                    !current.TryGetValue(user, out var previous)
                    || previous.Raid != response.ServerId
                )
            )
            {
                groups.Remove(key);
                foreach (var old in current.Values)
                    if (old.Squad.Id == oldGroup.Squad.Id)
                        old.Room = "";
            }
            int kind;
            bool owner =
                room == "" || room.StartsWith(user + "/") || room.StartsWith(profile + "/");
            bool outdoor =
                !map.StartsWith("factory") && map != "laboratory" && !map.EndsWith("_event");
            var source =
                supported && outdoor && !infected && odds.EnableHeavyInfectedZone ? factory : null;
            var native = Timeline(source);
            if (
                supported
                && outdoor
                && !infected
                && odds.EnableHeavyInfectedZone
                && !Complete(native)
            )
            {
                source = laboratory;
                native = Timeline(source);
            }
            var blocked =
                supported && outdoor && !infected ? BlockedZones(map, loc) : new HashSet<string>();
            var zones = supported && outdoor && !infected ? BotZones(loc, blocked) : [];
            bool canHeavy =
                Complete(native)
                && zones.Length > 0
                && double.IsFinite(loc.EscapeTimeLimit)
                && loc.EscapeTimeLimit > 0;
            bool eligible = owner && AllowSelection && canHeavy;
            var previousTicket = current.GetValueOrDefault(user);
            var sharedTicket =
                previousTicket?.Raid == response.ServerId ? previousTicket
                : room == "" ? null
                : groups.GetValueOrDefault(key)
                    ?? current.Values.FirstOrDefault(x => x.Room == room && x.Map == map);
            var target = Target(loc, map, sharedTicket?.Squad.Mark);
            var fox =
                map == "laboratory" && odds.BlackFoxPercent > 0
                    ? BlackFox.Plan(loc, laboratoryDark)
                    : null;
            bool rolled = false;
            string ownerKey = room == "" ? profile : room.Split('/')[0];
            var history = rooms.Recent.GetValueOrDefault(ownerKey) ?? new History();
            if (current.TryGetValue(user, out var prior) && prior.Raid == response.ServerId)
                kind = prior.Kind;
            else if (
                owner
                && !(room != "" && groups.ContainsKey(key))
                && (
                    fox != null && AllowFoxSelection
                        ? activateFox?.Invoke(room != "") == true
                        : eligible && activate?.Invoke(room != "") == true
                )
            )
            {
                kind = fox != null ? BlackFox.Event : 10;
                // A joining client may have requested its location before the simulation host.
                if (room != "")
                    foreach (
                        var member in current.Values.Where(t => t.Room == room && t.Map == map)
                    )
                        member.Kind = kind;
            }
            else if (room != "" && groups.TryGetValue(key, out var entry))
                kind = entry.Kind;
            else if (
                room != ""
                && current.Values.FirstOrDefault(t => t.Map == map && t.Room == room) is { } peer
            )
                kind = peer.Kind;
            else if (infected)
                kind = 1;
            else
            {
                kind =
                    fox != null && Random.Shared.Next(100) < odds.BlackFoxPercent
                        ? BlackFox.Event
                        : Draw(history, supported, outdoor, target != null, canHeavy);
                rolled = true;
            }
            kind = odds.Filter(kind);
            if (kind == BlackFox.Event)
            {
                if (fox != null)
                {
                    response.LocationLoot = loc = loc with
                    {
                        BossLocationSpawn = loc.BossLocationSpawn.Append(fox).ToList(),
                    };
                    Console.WriteLine(
                        $"[Resonance] Black Fox requested map={map} role={fox.BossName} guards={fox.BossEscortAmount} zones={fox.BossZone}"
                    );
                }
                else if (loc.BossLocationSpawn?.Any(b => BlackFox.IsLeader(b?.BossName)) != true)
                    kind = 0;
            }
            if (kind == 4 && target != null)
            {
                response.LocationLoot = loc = ForceHuntTarget(loc, target);
                Console.WriteLine(
                    $"[Resonance] decapitation requested map={map} role={target.BossName} chance=100"
                );
            }
            if (rolled)
            {
                history.Record(kind);
                rooms.Recent[ownerKey] = history;
            }
            Console.WriteLine(
                $"[Resonance] event start map={map} kind={kind} source={(rolled ? "roll" : infected ? "native" : "booking/room/retry")} room={room != ""}"
            );
            if (kind is 1 or 10 && !infected)
            {
                if (!supported || !outdoor || zones.Length == 0 || (kind == 10 && !canHeavy))
                    kind = 0;
                else
                {
                    bool heavy = kind == 10;
                    var settings = config
                        .Events?.FirstOrDefault(e =>
                            string.Equals(e.Name, "halloween", StringComparison.OrdinalIgnoreCase)
                        )
                        ?.Settings;
                    bool squad = room != "";
                    double intensity = heavy
                        ? 100
                        : Math.Min(odds.InfectionIntensity, odds.InfectionCap);
                    int limit = Limit(heavy, squad);
                    var crowd = heavy ? (source?.Events?.Halloween2024 ?? halloween) : halloween;
                    var cooldown = heavy ? crowd.CrowdCooldownPerPlayerSec : 180;
                    response.LocationLoot = loc = heavy
                        ? loc with
                        {
                            Waves = [],
                            BossLocationSpawn = [],
                            MinMaxBots = [],
                            NewSpawn = false,
                            OfflineNewSpawn = false,
                            BotMax = loc.BotMax > 0 ? Math.Min(loc.BotMax, limit) : limit,
                            BotMaxPvE = loc.BotMaxPvE > 0 ? Math.Min(loc.BotMaxPvE, limit) : limit,
                        }
                        : loc with
                        { };
                    if (heavy)
                    {
                        if (loc.NonWaveGroupScenario is { } scenario)
                            loc.NonWaveGroupScenario = scenario with
                            {
                                IsEnabled = false,
                                Chance = 0,
                            };
                        loc.BotEasy = loc.BotNormal = loc.BotHard = loc.BotImpossible = 0;
                    }
                    var rules = settings?.LocationOverrides?.GetValueOrDefault(map);
                    var exempt = settings?.ZombieSettings?.UnscaledBosses;
                    var existing = loc.BossLocationSpawn ?? new();
                    if (!heavy && settings?.ZombieSettings != null)
                    {
                        existing = existing
                            .Select(b =>
                            {
                                if (
                                    string.IsNullOrEmpty(b.BossName)
                                    || b.BossName.StartsWith(
                                        "infected",
                                        StringComparison.OrdinalIgnoreCase
                                    )
                                )
                                    return b;
                                if (rules?.ZeroChanceBosses?.Contains(b.BossName) == true)
                                    return b with { BossChance = 0 };
                                if (
                                    intensity >= 100
                                    || exempt?.Contains(b.BossName) == true
                                    || b.BossChance == null
                                )
                                    return b;
                                return b with
                                {
                                    BossChance = Math.Ceiling(
                                        b.BossChance.Value * (100 - intensity) / 100d
                                    ),
                                };
                            })
                            .ToList();
                    }
                    // Apply native faction relations for the event, retaining unrelated custom roles.
                    if (
                        loc.BotLocationModifier is { } modifier
                        && rules?.AdditionalHostilitySettings is { } overrides
                    )
                    {
                        var rows =
                            modifier.AdditionalHostilitySettings?.ToList()
                            ?? new List<AdditionalHostilitySettings>();
                        foreach (var rule in overrides)
                        {
                            if (string.IsNullOrEmpty(rule.BotRole))
                                continue;
                            rows.RemoveAll(r =>
                                string.Equals(
                                    r.BotRole,
                                    rule.BotRole,
                                    StringComparison.OrdinalIgnoreCase
                                )
                            );
                            rows.Add(rule with { });
                        }
                        loc.BotLocationModifier = modifier with
                        {
                            AdditionalHostilitySettings = rows,
                        };
                    }
                    // SPT compares against pre-existing bosses only. Repeated seasonal rows are distinct.
                    var existingNames = existing
                        .Where(x => x.TriggerName != "botEvent")
                        .Select(x => x.BossName)
                        .ToHashSet(StringComparer.OrdinalIgnoreCase);
                    var added = heavy
                        ? Schedule(native, zones, loc.EscapeTimeLimit, limit, squad)
                        : waves
                            .Where(x => !existingNames.Contains(x.BossName))
                            .Select(x => x with { })
                            .ToList();
                    loc.BossLocationSpawn = existing
                        .Concat(added)
                        .Select(SafeWave)
                        .Select((row, index) => RestrictInfected(row, blocked, zones, index))
                        .ToList();
                    Console.WriteLine(
                        $"[Resonance] infected zones map={map} excluded={string.Join(",", blocked)} eligible={string.Join(",", zones)}"
                    );
                    loc.Events = loc.Events with
                    {
                        Halloween2024 = halloween with
                        {
                            InfectionPercentage = intensity,
                            CrowdAttackSpawnParams = (
                                crowd.CrowdAttackSpawnParams ?? halloween.CrowdAttackSpawnParams
                            )
                                ?.GroupBy(x => (Role: SafeRole(x.Role), x.Difficulty))
                                .Select(group =>
                                    group.First() with
                                    {
                                        Role = group.Key.Role,
                                        Weight = group.Sum(x => x.Weight),
                                    }
                                )
                                .ToList(),
                            CrowdCooldownPerPlayerSec = cooldown,
                            MaxCrowdAttackSpawnLimit = Math.Min(
                                halloween.MaxCrowdAttackSpawnLimit,
                                limit
                            ),
                        },
                    };
                    Console.WriteLine(
                        $"[Resonance] Halloween map={map} heavy={heavy} intensity={intensity} squad={squad} cooldown={cooldown} crowdLimit={loc.Events.Halloween2024.MaxCrowdAttackSpawnLimit} waves={added.Count} zones={zones.Length} last={added.LastOrDefault()?.Time} botMax={loc.BotMax} template={(heavy ? (ReferenceEquals(source, factory) ? "factory_event" : "laboratory_event") : "seasonal")} firstTimed={added.FirstOrDefault(x => x.Time > 0)?.Time}"
                    );
                }
            }
            var ticket = new Ticket(response.ServerId, map, profile, kind)
            {
                Room = room,
                ManagedInfection = !infected && kind is 1 or 10,
            };
            if (prior?.Raid == response.ServerId)
            {
                ticket.ManagedInfection = prior.ManagedInfection;
                ticket.Finished = prior.Finished;
                ticket.Grouped = prior.Grouped;
                ticket.Bound = prior.Bound;
                ticket.Room = prior.Room;
            }
            if (ticket.Room != "")
                foreach (var pair in current)
                    if (pair.Key != user && pair.Value.Room == ticket.Room && pair.Value.Map == map)
                        pair.Value.Grouped = ticket.Grouped = true;
            ticket.Squad.Profiles.Add(profile);
            if (prior?.Raid == response.ServerId)
            {
                ticket.Squad = prior.Squad;
                ticket.Aid = prior.Aid;
            }
            else if (room != "")
            {
                var known =
                    groups.GetValueOrDefault(key)
                    ?? current.Values.FirstOrDefault(x => x.Room == room && x.Map == map);
                if (known != null)
                    Join(ticket, known);
            }
            if (kind == 4 && target != null && ticket.Squad.Mark == "")
                ticket.Squad.Mark = target.BossName;
            if (kind == BlackFox.Event)
                ticket.Squad.Mark = BlackFox.Leader;
            current[user] = ticket;
            if (room != "" && (room.StartsWith(profile + "/") || room.StartsWith(user + "/")))
                groups[key] = ticket;
            Save();
        }
    }
}
