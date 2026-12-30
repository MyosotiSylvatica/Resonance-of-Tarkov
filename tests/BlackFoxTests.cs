using System;
using System.Linq;
using Echo;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Match;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Utils;

static class BlackFoxTests
{
    public static void Run(JsonUtil parser, string data)
    {
        if (
            !ScanPolicy.Hostile(false, true, "team", "bot")
            || !ScanPolicy.Hostile(true, false, "0", "0")
            || ScanPolicy.Hostile(false, false, "team", "human")
            || ScanPolicy.Hostile(false, true, "team", "team")
        )
            throw new Exception("Fika UAV identity and squad filtering");
        LocationBase Read(string map) =>
            parser.DeserializeFromFile<LocationBase>(
                data + "database/locations/" + map + "/base.json"
            );
        foreach (
            var role in new[]
            {
                "bossWedgeLab",
                "followerWedgeLab",
                "pmcBotBlackDiv",
                "blackDivision",
                "bossBullyBlackDiv",
                "followerBullyBlackDiv",
                "bossWedge",
                "infectedScreamer",
                "infectedCivil",
                "infectedPmc",
                "infectedLaborant",
                "infectedAssault",
                "infectedTagilla",
                "pmcBot",
                "marksman",
                "bossScourgeEventLab",
            }
        )
        {
            if (
                !ScanPolicy.InRange(true, true, 2500, role)
                || ScanPolicy.InRange(true, true, 2501, role)
                || ScanPolicy.Fox(role)
                    != (
                        role
                        is "bossWedgeLab"
                            or "followerWedgeLab"
                            or "pmcBotBlackDiv"
                            or "blackDivision"
                            or "bossBullyBlackDiv"
                            or "followerBullyBlackDiv"
                            or "bossWedge"
                    )
                || ScanPolicy.InRange(false, true, 15625, role) != role.StartsWith("infected")
                || ScanPolicy.InRange(false, false, 10000, role) != role.StartsWith("infected")
                || ScanPolicy.InRange(false, false, 10001, role)
            )
                throw new Exception("UAV filter " + role);
        }
        if (
            ScanPolicy.FoxTiming(false, true) != (30, 5)
            || ScanPolicy.FoxTiming(true, false) != (15, 7)
            || ScanPolicy.FoxTiming(true, true) != (12, 8)
        )
            throw new Exception("UAV intervals");
        var lab = Read("laboratory");
        var dark = Read("laboratory_dark");
        var before = parser.Serialize(lab, false);
        var template = parser.Serialize(dark, false);
        var odds = new EventOdds { BlackFoxPercent = 100 };
        var events = new RaidEvents(odds, null, laboratoryDark: dark);
        StartLocalRaidResponseData Start(
            string uid,
            string map,
            LocationBase location,
            string side = "Pmc"
        )
        {
            var res = new StartLocalRaidResponseData { ServerId = uid, LocationLoot = location };
            events.Start(
                uid,
                uid,
                new StartLocalRaidRequestData { Location = map, PlayerSide = side },
                res,
                true
            );
            return res;
        }
        const string leader = "1234567890abcdef12345678",
            mate = "1234567890abcdef12345679";
        events.Sync(leader, leader, "LAB001", true);
        Start(leader, "laboratory", lab);
        events.Sync(mate, leader, "LAB001", true);
        Start(mate, "laboratory", lab);
        if (
            events.Token(leader) != events.Token(mate)
            || events.Preview(mate, mate, true, leader, "LAB001", out var mark) != 12
            || mark != BlackFox.Leader
        )
            throw new Exception("Black Fox room");
        var detour = new RaidEvents(odds, null, laboratoryDark: dark);
        int foxCharges = 0;
        foreach (var map in new[] { "sandbox", "laboratory" })
        {
            detour.Start(
                leader,
                leader,
                new() { Location = map, PlayerSide = "Pmc" },
                new() { ServerId = map, LocationLoot = Read(map) },
                true,
                activateFox: _ =>
                {
                    foxCharges++;
                    return true;
                }
            );
            if (foxCharges != (map == "laboratory" ? 1 : 0))
                throw new Exception("Black Fox unrelated map activation");
        }
        Console.WriteLine("Black Fox: Ground Zero detour then Labs activated once");
        // Guest-first and host-first reservations must only charge the room owner once.
        foreach (var guestFirst in new[] { false, true })
        {
            var booking = new RaidEvents(
                new EventOdds { BlackFoxPercent = 1 },
                null,
                laboratoryDark: dark
            );
            int charges = 0;
            void Request(string uid)
            {
                booking.Sync(uid, leader, "FOX002", true);
                booking.Start(
                    uid,
                    uid,
                    new() { Location = "laboratory", PlayerSide = "Pmc" },
                    new() { ServerId = uid, LocationLoot = lab },
                    true,
                    activateFox: room =>
                    {
                        if (uid != leader || !room)
                            throw new Exception("charged guest");
                        charges++;
                        return true;
                    }
                );
            }
            Request(guestFirst ? mate : leader);
            Request(guestFirst ? leader : mate);
            Request(leader);
            if (
                charges != 1
                || booking.Lookup(leader, leader) != 12
                || booking.Lookup(mate, mate) != 12
                || booking.Mark(mate) != BlackFox.Leader
                || booking.Token(mate) != booking.Token(leader)
            )
                throw new Exception("Fox booking ownership");
        }
        var res = Start("host", "laboratory", lab);
        var wave = res.LocationLoot.BossLocationSpawn.Single(b => BlackFox.IsLeader(b.BossName));
        if (
            !BlackFox.IsGuard(wave.BossEscortType)
            || wave.BossEscortAmount != "3"
            || wave.BossZone.Split(',').Length != 4
            || wave.BossChance != 100
            || wave.ForceSpawn != true
            || events.Mark("host", "host") != BlackFox.Leader
            || events.Lookup("host", "host") != 12
        )
            throw new Exception("Black Fox wave");
        if (
            Start("host", "laboratory", res.LocationLoot).LocationLoot.BossLocationSpawn.Count
                != lab.BossLocationSpawn.Count + 1
            || parser.Serialize(lab, false) != before
            || parser.Serialize(dark, false) != template
        )
            throw new Exception("Black Fox retry isolation");
        if (
            BlackFox.Plan(lab, null) != null
            || BlackFox.Plan(lab with { SpawnPointParams = [] }, dark) != null
            || BlackFox.Plan(res.LocationLoot, dark) != null
            || BlackFox.Plan(
                lab,
                dark with
                {
                    BossLocationSpawn = [wave with { BossEscortAmount = "4" }],
                }
            ) != null
        )
            throw new Exception("unsafe template");
        Start("other", "woods", Read("woods"));
        Start("scav", "laboratory", lab, "Savage");
        odds.BlackFoxPercent = 0;
        Start("off", "laboratory", lab);
        foreach (var uid in new[] { "other", "scav", "off" })
            if (events.Lookup(uid, uid) == 12)
                throw new Exception("unexpected wave " + uid);
        var s = new State();
        var hunter = new SquadResult("lab", 2, 12, "SURVIVED", 1, 1, 0, 120, false, 0, 1)
        {
            Mark = BlackFox.Leader,
            HuntMask = 1,
            Guards = ["a", "A", "b"],
        };
        var ally = hunter with { Outcome = "KILLED", HuntMask = 0, Guards = ["b", "c"] };
        var left = ally with { Outcome = "LEFT" };
        if (
            Coop.Evaluate(s, hunter, [hunter], 2).Tc != 60
            || Coop.Evaluate(s, hunter, [hunter, ally], 3).Tc != 40
            || Coop.Evaluate(s, hunter, [hunter, ally], 4).Tc != 0
            || Coop.Evaluate(new State(), ally, [hunter, ally], 4).Tc != 100
            || Coop.Evaluate(new State(), left, [hunter, left], 4).Tc != 0
        )
            throw new Exception("Black Fox payout");
        var guardsOnly = new SquadResult("guards", 1, 12, "SURVIVED", 3, 0, 0, 120, false, 0, 1)
        {
            Mark = BlackFox.Leader,
            Guards = ["a", "b", "c"],
        };
        if (Coop.Evaluate(new State(), guardsOnly, [guardsOnly], 2).Tc != 0)
            throw new Exception("missing Wedge");
        Console.WriteLine("Black Fox native lab, isolation, retry, payout passed");
    }
}
