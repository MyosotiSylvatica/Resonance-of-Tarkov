// Resonance of Tarkov | Original author: Echo
// Copyright (c) 2026 Echo
// SPDX-License-Identifier: MIT
// https://github.com/MyosotiSylvatica/Resonance-of-Tarkov
using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Seasons;
using TraderAssort = SPTarkov.Server.Core.Models.Eft.Common.Tables.TraderAssort;

namespace Echo;

public class PerkRules
{
    public int Season { get; set; } = 1;

    [System.Text.Json.Serialization.JsonIgnore]
    public bool Unified { get; set; }
    public bool DisableInsurance { get; set; }
    public bool SkillBoost { get; set; }

    public static PerkRules Load(string dir)
    {
        var path = Path.Combine(dir, "perk-rules.json");
        if (!File.Exists(path))
            File.WriteAllText(path, JsonSerializer.Serialize(new PerkRules()));
        var r = JsonSerializer.Deserialize<PerkRules>(File.ReadAllText(path));
        if (r?.Season is not (1 or 2))
            throw new InvalidDataException(path);
        r.Season = 2;
        r.Unified = true;
        return r;
    }
}

public static class S2
{
    public static readonly string[] Keys =
    [
        "5780cf692459777de4559321",
        "591382d986f774465a6413a7",
        "591383f186f7744a4c5edcf3",
        "59148c8a86f774197930e983",
        "5938504186f7740991483f30",
        "5938994586f774523a425196",
    ];
    public static readonly int[] Cost =
    [
        3,
        3,
        2,
        2,
        -6,
        -2,
        -2,
        -2,
        -4,
        2,
        5,
        -5,
        -6,
        8,
        7,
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
        3,
        6,
        2,
        5,
        3,
        4,
        4,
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

    // Stable per-perk reward weights. Changing allocation points never changes pay or XP.
    public static readonly int[] RiskWeights =
    [
        2,
        2,
        1,
        1,
        0,
        0,
        0,
        0,
        0,
        1,
        5,
        0,
        0,
        6,
        6,
        2,
        2,
        5,
        0,
        0,
        0,
        0,
        0,
        1,
        0,
        0,
        0,
        1,
        0,
        0,
        0,
        0,
        1,
        5,
        0,
        2,
        0,
        0,
        0,
        2,
        2,
        2,
        2,
        2,
        3,
        3,
        4,
        3,
        0,
        0,
        0,
        0,
        0,
        0,
        0,
        0,
        2,
    ];

    public static bool Conflict(int a, int b)
    {
        int x = Math.Min(a, b),
            y = Math.Max(a, b);
        return y < 34 && Season.Conflict(x, y)
            || (x, y)
                is
                    (32, 34)
                    or
                    (31, 36)
                    or
                    (13, 34)
                    or
                    (13, 32)
                    or
                    (13, 21)
                    or
                    (31, 32)
                    or
                    (31, 34)
                    or
                    (31, 37)
                    or
                    (31, 38)
                    or
                    (13, 36)
                    or
                    (13, 37)
                    or
                    (4, 47);
    }

    public static double SoloRate(int[] picks) =>
        picks.Contains(32) ? -.30
        : picks.Contains(34) ? .30
        : 0;

    public static int Status(int i) =>
        i switch
        {
            20 or 24 or 32 or 34 or 35 or 42 or 56 => 2,
            39 or 40 or 41 or 44 or 45 or 47 or 52 => 4,
            18 or 28 or 33 or 38 => 3,
            >= 0 and < 32 or 36 or 37 => 1,
            _ => 0,
        };

    public static bool Valid(int[] ids, int extra = 0) =>
        ids != null
        && ids.All(i => Status(i) > 0)
        && ids.Distinct().Count() == ids.Length
        && !ids.Any(i => ids.Any(j => Conflict(i, j)))
        && ids.Sum(i => Cost[i]) + extra >= 0;

    public static string Id(int i) =>
        Status(i) is 1 or 3 ? "7ec4020000000000000000" + i.ToString("D2") : null;

    public static string[] Native(int mode, int[] picks) =>
        picks
            .Where(i => mode != 2 || i is not (19 or 29))
            .Select(i => mode == 2 ? Id(i) : Season.Ids[i])
            .Where(x => x != null && (mode != 2 || installed == null || installed.Contains(x)))
            .ToArray();

    static readonly System.Collections.Generic.HashSet<string> managed = Enumerable
        .Range(0, Cost.Length)
        .Select(Id)
        .Where(id => id != null)
        .ToHashSet();

    public static bool Managed(string id) => managed.Contains(id);

    public static readonly string[] Zh =
        "出血概率 +70%|骨折与摔伤 +50%|耗水 +25%|能耗 +20%|出血概率 −100%|骨折 −50% · 摔伤 −30%|耗水 −50%|能耗 −45%|冲刺速度 +15%|医疗消耗 +33%|四肢耐力 −20，恢复 −20%|耐力消耗 −25%|耐力 +25 · 能耗 −20%|停止技能经验增长|魅力经验停止增长。向 8 名商人用货币购买商品时涨价 50%，卖出和以物易物不变。|新伤口持续整局|随机 4 项过敏|跳蚤市场仅限 NPC|降低植被阻力和噪音|果汁镇痛 240 秒|每周 15 万卢布、1000 美元、1000 欧元和 10 TC|栓动步枪 51 级，经验翻倍|饮食消耗减半|冲刺 −2% · 医疗商九五折|30 级领 Kappa，卸下保留 6 点占用|技能经验 +30%|幸运|厄运|机械钥匙和门卡损耗 ×0.25，撤离 5% 得钥匙|鱼罐头回血 +2 持续 600 秒，水分 +15|力量和耐力预设 20 级|技能固定 30 级|外向·单排技能经验 −30%|安全箱仅可放入现金、钥匙、狗牌、特殊装备、指定容器和战斗通行证文件。|内向·单排技能经验 +30%|禁止维修·关闭商人维修|快速制作·制作 40 级，经验翻倍|顺手牵羊·搜索 40 级，经验翻倍|故障排除·故障排除 40 级，排障前无需检查|幻听·每 45–100 秒随机听见装备声|口无遮拦·每 60–120 秒随机喊话|三指·换弹时有 15% 概率丢下弹匣|失宠·Fence 声望暂设为 −7，取消恢复|白手起家·清空仓库（禁用）|手抖·瞄准超过 3 秒后颤抖、疼痛、视野收窄|独行·禁止 Scav 出击|期限·限时重置（禁用）|凝血障碍·出血转为重伤|开锁匠·工具开锁|强化安全箱·保留战局标记|裁判施工队·代币建设|好友撤离·使用 Scav 出口|重量级·负重上限 +30 kg，阈值 +5 kg，冲刺 −5%|冷血·降低体温|高级藏身处·预建设施|维和保险·欧元投保|逆袭者·撤离基础薪资 80%，阵亡保留 70%".Split(
            '|'
        );
    public static readonly string[] En =
        "Bleed +70%|Fracture and fall +50%|Thirst +25%|Hunger +20%|Bleed −100%|Fracture −50%, fall −30%|Thirst −50%|Energy drain −45%|Sprint +15%|Med use +33%|Limb stamina −20, regen −20%|Stamina use −25%|Stamina +25, hunger −20%|No skill XP|Charisma XP frozen. Cash purchases from 8 traders cost 50% more. Sales and barters unchanged.|Persistent fresh wounds|4 random allergies|NPC flea only|Reduced bush noise and drag|Juice pain relief 240s|Weekly 150k RUB, 1k USD, 1k EUR and 10 TC|Bolt-action 51, double XP|Half provision use|Sprint −2%, Therapist −5%|Lv30 Kappa, 6 pts held if removed|Skill XP +30%|Lucky|Unlucky|Key and keycard wear ×0.25, 5% key on survival|Fish +2 HP for 600s, +15 hydration|Strength and endurance 20|Fixed skills 30|Extrovert·Solo skill XP −30%|Only cash, keys, dogtags, special equipment, select containers and Battle Pass documents fit in the secure container.|Introvert·Solo skill XP +30%|No Repairs·Trader repairs blocked|Fast Crafting·Crafting 40, double XP|Kleptomaniac·Search 40, double XP|Tap, Rack, Roll·Troubleshooting 40, skip malfunction inspection|Schizo·Gear sounds every 45–100s|Loose Tongue·Voice lines every 60–120s|Three-Fingered·15% chance to drop the magazine on reload|No Love From Fence·Rep set to −7 until removed|Zero to Hero·Empty stash (disabled)|Shaky Aim·After 3s ADS: tremor, pain, tunnel vision|No Scav Runs·PMC only|Deadline·Timed reset (disabled)|Coagulopathy·Heavy bleeds|Lockpicker·Multitool entry|Enhanced Container·Keep FIR|Ref's Builders·Token builds|Friend's Extract·Scav exits|Heavyweight·+30 kg max, +5 kg threshold, sprint −5%|Cold-Blooded·Lower temperature|Advanced Hideout·Prebuilt facilities|Peacekeeper's Insurance·Euro cover|Comeback·Base pay 80% on extraction, 70% on death".Split(
            '|'
        );
    public static readonly object Rows = Cost.Select(
            (cost, i) =>
                new
                {
                    cost,
                    risk = RiskWeights[i],
                    zh = Zh[i],
                    en = En[i],
                    status = Status(i),
                    conf = Enumerable.Range(0, Cost.Length).Where(j => Conflict(i, j)).ToArray(),
                }
        )
        .ToArray();

    // SPT builds a per-session assortment. Only transform pure cash offers on a copy.
    static string[] expensive = Array.Empty<string>(),
        therapist = Array.Empty<string>();

    public static decimal BuyRate(State state, string trader)
    {
        if (state?.PerkMode != 2)
            return 1m;
        if (state.Perks.Contains(14) && expensive.Contains(trader))
            return 1.5m;
        if (state.Perks.Contains(23) && therapist.Contains(trader))
            return .95m;
        return 1m;
    }

    public static TraderAssort Quote(TraderAssort original, decimal rate)
    {
        if (rate == 1m || original?.BarterScheme == null)
            return original;
        var offers = original.BarterScheme.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var (offer, options) in original.BarterScheme)
        {
            if (options == null)
                continue;
            for (int n = 0; n < options.Count; n++)
            {
                var line = options[n];
                if (
                    line?.Count != 1
                    || line[0]?.Count is not double amount
                    || !(amount > 0 && amount <= int.MaxValue)
                )
                    continue;
                if (
                    line[0].Template.ToString()
                    is not (
                        "5449016a4bdc2d6f028b456f"
                        or "5696686a4bdc2da3298b456a"
                        or "569668774bdc2da2298b4568"
                    )
                )
                    continue;
                if (ReferenceEquals(offers[offer], options))
                    offers[offer] = new(options);
                offers[offer][n] =
                [
                    line[0] with
                    {
                        Count = (double)
                            Math.Max(
                                1m,
                                Math.Round((decimal)amount * rate, MidpointRounding.AwayFromZero)
                            ),
                    },
                ];
            }
        }
        return original with { BarterScheme = offers };
    }

    static System.Collections.Generic.HashSet<string> installed;

    public static void Initialize(
        SeasonalPerksResponse db,
        SPTarkov.Server.Core.Utils.JsonUtil json,
        bool merged
    )
    {
        // Other mods may have replaced the live perk list. Read vanilla templates privately.
        var templates = db;
        try
        {
            var file = Path.Combine(
                Path.GetDirectoryName(typeof(SeasonalPerksResponse).Assembly.Location),
                "SPT_Data",
                "database",
                "season",
                "perks.json"
            );
            if (json != null && File.Exists(file))
            {
                var stock = json.DeserializeFromFile<SeasonalPerksResponse>(file);
                if (stock?.Personal?.Count > 0)
                    templates = stock;
            }
            else
                Console.Error.WriteLine(
                    "[Resonance] Stock perk file unavailable. Using live templates."
                );
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("[Resonance] Stock perks unavailable: " + ex.Message);
        }
        SkillPresets.Load(templates);
        if (merged)
            Install(db, templates);
    }

    public static void Install(SeasonalPerksResponse db, SeasonalPerksResponse templates = null)
    {
        var source = (templates ?? db)?.Personal;
        if (db?.Personal == null || source == null)
        {
            installed = new();
            return;
        }
        var src = Season
            .Ids.Select(id => source.FirstOrDefault(p => p != null && p.Id.ToString() == id))
            .ToArray();
        var existing = db.Personal.Where(p => p != null).Select(p => p.Id.ToString()).ToHashSet();
        var added = Enumerable
            .Range(0, Cost.Length)
            .Where(i => Id(i) != null && !existing.Contains(Id(i)))
            .Select(i =>
            {
                try
                {
                    var p = src[i >= 36 ? 21 : i];
                    if (p?.Effects == null || p.Effects.Count == 0)
                        throw new InvalidDataException("missing template");
                    var e = p.Effects.Select(v => v with { }).ToList();
                    void Mult(double m, int k = 0) => e[k].Multiplicator = m;
                    switch (i)
                    {
                        case 0:
                            Mult(1.7);
                            break;
                        case 1:
                            Mult(1.5);
                            Mult(1.5, 1);
                            break;
                        case 2:
                            Mult(1.25);
                            break;
                        case 4:
                            Mult(0);
                            break;
                        case 5:
                            Mult(.5);
                            Mult(.7, 1);
                            break;
                        case 6:
                            Mult(.5);
                            break;
                        case 7:
                            Mult(.55);
                            break;
                        case 8:
                            Mult(1.15);
                            break;
                        case 9:
                            Mult(1.33);
                            break;
                        case 10:
                            e[1].IntValue = -20;
                            break;
                        case 11:
                            Mult(.75);
                            break;
                        case 12:
                            e[0].IntValue = 25;
                            break;
                        case 13:
                            e.RemoveAt(1);
                            Mult(0);
                            e[0].SkillIds = src[25].Effects[0].SkillIds;
                            break;
                        case 14:
                            expensive = e[1].TraderIds.Select(id => id.ToString()).ToArray();
                            e.RemoveAt(1);
                            break;
                        case 16:
                            e[0].RandomSlotCount = 4;
                            break;
                        case 19:
                            var a = e[0].SubEffects;
                            e[0].SubEffects = a with
                            {
                                OnPainkillers = a.OnPainkillers with { DurationSeconds = 240 },
                            };
                            break;
                        case 21:
                            e[0].IntValue = 51;
                            break;
                        case 23:
                            therapist = e[1].TraderIds.Select(id => id.ToString()).ToArray();
                            e.RemoveAt(1);
                            Mult(.98);
                            break;
                        case 25:
                            Mult(1.3);
                            break;
                        case 28:
                            Mult(.25);
                            e[0].KeyTypes = ["mechanical", "electronic"];
                            break;
                        case 29:
                            var b = e[0].SubEffects;
                            e[0].SubEffects = b with
                            {
                                HydrationRecovery = b.HydrationRecovery with
                                {
                                    Enabled = true,
                                    Amount = 15,
                                    DurationSeconds = 1,
                                },
                                HealthRegeneration = b.HealthRegeneration with
                                {
                                    Amount = 2,
                                    DurationSeconds = 600,
                                },
                            };
                            break;
                        case 30:
                            e[0].IntValue = 20;
                            break;
                        case 31:
                            e[1].IntValue = 30;
                            break;
                        case 36:
                        case 37:
                        case 38:
                            e[0].IntValue = 40;
                            if (i == 38)
                                e.RemoveAt(1);
                            foreach (var v in e)
                                v.SkillIds =
                                [
                                    i == 36 ? "Crafting"
                                    : i == 37 ? "Search"
                                    : "TroubleShooting",
                                ];
                            break;
                    }
                    return p with
                    {
                        Id = new MongoId(Id(i)),
                        Points = Cost[i],
                        Effects = e,
                        MutuallyExclusiveSeasonalPerkIds = Enumerable
                            .Range(0, Cost.Length)
                            .Where(j => Id(j) != null && Conflict(i, j))
                            .Select(j => new MongoId(Id(j)))
                            .ToList(),
                    };
                }
                catch (Exception ex)
                    when (ex
                            is InvalidDataException
                                or NullReferenceException
                                or ArgumentOutOfRangeException
                                or ArgumentNullException
                    )
                {
                    Console.Error.WriteLine("[Resonance] Skipped perk " + i + ": " + ex.Message);
                    return null;
                }
            })
            .Where(p => p != null)
            .ToList();
        existing.UnionWith(added.Select(p => p.Id.ToString()));
        foreach (var perk in added)
            perk.MutuallyExclusiveSeasonalPerkIds.RemoveAll(id =>
                !existing.Contains(id.ToString())
            );
        db.Personal.AddRange(added);
        installed = existing;
    }
}
