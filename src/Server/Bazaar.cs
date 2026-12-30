// Resonance of Tarkov | Original author: Echo
// Copyright (c) 2026 Echo
// SPDX-License-Identifier: MIT
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace Echo;

public record BazaarGood(
    int Sku,
    string Tpl,
    int Group,
    int Tc,
    int Qty,
    bool Rare,
    string Preset,
    string Zh,
    string En,
    string Ru
);

public sealed class BazaarCatalog
{
    public const int WeeklyLimit = 3;
    public const int Fee = 5;
    public readonly Dictionary<int, BazaarGood> Goods;
    readonly Dictionary<int, BazaarGood[]> groups;

    public BazaarCatalog(Func<BazaarGood, bool> available)
    {
        using var stream = typeof(BazaarCatalog).Assembly.GetManifestResourceStream("Bazaar.json");
        var entries = JsonSerializer.Deserialize<BazaarGood[]>(stream);
        Goods = entries.Where(available).ToDictionary(g => g.Sku);
        groups = Goods.Values.GroupBy(g => g.Group).ToDictionary(g => g.Key, g => g.ToArray());
    }

    // Freeze the sold list at reroll time so purchases cannot reshuffle other slots.
    public int[] Shelf(State state, string account, int[] prices)
    {
        var old = state.Bazaar(account, prices);
        if (Goods.Count < 6)
            return old;
        var result = old.Take(3).ToList();
        int seed = state.Day;
        foreach (var c in account)
            seed = unchecked(seed * 31 + c);
        var rng = new Random(unchecked(seed * 397 + state.BazaarRoll));
        var seen = new HashSet<int>(state.BazaarExcluded);
        bool rare = !state.BazaarRareExhausted && state.Peak >= 2 && rng.Next(100) < 65;
        int rareSlot = rare ? rng.Next(2, 5) : -1;
        for (int i = 0; i < 5; i++)
        {
            int preference = i < 2 ? state.BazaarGroup : 0;
            bool special = i == rareSlot;
            var choices = groups
                .Keys.Where(key => groups[key].Any(g => g.Rare == special && !seen.Contains(g.Sku)))
                .ToArray();
            if (choices.Length == 0)
                continue;
            int group = choices.Contains(preference)
                ? preference
                : choices[rng.Next(choices.Length)];
            var pool = groups[group]
                .Where(g => g.Rare == special && !seen.Contains(g.Sku))
                .ToArray();
            var good = pool[rng.Next(pool.Length)];
            seen.Add(good.Sku);
            int discount = rng.Next(special ? 0 : 2, special ? 4 : 9) * 5;
            result.Add(good.Sku);
            result.Add(discount);
            result.Add(Math.Max(1, (good.Tc * (100 - discount) + 50) / 100));
        }
        return result.Concat(old.Skip(3).Take(18 - result.Count)).ToArray();
    }

    public bool Trade(
        State state,
        string account,
        int[] prices,
        int day,
        int roll,
        int sku,
        out int cost
    )
    {
        cost = 0;
        if (day != state.Day || roll != state.BazaarRoll || state.Peak < 1)
            return false;
        if (Goods.Count < 6)
            return state.TradeDaily(account, prices, day, roll, sku, out cost);
        if (sku < 0)
        {
            if (sku < -5 || roll == int.MaxValue)
                return false;
            state.BazaarRareExhausted = state.BazaarRare >= WeeklyLimit;
            state.BazaarGroup = -1 - sku;
            state.BazaarExcluded = new(state.BazaarSold);
            state.BazaarExcluded.UnionWith(state.LegacyUnavailable());
            state.BazaarRoll++;
            cost = roll == 0 ? 0 : Fee;
            return true;
        }
        var rows = Shelf(state, account, prices);
        for (int i = 0; i < rows.Length; i += 3)
        {
            if (sku != rows[i])
                continue;
            if (!Goods.TryGetValue(sku, out var good))
                return state.TradeDaily(account, prices, day, roll, sku, out cost);
            if (good.Rare && state.BazaarRare >= WeeklyLimit || !state.BazaarSold.Add(sku))
                return false;
            if (good.Rare)
                state.BazaarRare++;
            cost = rows[i + 2];
            return true;
        }
        return false;
    }
}
