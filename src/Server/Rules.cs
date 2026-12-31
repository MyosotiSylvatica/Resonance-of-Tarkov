// Resonance of Tarkov | Original author: Echo
// Copyright (c) 2026 Echo
// SPDX-License-Identifier: MIT
// https://github.com/MyosotiSylvatica/Resonance-of-Tarkov
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Echo;

public record Raid(
    string Id,
    int Xp,
    int Kills,
    int Boss,
    string Result,
    string Map,
    int Event = 0,
    int Infected = 0,
    int Seconds = 0,
    int Pmc = 0,
    int Scav = 0,
    bool LiveStats = false,
    double Longest = 0,
    int HeadChain = 0,
    double HeadDistance = 0,
    int Heads = 0,
    int HuntMask = 0,
    string[] Guards = null
);

public record RaidReport(
    string Map,
    string Result,
    int Event,
    int Kills,
    int Boss,
    int Infected,
    int RaidXp,
    int Baseline,
    int Percent,
    int Bonus,
    int Survival,
    int Tasks,
    int EventXp,
    int Earned,
    int Combat,
    int Outcome,
    int Delta,
    int Rp,
    int EventCoins,
    int Extra,
    int Coins,
    int Xp,
    int TeamXp = 0,
    int Assist = 0,
    bool Crate = false,
    int TeamStatus = 0,
    int Members = 1,
    int Returned = 1,
    int Progress = 0,
    int Target = 0,
    int Salary = 0,
    int RiskTc = 0,
    int Bounty = 0,
    int[] Loot = null,
    int LuckyTc = 0,
    bool LuckyCrate = false,
    int Card = 0,
    int MedalMask = 0,
    int NewSecrets = 0,
    int FieldXp = 0,
    int FieldTc = 0,
    int CardGift = 0,
    string Mark = "",
    int GuardKills = 0,
    int HuntBonus = 0
);

public record SeasonRecord(
    int Index,
    int Xp,
    int Rp,
    int Peak,
    int Raids,
    int Wins,
    int Kills,
    int[] Contribution
);

public static class Calendar31
{
    public static DateTime LoadEpoch(string path, DateTime today)
    {
        const string format = "yyyy-MM-dd";
        var invariant = CultureInfo.InvariantCulture;
        today = today.Date;
        if (!File.Exists(path))
        {
            File.WriteAllText(path, today.ToString(format, invariant));
            return today;
        }

        string raw = File.ReadAllText(path).Trim();
        // Older builds wrote the local calendar. Convert the year before parsing
        // so a Buddhist leap date such as 2567-02-29 remains valid.
        if (
            raw.Length == 10
            && int.TryParse(raw.AsSpan(0, 4), NumberStyles.None, invariant, out int year)
            && year > today.Year + 500
        )
        {
            string corrected = (year - 543).ToString("D4", invariant) + raw[4..];
            if (
                DateTime.TryParseExact(
                    corrected,
                    format,
                    invariant,
                    DateTimeStyles.None,
                    out var start
                )
                && start >= today.AddYears(-10)
                && start <= today
            )
            {
                var backup = path + "." + Guid.NewGuid().ToString("N") + ".bak";
                var temp = backup + ".tmp";
                try
                {
                    File.WriteAllText(temp, corrected);
                    File.Replace(temp, path, backup);
                }
                finally
                {
                    File.Delete(temp);
                }
                Console.WriteLine(
                    $"[Resonance] Repaired Buddhist calendar date {raw} -> {corrected}. Backup {backup}"
                );
                return start;
            }
        }
        return DateTime.ParseExact(raw, format, invariant);
    }

    // 0 normal, 1 rare, 2 legendary. Stable IDs stored in calendar.
    public static readonly (int group, int tier, string zh, string en, string ru)[] Pool =
    [
        (
            0,
            0,
            "强化训练 · 战局技能经验 +20%",
            "Training · raid skill XP +20%",
            "Тренировка · опыт навыков в рейде +20%"
        ),
        (
            0,
            0,
            "精英培养 · 战局力量、耐力经验 +35%",
            "Athletics · raid strength & endurance XP +35%",
            "Атлетика · сила и выносливость в рейде +35% опыта"
        ),
        (
            0,
            2,
            "战斗学院 · 战局技能经验 +50%",
            "Academy · raid skill XP +50%",
            "Академия · опыт навыков в рейде +50%"
        ),
        (1, 0, "轻装上阵 · 移速 +5%", "Light step · movement +5%", "Налегке · скорость +5%"),
        (
            1,
            0,
            "负重训练 · 最大负重 +10 kg",
            "Pack training · max weight +10 kg",
            "Подготовка · макс. вес +10 кг"
        ),
        (
            1,
            1,
            "快速反应 · 人机功效 +15",
            "Quick response · ergonomics +15",
            "Реакция · эргономика +15"
        ),
        (
            2,
            0,
            "荣誉行动 · 正段位分 +20%，单局仍限 60",
            "Honor · positive raid RP +20%, cap 60",
            "Честь · положительные RP +20%, до 60"
        ),
        (
            2,
            1,
            "赛季冲刺 · 战局基础通行证经验 +30%",
            "Sprint · base raid pass XP +30%",
            "Рывок · базовый опыт пропуска +30%"
        ),
        (
            3,
            1,
            "无限制行动 · 每日薪资上限翻倍",
            "Overtime · daily wage cap ×2",
            "Сверхурочные · лимит оплаты ×2"
        ),
        (
            3,
            2,
            "全民补贴 · 每日首次撤离 +30 TC",
            "Subsidy · first daily extraction +30 TC",
            "Субсидия · первый выход за день +30 TC"
        ),
        (
            4,
            1,
            "黄金猎场 · 每个首领 +10 TC，单局最多 30",
            "Hunt · +10 TC per boss, max 30",
            "Охота · +10 TC за босса, до 30"
        ),
        (
            4,
            0,
            "战斗津贴 · 成功撤离 +5 TC",
            "Field pay · extraction +5 TC",
            "Выплата · выход +5 TC"
        ),
        (
            3,
            0,
            "后勤津贴 · 首次成功撤离 +10 TC / 天",
            "Support · first daily extraction +10 TC",
            "Поддержка · первый выход за день +10 TC"
        ),
        (
            2,
            1,
            "任务激励 · 战局任务经验 +30%",
            "Objectives · raid task XP +30%",
            "Задания · опыт задач рейда +30%"
        ),
        (
            5,
            0,
            "工业复苏 · 新开普通制作时间 −35%",
            "Industry · new standard crafts −35% time",
            "Промышленность · новые рецепты −35% времени"
        ),
        (
            5,
            1,
            "自动化生产 · 新开普通制作时间 −75%",
            "Automation · new standard crafts −75% time",
            "Автоматизация · новые рецепты −75% времени"
        ),
        (
            5,
            1,
            "情报网络 · Scav 宝箱派遣时间 −60%",
            "Intel · Scav case time −60%",
            "Разведка · ящик Диких −60% времени"
        ),
        (
            5,
            0,
            "基建计划 · 手动建设时间 −50%",
            "Infrastructure · manual upgrades −50% time",
            "Стройка · ручные улучшения −50% времени"
        ),
        (
            0,
            0,
            "战术研修 · 搜索、感知、注意力战局经验 +50%",
            "Field study · search, perception & attention XP +50%",
            "Практика · поиск, восприятие, внимание +50%"
        ),
        (
            1,
            2,
            "钢铁意志 · 直接伤害 −10%",
            "Iron will · direct damage −10%",
            "Стальная воля · прямой урон −10%"
        ),
        (1, 1, "稳定射击 · 后坐力 −10%", "Steady aim · recoil −10%", "Стабильность · отдача −10%"),
        (
            2,
            0,
            "联合作战 · 全服战役贡献 +30%",
            "Joint ops · campaign contribution +30%",
            "Операция · вклад в кампанию +30%"
        ),
        (
            3,
            1,
            "委托热潮 · 委托奖励 +50%",
            "Orders · delivery rewards +50%",
            "Заказы · выплаты +50%"
        ),
        (
            4,
            1,
            "感染悬赏 · 感染者随机掉率 +50%",
            "Bounty · random infected drops +50%",
            "Охота · случайная добыча заражённых +50%"
        ),
    ];

    public static int Craft(int seconds, int[] events)
    {
        int rate =
            events.Contains(15) ? 25
            : events.Contains(14) ? 65
            : 100;
        return seconds <= 5 || rate == 100
            ? seconds
            : Math.Max(5, (int)Math.Ceiling(seconds * rate / 100d));
    }

    public static int[] Draw(Random rng, int[] previous, bool infection = true)
    {
        var result = new List<int>();
        for (int k = 0; k < 3; k++)
        {
            int tier = (k == 0 ? 1 : 0) + (rng.Next(100) < 20 ? 1 : 0);
            var available = Enumerable
                .Range(0, Pool.Length)
                .Where(i =>
                    (infection || i != 23)
                    && !previous.Contains(i)
                    && !result.Any(j => Pool[j].group == Pool[i].group)
                )
                .ToArray();
            // Never let a scarce category force a legendary secondary.
            var options = available.Where(i => Pool[i].tier == tier).ToArray();
            if (options.Length == 0)
                options = available.Where(i => Pool[i].tier == (k == 0 ? 1 : 0)).ToArray();
            if (options.Length == 0)
                options = available.Where(i => Pool[i].tier == 1).ToArray();
            result.Add(options[rng.Next(options.Length)]);
        }
        return result.ToArray();
    }

    public static int EventWeek(int days) => Math.Max(0, days / 7);

    public static int Index(int days) => Math.Max(0, days / 60);

    public static int Day(int days) => days < 0 ? days : days % 60;
}

public sealed class Bond34
{
    public string Name { get; set; } = "";
    public int Runs { get; set; }
    public int Wins { get; set; }
    public int Kills { get; set; }
    public int Level =>
        Runs >= 50 ? 5
        : Runs >= 25 ? 4
        : Runs >= 10 ? 3
        : Runs >= 3 ? 2
        : 1;
}

public class State
{
    public int NextCard { get; set; }
    public int ActiveCard { get; set; }
    public string CardRaid { get; set; } = "";
    public int[] Medals { get; set; } = new int[8];
    public int Secrets { get; set; }
    public int QuietWins { get; set; }
    public int FactoryRuns { get; set; }
    public Dictionary<string, Bond34> Bonds { get; set; } = new();

    // Keep the offer stable across restarts, views, purchases and cancellations.
    public int DryEpic { get; set; }
    public int DryGold { get; set; }
    public int[] RecentCards { get; set; } = [];
    public int[] Repeats { get; set; } = [];

    public int[] Offer(string account)
    {
        uint seed = 2166136261;
        foreach (char c in account + "|" + SeasonIndex + "|" + Raids.Count)
            seed = unchecked((seed ^ c) * 16777619);
        var random = new Random((int)seed);
        int forced =
            DryGold >= 19 ? 3
            : DryEpic >= 4 ? 2
            : 0;
        int slot = random.Next(3);
        if (forced != 0 && Repeats.Length == 3 && RecentCards.Length == 3)
        {
            for (
                int n = 0;
                n < 3 && Repeats[slot] >= 3 && Season.Quality(RecentCards[slot]) == forced;
                n++
            )
                slot = (slot + 1) % 3;
        }
        int[] offer = new int[3];
        bool cursed = false;
        for (int i = 0; i < 3; i++)
        {
            int roll = random.Next(100);
            int q =
                roll < 50 ? 0
                : roll < 80 ? 1
                : roll < 92 ? 2
                : roll < 97 ? 3
                : cursed ? 0
                : 4;
            if (i == slot && forced > 0 && q != 3)
                q = forced;
            int[] pool = Season
                .Deck[i]
                .Where(c =>
                    !Global.Contains(CardEvent(c))
                    && !(c == 18 && Global.Contains(0))
                    && !(
                        RecentCards.Length == 3
                        && Repeats.Length == 3
                        && RecentCards[i] == c
                        && Repeats[i] >= 3
                    )
                )
                .ToArray();
            var options = pool.Where(c => Season.Quality(c) == q).ToArray();
            if (options.Length == 0 && i == slot && forced > 0)
                options = pool.Where(c => Season.Quality(c) is 2 or 3).ToArray();
            if (options.Length == 0)
                options = pool.Where(c => Season.Quality(c) <= 1).ToArray();
            offer[i] = options[random.Next(options.Length)];
            cursed |= Season.Quality(offer[i]) == 4;
        }
        // Keep a pre-upgrade selection visible even when its old draw no longer matches.
        if (NextCard is >= 1 and <= 11 && !offer.Contains(NextCard))
            offer[Array.FindIndex(Season.Deck, row => row.Contains(NextCard))] = NextCard;
        return offer;
    }

    static int CardEvent(int id) =>
        id switch
        {
            1 => 3,
            2 => 19,
            3 => 20,
            4 => 5,
            _ => -1,
        };

    public int[] RaidGlobals()
    {
        int effect = CardEvent(ActiveCard);
        return effect < 0 || Global.Contains(effect) ? Global : Global.Append(effect).ToArray();
    }

    public void RecordOffer(string account)
    {
        var hand = Offer(account);
        DryGold = hand.Any(c => Season.Quality(c) == 3) ? 0 : DryGold + 1;
        DryEpic = hand.Any(c => Season.Quality(c) is 2 or 3) ? 0 : DryEpic + 1;
        if (Repeats.Length != 3)
            Repeats = new int[3];
        for (int i = 0; i < 3; i++)
            Repeats[i] = RecentCards.Length == 3 && RecentCards[i] == hand[i] ? Repeats[i] + 1 : 1;
        RecentCards = hand;
    }

    public bool PickCard(string account, int card)
    {
        if (card == NextCard || card != 0 && !Offer(account).Contains(card))
            return false;
        NextCard = card;
        return true;
    }

    public bool BindCard(string raid)
    {
        if (
            string.IsNullOrEmpty(raid)
            || raid == CardRaid
            || Raids.Contains(raid)
            || PreviousRaids.Contains(raid)
            || NextCard == 0 && ActiveCard == 0
        )
            return false;
        CardRaid = raid;
        ActiveCard = NextCard;
        NextCard = 0;
        Revision++;
        return true;
    }

    public bool CanWear34(int title) =>
        title is >= 21 and <= 25 && (Secrets & (1 << (title - 21))) != 0
        || title == 26 && Bonds.Values.Any(b => b.Level == 5);

    public bool Pair34(SquadResult mine, SquadResult other, string peer, string name)
    {
        if (
            !mine.Eligible
            || !other.Eligible
            || mine.Group != other.Group
            || mine.Kind != other.Kind
            || !mine.Partners.Add(peer)
        )
            return false;
        if (!Bonds.TryGetValue(peer, out var b))
            Bonds[peer] = b = new();
        b.Name = name ?? "PMC";
        b.Runs++;
        b.Kills += mine.Kills + other.Kills + mine.Infected + other.Infected;
        if (mine.Winner && other.Winner)
        {
            b.Wins++;
            if (b.Level >= 2 && !mine.BondCash)
            {
                mine.BondCash = true;
                mine.PendingBondTc += 3;
            }
            if (
                b.Level >= 4
                && !mine.BondTask
                && mine.Kills + mine.Infected + other.Kills + other.Infected >= 20
            )
            {
                mine.BondTask = true;
                mine.PendingBondTc += 5;
            }
        }
        return true;
    }

    (int card, int medals, int secrets, int xp, int tc) Debrief34(Raid r, int baseline)
    {
        int card = CardRaid == r.Id ? ActiveCard : 0;
        if (card != 0)
            ActiveCard = 0;
        bool win = r.Result == "SURVIVED",
            dead = r.Result is "KILLED" or "DEAD";
        if (!win && !dead)
            return (card, 0, 0, 0, 0);
        int kills = r.Kills + r.Infected;
        int tc = card switch
        {
            6 when win => 8,
            7 when kills >= 5 => 10,
            9 when win && r.Boss > 0 => 20,
            10 when win && kills >= 10 => 25,
            _ => 0,
        };
        int xp = card switch
        {
            5 => baseline / 5,
            8 => baseline / 2,
            11 when win && r.Seconds >= 900 => 1000,
            _ => 0,
        };
        if (win)
        {
            tc += card switch
            {
                21 => 25,
                22 => 40,
                23 => 60,
                24 when kills == 0 && r.Seconds >= 480 => 15,
                25 when r.Heads >= 5 => 30,
                26 when r.Longest >= 150 => 35,
                27 when r.Seconds is > 0 and <= 600 && kills >= 3 => 30,
                28 when kills >= 20 => 50,
                29 when kills >= 25 || r.Boss >= 2 => 80,
                30 when kills >= 12 => 100,
                _ => 0,
            };
            xp += card switch
            {
                23 => baseline * 3 / 2,
                25 or 26 when tc > 0 => 500,
                27 when tc > 0 => 800,
                29 when tc > 0 => 2000,
                30 when tc > 0 => 3000,
                _ => 0,
            };
        }
        if (card == 19)
            tc = Math.Min(24, kills * 2);
        if (card == 22)
            xp = baseline;
        if (!r.LiveStats)
            return (card, 0, 0, xp, tc);
        bool[] hits =
        [
            r.Longest >= 150,
            r.HeadChain >= 3,
            r.Kills >= 20,
            r.Infected >= 50,
            r.Boss > 0,
            r.Pmc >= 3,
            win && kills == 0 && r.Seconds >= 300,
            win && r.Seconds >= 1800,
        ];
        int mask = 0,
            count = 0;
        for (int i = 0; i < hits.Length; i++)
            if (hits[i])
            {
                Medals[i]++;
                mask |= 1 << i;
                count++;
            }
        QuietWins = win && kills == 0 ? QuietWins + 1 : 0;
        if (r.Map.StartsWith("factory4", StringComparison.OrdinalIgnoreCase))
            FactoryRuns++;
        int old = Secrets;
        if (r.HeadDistance >= 300)
            Secrets |= 1;
        if (r.Infected >= 100)
            Secrets |= 2;
        if (FactoryRuns >= 100)
            Secrets |= 4;
        if (dead && r.Seconds is > 0 and <= 60)
            Secrets |= 8;
        if (QuietWins >= 5)
            Secrets |= 16;
        return (
            card,
            mask,
            Secrets & ~old,
            xp + Math.Min(3, count) * 100,
            tc + Math.Min(3, count) * 2
        );
    }

    public int[][] Loadouts { get; set; } = new int[5][];
    public int SlotCount =>
        3 + Math.Min(2, Math.Max(Xp, History.Select(h => h.Xp).DefaultIfEmpty(0).Max()) / 50000);

    public bool SaveLoadout(int slot, int[] picks)
    {
        if (
            (uint)slot >= SlotCount
            || picks == null
            || picks.Length > 64
            || !(PerkMode == 2 ? S2.Valid(picks, Budget(picks)) : Valid(picks, Boost))
        )
            return false;
        Loadouts[slot] = picks.Order().ToArray();
        return true;
    }

    public int Summit => Math.Max(0, Xp - 100000) / 5000;
    public int SummitClaimed { get; set; }

    public bool ClaimSummit(int target, int choice, out int tc, out int box)
    {
        tc = 0;
        box = -1;
        if (
            target <= SummitClaimed
            || target > Summit
            || target > SummitClaimed + 5 - SummitClaimed % 5
        )
            return false;
        if (target % 25 == 0)
        {
            if ((uint)choice >= 3)
                return false;
            box = Market.Boxes[3 + choice];
        }
        else if (target % 5 == 0)
            box = target % 10 == 0 ? 188 : Market.Boxes[Random.Shared.Next(3)];
        tc = 5 * (target - SummitClaimed);
        SummitClaimed = target;
        return true;
    }

    public int SeasonIndex { get; set; }
    public List<SeasonRecord> History { get; set; } = new();
    public int[] Permanent { get; set; } = new int[18];
    public int LegacyStars { get; set; }
    public int TitleStars => Math.Max(LegacyStars, HonorStars);
    public int[] Global { get; set; } = [];
    public HashSet<string> PreviousRaids { get; set; } = new();

    public State Advance(int index, int[] events)
    {
        if (index < SeasonIndex)
            throw new InvalidOperationException("Season clock moved backwards. Check start.txt");
        if (index == SeasonIndex)
        {
            bool boosted = Global.Contains(21);
            if (boosted != events.Contains(21))
            {
                // Bank boosted activity before changing weeks, including legacy saves.
                if (boosted)
                    BoostedActivity = EligibleActivity();
                else
                    ActivityAtStart = Activity();
            }
            Global = events;
            return this;
        }
        var h = Honors;
        h[10] = (Legends & 1) != 0 ? 5 : 0;
        var next = new State
        {
            SavedLegends = Legends,
            SeasonIndex = index,
            Global = events,
            History = new(History),
            Permanent = h.Select((v, i) => v >= Threshold[i] ? Threshold[i] : 0).ToArray(),
            LegacyStars = TitleStars,
            Title = Title == 20 ? -1 : Title,
            Rebirth = Rebirth,
            RebirthGifts = RebirthGifts,
            Revision = Revision + 1,
            Medals = Medals.ToArray(),
            Secrets = Secrets,
            FactoryRuns = FactoryRuns,
            Bonds = new(Bonds),
            Loadouts = Loadouts.ToArray(),
            Perks = Perks,
            OtherPicks = OtherPicks,
            PerkMode = PerkMode,
            SkillBackup = SkillBackup,
            FenceBackup = FenceBackup,
            PreviousRaids = new(Raids),
            TeamLog = TeamLog,
            FreeRespec = true,
            Receipts = new(
                Receipts.Where(x =>
                    x is "picked" or "merged31"
                    || x.StartsWith("prestige-")
                    || x.StartsWith("medal-")
                )
            ),
        };
        next.History.Add(new(SeasonIndex, Xp, Rp, Peak, Raids.Count, Wins, Kills, Contribution));
        if (PerkMode == 2 && !S2.Valid(Perks, next.Budget(Perks)))
            next.MergePerks();
        return next;
    }

    public Dictionary<string, SkillLease> SkillBackup { get; set; } = new();
    public List<SquadResult> TeamLog { get; set; } = new();
    public string LatestGroup { get; set; } = "";
    public int[] Delivered { get; set; } = new int[8];
    public Dictionary<int, int> Wages { get; set; } = new();
    public int TeamVersion { get; set; }
    public string TeamNotice { get; set; } = "";
    public string PendingReport { get; set; } = "";
    public RaidReport Report { get; set; }
    public int Revision { get; set; }
    public int Xp { get; set; }
    public int Rp { get; set; }
    public int HonorStars { get; set; }
    public int HonorClaimed { get; set; }
    public int BazaarGroup { get; set; }
    public int BazaarRare { get; set; }
    public bool BazaarRareExhausted { get; set; }

    internal IEnumerable<int> LegacyUnavailable() => BazaarPool().Where(Unavailable);

    public int BazaarRoll { get; set; }
    public HashSet<int> BazaarSold { get; set; } = new();

    public void UpdateHonor() => HonorStars = Math.Max(HonorStars, Math.Max(0, Rp - 3000) / 2000);

    public bool ClaimStar(int star)
    {
        if (star != HonorClaimed + 1 || star > HonorStars)
            return false;
        HonorClaimed = star;
        return true;
    }

    public bool ReserveBox(int id)
    {
        if (!Market.Twitch(id) || Level < Market.Gate(id))
            return false;
        string prefix = Market.BoxKey(Week, id);
        for (int n = 0; n < Market.Limit(id); n++)
            if (Receipts.Add(prefix + n))
                return true;
        return false;
    }

    public HashSet<int> BazaarExcluded { get; set; } = new();

    bool Unavailable(int id) =>
        BazaarSold.Contains(id)
        || (
            Market.Twitch(id)
            && Enumerable
                .Range(0, Market.Limit(id))
                .All(n => Receipts.Contains(Market.BoxKey(Week, id) + n))
        );

    public int[] Bazaar(string account, int[] prices)
    {
        // Stable per account across server restarts. Each triple is item, discount, final TC.
        int seed = 17;
        foreach (char c in account)
            seed = unchecked(seed * 31 + c);
        var rng = new Random(unchecked((seed * 397 + Day) * 397 + BazaarRoll));
        var pool = BazaarPool();
        pool.RemoveAll(BazaarExcluded.Contains);
        return DrawShelf(pool, rng, prices);
    }

    public bool CanRefresh(string account, int[] prices)
    {
        var current = Bazaar(account, prices).Where((_, i) => i % 3 == 0).ToHashSet();
        return BazaarPool().Any(id => !current.Contains(id) && !Unavailable(id));
    }

    List<int> BazaarPool()
    {
        var pool = new List<int>
        {
            140,
            141,
            142,
            143,
            144,
            145,
            146,
            147,
            148,
            149,
            151,
            152,
            16,
            18,
            19,
            20,
        };
        pool.AddRange(Enumerable.Range(168, 15));
        for (int box = 187; box <= 189; box++)
            if (Level >= Market.Gate(box))
                pool.Add(box);
        if (Peak >= 2)
            pool.AddRange(new[] { 153, 154, 155 });
        if (Peak >= 3)
            pool.AddRange(Enumerable.Range(132, 8));
        if (Peak >= 4)
            pool.AddRange(new[] { 156, 158, 159 });
        if (Peak >= 5 && Level >= 60)
            pool.Add(161);
        if (Peak >= 6)
            pool.AddRange(new[] { 17, 21, 157, 160 });
        return pool;
    }

    static int[] DrawShelf(List<int> pool, Random rng, int[] prices)
    {
        int[] rows = new int[3 * Math.Min(6, pool.Count)];
        for (int i = 0; i < rows.Length; i += 3)
        {
            int k = rng.Next(pool.Count),
                id = pool[k];
            pool.RemoveAt(k);
            int off = rng.Next(2, 9) * 5;
            rows[i] = id;
            rows[i + 1] = off;
            rows[i + 2] = Math.Max(1, (Market.Price(id, prices) * (100 - off) + 50) / 100);
        }
        return rows;
    }

    public bool TradeDaily(string account, int[] prices, int day, int roll, int id, out int cost)
    {
        cost = 0;
        if (Peak < 1 || day != Day || roll != BazaarRoll)
            return false;
        if (id == -1)
        {
            if (roll == int.MaxValue || !CanRefresh(account, prices))
                return false;
            // Freeze exclusions so buying does not reshuffle this shelf.
            BazaarExcluded = new(BazaarPool().Where(Unavailable));
            cost = roll == 0 ? 0 : 15;
            BazaarRoll++;
            return true;
        }
        var rows = Bazaar(account, prices);
        for (int i = 0; i < rows.Length; i += 3)
            if (
                rows[i] == id
                && !BazaarSold.Contains(id)
                && (!Market.Twitch(id) || ReserveBox(id))
                && BazaarSold.Add(id)
            )
            {
                cost = rows[i + 2];
                return true;
            }
        return false;
    }

    public int Peak { get; set; }
    public int PmcKills { get; set; }
    public int Scavs { get; set; }
    public int Zombies { get; set; }
    public int SecondsPlayed { get; set; }
    public int Streak { get; set; }
    public int BestStreak { get; set; }
    public int Missions { get; set; }
    public int Title { get; set; } = -1;

    // Bit 0 retains legacy Blockade Ace. Bits 1..3 require a full campaign in their own season.
    public int SavedLegends { get; set; }
    public int Legends =>
        SavedLegends
        | (Permanent is { Length: > 10 } && Permanent[10] >= 5 ? 1 : 0)
        | (CampaignCrates >= 5 ? 1 << (SeasonIndex % 4) : 0);

    public bool CanWearLegend(int id) =>
        id switch
        {
            10 => (Legends & 1) != 0,
            >= 27 and <= 29 => (Legends & (1 << (id - 26))) != 0,
            _ => false,
        };

    public int[] BoostedActivity { get; set; } = new int[5];
    public int[] ActivityAtStart { get; set; } = new int[5];

    int[] Activity() => new[] { Scavs, Wins, Boss, Zombies, Missions };

    int[] EligibleActivity() =>
        Activity()
            .Select(
                (v, i) =>
                    BoostedActivity[i]
                    + (Global.Contains(21) ? Math.Max(0, v - ActivityAtStart[i]) : 0)
            )
            .ToArray();

    public int[] Contribution
    {
        get
        {
            var eligible = EligibleActivity();
            return Activity().Select((v, i) => v + eligible[i] * 3 / 10).ToArray();
        }
    }
    public int Rebirth { get; set; }
    public int Boost => Math.Clamp(Rebirth, 0, 5);
    public int WageCap => (50 + Boost * 5) * (Global.Contains(8) ? 2 : 1);
    public Dictionary<int, int> RebirthGifts { get; set; } = new();
    public int CampaignCrates => Receipts.Count(x => x.StartsWith("cycle-crate-"));
    public int OpChoice { get; set; } = 1;
    public int OpRaidChoice { get; set; } = 1;
    public bool FoxUavQueued { get; set; }
    public string FoxUavRaid { get; set; } = "";
    public bool UavQueued { get; set; }
    public string UavRaid { get; set; } = "";
    public int OpDay { get; set; } = -1;
    public int OpFreeDay { get; set; } = -1;
    public bool OpRoom { get; set; }
    public string OpRaid { get; set; } = "";
    public int HeavyWins { get; set; }
    public int HeavyKills { get; set; }
    public int HeavyClears { get; set; }
    public int HeavySolo { get; set; }
    public int[] Honors =>
        new int[]
        {
            Wins,
            Scavs,
            Boss,
            Zombies,
            BestStreak,
            Missions,
            Maps.Count,
            PmcKills,
            CampaignCrates,
            CampaignCrates,
            CampaignCrates,
            Rebirth,
            Rebirth,
            Rebirth,
            HeavyWins,
            HeavyKills,
            HeavyClears,
            HeavySolo,
        }
            .Select((v, i) => Math.Max(v, Permanent[i]))
            .ToArray();
    public static readonly int[] Threshold =
    [
        1,
        1000,
        30,
        500,
        10,
        20,
        7,
        100,
        1,
        3,
        5,
        1,
        3,
        5,
        1,
        300,
        10,
        1,
    ];
    public int Wins { get; set; }
    public int Kills { get; set; }
    public int Boss { get; set; }
    public bool Elite { get; set; }
    public HashSet<string> Maps { get; set; } = new();
    public HashSet<string> Receipts { get; set; } = new();
    public HashSet<string> Raids { get; set; } = new();
    public int[] Perks { get; set; } = [];
    public int Day { get; set; } = -1;
    public int Week { get; set; } = -1;
    public int Resets { get; set; }
    public int[] Daily { get; set; } = new int[3];
    public int[] Weekly { get; set; } = new int[7];
    public int Stars { get; set; }
    public int PrestigeToday { get; set; }
    public string Last { get; set; } = "等待首局 PMC 结算";
    public int Level => Math.Min(100, Xp / 1000);
    public double? FenceBackup { get; set; }
    public int Specialization { get; set; }

    public bool ChooseSpecialization(int id, int previous, int quote, out int cost)
    {
        cost = Specialization == 0 ? 0 : 30;
        if (
            Level < 5
            || id is < 1 or > 3
            || previous != Specialization
            || id == previous
            || cost != quote
        )
            return false;
        Specialization = id;
        return true;
    }

    public int PerkMode { get; set; } = 1;
    public int[] OtherPicks { get; set; } = [];

    public void Switch(int mode)
    {
        if (mode == PerkMode)
            return;
        (OtherPicks, Perks) = (Perks, OtherPicks);
        PerkMode = mode;
    }

    public int Risk => Perks.Sum(i => PerkMode == 2 ? S2.RiskWeights[i] : Math.Max(0, Cost[i]));
    public string Summary { get; set; } = "";
    public static int[] Cost = Season.Costs;
    public static int[] Goals = [10, 2, 3000, 100, 12, 30000, 3, 20, 6, 5];
    public static int[] Bonuses = [300, 400, 300, 2000, 2000, 1500, 2500, 1500, 1500, 1500];
    public static int[] Coins =
    [
        10,
        15,
        10,
        25,
        15,
        20,
        15,
        30,
        20,
        25,
        20,
        35,
        25,
        30,
        25,
        40,
        30,
        35,
        30,
        100,
    ];
    public bool[] Contracts =>
        [Level >= 10, Wins >= 10, Kills >= 60, Boss >= 2, Maps.Count >= 4, Stars >= 15];
    public bool FreeRespec { get; set; }
    public int[] ArchivedPerks { get; set; } = [];

    public int Budget(int[] picks) =>
        Boost - (Receipts.Contains("kappa-lock") && !picks.Contains(24) ? 6 : 0);

    public void MergePerks()
    {
        ArchivedPerks = Perks;
        var next = Perks.Select(i => PerkMode == 1 && i == 32 ? 56 : i).Distinct().ToList();
        PerkMode = 2;
        while (!S2.Valid(next.ToArray(), Budget(next.ToArray())) && next.Count > 0)
        {
            int k = next.FindLastIndex(i => S2.Status(i) == 0 || next.Any(j => S2.Conflict(i, j)));
            if (k < 0)
                k = next.FindLastIndex(i => S2.Cost[i] < 0);
            if (k < 0)
                break;
            next.RemoveAt(k);
        }
        Perks = next.ToArray();
        FreeRespec = Receipts.Contains("picked");
        Receipts.Add("merged31");
    }

    public int ResetCost =>
        FreeRespec ? 0
        : Resets == 0 ? 0
        : Resets == 1 ? 30
        : Resets == 2 ? 60
        : 100;

    public static bool Valid(int[] ids, int extra = 0) =>
        ids != null
        && ids.All(i => i >= 0 && i < Cost.Length)
        && ids.Distinct().Count() == ids.Length
        && !ids.Any(i => ids.Any(j => Season.Conflict(i, j)))
        && ids.Sum(i => Cost[i]) + extra >= 0;

    public void Roll(int day)
    {
        UpdateHonor();
        if (day != Day)
        {
            BazaarRareExhausted = day / 7 == Week && BazaarRare >= BazaarCatalog.WeeklyLimit;
            BazaarGroup = 0;
            BazaarRoll = 0;
            BazaarSold.Clear();
            BazaarExcluded.Clear();
            Day = day;
            Daily = new int[3];
            PrestigeToday = 0;
        }
        if (day / 7 != Week)
        {
            BazaarRare = 0;
            Week = day / 7;
            Weekly = new int[7];
            Delivered = new int[8];
            Resets = 0;
        }
    }

    public int Apply(Raid raid)
    {
        if (PreviousRaids.Contains(raid.Id) || !Raids.Add(raid.Id))
            return 0;
        bool win = raid.Result == "SURVIVED";
        int kills = raid.Kills,
            boss = raid.Boss,
            xp = raid.Xp;
        int percent = Season.RiskXp(Risk) + Boost * 3;
        int bound = CardRaid == raid.Id ? ActiveCard : 0;
        bool debt = bound == 23 && (raid.Result is "KILLED" or "DEAD");
        int baseline = debt ? 0 : xp / 10;
        int bonus = baseline * percent / 100;
        bool firstWin = win && Daily[1] == 0;
        int survival = win ? 100 + (Daily[1] == 0 ? 300 : 0) : 0;
        int earned = baseline + bonus + survival;
        if (win)
        {
            Wins++;
            Maps.Add(raid.Map);
        }
        PmcKills += raid.Pmc;
        Scavs += raid.Scav;
        Zombies += raid.Infected;
        SecondsPlayed += raid.Seconds;
        Streak = win ? Streak + 1 : 0;
        BestStreak = Math.Max(BestStreak, Streak);
        Kills += kills;
        Boss += boss;
        int[] stats =
        [
            kills,
            win ? 1 : 0,
            xp,
            kills,
            win ? 1 : 0,
            xp,
            boss,
            1,
            win && kills >= 3 ? 1 : 0,
            win && xp >= 3000 ? 1 : 0,
        ];
        for (int i = 0; i < stats.Length; i++)
        {
            int[] counters = i < 3 ? Daily : Weekly;
            int j = i < 3 ? i : i - 3;
            if (counters[j] >= Goals[i])
                continue;
            counters[j] = Math.Min(Goals[i], counters[j] + stats[i]);
            if (counters[j] == Goals[i])
            {
                earned += Bonuses[i];
                if (i < 3)
                    Stars++;
            }
        }
        int tasks = earned - baseline - bonus - survival;
        if (Global.Contains(13))
        {
            earned += tasks * 30 / 100;
            tasks += tasks * 30 / 100;
        }
        bool severe = raid.Event == 10 && (win || raid.Result is "KILLED" or "DEAD");
        if (severe)
        {
            if (win)
                HeavyWins++;
            HeavyKills += Math.Max(0, raid.Infected);
        }
        int eventXp =
            raid.Event == 2 ? baseline + bonus + survival
            : severe ? (baseline + bonus + survival) / 2
            : 0;
        if (Global.Contains(7))
            eventXp += baseline * 30 / 100;
        var field = Debrief34(raid, baseline);
        earned += eventXp + field.xp;
        int rank = Math.Min(6, Rp / 500);
        int raw = (kills - boss) * 2 + boss * 10;
        int combat =
            win ? Math.Min(40, raw)
            : raid.Result is "KILLED" or "DEAD" ? Math.Min(20, raw / 2)
            : 0;
        int outcome = win
            ? 20
            : raid.Result switch
            {
                "RUNNER" => -5,
                "MISSINGINACTION" => -30,
                "LEFT" => -40,
                _ => -new[] { 0, 5, 12, 20, 30, 40, 40 }[rank],
            };
        int points = Math.Min(60, combat + outcome);
        if (points > 0 && Global.Contains(6))
            points = Math.Min(60, points * 120 / 100);
        if (bound == 20 && points > 0)
            points += Math.Min(15, points * 3 / 10);
        if (bound == 30 && (!win || kills + raid.Infected < 12))
            points = Math.Min(0, points);
        int gift = win
            ? bound switch
            {
                13 => 184,
                21 or 23 => 188,
                22 => 189,
                28 when kills + raid.Infected >= 20 => 188,
                29 when kills + raid.Infected >= 25 || boss >= 2 => 189,
                30 when kills + raid.Infected >= 12 => 189,
                _ => 0,
            }
            : 0;
        int old = Rp;
        Rp = Math.Max(0, Rp + points);
        UpdateHonor();
        int eventCoins =
            (Global.Contains(10) ? Math.Clamp(boss, 0, 3) * 10 : 0)
            + (win && Global.Contains(11) ? 5 : 0)
            + (
                firstWin
                    ? (
                        Global.Contains(9) ? 30
                        : Global.Contains(12) ? 10
                        : 0
                    )
                    : 0
            );
        int coins = eventCoins + field.tc;
        while (Peak < Math.Min(6, Rp / 500))
            coins += new[] { 30, 50, 80, 120, 200, 200 }[Peak++];
        int before = Math.Max(0, Xp - 100000) / 2000;
        Xp += earned;
        int extra = Math.Min(50 - PrestigeToday, 10 * (Math.Max(0, Xp - 100000) / 2000 - before));
        PrestigeToday += extra;
        PendingReport = Guid.NewGuid().ToString("N");
        Report = new(
            raid.Map,
            raid.Result,
            raid.Event,
            kills,
            boss,
            raid.Infected,
            xp,
            baseline,
            percent,
            bonus,
            survival,
            tasks,
            eventXp,
            earned,
            combat,
            outcome,
            Rp - old,
            Rp,
            eventCoins,
            extra,
            coins + extra,
            Xp,
            Card: field.card,
            MedalMask: field.medals,
            NewSecrets: field.secrets,
            FieldXp: field.xp,
            FieldTc: field.tc,
            CardGift: gift
        );
        Summary =
            $"基础 {baseline}   减益与转生 +{percent}%（+{bonus}）   撤离 +{survival}   任务 +{tasks}   总计 +{earned} XP\n击杀 {kills}（首领 {boss}） +{combat} RP   战果 {outcome:+0;-0;0} RP   实际 {Rp - old:+0;-0;0} RP   单局上限 60";
        if (severe)
            Summary += $"\n重度感染 +50%   +{eventXp} XP";
        if (raid.Event == 2)
            Summary += $"\n双倍通行证经验 +{eventXp} XP";

        Last =
            $"{raid.Map} · {raid.Result} · +{earned} XP · {Rp - old:+0;-0;0} RP · +{coins + extra} TC";
        return coins + extra;
    }
}

public static class Fortune
{
    public static int Modifier(int[] picks) =>
        (picks.Contains(26) ? 1 : 0) - (picks.Contains(27) ? 1 : 0);

    public static (int coins, int box) Draw(int modifier, string outcome, Random rng)
    {
        if (modifier != 1 || outcome is not ("SURVIVED" or "DEAD" or "KILLED"))
            return (0, -1);
        int coins = rng.Next(100) < 15 ? 5 : 0;
        int box = rng.Next(100) < 3 ? Market.Boxes[rng.Next(2) == 0 ? 0 : 3] : -1;
        return (coins, box);
    }
}

public static class InfectionLoot
{
    static readonly string[][] pool =
    [
        ["5448fee04bdc2dbc018b4567", "57347d7224597744596b4e72", "5755356824597772cb798962"],
        ["544fb3f34bdc2d03748b456a", "544fb45d4bdc2dee738b4568", "5734758f24597738025ee253"],
        ["57347ca924597744596b4e71", "5c12613b86f7743bbe2c3f76", "5ed51652f6c34d2cc26336a1"],
        ["59faff1d86f7746c51718c9c", "5c0530ee86f774697952d952", "665732e7ac60f009f270d1ef"],
        ["6a3567f687d90a0deb066c1b"],
    ];

    public static int Tier(bool heavy, int roll) =>
        heavy
            ? roll < 30
                ? 3
                : roll < 130
                    ? 2
                    : roll < 530
                        ? 1
                        : roll < 1530
                            ? 0
                            : -1
            : roll < 10
                ? 3
                : roll < 60
                    ? 2
                    : roll < 260
                        ? 1
                        : roll < 860
                            ? 0
                            : -1;

    // One million equally likely outcomes preserve the relative weights of all four tiers.
    public static int AdjustedTier(bool heavy, int roll, int modifier) =>
        Tier(heavy, roll / (100 + 15 * Math.Clamp(modifier, -1, 1)));

    public static List<string> Roll(
        int kind,
        int kills,
        Random rng,
        out int[] counts,
        int modifier = 0,
        bool bounty = false
    )
    {
        var result = new List<string>();
        counts = new int[5];
        if (kind is not (1 or 10) || kills <= 0)
            return result;
        bool heavy = kind == 10;
        for (int i = 1; i <= Math.Min(10000, kills); i++)
        {
            int tier =
                bounty ? Tier(heavy, rng.Next(2000000) / (300 + 45 * Math.Clamp(modifier, -1, 1)))
                : modifier == 0 ? Tier(heavy, rng.Next(10000))
                : AdjustedTier(heavy, rng.Next(1000000), modifier);
            if (tier >= 0)
                counts[tier]++;
            if (heavy && rng.Next(10000) < 5)
                counts[4]++;
            foreach (int step in steps)
                if (i % step == 0)
                {
                    int floor =
                        step == 100 ? 2
                        : step == 50 ? 1
                        : 0;
                    counts[Math.Max(floor, Tier(heavy, rng.Next(10000)))]++;
                }
        }
        for (int k = 4; k >= 0; k--)
        {
            counts[k] = Math.Min(counts[k], 15 - result.Count);
            for (int i = 0; i < counts[k]; i++)
                result.Add(pool[k][rng.Next(pool[k].Length)]);
        }
        return result;
    }

    static readonly int[] steps = [20, 50, 100];
}

public sealed record SkillLease(double Original, double Applied, bool Frozen, double Floor = 0);

public static class SkillPresets
{
    static string[] fixedIds = Array.Empty<string>(),
        frozenIds = Array.Empty<string>();

    public static void Load(SPTarkov.Server.Core.Models.Eft.Seasons.SeasonalPerksResponse db)
    {
        fixedIds = frozenIds = Array.Empty<string>();
        var effects = db
            ?.Personal?.FirstOrDefault(p => p != null && p.Id.ToString() == Season.Ids[31])
            ?.Effects;
        var levels = effects?.FirstOrDefault(e => e?.EffectId == "skill_level_preset")?.SkillIds;
        var frozen = effects?.FirstOrDefault(e => e?.EffectId == "skill_not_growing")?.SkillIds;
        if (levels == null || frozen == null)
        {
            Console.Error.WriteLine(
                "[Resonance] Equalizer preset missing. Skill changes will be refused for Equalizer."
            );
            return;
        }
        fixedIds = levels.ToArray();
        frozenIds = frozen.ToArray();
    }

    public static bool Plan(
        State s,
        IEnumerable<SPTarkov.Server.Core.Models.Eft.Common.Tables.CommonSkill> skills,
        bool active,
        out Action commit
    )
    {
        commit = null;
        bool strong = active && s.Perks.Contains(30),
            equal = active && s.Perks.Contains(31);
        bool s2 = s.PerkMode == 2;
        var targets = new Dictionary<string, double>();
        if (strong)
            targets["Strength"] = targets["Endurance"] = s2 ? 2000 : 1500;
        if (active && s.Perks.Contains(21))
            targets["Sniper"] = s2 ? 5100 : 2500;
        if (active && s2)
        {
            if (s.Perks.Contains(36))
                targets["Crafting"] = 4000;
            if (s.Perks.Contains(37))
                targets["Search"] = 4000;
            if (s.Perks.Contains(38))
                targets["TroubleShooting"] = 4000;
        }
        if (equal)
        {
            if (
                fixedIds.Length == 0
                || frozenIds.Length == 0
                || targets.Keys.Any(k => k != "Crafting")
            )
                return false;
            // Crafting is frozen but has no fixed level in Equalizer.
            bool craft = targets.ContainsKey("Crafting");
            foreach (var id in frozenIds)
                targets[id] = -1;
            foreach (var id in fixedIds)
                targets[id] = s.PerkMode == 2 ? 3000 : 2500;
            if (craft)
                targets["Crafting"] = 4000;
        }
        if (active && s2 && s.Perks.Contains(13))
            foreach (var id in frozenIds)
                targets.TryAdd(id, -1);
        if (active && s.Perks.Contains(14))
            targets.TryAdd("Charisma", -1);
        if (targets.Count == 0 && s.SkillBackup.Count == 0)
            return true;
        if (skills == null)
            return false;
        var next = new Dictionary<string, SkillLease>();
        var writes = new List<Action>();
        var seen = new HashSet<string>();
        foreach (var skill in skills)
        {
            var id = skill.Id.ToString();
            bool wanted = targets.TryGetValue(id, out double target);
            bool leased = s.SkillBackup.TryGetValue(id, out var saved);
            if (!wanted && !leased)
                continue;
            if (!seen.Add(id) || !double.IsFinite(skill.Progress) || skill.Progress < 0)
                return false;
            // Preserve earned XP above the temporary floor, never bank frozen gains.
            double real = !leased
                ? skill.Progress
                : saved.Original + (saved.Frozen ? 0 : Math.Max(0, skill.Progress - saved.Applied));
            double value = real;
            if (wanted)
            {
                value = equal && target >= 0 && id != "Crafting" ? target : Math.Max(real, target);
                bool frozen = equal || target < 0 || s2 && s.Perks.Contains(13);
                if (
                    !frozen
                    && leased
                    && !saved.Frozen
                    && (saved.Floor == target || saved.Floor == 0 && saved.Applied == target)
                )
                    value = Math.Max(value, Math.Max(saved.Applied, skill.Progress));
                next[id] = new(real, value, frozen, target);
            }
            if (value != skill.Progress)
                writes.Add(() => skill.Progress = value);
        }
        if (next.Count != targets.Count || s.SkillBackup.Keys.Any(k => !seen.Contains(k)))
            return false;
        if (
            writes.Count > 0
            || next.Count != s.SkillBackup.Count
            || next.Any(k => s.SkillBackup.GetValueOrDefault(k.Key) != k.Value)
        )
            commit = () =>
            {
                foreach (var write in writes)
                    write();
                s.SkillBackup = next;
            };
        return true;
    }
}
