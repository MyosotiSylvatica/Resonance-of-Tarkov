using System;
using System.Linq;
using Echo;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Match;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Utils;

static class EventTests
{
    sealed class NoRoll : Random
    {
        public override int Next(int maxValue) => maxValue - 1;
    }

    sealed class AllRoll : Random
    {
        public override int Next(int maxValue) => 0;
    }

    sealed class Sequence(params int[] rolls) : Random
    {
        int index;

        public override int Next(int maxValue)
        {
            int n = rolls[index++];
            return n >= 0 && n < maxValue ? n : throw new Exception("Roll range");
        }
    }

    public static void Run()
    {
        if (
            Fortune.Draw(1, "SURVIVED", new Sequence(14, 3)) != (5, -1)
            || Fortune.Draw(1, "DEAD", new Sequence(15, 2, 1)) != (0, Market.Boxes[3])
            || Fortune.Draw(1, "KILLED", new Sequence(14, 2, 0)) != (5, Market.Boxes[0])
            || Fortune.Draw(1, "SURVIVED", new Sequence(15, 3)) != (0, -1)
        )
            throw new Exception("Independent luck rolls");
        if (
            Fortune.Modifier([26]) != 1
            || Fortune.Modifier([27]) != -1
            || Fortune.Modifier([]) != 0
            || Fortune.Draw(1, "SURVIVED", new AllRoll()) != (5, Market.Boxes[0])
            || Fortune.Draw(1, "KILLED", new AllRoll()).coins != 5
            || Fortune.Draw(1, "RUNNER", new AllRoll()) != (0, -1)
            || Fortune.Draw(-1, "SURVIVED", new AllRoll()) != (0, -1)
            || Fortune.Draw(1, "DEAD", new NoRoll()) != (0, -1)
        )
            throw new Exception("Fortune eligibility");
        foreach (int sign in new[] { -1, 0, 1 })
        foreach (bool heavyTest in new[] { false, true })
        {
            int endRoll = (heavyTest ? 1530 : 860) * (100 + sign * 15);
            if (
                InfectionLoot.AdjustedTier(heavyTest, endRoll - 1, sign) != 0
                || InfectionLoot.AdjustedTier(heavyTest, endRoll, sign) != -1
                || InfectionLoot.Roll(10, 100, new NoRoll(), out _, sign).Count != 8
                || InfectionLoot.Roll(10, 100, new AllRoll(), out var black, sign).Count != 15
                || black[4] != 15
            )
                throw new Exception("Fortune thresholds");
        }
        Console.WriteLine("Fortune thresholds, eligibility, guarantees and cap passed");
        {
            if (
                HordePolicy.RetryDelay(1) != 6
                || HordePolicy.RetryDelay(2) != 12
                || HordePolicy.RetryDelay(3) != 24
                || HordePolicy.RetryDelay(99) != 24
            )
                throw new Exception("retry backoff");
            if (
                !HordePolicy.KeepRoute(false, 35, 9)
                || HordePolicy.KeepRoute(true, 0, 1)
                || HordePolicy.KeepRoute(false, 36, 1)
                || HordePolicy.KeepRoute(false, 0, 10)
            )
                throw new Exception("repath gates");
            foreach (bool slow in new[] { true, false })
            {
                if (
                    HordePolicy.ExtendRoute(false, 59 * 59, 49, 2, slow)
                    || HordePolicy.ExtendRoute(true, 150 * 150, 0, 3, slow)
                    || HordePolicy.ExtendRoute(false, 150 * 150, 400, 2, slow)
                    || HordePolicy.ExtendRoute(false, 150 * 150, 0, 16, slow)
                    || !HordePolicy.ExtendRoute(false, 150 * 150, 81, 11, slow)
                    || HordePolicy.ExtendRoute(false, 110 * 110, 225, 5, slow) != slow
                    || HordePolicy.ExtendRoute(false, 110 * 110, 225, 6, slow)
                )
                    throw new Exception("route safety");
            }
            int Sim(float distance, bool slow, bool adaptive)
            {
                int n = 0,
                    last = -20;
                for (int t = 0; t < 60; t++)
                {
                    int age = t - last;
                    if (age < 2 || HordePolicy.KeepRoute(false, 9 * age * age, age))
                        continue;
                    if (
                        adaptive
                        && HordePolicy.ExtendRoute(
                            false,
                            distance * distance,
                            9 * age * age,
                            age,
                            slow
                        )
                    )
                        continue;
                    n++;
                    last = t;
                }
                return n;
            }
            if (
                Sim(40, true, true) != Sim(40, true, false)
                || Sim(130, true, true) >= Sim(130, false, true)
                || Sim(130, false, true) >= Sim(130, false, false)
            )
                throw new Exception("route simulation");
            Console.WriteLine(
                $"Route 60s simulated moving target: base={Sim(130, false, false)} near={Sim(40, true, true)} far={Sim(130, false, true)} costlyFar={Sim(130, true, true)}"
            );
            for (int k = 0; k <= 10; k++)
                foreach (bool owner in new[] { true, false })
                foreach (int pct in new[] { 0, 22 })
                foreach (string key in new[] { "", "raid" })
                {
                    if (
                        NativeRaidPolicy.Eligible(k, owner, key, pct)
                        != ((k == 1 || k == 10) && owner && pct == 22 && key == "raid")
                    )
                        throw new Exception("native scope");
                }
            if (
                !NativeRaidPolicy.Request(false, false, false)
                || NativeRaidPolicy.Request(true, false, false)
                || NativeRaidPolicy.Request(false, true, false)
                || NativeRaidPolicy.Request(false, false, true)
            )
                throw new Exception("native duplicate");
            Console.WriteLine("Native raid scope and duplicate gates passed");
            var cc = new CrowdClock();
            if (
                cc.Due(12, 10)
                || cc.Due(12, 11)
                || cc.Due(18, 25)
                || !cc.Due(18, 40)
                || cc.Due(41, 45)
                || !cc.Due(41, 60)
                || !cc.Due(41, 75)
                || !cc.Due(41, 90)
                || new CrowdClock().Due(41, 95)
            )
                throw new Exception("timer fallback");
            cc.Result(41, 90);
            if (cc.Due(41, 91) || !cc.Due(41, 92))
                throw new Exception("timer backoff");
            cc.Result(96, 92);
            for (int i = 96; i < 600; i += 4)
                if (cc.Due(i, i - 1) || cc.Due(i, i))
                    throw new Exception("native double tick");
            Console.WriteLine("Crowd clock: fresh, advancing, stalled, bounded and reset passed");
            var due = new float[22];
            var sent = new int[22];
            int index = 0;
            for (int tick = 0; tick < 1200; tick++)
            {
                float time = tick * HordePolicy.PatrolInterval;
                for (int step = 0; step < HordePolicy.PatrolSlice; step++)
                {
                    int who = index++ % 22;
                    if (who < 4 || time < due[who])
                        continue;
                    sent[who]++;
                    due[who] = time + (who < 6 ? HordePolicy.RetryDelay(sent[who]) : 2);
                    break;
                }
            }
            for (int k = 4; k < 22; k++)
                if (k < 6 ? sent[k] < 5 || sent[k] > 6 : sent[k] < 34)
                    throw new Exception("patrol starvation or retry storm");
            Console.WriteLine("Patrol simulation passed: 4 humans, 18 infected, 2 failing routes");
        }
        if (
            HordePolicy.NearbyDeficit(1, false, 0, 5, 10) != 4
            || HordePolicy.NearbyDeficit(2, true, 0, 9, 18) != 9
            || HordePolicy.NearbyDeficit(2, true, 10, 10, 18) != 0
            || HordePolicy.NearbyDeficit(1, true, 0, 0, 14) != 7
            || HordePolicy.NearbyDeficit(0, true, 0, 0, 14) != 0
        )
            throw new Exception("local pressure");
        for (int limit6 = 1; limit6 <= 18; limit6++)
        for (int alive6 = 0; alive6 <= 20; alive6++)
            if (
                HordePolicy.NearbyDeficit(2, true, 0, alive6, limit6) > Math.Max(0, limit6 - alive6)
            )
                throw new Exception("local cap");
        if (
            !HordePolicy.InRing(80)
            || !HordePolicy.InRing(45)
            || !HordePolicy.InRing(150)
            || HordePolicy.InRing(151)
            || HordePolicy.InRing(44)
            || !HordePolicy.Pursue(false, 150 * 150)
            || HordePolicy.Pursue(false, 161 * 161)
            || !HordePolicy.Pursue(true, 400 * 400)
            || HordePolicy.Pursue(true, 1)
            || HordePolicy.ZoneScore(55, 60, 80, 6, true)
                >= HordePolicy.ZoneScore(105, 110, 115, 0, false)
        )
            throw new Exception("UAV zones");
        foreach (bool heavy287 in new[] { true, false })
        {
            int[] freq = new int[4];
            for (int roll = 0; roll < 10000; roll++)
            {
                int t = InfectionLoot.Tier(heavy287, roll);
                if (t >= 0)
                    freq[t]++;
            }
            if (
                !freq.SequenceEqual(
                    heavy287 ? new[] { 1000, 400, 100, 30 } : new[] { 600, 200, 50, 10 }
                )
            )
                throw new Exception("loot rates");
        }
        if (
            InfectionLoot.Roll(1, 100, new NoRoll(), out var floors).Count != 8
            || !floors.SequenceEqual(new[] { 5, 2, 1, 0, 0 })
            || InfectionLoot.Roll(10, 100, new AllRoll(), out var rare).Count != 15
            || rare[4] != 15
            || InfectionLoot.Roll(1, 100, new AllRoll(), out var basic).Count != 15
            || basic[4] != 0
            || InfectionLoot.Roll(0, 100, new AllRoll(), out _).Count != 0
            || InfectionLoot.Roll(10, 0, new AllRoll(), out _).Count != 0
        )
            throw new Exception("loot guarantees");
        Console.WriteLine(
            "Infected loot probabilities, guarantees, cap, exclusions and UAV zone tests passed"
        );
        if (
            HordePolicy.ZoneScore(24, 55, 60, 0, false) != float.MaxValue
            || HordePolicy.ZoneScore(50, 180, 220, 0, false) != float.MaxValue
            || HordePolicy.ZoneScore(55, 55, 70, 5, true)
                <= HordePolicy.ZoneScore(45, 75, 95, 0, false)
        )
            throw new Exception("zone scoring");
        foreach (int humans282 in new[] { 1, 2 })
            for (int initial = 0; initial <= 18; initial++)
            for (int budget282 = 0; budget282 <= 10; budget282++)
            {
                int pending282 = budget282,
                    n282 = initial;
                for (int k = 0; k < 5; k++)
                {
                    int add = HordePolicy.Slice(pending282, n282, humans282);
                    if (add < 0 || add > 3)
                        throw new Exception("slice");
                    pending282 -= add;
                    n282 += add;
                }
                if (
                    n282 - initial
                    != Math.Min(budget282, Math.Max(0, (humans282 == 1 ? 14 : 18) - initial))
                )
                    throw new Exception("capacity");
            }
        Console.WriteLine("Zone safety, spread and 418 wave budgets passed");
        foreach (bool raidHeavy in new[] { false, true })
        foreach (int players in new[] { 1, 2 })
        {
            var clockRng = new Random(17);
            int limit = HordePolicy.DefaultLimit(raidHeavy, players > 1);
            int last = 0;
            for (int sec = 5; sec < 2400; )
            {
                int count = HordePolicy.Amount(
                    players,
                    0,
                    sec > 5,
                    clockRng.Next(12),
                    raidHeavy,
                    limit
                );
                if (HordePolicy.Slice(count, 0, players, limit) != 3)
                    throw new Exception("empty raid refill");
                int delay = HordePolicy.Delay(raidHeavy, players > 1, clockRng);
                if (delay < 15 || delay > (raidHeavy ? 29 : 50))
                    throw new Exception("raid interval");
                last = sec;
                sec += delay;
            }
            if (last < 2350)
                throw new Exception("late wave");
        }
        var r28 = new Random(1);
        foreach (int h in new[] { 1, 2, 6 })
            for (int n = 0; n < 12; n++)
            {
                bool party = h > 1;
                int cap = party ? 18 : 14;
                if (
                    HordePolicy.Amount(h, 0, false, n, true) != (party ? 10 : 6)
                    || HordePolicy.Amount(h, 0, true, n, true) != (party ? 6 + n % 4 : 4 + n % 3)
                )
                    throw new Exception("first and recurring wave");
                int batch = HordePolicy.Amount(h, 0, true, n, true);
                if (batch < (party ? 6 : 4) || batch > (party ? 9 : 6))
                    throw new Exception("wave size");
                for (int alive = 0; alive <= 20; alive++)
                    if (HordePolicy.Amount(h, alive, true, n, true) > Math.Max(0, cap - alive))
                        throw new Exception("cap");
                int interval28 = HordePolicy.Delay(true, party, r28);
                if (interval28 < (party ? 15 : 18) || interval28 > (party ? 25 : 29))
                    throw new Exception("interval");
            }
        var sync = new SyncWindow();
        sync.Begin(0);
        if (
            sync.StartRequest(0, false)
            || !sync.StartRequest(1, false)
            || sync.StartRequest(5, true)
            || sync.StartRequest(15, true)
            || sync.Sent != 1
            || !sync.Expired(25)
        )
            throw new Exception("slow sync");
        sync.Begin(0);
        for (int k = 0; k < 25; k++)
            sync.StartRequest(k, false);
        if (sync.Sent != 5)
            throw new Exception("retry count");
        sync.Stop();
        if (sync.StartRequest(30, false))
            throw new Exception("late request");
        Console.WriteLine("Slow network, retry cap and timeout passed");
        var parser = new JsonUtil([
            new SPTarkov.Server.Core.Utils.Json.SptJsonConverterRegistrator(),
        ]);
        var data = System.Environment.GetEnvironmentVariable("ROT_RUNTIME") + @"/SPT_Data/";
        var config = parser.DeserializeFromFile<SeasonalEventConfig>(
            data + "configs/seasonalevents.json"
        );
        BlackFoxTests.Run(parser, data);
        DecapTests.Run(parser, data);
        var loc = parser.DeserializeFromFile<LocationBase>(
            data + "database/locations/bigmap/base.json"
        );
        if (typeof(Engine).Assembly.GetType("Echo.InfectedVitals") != null)
            throw new Exception("global health override");
        Console.WriteLine("Global infected health override absent");
        var odds = new EventOdds();
        var split = Enumerable.Range(0, 100).Select(n => odds.Pick(n, true)).ToArray();
        if (
            !Enumerable
                .Range(0, 9)
                .Select(k => split.Count(v => v == k))
                .SequenceEqual(new[] { 25, 15, 10, 8, 8, 6, 6, 6, 6 })
        )
            throw new Exception("event distribution");
        var selector = new RaidEvents(odds, config);
        if (
            selector.Draw(new() { Last = 0, Streak = 2 }, true, true, true, false, 99) == 0
            || selector.Draw(new(), true, true, false, false, 43) is 0 or 4
        )
            throw new Exception("pity or missing boss");
        foreach (
            var zone in new[]
            {
                "lighthouse",
                "interchange",
                "factory4_day",
                "factory4_night",
                "bigmap",
                "woods",
                "tarkovstreets",
                "shoreline",
                "rezervbase",
                "sandbox",
                "laboratory",
            }
        )
        {
            var mapData = parser.DeserializeFromFile<LocationBase>(
                data + "database/locations/" + zone + "/base.json"
            );
            var selected = RaidEvents.Target(mapData, zone);
            if (zone is "sandbox" or "laboratory")
            {
                if (selected != null)
                    throw new Exception("invalid hunt " + zone);
                continue;
            }
            if (
                selected == null
                || Hunt.Name(selected.BossName) == ""
                || zone == "lighthouse" && !Hunt.Trio(selected.BossName)
            )
                throw new Exception("hunt " + zone);
        }
        var huntTeam = new RaidEvents(
            new EventOdds
            {
                CoopPercent = 100,
                DoubleXpPercent = 0,
                InfectionPercent = 0,
            },
            config
        );
        string huntLead = "1234567890abcdef12345678",
            huntMate = "1234567890abcdef12345679";
        var huntRequest = new StartLocalRaidRequestData { Location = "bigmap", PlayerSide = "Pmc" };
        var savedChance = loc.BossLocationSpawn.Select(x => x.BossChance).ToArray();
        for (int round = 0; round < 250; round++)
        {
            huntTeam.Sync(huntLead, huntLead, "HNT001", true);
            var huntResponse = new StartLocalRaidResponseData
            {
                ServerId = "trial" + round,
                LocationLoot = loc,
            };
            huntTeam.Start(huntLead, huntLead, huntRequest, huntResponse, true);
            if (huntTeam.Lookup(huntLead, huntResponse.ServerId) != 4)
                continue;
            if (
                huntResponse.LocationLoot.BossLocationSpawn.Count(b =>
                    b.BossName == huntTeam.Mark(huntLead)
                    && b.ForceSpawn == true
                    && b.BossChance == 100
                ) != 1
                || huntResponse
                    .LocationLoot.BossLocationSpawn.Zip(loc.BossLocationSpawn)
                    .Count(pair => !ReferenceEquals(pair.First, pair.Second)) != 1
                || !savedChance.SequenceEqual(loc.BossLocationSpawn.Select(x => x.BossChance))
            )
                throw new Exception("boss map leak");
            using var bossDoc = System.Text.Json.JsonDocument.Parse(
                parser.Serialize(huntResponse, false)
            );
            var forced = bossDoc
                .RootElement.GetProperty("locationLoot")
                .GetProperty("BossLocationSpawn")
                .EnumerateArray()
                .Single(b => b.GetProperty("BossName").GetString() == huntTeam.Mark(huntLead));
            if (
                !forced.GetProperty("ForceSpawn").GetBoolean()
                || forced.GetProperty("BossChance").GetDouble() != 100
            )
                throw new Exception("boss wire");
            huntTeam.Sync(huntMate, huntLead, "HNT001", true);
            huntTeam.Start(
                huntMate,
                huntMate,
                huntRequest,
                new() { ServerId = "guest", LocationLoot = loc },
                true
            );
            if (
                huntTeam.Preview(huntMate, "guest", true, huntLead, "HNT001", out var shown) != 4
                || shown != huntTeam.Mark(huntLead)
                || huntTeam.Preview(huntMate, "guest", true, huntLead, "HNT002", out _) != -1
                || huntTeam.Preview(huntMate, "old", true, huntLead, "HNT001", out _) != -1
            )
                throw new Exception("loading preview scope");
            if (
                huntTeam.Mark(huntMate) != huntTeam.Mark(huntLead)
                || huntTeam.Lookup(huntMate, "guest") != 4
            )
                throw new Exception("shared mark");
            huntTeam.Sync(huntLead, huntLead, "HNT001", false);
            huntTeam.Sync(huntMate, huntLead, "HNT001", false);
            string roomToken = huntTeam.Token(huntLead);
            if (
                huntTeam.Objective(huntLead, "wrong", 1, true).Target != 0
                || !huntTeam.Objective(huntLead, roomToken, 1, true).Seen
                || huntTeam.Objective(huntMate, roomToken, 1, false).Count != 1
            )
                throw new Exception("hunt progress isolation");
            break;
        }
        if (huntTeam.Mark(huntLead) == "")
            throw new Exception("missing mark");
        var hunter = new SquadResult("hunt", 2, 4, "SURVIVED", 1, 1, 0, 120, false, 0, 1)
        {
            Mark = "bossBully",
            Guards = ["g1", "g1"],
        };
        var ally = hunter with { Guards = ["g1", "g2"], HuntMask = 1 };
        var huntState = new State();
        if (
            Coop.Evaluate(huntState, hunter, [hunter], 5).Tc != 0
            || Coop.Evaluate(huntState, hunter, [hunter, ally], 6).Tc != 31
            || Coop.Evaluate(huntState, hunter, [hunter, ally], 7).Tc != 0
            || Hunt.Guard("bossBully", "assault")
        )
            throw new Exception("guards and unrelated boss");
        foreach (var member in new[] { "bossKnight", "followerBigPipe", "followerBirdEye" })
        {
            var firstDog = new SquadResult("trio", 2, 4, "SURVIVED", 1, 0, 0, 120, false, 0, 1)
            {
                Mark = "bossKnight",
                HuntMask = Hunt.Member("bossKnight", member),
            };
            var others = firstDog with { HuntMask = 7 };
            if (
                Coop.Evaluate(huntState, firstDog, [firstDog], 5).Tc != 25
                || Coop.Evaluate(huntState, firstDog, [firstDog, others], 6).Tc != 20
                || Coop.Evaluate(huntState, firstDog, [firstDog, others], 7).Tc != 0
            )
                throw new Exception("trio " + member);
        }
        Console.WriteLine("Hunt 11 maps, shared target, guard dedup, trio, pity and odds passed");
        if (
            Enumerable.Range(0, 100).Count(r => odds.Pick(r, true) == 1) != 15
            || Enumerable.Range(0, 100).Count(r => odds.Pick(r, true) == 2) != 10
            || split.Count(v => v == 11) != 10
            || Enumerable.Range(0, 100).Count(r => odds.Pick(r, false) == 1) != 0
        )
            throw new Exception("odds");
        if (
            Enumerable
                .Range(0, 100)
                .Any(x => odds.Pick(x, true) == 10 || odds.Pick(x, true, false) is 1 or 10)
        )
            throw new Exception("default infection map and booking");
        for (int cap = 1; cap <= 18; cap++)
        for (int alive = 0; alive <= 20; alive++)
            if (
                HordePolicy.Amount(2, alive, true, 3, true, cap) > Math.Max(0, cap - alive)
                || HordePolicy.Slice(9, alive, 2, cap) > Math.Max(0, cap - alive)
            )
                throw new Exception("custom infection limit");
        odds.RandomHeavy = true;
        if (
            Enumerable.Range(0, 100).Count(x => odds.Pick(x, true) == 10) != 5
            || Enumerable
                .Range(0, 100)
                .Any(x => odds.Pick(x, true, false) == 10 || odds.Pick(x, false) == 10)
        )
            throw new Exception("heavy odds");
        foreach (bool normalOn in new[] { false, true })
        foreach (bool heavyOn in new[] { false, true })
        {
            var flags = new EventOdds
            {
                RandomHeavy = true,
                EnableInfectedZone = normalOn,
                EnableHeavyInfectedZone = heavyOn,
            };
            for (int n = 0; n < 100; n++)
            {
                int baseline = odds.Pick(n, true);
                if (
                    flags.Pick(n, true)
                    != (baseline == 1 && !normalOn || baseline == 10 && !heavyOn ? 0 : baseline)
                )
                    throw new Exception("infection toggle odds");
            }
            if (new RaidEvents(flags, config).AllowSelection != heavyOn)
                throw new Exception("manual toggle");
        }
        var legacyFile = System.IO.Path.GetTempFileName();
        try
        {
            System.IO.File.WriteAllText(
                legacyFile,
                "{\"InfectionPercent\":32,\"EnableInfectedZone\":false,\"Custom\":9}"
            );
            var migrated = EventOdds.Load(legacyFile);
            if (
                migrated.EnableInfectedZone
                || !migrated.EnableHeavyInfectedZone
                || migrated.InfectionPercent != 32
                || !System.IO.File.ReadAllText(legacyFile).Contains("Custom")
                || !System.IO.File.ReadAllText(legacyFile).Contains("EnableHeavyInfectedZone")
            )
                throw new Exception("settings migration");
            System.IO.File.WriteAllText(
                legacyFile,
                "{\"InfectionIntensity\":35,\"InfectionCap\":22,\"Custom\":9}"
            );
            var upgraded = EventOdds.Load(legacyFile);
            if (
                upgraded.InfectionIntensity != 30
                || EventOdds.Load(legacyFile).InfectionCap != 30
                || !System.IO.File.ReadAllText(legacyFile).Contains("Custom")
            )
                throw new Exception("legacy cap");
            System.IO.File.WriteAllText(
                legacyFile,
                "{\"InfectionIntensity\":27,\"InfectionCap\":22}"
            );
            if (EventOdds.Load(legacyFile).InfectionCap != 22)
                throw new Exception("custom cap");
        }
        finally
        {
            System.IO.File.Delete(legacyFile);
        }
        var offEvents = new RaidEvents(
            new EventOdds
            {
                EnableInfectedZone = false,
                EnableHeavyInfectedZone = false,
                DoubleXpPercent = 0,
                InfectionPercent = 100,
            },
            config
        );
        string lead = new string('e', 24),
            mate = new string('f', 24);
        foreach (var who in new[] { mate, lead })
        {
            offEvents.Sync(who, lead, "ABC123", true);
            var reply = new StartLocalRaidResponseData { ServerId = who, LocationLoot = loc };
            offEvents.Start(
                who,
                who,
                new() { Location = "bigmap", PlayerSide = "Pmc" },
                reply,
                true,
                _ => throw new Exception("disabled reservation consumed")
            );
            if (!ReferenceEquals(reply.LocationLoot, loc) || offEvents.Lookup(who, who) != 0)
                throw new Exception("disabled raid");
        }
        foreach (var who in new[] { lead, mate })
            if (offEvents.Sync(who, lead, "ABC123", false) != 0)
                throw new Exception("disabled Fika infection");
        Console.WriteLine(
            "Infection switches, legacy migration, manual selection and Fika guest-first passed"
        );
        var heavyOdds = new EventOdds
        {
            DoubleXpPercent = 0,
            InfectionPercent = 0,
            CoopPercent = 0,
            RandomHeavy = true,
            HeavyInfectionPercent = 100,
        };
        heavyOdds.Validate();
        var template = parser.DeserializeFromFile<LocationBase>(
            data + "database/locations/factory_event/base.json"
        );
        void CheckCivil(LocationBase original, LocationBase result)
        {
            var before = original.Events.Halloween2024.CrowdAttackSpawnParams;
            var after = result.Events.Halloween2024.CrowdAttackSpawnParams;
            if (
                !before.Any(x => x.Role == "infectedCivil")
                || after.Any(x => x.Role == "infectedCivil")
                || before
                    .GroupBy(x =>
                        (Role: x.Role == "infectedCivil" ? "infectedAssault" : x.Role, x.Difficulty)
                    )
                    .Any(g =>
                        g.Sum(x => x.Weight)
                        != after
                            .Where(x => x.Difficulty == g.Key.Difficulty && x.Role == g.Key.Role)
                            .Sum(x => x.Weight)
                    )
                || result.BossLocationSpawn.Any(b =>
                    b.BossName == "infectedCivil"
                    || b.BossEscortType == "infectedCivil"
                    || b.Supports?.Any(x => x.BossEscortType == "infectedCivil") == true
                )
            )
                throw new Exception("civilian isolation/weight");
        }
        var severe = new RaidEvents(heavyOdds, config, factory: template);
        int outdoor = 0;
        foreach (var map24 in config.EventBossSpawns["halloweenzombies"].Keys)
        {
            var original24 = parser.DeserializeFromFile<LocationBase>(
                data + "database/locations/" + map24 + "/base.json"
            );
            var response24 = new StartLocalRaidResponseData
            {
                ServerId = map24,
                LocationLoot = original24,
            };
            int wavesBefore = original24.Waves?.Count ?? 0,
                bossBefore = original24.BossLocationSpawn.Count;
            severe.Start(
                "test24",
                "test24",
                new() { Location = map24, PlayerSide = "Pmc" },
                response24,
                true
            );
            if (map24.StartsWith("factory"))
            {
                if (severe.Lookup("test24", map24) != 0)
                    throw new Exception("heavy indoor");
                continue;
            }
            var edited = response24.LocationLoot;
            var normalZoneEvents = new RaidEvents(
                new EventOdds
                {
                    DoubleXpPercent = 0,
                    InfectionPercent = 100,
                    CoopPercent = 0,
                },
                config,
                factory: template
            );
            var normalZoneReply = new StartLocalRaidResponseData
            {
                ServerId = "mixed-" + map24,
                LocationLoot = original24,
            };
            normalZoneEvents.Start(
                "mixed",
                "mixed",
                new() { Location = map24, PlayerSide = "Pmc" },
                normalZoneReply,
                true
            );
            if (
                normalZoneEvents.Lookup("mixed", "mixed-" + map24) != 1
                || normalZoneReply.LocationLoot.Waves != original24.Waves
                || normalZoneReply.LocationLoot.SpawnPointParams != original24.SpawnPointParams
            )
                throw new Exception("mixed map isolation " + map24);
            foreach (var variant in new[] { edited, normalZoneReply.LocationLoot })
            {
                var infectedZones = variant
                    .BossLocationSpawn.Where(b => b.BossName.StartsWith("infected"))
                    .Select(b => b.BossZone ?? "")
                    .ToArray();
                if (
                    infectedZones.Length == 0
                    || infectedZones.Any(z =>
                        z.Contains("Snip", StringComparison.OrdinalIgnoreCase)
                        || z.Contains("ZoneHighRocks")
                    )
                    || (map24 == "sandbox" || map24 == "sandbox_high")
                        && infectedZones.Any(z => z != "ZoneSandbox")
                    || (
                        map24
                        is "bigmap"
                            or "woods"
                            or "shoreline"
                            or "lighthouse"
                            or "tarkovstreets"
                    ) && infectedZones.Any(string.IsNullOrWhiteSpace)
                )
                    throw new Exception("infected sniper zone " + map24);
            }
            if (map24 == "sandbox")
            {
                var onlySniper = original24 with
                {
                    OpenZones = "ZoneSandSnipeCenter,ZoneSandSnipeCenter2",
                };
                var unsafeReply = new StartLocalRaidResponseData
                {
                    ServerId = "unsafe",
                    LocationLoot = onlySniper,
                };
                var noZones = new RaidEvents(heavyOdds, config, factory: template);
                noZones.Start(
                    "unsafe",
                    "unsafe",
                    new() { Location = map24, PlayerSide = "Pmc" },
                    unsafeReply,
                    true,
                    _ => throw new Exception("unsafe booking consumed")
                );
                if (
                    noZones.Lookup("unsafe", "unsafe") == 10
                    || unsafeReply.LocationLoot != onlySniper
                )
                    throw new Exception("unsafe fallback");
            }
            if (map24 == "interchange")
            {
                var custom = new EventOdds
                {
                    DoubleXpPercent = 0,
                    InfectionPercent = 0,
                    RandomHeavy = true,
                    HeavyInfectionPercent = 100,
                    CoopPercent = 0,
                };
                custom.InfectedZoneBlacklist[map24] = [" ZoneOLI "];
                var filtered = new RaidEvents(custom, config, factory: template);
                var filteredReply = new StartLocalRaidResponseData
                {
                    ServerId = "custom",
                    LocationLoot = original24 with
                    {
                        Waves =
                        [
                            loc.Waves.First() with
                            {
                                WildSpawnType = WildSpawnType.marksman,
                                SpawnPoints = "ZoneIDEA, ZoneTrucks",
                            },
                        ],
                    },
                };
                filtered.Start(
                    "custom",
                    "custom",
                    new() { Location = map24, PlayerSide = "Pmc" },
                    filteredReply,
                    true
                );
                if (
                    filtered.Lookup("custom", "custom") != 10
                    || filteredReply.LocationLoot.BossLocationSpawn.Any(b =>
                        b.BossZone.Split(',').Any(z => z is "ZoneOLI" or "ZoneTrucks" or "ZoneIDEA")
                    )
                )
                    throw new Exception("custom sniper zones");
            }
            if (map24.Equals("sandbox", StringComparison.OrdinalIgnoreCase))
            {
                using var doc = System.Text.Json.JsonDocument.Parse(
                    parser.Serialize(response24, false)
                );
                var mapJson = doc.RootElement.GetProperty("locationLoot");
                var percent = mapJson
                    .GetProperty("Events")
                    .GetProperty("Halloween2024")
                    .GetProperty("InfectionPercentage")
                    .GetInt32();
                var wavesJson = mapJson.GetProperty("BossLocationSpawn").EnumerateArray().ToArray();
                if (
                    percent != 100
                    || wavesJson.Length != 15
                    || wavesJson.Any(x =>
                        !x.GetProperty("BossName").GetString().StartsWith("infected")
                    )
                )
                    throw new Exception("Sandbox heavy infection lost during SPT serialization");
                Console.WriteLine(
                    $"Sandbox serialized: infection={percent}, infected groups={wavesJson.Length}"
                );
            }
            CheckCivil(template, edited);
            var scheduled = edited.BossLocationSpawn.Where(x => x.Time > 0).ToArray();
            var originalTimes = template
                .BossLocationSpawn.Where(x =>
                    x.BossChance > 0
                    && x.Time > 0
                    && x.BossName is "infectedAssault" or "infectedPmc"
                )
                .OrderBy(x => x.Time)
                .ToArray();
            double stretch =
                (edited.EscapeTimeLimit * 60 - 90) / Convert.ToDouble(originalTimes[^1].Time);
            for (int t = 0; t < 2; t++)
            {
                var row = originalTimes[t];
                if (
                    scheduled[t].Time != Math.Floor(Convert.ToDouble(row.Time) * stretch + 1e-7)
                    || scheduled[t].BossName != row.BossName
                    || scheduled[t].BossDifficulty != row.BossDifficulty
                    || scheduled[t].Supports.Count() != row.Supports.Count()
                )
                    throw new Exception("native cadence or composition " + map24);
            }
            if (
                !template.BossLocationSpawn.Any(x =>
                    x.Supports?.Any(y => y.BossEscortType == "infectedCivil") == true
                )
                || !edited.BossLocationSpawn.Any(x =>
                    x.Supports?.Any(y => y.BossEscortType == "infectedAssault") == true
                )
            )
                throw new Exception("native escort preservation");
            if (
                edited.BossLocationSpawn.Count != 15
                || edited.Events.Halloween2024.CrowdCooldownPerPlayerSec != 300
                || edited.Events.Halloween2024.MaxCrowdAttackSpawnLimit != 14
                || edited.BossLocationSpawn.Count(x => x.Time == -1) != 2
                || edited
                    .BossLocationSpawn.Where(x => x.Time > 0)
                    .Select(x => x.Time)
                    .Distinct()
                    .Count() != 13
                || edited.Events.Halloween2024.InfectionPercentage != 100
                || edited.BotMax > heavyOdds.HeavySoloLimit
                || !edited.BossLocationSpawn.Any(x => x.Time == -1)
                || !edited.BossLocationSpawn.Any(x => x.Time >= edited.EscapeTimeLimit * 60 - 180)
                || edited.BossLocationSpawn.Any(x =>
                    x.IgnoreMaxBots == true
                    || x.Time >= edited.EscapeTimeLimit * 60
                    || x.BossZone.Split(',')
                        .Any(z =>
                            !original24.SpawnPointParams.Any(p =>
                                p.BotZoneName == z && p.Categories.Contains("Bot")
                            )
                        )
                )
            )
                throw new Exception("template timeline " + map24);
            if (
                severe.Lookup("test24", map24) != 10
                || edited.Waves.Count != 0
                || edited.MinMaxBots.Count != 0
                || edited.NewSpawn
                || edited.OldSpawn != original24.OldSpawn
                || edited.OfflineOldSpawn != original24.OfflineOldSpawn
                || edited.OfflineNewSpawn
                || edited.BossLocationSpawn.Count < 1
                || edited.BossLocationSpawn.Any(x =>
                    !x.BossName.StartsWith("infected") || !x.BossEscortType.StartsWith("infected")
                )
                || (original24.Waves?.Count ?? 0) != wavesBefore
                || original24.BossLocationSpawn.Count != bossBefore
                || original24.Events.Halloween2024.InfectionPercentage > 0
            )
                throw new Exception("heavy isolation " + map24);
            outdoor++;
        }
        {
            var isolated = new RaidEvents(heavyOdds, config, factory: template);
            var req = new StartLocalRaidRequestData { Location = "bigmap", PlayerSide = "Pmc" };
            var a = new StartLocalRaidResponseData { ServerId = "severe-room", LocationLoot = loc };
            var b = new StartLocalRaidResponseData
            {
                ServerId = "ordinary-room",
                LocationLoot = loc,
            };
            isolated.Sync("aaaaaaaaaaaaaaaaaaaaaaaa", "aaaaaaaaaaaaaaaaaaaaaaaa", "ABC123", true);
            isolated.Start("aaaaaaaaaaaaaaaaaaaaaaaa", "aaaaaaaaaaaaaaaaaaaaaaaa", req, a, true);
            heavyOdds.HeavyInfectionPercent = 0;
            isolated.Sync("bbbbbbbbbbbbbbbbbbbbbbbb", "bbbbbbbbbbbbbbbbbbbbbbbb", "DEF456", true);
            isolated.Start("bbbbbbbbbbbbbbbbbbbbbbbb", "bbbbbbbbbbbbbbbbbbbbbbbb", req, b, true);
            heavyOdds.HeavyInfectionPercent = 100;
            if (
                !isolated.ManagedInfection("aaaaaaaaaaaaaaaaaaaaaaaa")
                || isolated.ManagedInfection("bbbbbbbbbbbbbbbbbbbbbbbb")
                || !ReferenceEquals(b.LocationLoot, loc)
                || a.LocationLoot.Events.Halloween2024.InfectionPercentage != 100
                || loc.Events.Halloween2024.InfectionPercentage > 0
                || a.LocationLoot.BotMax != heavyOdds.HeavySquadLimit
                || a.LocationLoot.BossLocationSpawn.Count != 25
                || a.LocationLoot.Events.Halloween2024.MaxCrowdAttackSpawnLimit != 18
                || !template.BossLocationSpawn.Any(x =>
                    x.BossZone == "BotZone" && x.IgnoreMaxBots == true
                )
            )
                throw new Exception("concurrent room/template isolation");
            var external = loc with
            {
                Events = loc.Events with
                {
                    Halloween2024 = loc.Events.Halloween2024 with { InfectionPercentage = 42 },
                },
            };
            var orig = new StartLocalRaidResponseData
            {
                ServerId = "external",
                LocationLoot = external,
            };
            isolated.Start(
                "external",
                "external",
                req,
                orig,
                true,
                _ => throw new Exception("external charge")
            );
            if (
                isolated.ManagedInfection("external")
                || !ReferenceEquals(orig.LocationLoot, external)
            )
                throw new Exception("external Halloween changed");
            var missing = new RaidEvents(heavyOdds, config);
            var unsupported = new StartLocalRaidResponseData
            {
                ServerId = "missing",
                LocationLoot = loc,
            };
            missing.Start(
                "missing",
                "missing",
                req,
                unsupported,
                true,
                _ => throw new Exception("missing template charge")
            );
            if (
                missing.Lookup("missing", "missing") != 0
                || !ReferenceEquals(unsupported.LocationLoot, loc)
            )
                throw new Exception("missing template mutated map");
            var lab = parser.DeserializeFromFile<LocationBase>(
                data + "database/locations/laboratory_event/base.json"
            );
            var backup = new RaidEvents(heavyOdds, config, laboratory: lab);
            var alt = new StartLocalRaidResponseData { ServerId = "alt", LocationLoot = loc };
            backup.Start("alt", "alt", req, alt, true);
            CheckCivil(lab, alt.LocationLoot);
            if (
                !alt.LocationLoot.Events.Halloween2024.CrowdAttackSpawnParams.Any(x =>
                    x.Role == "infectedLaborant" && x.Weight > 0
                )
            )
                throw new Exception("lab crowd pool");
            if (
                backup.Lookup("alt", "alt") != 10
                || alt.LocationLoot.BossLocationSpawn.Any(x => x.BossZone.Contains("BotZoneFloor"))
            )
                throw new Exception("lab fallback");
            Console.WriteLine(
                "Independent rooms, external Halloween, missing template, lab fallback passed"
            );
        }
        var early24 = new SquadResult("heavy", 2, 10, "SURVIVED", 0, 0, 13, 900, false, 0, 1);
        var dead24 = early24 with { Outcome = "KILLED", Infected = 55 };
        var survivor24 = new State();
        var lost24 = new State();
        if (Coop.Evaluate(survivor24, early24, [early24], 2).Tc != 41)
            throw new Exception("heavy partial");
        var loaded24 = System.Text.Json.JsonSerializer.Deserialize<SquadResult>(
            System.Text.Json.JsonSerializer.Serialize(early24)
        );
        SquadResult[] team24 = [loaded24, dead24];
        if (
            Coop.Evaluate(survivor24, loaded24, team24, 3).Tc != 94
            || Coop.Evaluate(lost24, dead24, team24, 3).Tc != 60
            || Coop.Evaluate(survivor24, loaded24, team24, 4).Tc != 0
            || survivor24.Missions != 1
        )
            throw new Exception("heavy cap");
        if (
            survivor24.Xp != 1500
            || lost24.Xp != 1500
            || survivor24.HeavyClears != 1
            || lost24.HeavyClears != 0
            || survivor24.HeavySolo != 0
        )
            throw new Exception("squad stages");
        foreach (var n27 in new[] { 0, 4, 5, 9, 10, 19, 20, 29, 30, 90 })
        {
            var solo27 = new SquadResult("solo", 1, 10, "SURVIVED", 0, 0, n27, 600, false, 0, 1);
            var st27 = new State();
            var a27 = Coop.Evaluate(st27, solo27, [solo27], 3);
            if (
                a27.Tc != Math.Min(120, 4 * n27) + 15
                || a27.Xp
                    != (
                        n27 < 5 ? 0
                        : n27 < 10 ? 500
                        : 1500
                    )
                || a27.Box != (n27 >= 20 ? 112 : -1)
                || a27.SecondBox != (n27 >= 30 ? 120 : -1)
                || st27.HeavySolo != (n27 >= 30 ? 1 : 0)
            )
                throw new Exception("solo " + n27);
            var dupe27 = Coop.Evaluate(st27, solo27, [solo27], 4);
            if (dupe27.Tc + dupe27.Xp != 0 || dupe27.Box != -1 || dupe27.SecondBox != -1)
                throw new Exception("duplicate");
        }
        var pass27 = new State();
        pass27.Roll(0);
        var raid27 = new Raid("h27", 6000, 0, 0, "SURVIVED", "bigmap", 10, 300);
        pass27.Apply(raid27);
        pass27.Apply(raid27);
        if (pass27.Report.EventXp != 500 || pass27.Honors[14] != 1 || pass27.Honors[15] != 300)
            throw new Exception("heavy XP and titles");
        var left24 = new SquadResult("quit", 1, 10, "LEFT", 0, 0, 120, 900, false, 0, 2);
        if (Coop.Evaluate(new State(), left24, [left24], 3).Tc != 0)
            throw new Exception("heavy quit");
        Console.WriteLine(
            "Heavy infection maps="
                + outdoor
                + "; isolation, partial, reload, death, cap, quit passed"
        );
        odds.InfectionPercent = 100;
        odds.DoubleXpPercent = 0;
        var events = new RaidEvents(odds, config);
        int checkedMaps = 0;
        foreach (var map in config.EventBossSpawns["halloweenzombies"].Keys)
        {
            var path = data + "database/locations/" + map + "/base.json";
            if (!System.IO.File.Exists(path))
                continue;
            var origin = parser.DeserializeFromFile<LocationBase>(path);
            var resp = new StartLocalRaidResponseData { ServerId = map, LocationLoot = origin };
            events.Start(
                "maptest",
                "maptest",
                new() { Location = map, PlayerSide = "Pmc" },
                resp,
                true
            );
            if (map.StartsWith("factory") || map == "laboratory")
            {
                if (
                    events.Lookup("maptest", map) != 0
                    || !ReferenceEquals(resp.LocationLoot, origin)
                )
                    throw new Exception("excluded map");
                continue;
            }
            if (
                resp.LocationLoot.NewSpawn != origin.NewSpawn
                || resp.LocationLoot.OfflineNewSpawn != origin.OfflineNewSpawn
                || resp.LocationLoot.Waves != origin.Waves
                || resp.LocationLoot.MinMaxBots != origin.MinMaxBots
                || resp.LocationLoot.NonWaveGroupScenario != origin.NonWaveGroupScenario
                || resp.LocationLoot.Events.Halloween2024.MinSpawnDistToPlayer
                    != origin.Events.Halloween2024.MinSpawnDistToPlayer
            )
                throw new Exception("ordinary spawn preservation");
            CheckCivil(origin, resp.LocationLoot);
            var added = resp
                .LocationLoot.BossLocationSpawn.Skip(origin.BossLocationSpawn.Count)
                .ToArray();
            if (added.Length == 0 || added.Any(x => x.BossName == "infectedAssault"))
                throw new Exception("unexpected synthetic wave " + map);
            if (
                !added
                    .Select(x => (x.BossName, x.Time, x.IgnoreMaxBots))
                    .SequenceEqual(
                        config
                            .EventBossSpawns["halloweenzombies"][map]
                            .Select(x => (x.BossName, x.Time, x.IgnoreMaxBots))
                    )
            )
                throw new Exception("native event rows " + map);
            if (
                resp.LocationLoot.Events.Halloween2024.CrowdCooldownPerPlayerSec != 180
                || resp.LocationLoot.Events.Halloween2024.MaxCrowdAttackSpawnLimit != 10
                || resp.LocationLoot.BotMax != origin.BotMax
                || origin.Events.Halloween2024.CrowdCooldownPerPlayerSec != 300
                || events.Lookup("maptest", map) != 1
                || resp.LocationLoot.Events.Halloween2024.InfectionPercentage != 30
                || origin.Events.Halloween2024.InfectionPercentage > 0
                || object.ReferenceEquals(origin, resp.LocationLoot)
            )
                throw new Exception("map isolation " + map);
            checkedMaps++;
        }
        Console.WriteLine("Ordinary location response isolation: " + checkedMaps);
        var request = new StartLocalRaidRequestData { Location = "bigmap", PlayerSide = "Pmc" };
        string host = "1234567890abcdef12345678";
        StartLocalRaidResponseData Start(string user, string id)
        {
            var response = new StartLocalRaidResponseData
            {
                ServerId = id,
                LocationLoot = loc with { },
            };
            events.Start(user, user, request, response, true);
            return response;
        }
        Start("noFika", "opaque");
        if (
            events.Sync("noFika", "", "", false) != 1
            || events.PmcMap("noFika", "opaque") != "bigmap"
            || events.PmcMap("noFika", "wrong") != null
        )
            throw new Exception("solo opaque ticket");
        Console.WriteLine("No Fika: empty lobby and opaque raid ID passed");
        events.Sync(host, host, "ABCDEF", true);
        var one = Start(host, "A");
        odds.InfectionPercent = 0;
        odds.DoubleXpPercent = 100;
        odds.SkillXpSharePercent = 0;
        events.Sync("guest", host, "ABCDEF", true);
        var two = Start("guest", "B");
        if (
            events.Sync("guest", host, "ABCDEF", false) != 1
            || events.Lookup("guest", "B") != 1
            || events.Lookup("guest", "x") != 0
        )
            throw new Exception("room");
        if (
            two.LocationLoot.Events.Halloween2024.MaxCrowdAttackSpawnLimit != 16
            || two.LocationLoot.Events.Halloween2024.CrowdCooldownPerPlayerSec != 180
            || two.LocationLoot.Events.Halloween2024.InfectionPercentage != 30
            || one.LocationLoot.BossLocationSpawn.Count <= loc.BossLocationSpawn.Count
            || loc.Events.Halloween2024.InfectionPercentage > 0
        )
            throw new Exception("location isolation");
        {
            var raw = loc.BossLocationSpawn.First();
            var baseline318 = loc with
            {
                BossLocationSpawn =
                [
                    raw with
                    {
                        BossName = "bossBully",
                        BossChance = 75,
                    },
                    raw with
                    {
                        BossName = "bossPartisan",
                        BossChance = 25,
                    },
                    raw with
                    {
                        BossName = "bossZryachiy",
                        BossChance = 55,
                    },
                    raw with
                    {
                        BossName = "infectedCivil",
                        BossChance = 80,
                    },
                ],
            };
            var sim318 = new RaidEvents(
                new EventOdds { DoubleXpPercent = 0, InfectionPercent = 100 },
                config
            );
            var copy = new StartLocalRaidResponseData
            {
                ServerId = "test318",
                LocationLoot = baseline318,
            };
            sim318.Start("test318", "test318", request, copy, true);
            var result318 = copy.LocationLoot;
            CheckCivil(baseline318, result318);
            if (baseline318.BossLocationSpawn[3].BossName != "infectedCivil")
                throw new Exception("source changed");
            if (
                !result318
                    .BossLocationSpawn.Take(4)
                    .Select(x => x.BossChance)
                    .SequenceEqual(new double?[] { 53, 0, 55, 80 })
                || baseline318.BossLocationSpawn[0].BossChance != 75
                || baseline318.BossLocationSpawn[1].BossChance != 25
            )
                throw new Exception("Halloween scaling or exclusions");
            var relations = result318.BotLocationModifier.AdditionalHostilitySettings;
            if (
                relations
                    .Single(x => x.BotRole == "infectedScreamer")
                    .AlwaysEnemies.Contains("assault")
                || !loc
                    .BotLocationModifier.AdditionalHostilitySettings.Single(x =>
                        x.BotRole == "infectedScreamer"
                    )
                    .AlwaysEnemies.Contains("assault")
                || !relations.Any(x => x.BotRole == "pmcBEAR")
            )
                throw new Exception("Halloween hostility isolation");
            sim318.Start("test318", "test318", request, copy, true);
            if (
                !ReferenceEquals(result318, copy.LocationLoot)
                || result318.BossLocationSpawn[0].BossChance != 53
            )
                throw new Exception("Halloween repeat scaling");
            if (
                !one
                    .LocationLoot.BossLocationSpawn.Select(x => x.BossChance)
                    .SequenceEqual(two.LocationLoot.BossLocationSpawn.Select(x => x.BossChance))
            )
                throw new Exception("Fika host and guest wave mismatch");
            Console.WriteLine(
                "Halloween scaling, exclusions, hostility isolation, repeat start and Fika parity passed"
            );
        }
        events.Sync(host, host, "ABCDEF", false);
        if (events.Solo(host, "A") || events.Solo("guest", "B"))
            throw new Exception("group marked solo");
        var token22 = events.Token(host);
        if (
            events.InfectionProgress(host, token22, 7) != (7, 30)
            || events.InfectionProgress("guest", token22, 5) != (12, 30)
            || events.InfectionProgress(host, token22, 7) != (12, 30)
            || events.InfectionProgress(host, token22, 3) != (12, 30)
            || events.InfectionProgress(host, "other", 9) != (0, 0)
        )
            throw new Exception("infection progress");
        if (
            HordePolicy.Amount(1, 3, false, 0) != 2
            || HordePolicy.Amount(2, 3, false, 0) != 5
            || HordePolicy.Amount(1, 10, true, 3) != 0
            || HordePolicy.Amount(2, 15, true, 3) != 1
            || HordePolicy.Amount(1, 0, true, 2) != 5
            || HordePolicy.Amount(0, 0, true, 2) != 0
        )
            throw new Exception("wave limits");
        for (int humans = 1; humans <= 4; humans++)
        for (int alive = 0; alive <= 16; alive++)
        for (int n = 0; n < 12; n++)
        {
            int cap = humans == 1 ? 10 : 16;
            int size = HordePolicy.Amount(humans, alive, true, n);
            if (size < 0 || size > Math.Max(0, cap - alive) || size > (humans == 1 ? 5 : 8))
                throw new Exception("dynamic wave");
        }
        Console.WriteLine("Horde budget, duplicate, team and token checks passed");
        Start("solo", "SO");
        if (events.Solo("solo", "SO"))
            throw new Exception("unbound");
        events.GameStarted("solo", 10, false);
        events.GameStarted("solo", 10, true);
        if (events.RecoverBooking("solo", true, false, "operation"))
            throw new Exception("same boot");
        events.GameStarted("solo", 20, true);
        if (
            !events.RecoverBooking("solo", true, false, "operation")
            || !events.RecoverBooking("solo", true, false, "uav")
            || events.RecoverBooking("solo", false, false, "operation")
            || events.RecoverBooking("solo", true, true, "operation")
            || events.RecoverBooking("solo", true, null, "operation")
            || events.RecoverBooking("solo", true, false, "claim")
        )
            throw new Exception("recovery isolation");
        events.GameStarted(host, 20, true);
        if (events.RecoverBooking(host, true, false, "operation"))
            throw new Exception("room recovery");
        events.ResetRecovery("solo");
        if (events.RecoverBooking("solo", true, false, "operation"))
            throw new Exception("raid boundary");
        Console.WriteLine("Solo restart booking and room isolation passed");
        events.Sync("solo", "", "", false);
        if (!events.Solo("solo", "SO") || events.Solo("solo", "bad"))
            throw new Exception("solo");
        Start("guest2", "C");
        if (events.Sync("guest2", host, "ABCDEF", false) != 1)
            throw new Exception("late sync");
        Start(host, "D");
        if (events.Lookup(host, "D") != 2)
            throw new Exception("new raid");
        events.Sync("early", host, "ZZZZZZ", true);
        Start("early", "F");
        odds.DoubleXpPercent = 0;
        odds.InfectionPercent = 100;
        var hostMap = Start(host, "G");
        if (
            hostMap.LocationLoot.Events.Halloween2024.InfectionPercentage != 30
            || events.Sync(host, host, "ZZZZZZ", false) != 1
            || events.Sync("early", host, "ZZZZZZ", false) != 1
            || events.Lookup("early", "F") != 1
        )
            throw new Exception("guest before host");
        odds.HeavyInfectionPercent = 0;
        odds.CoopPercent = 0;
        odds.InfectionPercent = 0;
        Start(host, "H");
        if (events.Lookup(host, "H") != 0)
            throw new Exception("normal");
        events.Sync("first", host, "A1B2C3", true);
        events.Sync(host, host, "A1B2C3", true);
        odds.InfectionPercent = 100;
        var first = Start("first", "I");
        odds.InfectionPercent = 0;
        odds.DoubleXpPercent = 100;
        odds.SkillXpSharePercent = 0;
        var later = Start(host, "J");
        if (
            events.Sync("first", host, "A1B2C3", false) != 1
            || events.Sync(host, host, "A1B2C3", false) != 1
            || later.LocationLoot.Events.Halloween2024.InfectionPercentage != 30
            || events.Solo(host, "J")
        )
            throw new Exception("guest-first room roll");
        request.PlayerSide = "Savage";
        Start(host, "E");
        if (events.Lookup(host, "E") != 0)
            throw new Exception("scav");
        var trainingOdds = new EventOdds
        {
            InfectionPercent = 0,
            DoubleXpPercent = 100,
            SkillXpSharePercent = 100,
            CoopPercent = 0,
        };
        var trainingEvents = new RaidEvents(trainingOdds, config);
        trainingEvents.Start(
            "student",
            "student",
            new() { Location = "bigmap", PlayerSide = "Pmc" },
            new() { ServerId = "skill", LocationLoot = loc },
            true
        );
        if (
            !trainingEvents.SkillEvent("student", "skill")
            || trainingEvents.SkillEvent("student", "old")
            || trainingEvents.Preview("student", "skill", false, "", "", out _) != 11
            || trainingEvents.Sync("student", "", "", false) != 11
            || RaidEvents.SkillExtra(100, 110, .25, true) != 12.5
            || RaidEvents.SkillExtra(100, 110, .25, false) != 2.5
            || RaidEvents.SkillExtra(5090, 5099, 0, true) != 1
            || RaidEvents.SkillExtra(10, 5, 0, true) != 0
            || RaidEvents.SkillExtra(10, 10, 0, true) != 0
        )
            throw new Exception("skill xp event");
        var medical = new RaidEvents(
            new EventOdds
            {
                InfectionPercent = 0,
                DoubleXpPercent = 0,
                CoopPercent = 100,
            },
            config
        );
        request.PlayerSide = "Pmc";
        for (int i = 0; i < 300; i++)
        {
            medical.Start(
                host,
                host,
                request,
                new() { ServerId = "med", LocationLoot = loc },
                true
            );
            if (medical.Lookup(host, "med") == 6)
                break;
            medical.Start(
                host,
                host,
                request,
                new() { ServerId = "other", LocationLoot = loc },
                true
            );
        }
        medical.Sync(host, "", "", false);
        if (
            medical.Aid(host, "wrong", "solo")
            || medical.Aid(host, medical.Token(host), "stranger")
            || !medical.Aid(host, medical.Token(host), "solo")
        )
            throw new Exception("medical binding");
        var s = new State();
        var raid = new Raid("a", 6000, 3, 0, "SURVIVED", "bigmap", 2);
        trainingEvents.FinishRaid("student", "skill");
        var trainingState = new State();
        trainingState.Apply(raid with { Event = 11 });
        if (
            trainingEvents.SkillEvent("student", "skill")
            || trainingState.Report.EventXp != 0
            || trainingState.Xp != 1300
        )
            throw new Exception("skill event isolation");
        s.Apply(raid);
        if (s.Xp != 2300 || s.Rp != 26)
            throw new Exception("double " + s.Xp);
        if (s.Report.Earned != 2300 || s.Report.Delta != 26 || s.Report.EventXp != 1000)
            throw new Exception("report totals");
        var zombie = raid with { Id = "b", Event = 1, Infected = 200, Kills = 0 };
        if (s.Apply(zombie) != 0 || s.Apply(zombie) != 0 || s.Kills != 3)
            throw new Exception("infected");
        if (s.Report.EventCoins != 0 || s.Report.Coins != 0)
            throw new Exception("report coins");
        if (
            s.Apply(zombie with { Id = "c", Result = "KILLED" }) != 0
            || s.Report.EventCoins != 0
            || s.Report.Coins != 0
        )
            throw new Exception("death report");
        SquadResult Row(int k, string outcome = "SURVIVED", int size = 2) =>
            new("group", size, k, outcome, 4, 1, 10, 900, true, 58, 1);
        foreach (int k in new[] { 1, 3, 4, 5, 6, 7, 8 })
        {
            var a = Row(k);
            var b = Row(k) with { Infected = 20, Kills = 6 };
            var st = new State();
            var reward = Coop.Evaluate(st, a, [a, b], 100);
            if (
                !reward.Complete
                || reward.Rp != 2
                || !a.Paid
                || k == 7 && reward.Xp != 500
                || k == 8 && reward.Box < 0
            )
                throw new Exception("team " + k);
            var duplicate = Coop.Evaluate(st, a, [a, b], 101);
            if (duplicate.Tc != 0 || duplicate.Rp != 0 || duplicate.Box != -1 || duplicate.Xp != 0)
                throw new Exception("duplicate");
            var solo = Row(k, size: 1);
            Coop.Evaluate(new State(), solo, [solo], 100);
            if (!solo.Paid)
                throw new Exception("solo " + k);
        }
        var wait = Row(5);
        if (
            Coop.Evaluate(new State(), wait, [wait], 10).Complete
            || !Coop.Evaluate(new State(), wait, [wait], 15000).Complete
            || wait.Paid
        )
            throw new Exception("disconnect");
        var dead = Row(7, "DEAD");
        if (Coop.Evaluate(new State(), dead, [dead, Row(7)], 10).Xp != 250)
            throw new Exception("half");
        var alone = Row(1);
        if (
            Coop.Evaluate(
                new State(),
                alone,
                [alone, Row(1) with { Group = "other", Infected = 99 }],
                10
            ).Tc != 0
        )
            throw new Exception("isolation");
        Console.WriteLine(
            "All cooperative goals, solo, half XP, cap, timeout and room isolation passed"
        );
        Console.WriteLine(
            "Raid events: odds, map isolation, Fika room matching, XP, TC and duplicate tests passed"
        );
    }
}
