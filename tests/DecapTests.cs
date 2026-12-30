// Resonance of Tarkov | Original author: Echo
// Copyright (c) 2026 Echo
// SPDX-License-Identifier: MIT
using System;
using System.Linq;
using Echo;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Utils;

static class DecapTests
{
    public static void Run(JsonUtil parser, string data)
    {
        foreach (string map in new[] { "bigmap", "woods", "shoreline", "lighthouse" })
        {
            var native = parser.DeserializeFromFile<LocationBase>(
                data + "database/locations/" + map + "/base.json"
            );
            var knight = RaidEvents.Target(native, map, "bossKnight");
            if (knight == null || RaidEvents.Target(native, map, "bossZryachiy") != null)
                throw new Exception("Hunt whitelist " + map);
            var snapshot = parser.Serialize(knight, false);
            var raid = RaidEvents.ForceHuntTarget(native, knight);
            var forced = raid.BossLocationSpawn.Single(x => Hunt.Trio(x.BossName));
            if (
                forced.ForceSpawn != true
                || forced.BossChance != 100
                || forced.Time != -1
                || forced.Delay != 0
                || forced.IsRandomTimeSpawn != false
                || forced.IgnoreMaxBots != true
                || forced.BossZone != knight.BossZone
                || forced.Supports != knight.Supports
                || parser.Serialize(knight, false) != snapshot
                || native
                    .BossLocationSpawn.Zip(raid.BossLocationSpawn)
                    .Count(pair => !ReferenceEquals(pair.First, pair.Second)) != 1
            )
                throw new Exception("Hunt wave isolation " + map);

            var unavailable = native with
            {
                BossLocationSpawn =
                [
                    knight with
                    {
                        TriggerId = "required",
                    },
                    knight with
                    {
                        BossChance = 0,
                    },
                    knight with
                    {
                        Time = 90,
                    },
                    knight with
                    {
                        BossZone = "missing",
                    },
                ],
            };
            if (RaidEvents.Target(unavailable, map) != null)
                throw new Exception("Hunt accepted an unavailable wave " + map);
        }

        var state = new State();
        var hunter = new SquadResult("hunt", 3, 4, "SURVIVED", 1, 1, 0, 120, false, 0, 1)
        {
            Mark = "bossBully",
            Guards = ["A", "B", "C", "D", "E"],
        };
        var wrong = hunter with { Mark = "bossKilla", HuntMask = 1 };
        var ally = hunter with { Mark = "BossBully", HuntMask = 1 };
        if (
            Coop.Evaluate(state, hunter, [hunter, wrong], 5).Tc != 0
            || Coop.Evaluate(state, hunter, [hunter, wrong, ally], 6).Tc != 37
            || Coop.Evaluate(state, hunter, [hunter, wrong, ally], 7).Tc != 0
        )
            throw new Exception("Hunt target matching or guard cap");

        var first = new SquadResult("dogs", 3, 4, "DEAD", 1, 0, 0, 120, false, 0, 1)
        {
            Mark = "bossKnight",
            HuntMask = 4,
        };
        var second = first with { HuntMask = 2 };
        var third = first with { HuntMask = 1 };
        if (
            Coop.Evaluate(state, first, [first], 5).Tc != 12
            || Coop.Evaluate(state, first, [first, second], 6).Tc != 5
            || Coop.Evaluate(state, first, [first, second, third], 7).Tc != 5
            || Coop.Evaluate(state, first, [first, second, third], 8).Tc != 0
        )
            throw new Exception("Hunt incremental dead squad payout");
        Console.WriteLine(
            "Hunt native start waves, invalid zones, guard cap and delayed payouts passed"
        );
    }
}
