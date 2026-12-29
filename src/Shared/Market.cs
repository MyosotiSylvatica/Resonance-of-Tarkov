// Resonance of Tarkov | Original author: Echo
// Copyright (c) 2026 Echo
// SPDX-License-Identifier: MIT
// https://github.com/MyosotiSylvatica/Resonance-of-Tarkov
namespace Echo;

public static class Armory
{
    public const int Preview = 30000;

    public sealed class Kit(
        string preset,
        string gun,
        string mag,
        int parts,
        int level,
        int price,
        bool seasonal,
        int sku = 0,
        int seasonNumber = 0,
        string zh = "",
        string en = "",
        string caliber = ""
    )
    {
        public readonly int Sku = sku,
            SeasonNumber = seasonNumber;
        public readonly string Zh = zh,
            En = en,
            Caliber = caliber;
        public int Spares => SeasonNumber == 0 ? 2 : 0;
        public readonly string Preset = preset,
            Gun = gun,
            Mag = mag;
        public readonly int Parts = parts,
            Level = level,
            Price = price;
        public readonly bool Seasonal = seasonal;

        public string Ticket(int season, int week) =>
            (SeasonNumber > 0 ? "seasonGun:" : "arena:")
            + season
            + ":"
            + Gun
            + ":"
            + (Seasonal ? "season" : week.ToString());
    }

    public static readonly Kit[] Kits =
    [
        new(
            "68d3db3e0c47fe28c2067ab9",
            "6895bb82c4519957df062f82",
            "5aaa5dfee5b5b000140293d3",
            13,
            40,
            220,
            false
        ),
        new(
            "69a6bdfa896d77866e096752",
            "6981d72ed009ad83920da43a",
            "5a966f51a2750c00156aacf6",
            13,
            30,
            200,
            false
        ),
        new(
            "6a799f200b38edb61b0aca7b",
            "6a78b7f8c2016eb33e0027cd",
            "5cc70093e4a949033c734312",
            12,
            60,
            250,
            false
        ),
    ];

    // Add S2+ with a permanent unique SKU and one-based debut season.
    // Use seasonal=false for weekly stock. Listings persist across theme cycles.
    public static readonly Kit[] Weapons =
    [
        new(
            "6a5f8182948bfbabc30b0659",
            "6a3bffbebc377285900b85cf",
            "55802d5f4bdc2dac148b458e",
            12,
            0,
            120,
            false,
            101,
            1,
            "丰和 20 式",
            "Howa Type 20",
            "5.56 × 45"
        ),
        new(
            "6a3a73f7e7aba1d34a094a57",
            "69f9ebbcaae020b0db02f65d",
            "69f9ec5a7596e93e340c0a1e",
            11,
            0,
            150,
            false,
            102,
            1,
            "北方工业 QBZ-191",
            "Norinco QBZ-191",
            "5.8 × 42"
        ),
    ];
    public static readonly int WeaponPreview = Preview + 2 * Kits.Length;

    public static Kit PreviewKit(int id) =>
        id >= WeaponPreview ? Weapons[(id - WeaponPreview) / 2] : Kits[(id - Preview) / 2];

    public static bool Active(Kit k, int season) =>
        k.SeasonNumber > 0 && season >= k.SeasonNumber - 1;
}

public static class Hunt
{
    public static bool Trio(string mark) =>
        string.Equals(mark, "bossKnight", System.StringComparison.OrdinalIgnoreCase);

    public static string Name(string mark) =>
        mark?.ToLowerInvariant() switch
        {
            "bossbully" => "Reshala",
            "bosskojaniy" => "Shturman",
            "bosskilla" => "Killa",
            "bosstagilla" => "Tagilla",
            "bossgluhar" => "Glukhar",
            "bosssanitar" => "Sanitar",
            "bossboar" => "Kaban",
            "bosskolontay" => "Kollontay",
            "bossknight" => "Knight / Big Pipe / Birdeye",
            _ => "",
        };

    public static int Member(string mark, string role) =>
        Trio(mark)
            ? role?.ToLowerInvariant() switch
            {
                "bossknight" => 1,
                "followerbigpipe" => 2,
                "followerbirdeye" => 4,
                _ => 0,
            }
        : !string.IsNullOrEmpty(mark)
        && string.Equals(mark, role, System.StringComparison.OrdinalIgnoreCase)
            ? 1
        : 0;

    public static int Members(int mask) => (mask & 1) + ((mask >> 1) & 1) + ((mask >> 2) & 1);

    public static bool Guard(string mark, string role) =>
        (mark?.ToLowerInvariant(), role?.ToLowerInvariant()) switch
        {

            ("bossbully", "followerbully")
            or
            ("bosskojaniy", "followerkojaniy")
            or ("bosssanitar", "followersanitar") => true,
            (
                "bossgluhar",
                "followergluharassault"
                    or "followergluharsecurity"
                    or "followergluharscout"
            ) => true,
            ("bossboar", "followerboar" or "followerboarclose1" or "followerboarclose2") => true,
            ("bosskolontay", "followerkolontaysecurity" or "followerkolontayassault") => true,
            _ => false,
        };

    public static int GuardCap(string mark) =>
        mark?.ToLowerInvariant() switch
        {
            "bossgluhar" or "bossboar" => 6,
            "bossbully" or "bosskojaniy" or "bosssanitar" or "bosskolontay" => 4,
            _ => 0,
        };
}

public static class Market
{
    public static readonly string[] Drugs =
    [
        "544fb3f34bdc2d03748b456a",
        "5c10c8fd86f7743d7d706df3",
        "5c0e530286f7747fa1419862",
        "5c0e531d86f7747fa23f4d42",
        "5c0e533786f7747fa23f4d47",
        "5ed515f6915ec335206e4152",
        "5ed515e03a40a50460332579",
        "5ed5160a87bb8443d10680b5",
        "5ed51652f6c34d2cc26336a1",
        "5c0e534186f7747fa1419867",
        "637b60c3b7afa97bfc3d7001",
        "5ed515ece452db0eb56fc028",
        "637b612fb7afa97bfc3d7005",
    ];
    public static readonly string[] DrugNames =
    [
        "Morphine",
        "Adrenaline",
        "Propital",
        "SJ6",
        "Zagustin",
        "AHF1-M",
        "L1",
        "Meldonin",
        "M.U.L.E.",
        "eTG-change",
        "Obdolbos 2",
        "P22",
        "SJ12",
    ];
    public static readonly int[] Fees =
    [
        5,
        6,
        12,
        15,
        12,
        10,
        12,
        15,
        12,
        15,
        18,
        12,
        12,
        20,
        22,
        25,
    ];
    public static readonly int[] Units = [3, 3, 3, 2, 2, 2, 2, 2, 1, 1, 1, 2, 2];
    public static readonly int[][] Kits =
    [
        [143, 148, 142],
        [149, 144, 142],
        [143, 147, 148],
    ];
    public const string Black80 = "6a4fa628b4831242f306e8cd",
        Black100 = "6a3567f687d90a0deb066c1b";
    public static readonly string[] Storage =
    [
        "5c127c4486f7745625356c13",
        "590c60fc86f77412b13fddcf",
        "619cbf7d23893217ec30b689",
        "619cbf9e0a7c3a1a2731940a",
        "67600929bd0a0549d70993f6",
        "5d235bb686f77443f4331278",
    ];
    public static readonly int[] StorageLevel = [15, 25, 35, 45, 60, 80],
        StorageCost = [45, 75, 95, 110, 160, 250];
    public static readonly string[] Gear =
    [
        "66588b514de4820934746dc6",
        "6658285190486915542256c4",
        "6658876e146af22739040fad",
        "665730fa4de4820934746c48",
        "6658291eefd94e2d665b14a4",
        Black100,
    ];
    public static readonly int[] GearPrices = [35, 150, 50, 105, 170, 180];

    // 168–182 medical packs, 183–186 one of each component, 187–189 Twitch tiers.
    public static readonly string[] Medical =
    [
        "5755356824597772cb798962",
        "590c661e86f7741e566b646a",
        "590c678286f77426c9660122",
        "544fb45d4bdc2dee738b4568",
        "60098ad7c2240c0fe85c570a",
        "590c657e86f77412b013051d",
        "5751a25924597722c463c472",
        "60098af40accd37ef2175f27",
        "5e8488fa988a8701445df1e4",
        "5af0454c86f7746bf20992e8",
        "5d02778e86f774203e7dedbe",
        "5d02797c86f774203f38e30a",
        "5755383e24597772cb798966",
        "5751a89d24597722aa0e8db0",
        "5af0548586f7743a532b7e99",
    ];
    public static readonly int[] Packs = [5, 3, 1, 2, 2, 1, 5, 5, 3, 2, 1, 1, 1, 1, 1];
    public static readonly int[][] AidKits =
    [
        [171, 174, 175, 177],
        [172, 176, 178, 180],
        [173, 179, 181, 142],
        [171, 144, 142, 143, 176, 190],
    ];
    public static readonly int[] SupplyPrices =
    [
        3,
        4,
        5,
        8,
        10,
        15,
        2,
        3,
        5,
        4,
        8,
        18,
        5,
        10,
        8,
        6,
        16,
        38,
        21,
        35,
        75,
        150,
    ];
    public static readonly string[] SupplyZh =
        "AI-2|汽车急救包|IFAK|Salewa|AFAK|Grizzly|军用绷带|CAT 止血带|CALOK-B|铝制夹板|CMS|Surv12|凡士林|金星膏|布洛芬|新兵急救包|标准作战包|重装救援包|感染区生存包|Twitch 普通箱|Twitch 稀有箱|Twitch 史诗箱".Split(
            '|'
        );
    public static readonly string[] SupplyEn =
        "AI-2|Car kit|IFAK|Salewa|AFAK|Grizzly|Army bandage|CAT|CALOK-B|Alu splint|CMS|Surv12|Vaseline|Golden Star|Ibuprofen|Recruit kit|Combat kit|Rescue kit|Infection kit|Twitch Common|Twitch Rare|Twitch Epic".Split(
            '|'
        );
    public static readonly string[] SupplyRu =
        "АИ-2|Автоаптечка|IFAK|Salewa|AFAK|Grizzly|Арм. бинт|CAT|CALOK-B|Ал. шина|CMS|Surv12|Вазелин|Звёздочка|Ибупрофен|Набор новичка|Боевой набор|Спасатель|Зона заражения|Twitch обычный|Twitch редкий|Twitch эпический".Split(
            '|'
        );

    public static bool Twitch(int id) => id is >= 187 and <= 189;

    public static int Gate(int id) =>
        id switch
        {
            187 => 10,
            188 => 30,
            189 => 60,
            _ => 0,
        };

    public static int Limit(int id) =>
        id switch
        {
            187 => 5,
            188 => 3,
            189 => 1,
            _ => 0,
        };

    public static string BoxKey(int week, int id) => "twitch:" + week + ":" + id + ":";

    public static int DrawBox(int id, System.Random random) =>
        id switch
        {
            187 => random.Next(112, 120),
            188 => random.Next(120, 128),
            189 => random.Next(128, 132),
            _ => throw new System.ArgumentOutOfRangeException(nameof(id)),
        };

    public static int[] Shipment(int id) =>
        Twitch(id) ? [DrawBox(id, System.Random.Shared)]
        : id >= 183 ? AidKits[id - 183]
        : id >= 168
            ? System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Repeat(id, Packs[id - 168]))
        : id >= 156 ? [id]
        : id >= 153 ? Kits[id - 153]
        : id < 140 ? [id]
        : System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Repeat(id, Units[id - 140]));

    // Component 190 is not a standalone shop offer.
    public const string Antidote = "5fca138c2a7b221b2852a5c6",
        BlueBlood = "637b6251104668754b72f8f9";

    public static string TemplateFor(int id) =>
        id == 190 ? Antidote
        : Twitch(id) ? Catalog.Templates[112 + (id - 187) * 8]
        : id >= 183 ? TemplateFor(AidKits[id - 183][0])
        : id >= 168 ? Medical[id - 168]
        : id >= 162 ? Storage[id - 162]
        : id >= 156 ? Gear[id - 156]
        : id >= 140 ? Drugs[id - 140]
        : Catalog.Templates[id];

    public static string Ticket(int week, int id) => "special:" + week + ":" + id;

    public static int Price(int id, int[] prices) =>
        id >= 168 ? SupplyPrices[id - 168]
        : id >= 162 ? StorageCost[id - 162]
        : id >= 156 ? GearPrices[id - 156]
        : id >= 140 ? Fees[id - 140]
        : prices[id];

    public static int Sale(int price) => (price * 3 + 2) / 4;

    public static int[] Deals(int week)
    {
        var rng = new System.Random(19337 + week);
        int[] pool = [140, 141, 142, 143, 144, 145, 146, 147, 148, 149, 150, 151, 152];
        for (int i = 0; i < 3; i++)
        {
            int k = rng.Next(i, pool.Length);
            (pool[k], pool[i]) = (pool[i], pool[k]);
        }
        return
        [
            pool[0],
            pool[1],
            pool[2],
            rng.Next(153, 156),
            rng.Next(132, 140),
            week % 3 == 2 ? 161 : rng.Next(16, 22),
        ];
    }

    public record struct Pack(int Count, int Price, string Round, int Size, int Max);

    public static readonly int[][] Pages =
    [
        [31, 6, 13, 32, 33, 34, 35, 9],
        [36, 7, 37, 38, 39, 8, 12, 10],
        [40, 41, 42, 43, 44, 45, 46, 11],
    ];
    public static readonly int[] Boxes = [47, 48, 49, 50, 48, 51];
    public static readonly string[] Zh =

        [
            "稀有物资箱",
            "密封武器箱",
            "稀有贵重物品箱",
            "特等物资箱",
            "密封武器箱",
            "特等贵重物品箱",
        ],
        En =

        [
            "Rare supplies",
            "Sealed weapon case",
            "Rare valuables",
            "Epic supplies",
            "Sealed weapon case",
            "Epic valuables",
        ],
        Titles =
        ["新兵 I", "幸存者 II", "老兵 III", "冷酷战士 IV", "重生 V", "升格 VI", "引领者 VII"],
        English =

        [
            "Rookie I",
            "Survivor II",
            "Hardened III",
            "Relentless IV",
            "Reborn V",
            "Initiate VI",
            "Conductor VII",
        ];

    public static bool Part(int id) => id is >= 132 and <= 139;

    public static readonly int[] PartPrice = [18, 16, 16, 24, 28, 32, 8, 26];

    public static bool Ammo(int id) => id is >= 6 and <= 13 or >= 31 and <= 46;

    public static Pack Get(int id) =>
        id switch
        {
            6 => new(1, 17, "54527ac44bdc2d36668b4567", 50, 80),
            7 => new(5, 42, "59e0d99486f7744a32234762", 20, 70),
            8 => new(5, 75, "5a6086ea4f39f99cd479502f", 20, 50),
            9 => new(1, 17, "64b8725c4b75259c590fa899", 50, 70),
            10 => new(5, 34, "57a0e5022459774d1673f889", 20, 70),
            11 => new(10, 84, "5cadf6eeae921500134b2799", 10, 30),
            12 => new(5, 50, "5e023d34e8a400319a28ed44", 20, 40),
            13 => new(1, 33, "54527ac44bdc2d36668b4567", 100, 80),
            31 => new(1, 23, "59e6906286f7746c9f75e847", 100, 80),
            32 => new(1, 39, "59e690b686f7746c9f75e848", 50, 80),
            33 => new(1, 75, "59e690b686f7746c9f75e848", 100, 80),
            34 => new(2, 32, "56dff026d2720bb8668b4567", 30, 80),
            35 => new(2, 38, "61962b617c6c7b169525f168", 30, 80),
            36 => new(5, 25, "64b7af434b75259c590fa893", 20, 70),
            37 => new(5, 85, "601aa3d2b2bcb34913271e6d", 20, 70),
            38 => new(5, 29, "58dd3ad986f77403051cba8f", 20, 50),
            39 => new(5, 49, "5a608bf24f39f98ffc77720e", 20, 50),
            40 => new(1, 13, "5c925fa22e221601da359b7b", 50, 100),
            41 => new(1, 22, "5efb0da7a29a85116f6ea05f", 50, 100),
            42 => new(1, 19, "5efb0cabfb3e451d70735af5", 50, 100),
            43 => new(1, 14, "5ba2678ad4351e44f824b344", 40, 100),
            44 => new(1, 29, "5ba26835d4351e0035628ff5", 40, 100),
            45 => new(1, 19, "5cc80f38e4a949001152b560", 50, 100),
            46 => new(1, 18, "5d6e68a8a4b9360b6c0d54e2", 25, 25),
            _ => throw new System.ArgumentOutOfRangeException(nameof(id)),
        };
}

internal static class Cycle
{
    internal static readonly int[] Targets = [500, 150, 30, 500, 200],
        Payout = [20, 0, 50, 0, 100];

    internal static int Goal(int round, int i) =>
        Targets[i]
        * (
            round switch
            {
                1 => 100,
                2 => 120,
                3 => 140,
                _ => 150,
            }
        )
        / 100;

    internal static int Reward(int round, int i) =>
        (
            Payout[i]
                * (
                    round switch
                    {
                        1 => 100,
                        2 => 110,
                        3 => 120,
                        _ => 125,
                    }
                )
            + 50
        ) / 100;

    internal static long Before(int round, int i) =>
        Targets[i]
        * (
            round switch
            {
                1 => 0L,
                2 => 100L,
                3 => 220L,
                _ => 360L + 150L * (round - 4),
            }
        )
        / 100;

    internal static int Completed(int[] totals)
    {
        int done = int.MaxValue;
        for (int i = 0; i < 5; i++)
        {
            long v = totals[i];
            int n =
                v < Before(2, i) ? 0
                : v < Before(3, i) ? 1
                : v < Before(4, i) ? 2
                : 3 + (int)((v - Before(4, i)) / Goal(4, i));
            done = System.Math.Min(done, n);
        }
        return done;
    }

    internal static string Key(int round, int chapter) =>
        chapter == 5 ? "cycle-crate-" + round
        : round == 1 ? "chapter-" + chapter
        : $"cycle-{round}-{chapter}";
}
