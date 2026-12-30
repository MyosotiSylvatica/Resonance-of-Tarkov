// Resonance of Tarkov | Original author: Echo
// Copyright (c) 2026 Echo
// SPDX-License-Identifier: MIT
// https://github.com/MyosotiSylvatica/Resonance-of-Tarkov
using System;
using System.Linq;
using SPTarkov.Server.Core.Models.Eft.Common;

namespace Echo;

public static class BlackFox
{
    public const int Event = 12;
    public const string Leader = "bossWedgeLab";
    public const string Guard = "followerWedgeLab";
    public const int EscortCount = 3;

    public static bool IsLeader(string role) =>
        Leader.Equals(role, StringComparison.OrdinalIgnoreCase);

    public static bool IsGuard(string role) =>
        Guard.Equals(role, StringComparison.OrdinalIgnoreCase);

    // Only borrow the squad row. Never import the dark map's Raiders, lighting or loot.
    public static BossLocationSpawn Plan(LocationBase live, LocationBase dark)
    {
        if (
            live?.BossLocationSpawn == null
            || live.SpawnPointParams == null
            || live.Events?.Halloween2024?.InfectionPercentage > 0
            || live.BossLocationSpawn.Any(b =>
                b?.BossName?.Contains("Wedge", StringComparison.OrdinalIgnoreCase) == true
                || b?.BossName?.Contains("Scourge", StringComparison.OrdinalIgnoreCase) == true
                || b?.BossName?.StartsWith("infected", StringComparison.OrdinalIgnoreCase) == true
            )
        )
            return null;
        var rows = dark?.BossLocationSpawn?.Where(b => IsLeader(b?.BossName)).ToArray();
        if (rows?.Length != 1)
            return null;
        var row = rows[0];
        if (
            !IsGuard(row.BossEscortType)
            || row.BossEscortAmount != "3"
            || row.Time != -1
            || !string.IsNullOrEmpty(row.TriggerName)
            || !string.IsNullOrEmpty(row.TriggerId)
            || row.Supports?.Any() == true
            || string.IsNullOrWhiteSpace(row.BossZone)
        )
            return null;
        var zones = row
            .BossZone.Split(
                ',',
                StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries
            )
            .Intersect(
                live.SpawnPointParams.Select(p => p?.BotZoneName),
                StringComparer.OrdinalIgnoreCase
            )
            .ToArray();
        return zones.Length == 0
            ? null
            : row with
            {
                BossZone = string.Join(",", zones),
                BossChance = 100,
                ForceSpawn = true,
            };
    }
}
