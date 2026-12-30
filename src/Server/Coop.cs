// Resonance of Tarkov | Original author: Echo
// Copyright (c) 2026 Echo
// SPDX-License-Identifier: MIT
// https://github.com/MyosotiSylvatica/Resonance-of-Tarkov
using System;
using System.Collections.Generic;
using System.Linq;

namespace Echo;

// Group keys are server generated, never supplied by clients.
public record SquadResult(
    string Group,
    int Size,
    int Kind,
    string Outcome,
    int Kills,
    int Boss,
    int Infected,
    int Seconds,
    bool Aid,
    int AppliedRp,
    long At
)
{
    public int BasePassXp { get; set; }
    public string Mark { get; set; } = "";
    public int HuntMask { get; set; }
    public string[] Guards { get; set; } = [];
    public int HuntBonus { get; set; }
    public bool BondCash { get; set; }
    public int PendingBondTc { get; set; }
    public bool BondXp { get; set; }
    public bool BondTask { get; set; }
    public HashSet<string> Partners { get; set; } = new();
    public bool ForfeitWage { get; set; }
    public bool ForfeitRp { get; set; }
    public int PayDay { get; set; } = -1;
    public int Rate { get; set; }
    public int PmcKills { get; set; }
    public int ScavKills { get; set; }
    public bool Comeback { get; set; }
    public bool BadLuck { get; set; }
    public int Wage { get; set; }
    public bool Closed { get; set; }
    public int HeavyStage { get; set; }
    public int HeavyPaid { get; set; }
    public bool Paid { get; set; }
    public bool Assisted { get; set; }
    public bool Winner => Outcome == "SURVIVED";
    public bool Dead => Outcome is "KILLED" or "DEAD";
    public bool Eligible => Winner || Dead;
}

public record SquadAward(
    int Tc,
    int Xp,
    int Rp,
    int Promotion,
    int Box,
    bool Complete,
    int Wage = 0,
    int SecondBox = -1
);

public static class Coop
{
    public static SquadAward Evaluate(
        State state,
        SquadResult mine,
        SquadResult[] entries,
        long now
    )
    {
        var group = entries.Where(x => x.Group == mine.Group && x.Kind == mine.Kind).ToArray();
        int expected = Math.Max(group.Length, group.Max(x => x.Size));
        bool solo = expected == 1,
            all = group.Length >= expected,
            ended = all || now - mine.At >= 14400;
        var eligible = group.Where(x => x.Eligible).ToArray();
        int wage = Economy.Salary(state, mine, eligible, all && eligible.Length == group.Length);
        int kills = eligible.Sum(x => x.Kills),
            infected = eligible.Sum(x => x.Infected),
            seconds = eligible.Sum(x => x.Seconds);
        int target = mine.Kind switch
        {
            10 => solo ? 30 : 60,
            1 => solo ? 10 : 30,
            3 => solo ? 4 : 10,
            5 => expected,
            7 => solo ? 600 : 1800,
            _ => 1,
        };
        int progress = mine.Kind switch
        {
            1 or 10 => infected,
            3 => kills,
            4 => eligible.Sum(x => x.Boss),
            5 => group.Count(x => x.Winner),
            6 => eligible.Count(x => x.Aid),
            7 => seconds,
            8 => mine.Winner ? 1 : 0,
            _ => 0,
        };
        int guards = 0;
        if (mine.Kind == 4 && mine.Mark != "")
        {
            var hunters = eligible
                .Where(x => string.Equals(x.Mark, mine.Mark, StringComparison.OrdinalIgnoreCase))
                .ToArray();
            int validMask = Hunt.Trio(mine.Mark) ? 7 : 1;
            progress = Hunt.Members(
                hunters.Aggregate(0, (mask, x) => mask | x.HuntMask) & validMask
            );
            guards = Math.Min(
                Hunt.GuardCap(mine.Mark),
                hunters
                    .SelectMany(x => x.Guards ?? [])
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Count()
            );
        }
        if (mine.Kind == BlackFox.Event && BlackFox.IsLeader(mine.Mark))
        {
            var squad = eligible.Where(x => BlackFox.IsLeader(x.Mark)).ToArray();
            progress = squad.Any(x => (x.HuntMask & 1) != 0) ? 1 : 0;
            guards = squad
                .SelectMany(x => x.Guards ?? [])
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count();
        }
        bool done = mine.Kind switch
        {
            1 or 3 or 4 or 6 or 7 or 8 or 10 or BlackFox.Event => progress >= target,
            5 => all && group.All(x => x.Winner),
            _ => false,
        };
        int tc = 0,
            xp = 0,
            rp = 0,
            promotion = 0,
            box = -1,
            secondBox = -1;
        if (!mine.Paid && done && mine.Eligible)
        {
            tc = mine.Kind switch
            {
                BlackFox.Event => 60,
                1 => 30,
                4 => 25,
                3 or 6 => 10,
                5 => 20,
                _ => 0,
            };
            if (mine.Kind == 7)
                xp = 500;
            if (mine.Kind == 8)
                box = Market.Boxes[Random.Shared.Next(2) == 0 ? 0 : 2];
            if (mine.Dead && mine.Kind != BlackFox.Event)
            {
                tc /= 2;
                xp /= 2;
            }
            if (mine.Kind == 10 && mine.Winner)
            {
                state.HeavyClears++;
                if (solo)
                    state.HeavySolo++;
            }
            mine.Paid = true;
            state.Missions++;
        }
        if (mine.Kind == 4 && mine.Mark != "" && mine.Eligible && progress >= 1)
        {
            int extra = Hunt.Trio(mine.Mark) ? (progress - 1) * 10 : guards * 3;
            int due = mine.Dead ? (25 + extra) / 2 - 25 / 2 : extra;
            tc += Math.Max(0, due - mine.HuntBonus);
            mine.HuntBonus = Math.Max(mine.HuntBonus, due);
        }
        if (
            mine.Kind == BlackFox.Event
            && done
            && mine.Eligible
            && guards >= BlackFox.EscortCount
            && mine.HuntBonus == 0
        )
        {
            tc += 40;
            mine.HuntBonus = 40;
        }
        // Only confirmed raid results count. Keep a per-profile watermark for late teammates.
        if (mine.Kind == 10 && mine.Eligible)
        {
            int points = Math.Clamp(infected, 0, target) * (solo ? 2 : 1);
            int due = mine.Dead ? points : 2 * points + 15;
            int stage =
                points >= 60 ? 4
                : points >= 40 ? 3
                : points >= 20 ? 2
                : points >= 10 ? 1
                : 0;
            if (mine.HeavyStage < 1 && stage >= 1)
                xp += 500;
            if (mine.HeavyStage < 2 && stage >= 2)
                xp += 1000;
            if (mine.HeavyStage < 3 && stage >= 3)
                box = 112;
            if (mine.HeavyStage < 4 && stage >= 4)
            {
                if (box < 0)
                    box = 120;
                else
                    secondBox = 120;
            }
            mine.HeavyStage = Math.Max(mine.HeavyStage, stage);
            tc = Math.Max(0, due - mine.HeavyPaid);
            mine.HeavyPaid += tc;
        }
        if (
            !mine.Assisted
            && mine.Eligible
            && eligible.Any(x => !ReferenceEquals(x, mine) && x.Kills + x.Infected > 0)
        )
        {
            rp = mine.ForfeitRp ? 0 : Math.Min(mine.Dead ? 1 : 3, Math.Max(0, 60 - mine.AppliedRp));
            mine.Assisted = true;
        }
        // At most one payout per tier, even if squadmates return separately.
        foreach (var key in mine.Partners)
        {
            if (!state.Bonds.TryGetValue(key, out var bond))
                continue;
            if (!mine.BondXp && bond.Level >= 3)
            {
                mine.BondXp = true;
                xp += mine.BasePassXp / 20;
            }
        }
        tc += mine.PendingBondTc;
        mine.PendingBondTc = 0;
        state.Rp += rp;
        state.Xp += xp;
        while (rp > 0 && state.Peak < Math.Min(6, state.Rp / 500))
            promotion += new[] { 30, 50, 80, 120, 200, 200 }[state.Peak++];
        bool final =
            ended
            || !mine.Eligible
            || mine.Kind is not (4 or BlackFox.Event)
                && mine.PayDay < 0
                && ((mine.Paid || mine.Kind is 0 or 2 or 8) && mine.Assisted);
        if (state.LatestGroup == mine.Group && state.Report is { } r)
        {
            state.Report = r with
            {
                Delta = r.Delta + rp,
                Rp = state.Rp,
                Coins = r.Coins + tc + promotion,
                EventCoins = r.EventCoins + tc,
                Mark = mine.Mark,
                GuardKills = guards,
                HuntBonus = mine.HuntBonus,
                Xp = state.Xp,
                Earned = r.Earned + xp,
                TeamXp = r.TeamXp + xp,
                Assist = r.Assist + rp,
                Crate = r.Crate || box >= 0,
                TeamStatus =
                    mine.Paid || mine.Kind == 10 && final && mine.HeavyPaid > 0 ? 2
                    : mine.Kind is 0 or 2 ? 0
                    : final ? 3
                    : 1,
                Members = expected,
                Returned = group.Length,
                Progress = progress,
                Target = target,
            };
        }
        mine.Closed = final;
        return new(tc, xp, rp, promotion, box, final, wage, secondBox);
    }
}
