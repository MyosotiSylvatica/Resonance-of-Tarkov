// Resonance of Tarkov | Original author: Echo
// Copyright (c) 2026 Echo
// SPDX-License-Identifier: MIT
// https://github.com/MyosotiSylvatica/Resonance-of-Tarkov
using System;
using System.Collections.Generic;
using System.Linq;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;

namespace Echo;

public static class Economy
{
    public record Supply(string Id, string Zh, string En, int Need, int Pay);

    public record Zone(string Id, string Zh, string En, int Pay);

    public static readonly int[] Medals = [5, 100, 60, 80, 100, 50, 30, 50];
    public static readonly Supply[] Supplies =
    [
        new("57347c5b245977448d35f6e1", "螺栓", "Bolts", 10, 10),
        new("5c06779c86f77426e00dd782", "电线", "Wires", 8, 10),
        new("573477e124597737dd42e191", "处理器", "CPU", 5, 15),
        new("5d0375ff86f774186372f685", "军用电缆", "Military cable", 3, 25),
        new("57347ca924597744596b4e71", "显卡", "GPU", 1, 30),
        new("5c0530ee86f774697952d952", "LEDX", "LEDX", 1, 50),
        new("5d40407c86f774318526545a", "伏特加", "Vodka", 5, 10),
        new("5d03794386f77420415576f5", "军用电池", "Tank battery", 1, 40),
    ];
    static readonly Zone[] Zones =
    [
        new("factory4_day", "工厂", "Factory", 5),
        new("bigmap", "海关", "Customs", 5),
        new("woods", "森林", "Woods", 8),
        new("shoreline", "海岸线", "Shoreline", 8),
        new("interchange", "立交桥", "Interchange", 8),
        new("rezervbase", "储备站", "Reserve", 10),
        new("lighthouse", "灯塔", "Lighthouse", 10),
        new("tarkovstreets", "塔科夫街区", "Streets", 10),
        new("laboratory", "实验室", "Labs", 15),
    ];

    static int[] Draw(int size, int n, int seed)
    {
        var random = new Random(seed);
        var ids = Enumerable.Range(0, size).ToArray();
        for (int i = 0; i < n; i++)
        {
            int j = random.Next(i, size);
            (ids[i], ids[j]) = (ids[j], ids[i]);
        }
        return ids.Take(n).ToArray();
    }

    public static int[] Orders(int week) => Draw(Supplies.Length, 6, 1009 + week);

    public static Zone[] Maps(int day) =>
        Draw(Zones.Length, 2, 7091 + day).Select(i => Zones[i]).ToArray();

    public static int Bounty(State s, Raid raid)
    {
        if (raid.Result != "SURVIVED")
            return 0;
        string map = raid.Map.ToLowerInvariant();
        if (map == "factory4_night")
            map = "factory4_day";
        var z = Maps(s.Day).FirstOrDefault(x => x.Id == map);
        return z != null && s.Receipts.Add($"zone-{s.Day}-{map}") ? z.Pay : 0;
    }

    static readonly HashSet<string> SupplyIds = Supplies.Select(x => x.Id).ToHashSet();

    static int Units(Item x) =>
        (int)Math.Clamp((long)(x.Upd?.StackObjectsCount ?? 1), 0, int.MaxValue);

    static List<Item> Stock(PmcData p)
    {
        var inv = p.Inventory;
        if (inv?.Items == null || inv.Stash == null)
            return [];
        var stash = inv.Stash.ToString();
        // Only follow children of the stash grid. Equipped bags, other roots and
        // orphaned/cyclic trees must never be charged for a supply order.
        var children = inv.Items.Where(x => x != null).ToLookup(x => x.ParentId);
        var seen = new HashSet<string> { stash };
        var pending = new Queue<Item>(children[stash].Where(x => x.SlotId == "hideout"));
        var stock = new List<Item>();
        while (pending.TryDequeue(out var item))
        {
            string id = item.Id.ToString();
            if (!seen.Add(id))
                continue;
            if (children.Contains(id))
            {
                foreach (var child in children[id])
                    pending.Enqueue(child);
            }
            else if (
                item.Upd?.SpawnedInSession == true
                && Units(item) > 0
                && SupplyIds.Contains(item.Template.ToString())
            )
                stock.Add(item);
        }
        return stock;
    }

    public static int Reserved(State s) =>
        Orders(s.Week).Where(i => s.Delivered[i] > 0).Sum(i => Supplies[i].Pay);

    public static object View(State s, PmcData p)
    {
        var loose = Stock(p);
        var reserved = Reserved(s);
        return new
        {
            medals = Medals,
            wage = s.Wages.GetValueOrDefault(s.Day),
            risk = Rate(s.Risk),
            reserved,
            zones = Maps(s.Day)
                .Select(z => new
                {
                    z.Zh,
                    z.En,
                    z.Pay,
                    done = s.Receipts.Contains($"zone-{s.Day}-{z.Id}"),
                }),
            orders = Orders(s.Week)
                .Select(i =>
                {
                    var a = Supplies[i];
                    return new
                    {
                        i,
                        a.Zh,
                        a.En,
                        Pay = Payment(s, a.Pay),
                        a.Need,
                        done = s.Delivered[i],
                        open = s.Delivered[i] > 0 || reserved + a.Pay <= 100,
                        stock = (int)
                            Math.Min(
                                int.MaxValue,
                                loose
                                    .Where(x => x.Template.ToString() == a.Id)
                                    .Sum(x => (long)Units(x))
                            ),
                    };
                }),
        };
    }

    static int Payment(State s, int amount) => s.Global.Contains(22) ? amount * 3 / 2 : amount;

    public static bool Deliver(State s, PmcData p, int i, int week, int amount, out int pay)
    {
        pay = 0;
        if (s.Week != week || !Orders(week).Contains(i) || amount <= 0)
            return false;
        var a = Supplies[i];
        if (amount > a.Need - s.Delivered[i] || s.Delivered[i] == 0 && Reserved(s) + a.Pay > 100)
            return false;
        var take = Stock(p).Where(x => x.Template.ToString() == a.Id).Take(amount).ToArray();
        if (take.Sum(x => (long)Units(x)) < amount)
            return false;
        int left = amount;
        foreach (var x in take)
        {
            int count = Units(x);
            if (count > left)
            {
                x.Upd.StackObjectsCount = count - left;
                break;
            }
            p.Inventory.Items.Remove(x);
            left -= count;
            if (left == 0)
                break;
        }
        s.Delivered[i] += amount;
        if (s.Delivered[i] == a.Need)
            pay = Payment(s, a.Pay);
        return true;
    }

    public static int Rate(int risk) => Season.WageRate(risk);

    public static int Salary(State s, SquadResult mine, SquadResult[] group, bool all)
    {
        if (mine.ForfeitWage || mine.PayDay < 0 || !mine.Eligible)
            return 0;
        int raw =
            (mine.Winner ? 3 : 0)
            + (mine.Seconds >= 1200 ? 2 : 0)
            + Math.Min(5, group.Sum(x => x.PmcKills))
            + Math.Min(3, group.Sum(x => x.ScavKills) / 5)
            + Math.Min(6, 3 * group.Sum(x => x.Boss))
            + (all && group.Length > 1 && group.All(x => x.Winner) ? 3 : 0);
        int basic =
            Math.Min(15, raw)
            * (
                mine.Comeback
                    ? (
                        mine.Dead ? 7
                        : mine.Winner ? 8
                        : 10
                    )
                : mine.Dead ? 5
                : 10
            )
            / 10;
        int bonus = basic * mine.Rate / 100;
        int used = s.Wages.GetValueOrDefault(mine.PayDay);
        int diff = Math.Max(
            0,
            Math.Min(s.WageCap - used, basic + bonus - (mine.BadLuck ? 5 : 0) - mine.Wage)
        );
        mine.Wage += diff;
        s.Wages[mine.PayDay] = used + diff;
        if (s.LatestGroup == mine.Group && s.Report is { } r)
        {
            s.Report = r with
            {
                Salary = Math.Min(mine.Wage, basic),
                RiskTc = Math.Max(0, mine.Wage - basic),
                Coins = r.Coins + diff,
            };
        }
        return diff;
    }
}
