using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using System.Threading;
using Echo;

class Test
{
    static void Check(bool value, string name)
    {
        if (!value)
            throw new Exception(name);
        Console.WriteLine(name);
    }

    static void Main()
    {
        var root = System.Environment.GetEnvironmentVariable("ROT_RUNTIME") + @"";
        AssemblyLoadContext.Default.Resolving += (ctx, n) =>
        {
            var file = Path.Combine(root, n.Name + ".dll");
            return File.Exists(file) ? ctx.LoadFromAssemblyPath(file) : null;
        };
        Run();
    }

    [System.Runtime.CompilerServices.MethodImpl(
        System.Runtime.CompilerServices.MethodImplOptions.NoInlining
    )]
    static void TestAdminSchedule()
    {
        var temp = Directory.CreateTempSubdirectory("resonance-admin-");
        try
        {
            string dir = temp.CreateSubdirectory("mods/pass").FullName;
            var profiles = temp.CreateSubdirectory("profiles");
            File.WriteAllText(Path.Combine(profiles.FullName, "test.json"), "saved");
            string file = Path.Combine(dir, "season-settings.json");
            SeasonSchedule.Settings Read() =>
                JsonSerializer.Deserialize<SeasonSchedule.Settings>(File.ReadAllText(file));
            void Write(SeasonSchedule.Settings settings) =>
                File.WriteAllText(file, JsonSerializer.Serialize(settings));
            var legacy = SeasonSchedule.Load(dir, 251, true);
            Check(legacy.Resolve(251) == (4, 11), "Upgrade retains cycle and day");
            Write(new() { StartingSeason = 3, SeasonDurationDays = 30 });
            var custom = SeasonSchedule.Load(dir, 0, false);
            Check(
                custom.Resolve(0) == (2, 0)
                    && custom.Resolve(30) == (3, 0)
                    && custom.Resolve(60) == (4, 0),
                "S3 S4 S1 rotation"
            );
            Write(Read() with { SwitchToSeason = 1, AutoRotation = false });
            var manual = SeasonSchedule.Load(dir, 12, true);
            Check(
                manual.Resolve(12) == (4, 0)
                    && Read().SwitchToSeason == 0
                    && Read().Anchor == manual,
                "Manual switch consumed"
            );
            var backup = Directory.GetDirectories(Path.Combine(dir, "season-backups")).Single();
            Check(
                File.ReadAllText(Path.Combine(backup, "profiles", "test.json")) == "saved"
                    && SeasonSchedule.Load(Path.Combine(backup, "mod"), 12, true) == custom,
                "Restorable pre-switch backup"
            );
            var player = new State
            {
                SeasonIndex = 2,
                Rebirth = 3,
                Xp = 10000,
            };
            player = player.Advance(manual.Index, []);
            Write(Read() with { SwitchToSeason = 1 });
            var held = SeasonSchedule.Load(dir, 86, true);
            player = player.Advance(held.Resolve(86).Index, []);
            player.Roll(held.Resolve(86).Day);
            Check(
                held == manual
                    && player.History.Count == 1
                    && player.Rebirth == 3
                    && player.Xp == 0
                    && player.Week == 10
                    && player.Day == 74,
                "Fixed season keeps refreshing without repeated rollover"
            );
            Write(Read() with { AutoRotation = true, SeasonDurationDays = 90 });
            var resumed = SeasonSchedule.Load(dir, 86, true);
            Check(
                resumed.Resolve(86) == (4, 74) && resumed.Resolve(102) == (5, 0),
                "Resume preserves day"
            );
            Write(Read() with { SwitchToSeason = 5 });
            try
            {
                SeasonSchedule.Load(dir, 87, true);
                throw new Exception("Invalid target accepted");
            }
            catch (InvalidDataException)
            {
                Check(Read().Anchor == resumed, "Invalid target rejected before saving");
            }
            Write(Read() with { SwitchToSeason = 3 });
            profiles.MoveTo(Path.Combine(temp.FullName, "offline"));
            try
            {
                SeasonSchedule.Load(dir, 87, true);
                throw new Exception("Missing backup accepted");
            }
            catch (DirectoryNotFoundException)
            {
                Check(
                    Read().Anchor == resumed && Read().SwitchToSeason == 3,
                    "Failed backup preserves pending switch"
                );
            }
        }
        finally
        {
            temp.Delete(true);
        }
    }

    static void TestSeasonClock()
    {
        var dir = Directory.CreateTempSubdirectory("resonance-clock-");
        string path = Path.Combine(dir.FullName, "start.txt");
        var culture = System.Globalization.CultureInfo.CurrentCulture;
        var today = new DateTime(2026, 12, 30);
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo(
                "th-TH"
            );
            Check(
                Calendar31.LoadEpoch(path, today) == today
                    && File.ReadAllText(path) == "2026-12-30",
                "Gregorian first start on Thai servers"
            );
            File.WriteAllText(path, "2569-12-30");
            Check(
                Calendar31.LoadEpoch(path, today.AddDays(1)) == today
                    && File.ReadAllText(path) == "2026-12-30"
                    && File.ReadAllText(dir.GetFiles("*.bak").Single().FullName) == "2569-12-30",
                "Back up and recover Thai start date"
            );
            var epoch = Calendar31.LoadEpoch(path, today.AddDays(240));
            Check(
                epoch == today && dir.GetFiles("*.bak").Length == 1,
                "Restart preserves original epoch"
            );
            var state = new State();
            for (int elapsed = 0; elapsed <= 480; elapsed++)
            {
                int days = (today.AddDays(elapsed) - epoch).Days;
                state = state.Advance(Calendar31.Index(days), []);
                if (state.SeasonIndex != elapsed / 60 || Calendar31.Day(days) != elapsed % 60)
                    throw new Exception("Season rollover failed on day " + elapsed);
            }
            Check(state.SeasonIndex == 8 && state.SeasonIndex % 4 == 0, "Two full S1-S4 cycles");
            File.WriteAllText(path, "2027-01-01");
            Check(
                Calendar31.LoadEpoch(path, today) == new DateTime(2027, 1, 1),
                "Keep scheduled starts"
            );
            File.WriteAllText(path, "2567-02-29");
            Check(Calendar31.LoadEpoch(path, today) == new DateTime(2024, 2, 29), "Thai leap day");
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = culture;
            foreach (var file in dir.GetFiles())
                file.Delete();
            dir.Delete();
        }
    }

    static void Run()
    {
        TestSeasonClock();
        TestAdminSchedule();
        foreach (
            var size in new[]
            {
                (2560, 1440, 1707, 960),
                (1920, 1080, 1280, 720),
                (3440, 1440, 2293, 960),
                (3840, 2160, 1920, 1080),
                (2560, 1440, 2560, 1440),
            }
        )
        {
            var (w, h, rw, rh) = size;
            var rect = ScanViewport.Output(0, 0, (float)rw / w, (float)rh / h, w, h, true);
            foreach (float u in new[] { 0f, .1f, .5f, .9f, 1f })
            foreach (float v in new[] { 0f, .5f, 1f })
                if (
                    Math.Abs(rect.x + u * rect.width - u * w) > .01
                    || Math.Abs(rect.y + (1 - v) * rect.height - (1 - v) * h) > .01
                )
                    throw new Exception("UAV projected position");
        }
        Check(
            ScanViewport.Output(0, 0, .5f, 1, 2560, 1440, true) == (0, 0, 1280, 1440)
                && ScanViewport.Output(.25f, .25f, .5f, .5f, 2560, 1440, true)
                    == (640, 360, 1280, 720)
                && ScanViewport.Output(0, 0, .5f, .5f, 2560, 1440, false) == (0, 720, 1280, 720)
                && ScanViewport.Output(0, 0, 0, 0, 2560, 1440, true) == default,
            "UAV scaled gameplay, native, ultrawide and secondary viewports"
        );
        if (
            !ScanViewport.BadgePoint(.5f, .5f, 4, 1440, 810, 702, 390, 210, out var bx, out var by)
            || bx != 702
            || by != 390
            || !ScanViewport.BadgePoint(.75f, .25f, 4, 1440, 810, 702, 390, 210, out bx, out by)
            || bx != 807
            || by != 495
            || !ScanViewport.BadgePoint(.25f, .5f, 4, 1440, 810, 0, 0, 0, out bx, out by)
            || bx != 360
            || by != 405
            || ScanViewport.BadgePoint(.99f, .99f, 4, 1440, 810, 702, 390, 210, out _, out _)
            || ScanViewport.BadgePoint(.5f, .5f, -1, 1440, 810, 0, 0, 0, out _, out _)
            || ScanViewport.BadgePoint(1.2f, .5f, 4, 1440, 810, 0, 0, 0, out _, out _)
        )
            throw new System.Exception("ADS projection");
        foreach (float radius in new[] { 90f, 210f, 320f })
        {
            Check(
                ScanViewport.Marker(.5f, .5f, 4, 1440, 810, 702, 390, radius, true, out bx, out by)
                    == 1
                    && bx == 702
                    && by == 379
                    && ScanViewport.Marker(
                        .5f,
                        .5f,
                        4,
                        1440,
                        810,
                        702,
                        390,
                        radius,
                        false,
                        out _,
                        out _
                    ) == 0
                    && ScanViewport.Marker(
                        .1f,
                        .5f,
                        4,
                        1440,
                        810,
                        702,
                        390,
                        radius,
                        false,
                        out _,
                        out _
                    ) == 1
                    && ScanViewport.Marker(
                        .5f,
                        1 - 8f / radius,
                        4,
                        1440,
                        810,
                        702,
                        390,
                        radius,
                        true,
                        out _,
                        out _
                    ) == 0
                    && ScanViewport.Marker(
                        .5f,
                        .5f,
                        -1,
                        1440,
                        810,
                        702,
                        390,
                        radius,
                        true,
                        out _,
                        out _
                    ) == 0,
                "UAV lens edge and fixed head gap " + radius
            );
        }
        Check(
            new[]
            {
                "bossWedgeLab",
                "followerWedgeLab",
                "followerBully",
                "infectedPmc",
                "pmcBEAR",
                "sectantWarrior",
                "exUsec",
                "assault",
            }
                .Select(ScanPolicy.BadgeColor)
                .Distinct()
                .Count() == 8
                && ScanPolicy.BadgeColor("followerBigPipe") == ScanPolicy.BadgeColor("bossKnight")
                && ScanPolicy.BadgeColor("infectedTagilla") == ScanPolicy.BadgeColor("bossTagilla"),
            "UAV category colors"
        );
        var fox34 = new State { Global = [3, 5, 19] };
        var seen35 = new System.Collections.Generic.HashSet<int>();
        var sim35 = new State();
        for (int n = 0; n < 2500; n++)
        {
            var h = sim35.Offer("solo");
            if (
                h.Count(x => Season.Quality(x) == 4) > 1
                || !h.SequenceEqual(sim35.Offer("solo"))
                || h.Where((x, k) => !Season.Deck[k].Contains(x)).Any()
            )
                throw new Exception("deck");
            seen35.UnionWith(h);
            sim35.RecordOffer("solo");
            sim35.Raids.Add(n.ToString());
            if (sim35.DryGold >= 20 || sim35.DryEpic >= 5 || sim35.Repeats.Any(x => x > 3))
                throw new Exception("pity");
        }
        Check(seen35.Count == 30, "30 cards stable offers, pity and curse limit");
        var early35 = new SquadResult("g", 2, 0, "DEAD", 5, 1, 0, 1500, false, 0, 1)
        {
            PayDay = 1,
            ForfeitWage = true,
        };
        var late35 = new SquadResult("g", 2, 0, "SURVIVED", 6, 1, 0, 1500, false, 0, 2)
        {
            PayDay = 1,
            ForfeitRp = true,
        };
        early35 = JsonSerializer.Deserialize<SquadResult>(JsonSerializer.Serialize(early35));
        late35 = JsonSerializer.Deserialize<SquadResult>(JsonSerializer.Serialize(late35));
        var paid35 = Coop.Evaluate(new State(), early35, [early35, late35], 3);
        var blocked35 = Coop.Evaluate(new State(), late35, [early35, late35], 3);
        Check(
            paid35.Wage == 0 && paid35.Rp > 0 && blocked35.Wage > 0 && blocked35.Rp == 0,
            "late Fika wages and RP isolated"
        );
        {
            float lastCap = float.NaN;
            int extra = RoleEffects.CarryBonus(0, true, false);
            for (int frame = 0; frame < 120; frame++)
            {
                float nativeCap =
                    frame < 40 ? 77
                    : frame < 80 ? 82
                    : 77;
                float observed = frame % 2 == 0 ? nativeCap : lastCap;
                lastCap = RoleEffects.Limit(observed, lastCap, extra);
                Check(
                    lastCap == nativeCap + 30
                        && RoleEffects.DisplayLimit(observed, extra, lastCap) == lastCap,
                    "Heavy perk reset and skill changes"
                );
            }
        }
        Check(
            RoleEffects.Limit(78, float.NaN, -15) == 63
                && RoleEffects.Limit(63, 63, -15) == 63
                && RoleEffects.DisplayLimit(78, -15, 63) == 63,
            "Fool signed capacity"
        );
        var offer34 = fox34.Offer("host");
        Check(
            offer34[0] is not (1 or 2 or 4)
                && Season.Deck[1].Contains(offer34[1])
                && Season.Deck[2].Contains(offer34[2])
                && !fox34.PickCard("host", 99),
            "fox34 buckets and invalid pick"
        );
        Check(
            fox34.PickCard("host", offer34[0])
                && fox34.PickCard("host", 0)
                && fox34.Offer("host").SequenceEqual(offer34)
                && fox34.PickCard("host", offer34[0]),
            "draft"
        );
        fox34.NextCard = 3;
        Check(
            fox34.BindCard("abc") && !fox34.BindCard("abc"),
            "fox34 stable offers and repeat start"
        );
        fox34 = JsonSerializer.Deserialize<State>(JsonSerializer.Serialize(fox34));
        Check(
            fox34.RaidGlobals().Length == 4
                && fox34.Global.Length == 3
                && fox34.RaidGlobals().Count(x => x == 20) == 1,
            "fox34 raid only tactical"
        );
        var action34 = new Raid(
            "abc",
            1000,
            20,
            1,
            "SURVIVED",
            "factory4_day",
            0,
            100,
            1900,
            3,
            0,
            true,
            301,
            3,
            301
        );
        foreach (int c in new[] { 23, 30, 28, 29, 21, 22, 13 })
        {
            var test = new State { NextCard = c };
            test.BindCard("abc");
            test.Apply(action34);
            Check(
                test.Report.CardGift
                    == (
                        c switch
                        {
                            13 => 184,
                            23 or 28 or 21 => 188,
                            _ => 189,
                        }
                    )
                    && test.Apply(action34) == 0,
                "mail card " + c
            );
        }
        foreach (
            var line35 in new (int card, int n, int seconds, int heads, int tc, int xp)[]
            {
                (19, 14, 300, 0, 24, 0),
                (24, 0, 480, 0, 15, 0),
                (25, 5, 360, 5, 30, 500),
                (26, 1, 500, 0, 35, 500),
                (27, 3, 600, 0, 30, 800),
                (27, 3, 601, 0, 0, 0),
                (23, 1, 300, 0, 60, 150),
                (30, 12, 600, 0, 100, 3000),
            }
        )
        {
            var u35 = new State { NextCard = line35.card };
            u35.BindCard("abc");
            u35.Apply(
                action34 with
                {
                    LiveStats = false,
                    Heads = line35.heads,
                    Kills = line35.n,
                    Boss = 0,
                    Infected = 0,
                    Seconds = line35.seconds,
                }
            );
            Check(
                u35.Report.FieldTc == line35.tc && u35.Report.FieldXp == line35.xp,
                "threshold " + line35.card
            );
        }
        var debt35 = new State { NextCard = 23, Xp = 700 };
        debt35.BindCard("abc");
        debt35.Apply(action34 with { Result = "DEAD" });
        Check(
            debt35.Report.Baseline == 0 && debt35.Xp >= 700 && debt35.Report.CardGift == 0,
            "debt no asset deduction"
        );
        var fool35 = new State { NextCard = 30 };
        fool35.BindCard("abc");
        fool35.Apply(action34 with { Kills = 11, Infected = 0 });
        Check(fool35.Rp == 0 && fool35.Report.CardGift == 0, "fool missed threshold");
        fox34.Apply(action34);
        Check(
            fox34.Report.Card == 3
                && fox34.ActiveCard == 0
                && fox34.Report.FieldTc == 6
                && fox34.Report.FieldXp == 300
                && fox34.Secrets == 3
                && fox34.Medals.Sum() == 7
                && fox34.Apply(action34) == 0
                && fox34.Medals.Sum() == 7,
            "fox34 capped medals secrets replay"
        );
        Check(
            fox34.CanWear34(21) && !fox34.CanWear34(23) && fox34.Advance(1, []).Secrets == 3,
            "fox34 unlock persistence"
        );
        foreach (int c34 in new[] { 6, 7, 8, 9, 10, 11 })
        {
            var f34 = new State { NextCard = c34 };
            f34.BindCard("abc");
            f34.Apply(action34 with { LiveStats = false });
            Check(
                f34.Report.FieldTc
                    == (
                        c34 switch
                        {
                            6 => 8,
                            7 => 10,
                            9 => 20,
                            10 => 25,
                            _ => 0,
                        }
                    )
                    && f34.Report.FieldXp
                        == (
                            c34 == 8 ? 50
                            : c34 == 11 ? 1000
                            : 0
                        ),
                "card settlement " + c34
            );
        }
        var pair34 = new State();
        var mine34 = new SquadResult("group", 3, 0, "SURVIVED", 10, 0, 0, 600, false, 0, 1)
        {
            BasePassXp = 500,
            PayDay = 0,
        };
        var other34 = mine34 with { Partners = new() };
        pair34.Bonds["A"] = new() { Runs = 24 };
        pair34.Bonds["B"] = new() { Runs = 49 };
        Check(
            pair34.Pair34(mine34, other34, "A", "Alpha")
                && !pair34.Pair34(mine34, other34, "A", "Alpha"),
            "pair registered once"
        );
        var paid34 = Coop.Evaluate(pair34, mine34, [mine34, other34], 2);
        pair34.TeamLog.Add(mine34);
        pair34 = JsonSerializer.Deserialize<State>(JsonSerializer.Serialize(pair34));
        mine34 = pair34.TeamLog.Single();
        Check(
            !pair34.Pair34(mine34, other34, "A", "Alpha")
                && pair34.Pair34(mine34, other34, "B", "Beta"),
            "reconnect prior teammate"
        );
        var late34 = Coop.Evaluate(pair34, mine34, [mine34, other34, other34], 3);
        Check(
            paid34.Xp == 25
                && paid34.Tc == 8
                && late34.Tc == 0
                && late34.Xp == 0
                && pair34.CanWear34(26),
            "fox34 late return rewards do not stack"
        );
        var summit = new State { Xp = 99999, PerkMode = 2 };
        Check(!summit.ClaimSummit(1, 0, out _, out _) && summit.Summit == 0, "summit locked");
        summit.Xp = 600000;
        Check(
            summit.SaveLoadout(1, [])
                && !summit.SaveLoadout(5, [])
                && !summit.SaveLoadout(0, [-1])
                && !summit.SaveLoadout(0, [0, 0]),
            "loadout validation"
        );
        Check(
            !summit.ClaimSummit(6, 0, out _, out _)
                && summit.ClaimSummit(5, 0, out var coins33, out var box33)
                && coins33 == 25
                && Market.Boxes.Take(3).Contains(box33),
            "summit stop at crate"
        );
        summit = JsonSerializer.Deserialize<State>(JsonSerializer.Serialize(summit));
        Check(
            !summit.ClaimSummit(5, 0, out _, out _)
                && summit.ClaimSummit(10, 0, out _, out box33)
                && box33 == 188,
            "summit reload and rare"
        );
        summit.SummitClaimed = 24;
        summit.Title = 20;
        Check(
            !summit.ClaimSummit(25, -1, out _, out _)
                && summit.ClaimSummit(25, 2, out coins33, out box33)
                && coins33 == 5
                && box33 == Market.Boxes[5],
            "summit choice"
        );
        var blank33 = new State();
        Check(
            blank33.SlotCount == 3 && !blank33.SaveLoadout(3, []) && !blank33.SaveLoadout(-1, []),
            "preset slots locked"
        );
        blank33.Xp = 50000;
        Check(
            blank33.SlotCount == 4
                && blank33.SaveLoadout(3, [0])
                && !blank33.SaveLoadout(4, [])
                && blank33.Perks.Length == 0,
            "preset draft isolated"
        );
        var next33 = summit.Advance(1, []);
        Check(
            next33.SlotCount == 5 && next33.SaveLoadout(4, []),
            "preset unlock survives rollover"
        );
        Check(
            next33.SummitClaimed == 0
                && next33.Summit == 0
                && next33.Title == -1
                && next33.Loadouts[1] != null
                && next33.History.Last().Xp == 600000,
            "summit season reset and archive"
        );
        Check(
            RoleEffects.Movement(1, false, false, false, false) == .92f
                && RoleEffects.Movement(1, true, false, false, false) == .92f,
            "Breacher penalty"
        );
        Check(
            RoleEffects.Movement(2, false, true, true, true) == 1.08f
                && RoleEffects.Movement(2, true, true, true, false) == 1f,
            "Assault runner cap"
        );
        Check(
            RoleEffects.Movement(2, true, true, false, false) == 1.08f
                && RoleEffects.Movement(3, true, false, false, false) == 1f,
            "S1 sprint and scout"
        );
        Check(
            RoleEffects.Movement(0, true, false, true, true) == .95f
                && RoleEffects.Movement(1, true, false, true, true) == .92f * .95f,
            "Heavyweight sprint"
        );
        foreach (
            var (r, h, g, delta) in new[]
            {
                (1, false, false, 20),
                (1, true, false, 35),
                (0, true, false, 30),
                (1, true, true, 45),
                (1, false, true, 30),
                (2, false, false, 0),
            }
        )
        {
            int boost = RoleEffects.CarryBonus(r, h, g);
            float physical = 78;
            for (int rep = 0; rep < 50; rep++)
            {
                physical = RoleEffects.Limit(
                    rep % 3 == 0 ? 78 : physical,
                    rep == 0 ? float.NaN : physical,
                    boost
                );
                if (
                    physical != 78 + delta
                    || RoleEffects.DisplayLimit(78, boost, 0) != physical
                    || RoleEffects.DisplayLimit(physical, boost, physical) != physical
                )
                    throw new Exception("carry stacking");
            }
        }
        Check(
            RoleEffects.DisplayLimit(78, 0, 98) == 78 && RoleEffects.DisplayLimit(0, 20, 0) == 0,
            "stash, raid, role removal and refresh"
        );
        Check(
            RoleEffects.WeightDelta(1, false, false) == 0
                && RoleEffects.WeightDelta(1, false, true) == 20,
            "Breacher thresholds"
        );
        Check(
            RoleEffects.WeightDelta(1, true, false) == 5
                && RoleEffects.WeightDelta(1, true, true) == 35,
            "Heavyweight stack"
        );
        foreach (int r in new[] { 0, 2, 3 })
            Check(
                RoleEffects.WeightDelta(r, false, true) == 0
                    && RoleEffects.WeightDelta(r, true, false) == 5
                    && RoleEffects.WeightDelta(r, true, true) == 30,
                "Other roles"
            );
        Check(
            RoleEffects.Limit(26, float.NaN, RoleEffects.WeightDelta(1, false, false)) == 26
                && RoleEffects.Limit(78, float.NaN, RoleEffects.WeightDelta(1, false, true)) == 98
                && RoleEffects.Limit(98, 98, 20) == 98
                && RoleEffects.Limit(78, 98, 20) == 98,
            "Weight reapply"
        );
        Check(
            RoleEffects.Limit(80, 80, 20) == 80 && RoleEffects.Limit(65, 80, 20) == 85,
            "Weight refresh"
        );
        Check(Math.Abs(RoleEffects.Drill(.2f) - .38f) < .00001f, "Drills stacking");
        Language.Toggle();
        Check(Language.Text("通行证") == "Pass", "English navigation");
        Language.Toggle();
        Check(
            Language.Text("通行证") == "Пропуск"
                && Language.Text("任务") == "Задания"
                && Language.Local("Claim all") == "Забрать всё",
            "Russian navigation"
        );
        PerkBook.Load(Path.Combine(Environment.GetEnvironmentVariable("ROT_RUNTIME"), "SPT_Data"));
        Check(
            PerkBook.Get(30, true).Detail.Contains("15")
                && PerkBook.Get(31, true).Detail.Contains("25")
                && PerkBook.Web(false, true).Length > 10,
            "Russian perk presets"
        );
        Check(
            Enumerable
                .Range(0, 34)
                .All(i =>
                    PerkBook.Get(i, true).Name is "Juice Time" or "Kappa Protocol"
                    || PerkBook.Get(i, true).Name.Any(c => c >= 'А' && c <= 'я')
                ),
            "Russian native names"
        );
        Language.Toggle();
        Check(
            !Language.Russian && !Language.English && Language.Text("通行证") == "通行证",
            "Chinese restored"
        );
        var fox = new State { Xp = 4999 };
        Check(!fox.ChooseSpecialization(1, 0, 0, out _), "Fox level gate");
        fox.Xp = 5000;
        Check(
            !fox.ChooseSpecialization(4, 0, 0, out _)
                && fox.ChooseSpecialization(1, 0, 0, out var firstFee)
                && firstFee == 0,
            "Fox first free"
        );
        Check(
            !fox.ChooseSpecialization(1, 1, 30, out _)
                && !fox.ChooseSpecialization(2, 1, 0, out _)
                && !fox.ChooseSpecialization(2, 0, 30, out _)
                && fox.Specialization == 1,
            "Fox duplicate and stale quotes"
        );
        Check(
            fox.ChooseSpecialization(2, 1, 30, out var paidFee) && paidFee == 30,
            "Fox paid switch"
        );
        fox = JsonSerializer.Deserialize<State>(JsonSerializer.Serialize(fox));
        fox.Roll(8);
        fox.Rebirth++;
        Check(
            fox.Specialization == 2
                && !fox.ChooseSpecialization(2, 1, 30, out _)
                && fox.ChooseSpecialization(3, 2, 30, out _),
            "Fox persistence and replay"
        );

        var market29 = new State();
        market29.Roll(21);
        var fees29 = Enumerable.Repeat(80, 168).ToArray();
        for (int sku = 187; sku <= 189; sku++)
        {
            var buyer = new State { Peak = 6, Xp = Market.Gate(sku) * 1000 - 1 };
            buyer.Roll(0);
            Check(!buyer.ReserveBox(sku), "crate below gate " + sku);
            buyer.Xp++;
            while (buyer.BazaarRoll < 500 && !buyer.Bazaar("owner", fees29).Contains(sku))
                buyer.BazaarRoll++;
            int roll32 = buyer.BazaarRoll;
            Check(
                roll32 < 500
                    && buyer.TradeDaily("owner", fees29, 0, roll32, sku, out int fee32)
                    && fee32 > 0
                    && fee32 < Market.Price(sku, fees29),
                "daily crate " + sku
            );
            Check(
                !buyer.TradeDaily("owner", fees29, 0, roll32, sku, out _),
                "daily duplicate " + sku
            );
            buyer = JsonSerializer.Deserialize<State>(JsonSerializer.Serialize(buyer));
            buyer.Roll(1);
            for (int n = 1; n < Market.Limit(sku); n++)
                Check(buyer.ReserveBox(sku), "shared remaining");
            Check(
                !buyer.ReserveBox(sku) && new State { Xp = 100000, Week = 0 }.ReserveBox(sku),
                "weekly isolation"
            );
            buyer.Roll(7);
            Check(buyer.ReserveBox(sku), "new week");
        }
        Check(!market29.TradeDaily("p", fees29, 21, 0, -1, out _), "market locked");
        var expanded = new BazaarCatalog(_ => true);
        var shopper = new State { Peak = 6, Xp = 100000 };
        shopper.Roll(0);
        for (int roll = 0; roll < 300; roll++)
        {
            var shelf = expanded.Shelf(shopper, "shopper", fees29);
            var skus = shelf.Where((_, i) => i % 3 == 0).ToArray();
            Check(
                skus.Distinct().Count() == 6 && !skus.Any(shopper.BazaarSold.Contains),
                "market distinct"
            );
            Check(!expanded.Trade(shopper, "shopper", fees29, 0, roll, 99999, out _), "forged SKU");
            foreach (int sku in skus.Where(x => expanded.Goods.TryGetValue(x, out var g) && g.Rare))
            {
                bool canBuy = shopper.BazaarRare < BazaarCatalog.WeeklyLimit;
                Check(
                    expanded.Trade(shopper, "shopper", fees29, 0, roll, sku, out _) == canBuy,
                    "rare cap"
                );
            }
            Check(
                expanded.Trade(shopper, "shopper", fees29, 0, roll, -1 - roll % 5, out _),
                "refresh"
            );
        }
        shopper.Roll(1);
        Check(
            shopper.BazaarRare == 3 && shopper.BazaarGroup == 0 && shopper.BazaarSold.Count == 0,
            "daily reset"
        );
        shopper.Roll(7);
        Check(shopper.BazaarRare == 0, "weekly reset");
        Console.WriteLine("Bazaar: 300 rolls, rare cap, forged SKU, daily and weekly reset passed");
        market29.Peak = 6;
        market29.Xp = 100000;
        for (int day29 = 21; day29 < 121; day29++)
        {
            market29.Roll(day29);
            int[] pool29 = market29.Bazaar("p", fees29);
            if (
                pool29.Where((v, i) => i % 3 == 0).Distinct().Count() != 6
                || pool29.Where((v, i) => i % 3 == 1).Any(v => v < 10 || v > 40)
                || pool29.Where((v, i) => i % 3 == 2).Any(v => v <= 0)
            )
                throw new Exception("invalid market");
        }
        var rows29 = market29.Bazaar("p", fees29);
        Check(
            !market29.TradeDaily("p", fees29, 119, 0, rows29[0], out _)
                && !market29.TradeDaily("p", fees29, 120, 0, 999, out _),
            "invalid market request"
        );
        Check(
            market29.TradeDaily("p", fees29, 120, 0, rows29[0], out int price29)
                && price29 == rows29[2],
            "market price"
        );
        market29 = JsonSerializer.Deserialize<State>(JsonSerializer.Serialize(market29));
        Check(
            rows29.SequenceEqual(market29.Bazaar("p", fees29))
                && !market29.TradeDaily("p", fees29, 120, 0, rows29[0], out _),
            "persisted stock"
        );
        Check(
            market29.TradeDaily("p", fees29, 120, 0, -1, out int free29)
                && free29 == 0
                && !market29.TradeDaily("p", fees29, 120, 0, -1, out _)
                && market29.TradeDaily("p", fees29, 120, 1, -1, out int paid29)
                && paid29 == 15,
            "market refresh"
        );
        Check(
            !market29.Bazaar("p", fees29).Where((_, i) => i % 3 == 0).Contains(rows29[0]),
            "reroll excludes sold"
        );
        var limited35 = new State { Peak = 1 };
        limited35.Roll(120);
        limited35.BazaarSold = new(Enumerable.Range(0, 190).Except(new[] { 140, 141 }));
        Check(
            limited35.TradeDaily("p", fees29, 120, 0, -1, out _)
                && limited35.Bazaar("p", fees29).Length == 6
                && !limited35.TradeDaily("p", fees29, 120, 1, -1, out _),
            "partial shelf no wasted fee"
        );
        market29.Rp = 7000;
        market29.Roll(121);
        market29.Rp = 2800;
        market29.Roll(121);
        Check(
            market29.BazaarSold.Count == 0
                && market29.BazaarRoll == 0
                && market29.HonorStars == 2
                && !market29.ClaimStar(2)
                && market29.ClaimStar(1)
                && !market29.ClaimStar(1)
                && market29.ClaimStar(2)
                && !market29.ClaimStar(3),
            "daily reset and honor dedup"
        );
        var a = new State();
        var b = new State();
        a.Roll(0);
        b.Roll(0);
        Raid raid = new("x", 6000, 3, 0, "SURVIVED", "bigmap");
        a.Apply(raid);
        int first = a.Xp;
        a.Apply(raid);
        Check(first == 1300 && a.Xp == first && b.Xp == 0, "independent + dedup");
        b.Apply(raid);
        Check(b.Xp == first, "second account same raid");
        a.Roll(1);
        Check(a.Daily[0] == 0 && a.Weekly[0] == 3, "daily");
        a.Roll(7);
        Check(a.Weekly[0] == 0, "weekly");
        Check(!State.Valid([0, 4]) && !State.Valid([5]) && State.Valid([1, 4]), "perks");
        a.Rp = 490;
        Check(a.Apply(raid with { Id = "z" }) == 30, "rank");
        a.Rp = 490;
        Check(a.Apply(raid with { Id = "w" }) == 0, "rank dedup");
        Check(
            JsonSerializer.Deserialize<State>(JsonSerializer.Serialize(a)).Raids.Count == 3,
            "persistence"
        );
        Check(State.Coins.Sum() == 555, "coins");
        var p = new State { Perks = [1, 4] };
        p.Roll(0);
        p.Apply(raid);
        Check(p.Xp == 1372 && p.Rp == 26, "debuff retained after spending");
        p.Perks = [0, 1, 9, 10];
        p.Apply(raid with { Id = "mass", Kills = 70, Boss = 5 });
        Check(p.Rp == 86 && p.Summary.Contains("45%"), "both caps");
        p.Apply(raid with { Id = "lost", Result = "KILLED", Kills = 4, Boss = 1 });
        Check(p.Rp == 94 && p.Summary.Contains("+270"), "death credit");
        Check(
            !State.Valid([10, 11]) && !State.Valid([10, 12]) && State.Valid([0, 1, 12]),
            "new conflicts"
        );
        var e = new Engine(null, null, null, null, null, null, null, null, null, null);
        e.OnLoadAsync(default).Wait();
        var life = typeof(Engine)
            .GetCustomAttribute<SPTarkov.DI.Annotations.Injectable>()
            .InjectionType;
        Check(life == SPTarkov.DI.Annotations.InjectionType.Singleton, "Engine singleton");
        var user = new SPTarkov.Server.Core.Models.Common.MongoId();
        foreach (string action in new[] { "lobby", "event" })
        {
            var reply = JsonSerializer.Deserialize<JsonElement>(
                Echo.Engine.RouteRequest(user, new Input { Action = action })
                    .GetAwaiter()
                    .GetResult()
            );
            Check(
                reply.GetProperty("kind").GetInt32() == -1
                    && (
                        action == "lobby"
                        || reply.GetProperty("reason").GetString() == "no-raid-ticket"
                    ),
                "Route " + action + " returned JSON"
            );
        }
        var parser = new SPTarkov.Server.Core.Utils.JsonUtil([
            new SPTarkov.Server.Core.Utils.Json.SptJsonConverterRegistrator(),
        ]);
        var db =
            parser.DeserializeFromFile<SPTarkov.Server.Core.Models.Eft.Seasons.SeasonalPerksResponse>(
                System.Environment.GetEnvironmentVariable("ROT_RUNTIME")
                    + @"\SPT_Data\database\season\perks.json"
            );
        int original = db.Personal.Count;
        SkillPresets.Load(db);
        {
            var state = new State { Perks = [30] };
            var all = Enum.GetValues<SPTarkov.Server.Core.Models.Enums.SkillTypes>()
                .Distinct()
                .Select(id => new SPTarkov.Server.Core.Models.Eft.Common.Tables.CommonSkill
                {
                    Id = id,
                    Progress = 123.25,
                })
                .ToList();
            var str = all.Single(v => v.Id.ToString() == "Strength");
            var end = all.Single(v => v.Id.ToString() == "Endurance");
            var craft = all.Single(v => v.Id.ToString() == "Crafting");
            end.Progress = 3100;
            void Apply(bool live = true)
            {
                if (!SkillPresets.Plan(state, all, live, out var change))
                    throw new Exception("preset planning");
                change?.Invoke();
            }
            Apply();
            Check(
                str.Progress == 1500 && end.Progress == 3100 && craft.Progress == 123.25,
                "preset floor"
            );
            state = JsonSerializer.Deserialize<State>(JsonSerializer.Serialize(state));
            Check(
                SkillPresets.Plan(state, all, true, out var repeat) && repeat == null,
                "preset reload"
            );
            str.Progress += 17.5;
            state.Perks = [31];
            Apply();
            Check(
                str.Progress == 2500
                    && end.Progress == 2500
                    && craft.Progress == 123.25
                    && state.SkillBackup.Count == 35,
                "preset freeze"
            );
            craft.Progress += 100;
            str.Progress += 100;
            Apply();
            Check(craft.Progress == 123.25 && str.Progress == 2500, "freeze rollback");
            state.Perks = [];
            Apply();
            Check(
                str.Progress == 140.75 && end.Progress == 3100 && state.SkillBackup.Count == 0,
                "preset restore"
            );
            state.PerkMode = 2;
            state.Perks = [31];
            Apply();
            Check(str.Progress == 3000, "preset S2 fixed");
            state.Perks = [30];
            Apply();
            Check(str.Progress == 2000, "preset S2 floor");
            Apply(false);
            Check(str.Progress == 140.75 && end.Progress == 3100, "preset expiry");
            var sniper = all.Single(v => v.Id.ToString() == "Sniper");
            var charisma = all.Single(v => v.Id.ToString() == "Charisma");
            state.PerkMode = 1;
            state.Perks = [21, 30, 14];
            Apply();
            Check(
                sniper.Progress == 2500
                    && str.Progress == 1500
                    && state.SkillBackup["Charisma"].Frozen,
                "S1 shooter combined"
            );
            sniper.Progress += 16;
            charisma.Progress += 100;
            Apply();
            Check(sniper.Progress == 2516 && charisma.Progress == 123.25, "gain and freeze");
            state.PerkMode = 2;
            state.Perks = [21, 36, 37, 38];
            Apply();
            Check(
                sniper.Progress == 5100
                    && craft.Progress == 4000
                    && all.Count(v => v.Progress == 4000) == 3,
                "S2 shooter and specialists"
            );
            craft.Progress += 10;
            Apply();
            Apply(false);
            Check(
                sniper.Progress == 139.25
                    && craft.Progress == 133.25
                    && state.SkillBackup.Count == 0,
                "specialists restore"
            );
            state.Perks = [31, 36];
            Apply();
            Check(
                craft.Progress == 4000 && state.SkillBackup["Crafting"].Frozen,
                "combined frozen craft"
            );
            state.Perks = [];
            Apply();
            state.PerkMode = 2;
            state.Perks = [13];
            Apply();
            double before31 = str.Progress;
            str.Progress += 10;
            Apply();
            Check(str.Progress == before31, "no XP");
            state.Perks = [];
            Apply();
            Check(state.SkillBackup.Count == 0, "no XP restored");
            sniper.Progress = 3900;
            state.PerkMode = 1;
            state.Perks = [21];
            Apply();
            Check(sniper.Progress == 3900, "preserve higher sniper");
            state.Perks = [];
            Apply();
            state.PerkMode = 2;
            state.Perks = [14];
            Apply();
            double charm314 = charisma.Progress;
            charisma.Progress += 21;
            Apply();
            Check(
                charisma.Progress == charm314 && state.SkillBackup["Charisma"].Frozen,
                "merged Charisma freeze"
            );
            state.Perks = [];
            Apply();
            charisma.Progress += 2;
            Apply();
            Check(
                charisma.Progress == charm314 + 2 && !state.SkillBackup.ContainsKey("Charisma"),
                "merged Charisma resume"
            );
            state.Perks = [30, 31];
            Check(!SkillPresets.Plan(state, all, true, out _), "preset conflict");
            state.Perks = [30];
            Check(
                !SkillPresets.Plan(state, new[] { str }, true, out _) && str.Progress == 140.75,
                "preset partial data"
            );
        }
        {
            var changed = db with
            {
                Personal = db.Personal.Where(p => p.Id.ToString() != Season.Ids[31]).ToList(),
            };
            changed.Personal.Add(changed.Personal[0]);
            SkillPresets.Load(changed);
            S2.Install(changed);
            Check(!S2.Native(2, [31]).Any(), "no dangling ID on missing live template");
            var replaced = db with { Personal = [db.Personal[0], db.Personal[0]] };
            var before = replaced.Personal.ToArray();
            S2.Initialize(replaced, parser, true);
            Check(
                replaced.Personal.Count == 36
                    && replaced.Personal.Take(2).SequenceEqual(before)
                    && S2.Native(2, [31]).Length == 1,
                "replaced seasonal table preserves foreign entries and restores 34 templates"
            );
            S2.Initialize(replaced, parser, true);
            Check(replaced.Personal.Count == 36, "seasonal registration is idempotent");
            var empty = db with { Personal = [] };
            S2.Initialize(empty, parser, true);
            Check(empty.Personal.Count == 34, "empty live seasonal table");
        }
        S2.Install(db);
        {
            var trader = new State { PerkMode = 2, Perks = [14] };
            var med = new State { PerkMode = 2, Perks = [23] };
            var neutral = new State { PerkMode = 2 };
            const string doc = "54cb57776803fa99248b456e";
            Check(
                S2.BuyRate(trader, doc) == 1.5m
                    && S2.BuyRate(med, doc) == .95m
                    && S2.BuyRate(neutral, doc) == 1m
                    && S2.BuyRate(trader, "custom") == 1m,
                "per-profile trader rate"
            );
            foreach (var idx in new[] { 14, 23 })
                Check(
                    db.Personal.Single(v => v.Id.ToString() == S2.Id(idx))
                        .Effects.All(v => v.EffectId != "trader_prices_by_trader_multiplicator"),
                    "no native double price " + idx
                );
            var offer = new SPTarkov.Server.Core.Models.Common.MongoId();
            var prices = new SPTarkov.Server.Core.Models.Eft.Common.Tables.TraderAssort
            {
                BarterScheme = new()
                {
                    [offer] =
                    [
                        [new() { Template = new("5449016a4bdc2d6f028b456f"), Count = 1000 }],
                        [new() { Template = new("5696686a4bdc2da3298b456a"), Count = 11 }],
                        [new() { Template = new("569668774bdc2da2298b4568"), Count = 2 }],
                        [new() { Template = new("5673de654bdc2d180f8b456d"), Count = 2 }],
                        [
                            new() { Template = new("5449016a4bdc2d6f028b456f"), Count = 100 },
                            new() { Template = new("5673de654bdc2d180f8b456d"), Count = 1 },
                        ],
                    ],
                },
            };
            for (int rep = 0; rep < 10; rep++)
            {
                var quote = S2.Quote(prices, S2.BuyRate(trader, doc)).BarterScheme[offer];
                if (
                    quote[0][0].Count != 1500
                    || quote[1][0].Count != 17
                    || quote[2][0].Count != 3
                    || quote[3][0].Count != 2
                    || quote[4][0].Count != 100
                    || S2.Quote(prices, S2.BuyRate(med, doc)).BarterScheme[offer][0][0].Count != 950
                    || prices.BarterScheme[offer][0][0].Count != 1000
                )
                    throw new Exception("shared quote");
            }
            Console.WriteLine("Trade quotes, currencies, isolation and barter passed");
        }
        var expected314 = new System.Collections.Generic.Dictionary<int, double>
        {
            [0] = 1.70,
            [1] = 1.50,
            [2] = 1.25,
            [3] = 1.2,
            [4] = 0,
            [5] = .5,
            [6] = .5,
            [7] = .55,
            [8] = 1.15,
            [9] = 1.33,
            [10] = .8,
            [11] = .75,
            [13] = 0,
            [22] = .5,
            [23] = .98,
            [25] = 1.3,
            [28] = .25,
        };
        foreach (var (idx, mult) in expected314)
            Check(
                db.Personal.Single(v => v.Id.ToString() == S2.Id(idx)).Effects.First().Multiplicator
                    == mult,
                "effect multiplier " + idx
            );
        foreach (var (idx, lvl) in new[] { (21, 51), (30, 20), (36, 40), (37, 40), (38, 40) })
            Check(
                db.Personal.Single(v => v.Id.ToString() == S2.Id(idx)).Effects.First().IntValue
                    == lvl,
                "skill floor " + idx
            );
        foreach (var idx in new[] { 19, 29 })
        {
            var filter = db
                .Personal.Single(v => v.Id.ToString() == S2.Id(idx))
                .Effects.First()
                .ItemFilter.Include;
            Check(
                filter.Count() == 4
                    && filter.All(v => Season.ProvisionPerk(v.Value.ToString()) == idx),
                "provision mapping " + idx
            );
            Check(
                S2.Managed(S2.Id(idx)) && S2.Native(1, new[] { idx }).Single() == Season.Ids[idx],
                "legacy provision " + idx
            );
        }
        Check(
            Season.ProvisionPerk("water") == -1
                && S2.Native(2, new[] { 16, 19, 29 }).SequenceEqual(new[] { S2.Id(16) }),
            "retain allergy without double buffs"
        );
        var fish314 = db.Personal.Single(v => v.Id.ToString() == S2.Id(29)).Effects.First();
        Check(
            fish314.ItemFilter.Include.Count() == 4
                && fish314.SubEffects.HealthRegeneration.Amount == 2
                && fish314.SubEffects.HealthRegeneration.DurationSeconds == 600
                && fish314.SubEffects.HydrationRecovery.Amount == 15,
            "fish effects"
        );
        var keys312 = db.Personal.Single(v => v.Id.ToString() == S2.Id(28)).Effects.First();
        Check(
            keys312.Multiplicator == .25
                && keys312.KeyTypes.SequenceEqual(new[] { "mechanical", "electronic" }),
            "key types"
        );
        Check(
            Calendar31.Craft(3600, [14]) == 2340
                && Calendar31.Craft(3600, [15]) == 900
                && Calendar31.Craft(10, [15]) == 5
                && Calendar31.Craft(0, [15]) == 0
                && Calendar31.Craft(3600, [16]) == 3600,
            "craft duration"
        );
        Check(new State { Scavs = 10, Global = [21] }.Contribution[0] == 13, "campaign bonus");
        var random31 = new Random(1234);
        int[] last31 = [];
        for (int epoch31 = 0; epoch31 < 10000; epoch31++)
        {
            var draw = Calendar31.Draw(random31, last31);
            if (
                draw.Length != 3
                || draw.Intersect(last31).Any()
                || draw.Select(i => Calendar31.Pool[i].group).Distinct().Count() != 3
                || Calendar31.Pool[draw[0]].tier == 0
                || draw.Skip(1).Any(i => Calendar31.Pool[i].tier == 2)
            )
                throw new Exception("invalid rotation");
            if (Calendar31.Draw(random31, last31, false).Contains(23))
                throw new Exception("infection disabled");
            last31 = draw;
        }
        var weekly35 = new State { Scavs = 10 };
        weekly35.Advance(weekly35.SeasonIndex, [21]);
        Check(weekly35.Contribution[0] == 10, "weekly bonus excludes earlier raids");
        weekly35.Scavs += 10;
        weekly35.Advance(weekly35.SeasonIndex, [21]);
        weekly35.Advance(weekly35.SeasonIndex, [3]);
        weekly35.Scavs += 10;
        Check(weekly35.Contribution[0] == 33, "weekly bonus retained after expiry");
        var legacy35 = new State { Scavs = 10, Global = [21] };
        legacy35.Advance(legacy35.SeasonIndex, []);
        Check(legacy35.Contribution[0] == 13, "legacy contribution retained");
        Check(
            Calendar31.EventWeek(6) == 0
                && Calendar31.EventWeek(7) == 1
                && Calendar31.EventWeek(59) == Calendar31.EventWeek(60)
                && Calendar31.EventWeek(63) == 9,
            "weekly events independent of season rollover"
        );
        Check(
            Calendar31.Day(59) == 59
                && Calendar31.Day(60) == 0
                && Calendar31.Index(239) == 3
                && Calendar31.Index(240) == 4,
            "season calendar 10000 draws"
        );
        var beforeCycle = new State
        {
            Xp = 45000,
            Rp = 2020,
            Wins = 1,
            Title = 0,
            Raids = ["old"],
            Receipts = ["c0-1", "picked", "medal-0"],
        };
        var afterCycle = beforeCycle.Advance(1, [9, 6, 3]);
        Check(
            afterCycle.History.Single().Xp == 45000
                && afterCycle.Title == 0
                && afterCycle.Honors[0] == 1
                && afterCycle.Xp == 0
                && afterCycle.Rp == 0
                && !afterCycle.Receipts.Contains("c0-1")
                && afterCycle.Receipts.Contains("medal-0"),
            "season carry"
        );
        afterCycle.Roll(0);
        afterCycle.Apply(new Raid("first", 1000, 0, 0, "SURVIVED", "bigmap"));
        Check(afterCycle.Report.EventCoins == 30 && afterCycle.Rp == 24, "global season events");
        afterCycle.Apply(new Raid("second", 1000, 0, 0, "SURVIVED", "bigmap"));
        Check(
            afterCycle.Report.EventCoins == 0
                && afterCycle.Advance(1, [9, 6, 3]).History.Count == 1,
            "once per day"
        );
        var live31 = Enumerable.Range(0, S2.Cost.Length).Where(i => S2.Status(i) > 0).ToArray();
        Check(live31.Length == 48 && S2.Zh.Length == 57 && S2.En.Length == 57, "merged catalog");
        foreach (int i in live31)
        {
            Check(S2.Valid([i], 20) && !S2.Valid([i, i], 40), "valid " + i);
            if (S2.Id(i) != null)
                Check(
                    db.Personal.Single(v => v.Id.ToString() == S2.Id(i))
                        .Effects.Any(v => v.EffectId != "stub"),
                    "native " + i
                );
            Check(
                live31
                    .Where(j => j != i)
                    .All(j =>
                        S2.Valid([i, j], 40) == !S2.Conflict(i, j)
                        && S2.Conflict(i, j) == S2.Conflict(j, i)
                    ),
                "pairs " + i
            );
        }
        // Freeze the 0.31.4 schedule so any regression in either column fails the build.
        int[] old315 =
        [
            2,
            2,
            1,
            1,
            -6,
            -2,
            -2,
            -2,
            -4,
            1,
            5,
            -5,
            -6,
            6,
            6,
            2,
            2,
            5,
            -4,
            -1,
            -1,
            -3,
            -1,
            1,
            -12,
            -4,
            -2,
            1,
            -3,
            -2,
            -5,
            -9,
            1,
            5,
            -1,
            2,
            -2,
            -2,
            -1,
            2,
            2,
            2,
            2,
            2,
            3,
            3,
            4,
            3,
            -1,
            -2,
            -2,
            -2,
            -2,
            -4,
            -4,
            -4,
            2,
        ];
        var raises315 = new System.Collections.Generic.Dictionary<int, int>
        {
            [0] = 3,
            [1] = 3,
            [2] = 2,
            [3] = 2,
            [9] = 2,
            [13] = 8,
            [14] = 7,
            [41] = 3,
            [42] = 6,
            [44] = 5,
            [47] = 4,
        };
        var payload315 = JsonSerializer.SerializeToElement(S2.Rows);
        Check(
            S2.Cost.Length == old315.Length && S2.RiskWeights.Length == old315.Length,
            "schedule length"
        );
        foreach (int i in live31)
        {
            int price = raises315.TryGetValue(i, out int raised) ? raised : old315[i];
            int risk = Math.Max(0, old315[i]);
            if (
                S2.Cost[i] != price
                || price < old315[i]
                || S2.RiskWeights[i] != risk
                || payload315[i].GetProperty("risk").GetInt32() != risk
                || payload315[i].GetProperty("cost").GetInt32() != price
            )
                throw new Exception("perk schedule " + i);
            if (
                S2.Id(i) != null
                && db.Personal.Single(v => v.Id.ToString() == S2.Id(i)).Points != price
            )
                throw new Exception("native points " + i);
        }
        Check(
            S2.Valid([44, 30]) && !S2.Valid([44, 4]) && S2.Valid([13, 4, 5]),
            "new allocation budget"
        );
        var four315 = new State { PerkMode = 2, Perks = [0, 1, 2, 3] };
        Check(
            four315.Perks.Sum(i => S2.Cost[i]) == 10
                && four315.Risk == 6
                && Season.RiskXp(four315.Risk) == 24
                && Economy.Rate(four315.Risk) == 30,
            "four debuffs 10 points, risk 6"
        );
        Check(
            S2.Valid([0, 28])
                && S2.Valid([1, 28])
                && S2.Valid([2, 7])
                && S2.Valid([3, 6])
                && !S2.Valid([2, 6])
                && !S2.Valid([3, 7]),
            "new combinations and exclusions"
        );
        var host315 = new State
        {
            PerkMode = 2,
            Perks = [44, 28],
            Receipts = ["picked", "merged31"],
            Resets = 2,
        };
        var peer315 = new State
        {
            PerkMode = 2,
            Perks = [41, 5],
            Receipts = ["picked", "merged31"],
            Resets = 1,
            FreeRespec = true,
        };
        var fence317 = new State
        {
            PerkMode = 2,
            Perks = [42, 25],
            FenceBackup = 1,
            Receipts = ["picked", "merged31"],
            Resets = 1,
        };
        Check(
            S2.Valid([42, 4])
                && fence317.Perks.Sum(i => S2.Cost[i]) == 2
                && fence317.Risk == 2
                && Economy.Rate(fence317.Risk) == 10,
            "Fence +6, old build +2 spare, risk 2, pay 10%"
        );
        foreach (var prior in new[] { host315, peer315, fence317 })
        {
            var loaded315 = JsonSerializer.Deserialize<State>(JsonSerializer.Serialize(prior));
            var chosen = loaded315.Perks;
            int oldRisk = chosen.Sum(i => Math.Max(0, old315[i]));
            Check(
                S2.Valid(chosen)
                    && chosen.SequenceEqual(prior.Perks)
                    && loaded315.ResetCost == prior.ResetCost
                    && loaded315.FreeRespec == prior.FreeRespec
                    && loaded315.Receipts.SetEquals(prior.Receipts)
                    && loaded315.Risk == oldRisk,
                "saved build preserved " + oldRisk
            );
            loaded315.Apply(new Raid("test315", 10000, 0, 0, "SURVIVED", "bigmap"));
            Check(
                loaded315.Report.Percent == oldRisk * 4 && loaded315.Report.Bonus == oldRisk * 40,
                "unchanged XP " + oldRisk
            );
            Check(
                loaded315.Advance(1, [0, 9, 19]).Perks.SequenceEqual(chosen),
                "carry forward " + oldRisk
            );
        }
        var h315 = new SquadResult("squad315", 2, 0, "SURVIVED", 0, 0, 0, 1200, false, 0, 100)
        {
            PayDay = 2,
            PmcKills = 5,
            Rate = Economy.Rate(host315.Risk),
        };
        var p315 = h315 with { PmcKills = 0, Rate = Economy.Rate(peer315.Risk) };
        Check(
            Economy.Salary(host315, h315, [h315, p315], false) == 12
                && Economy.Salary(peer315, p315, [h315, p315], false) == 11
                && Economy.Salary(host315, h315, [h315, p315], false) == 0,
            "independent Fika risk and idempotent wages"
        );
        var old31 = new State
        {
            Perks = [32, 0, 26],
            Receipts = ["picked", "kappa"],
            Resets = 2,
        };
        old31.MergePerks();
        Check(
            old31.Perks.SequenceEqual(new[] { 56, 0, 26 })
                && old31.ResetCost == 0
                && old31.Receipts.Contains("kappa"),
            "old S1"
        );
        var other31 = new State { PerkMode = 2, Perks = [32, 36, 31] };
        other31.MergePerks();
        Check(
            other31.Perks.Contains(32)
                && S2.Valid(other31.Perks)
                && other31.ArchivedPerks.Length == 3,
            "old S2"
        );
        old31.Receipts.Add("kappa-lock");
        Check(old31.Budget([]) == -6 && old31.Budget([24]) == 0, "lock");
        Check(
            Season.RiskXp(10) == 40
                && Season.RiskXp(12) == 45
                && Season.RiskXp(15) == 50
                && Season.RiskXp(30) == 55,
            "risk curve"
        );
        Check(
            db.Personal.Count == original + 34
                && S2.Valid([35, 36])
                && !S2.Valid([43])
                && !S2.Valid([0, 4])
                && S2.Valid([32])
                && !S2.Valid([32, 34])
                && S2.SoloRate([32]) == -.3
                && S2.SoloRate([34]) == .3
                && !S2.Valid([100]),
            "S2 native clones, validation"
        );
        var temp = new State { Perks = [32] };
        temp.Switch(2);
        temp.Perks = [35, 36];
        Check(temp.Risk == 2, "S2 risk");
        temp.Switch(1);
        Check(temp.Perks.Single() == 32, "S1 roundtrip");
        EventTests.Run();
        Mock.Run();
        Check(new Api(null).CanHandle("/echo/v17/pass", false), "Harmony and route");
    }
}
