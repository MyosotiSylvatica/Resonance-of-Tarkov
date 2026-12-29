// Resonance of Tarkov | Original author: Echo
// Copyright (c) 2026 Echo
// SPDX-License-Identifier: MIT
// https://github.com/MyosotiSylvatica/Resonance-of-Tarkov
namespace Echo;

public static class Season
{
    // Stable save IDs, ordered by rarity within each category.
    public static readonly int[][] Deck =
    [
        [1, 2, 3, 4, 12, 13, 14, 15, 16, 17],
        [5, 6, 7, 18, 8, 19, 20, 21, 22, 23],
        [9, 10, 11, 24, 25, 26, 27, 28, 29, 30],
    ];

    public static int Quality(int id)
    {
        foreach (var row in Deck)
        {
            int n = System.Array.IndexOf(row, id);
            if (n >= 0)
                return n < 4 ? 0
                    : n < 7 ? 1
                    : n - 5;
        }
        return -1;
    }

    public static int ProvisionPerk(string tpl) =>
        tpl switch
        {
            "57513f07245977207e26a311"
            or "57513f9324597720a7128161"
            or "57513fcc24597720a31c09a6"
            or "544fb62a4bdc2dfb738b4568" => 19,
            "57347d5f245977448b40fa81"
            or "57347d9c245977448b40fa85"
            or "5673de654bdc2d180f8b456d"
            or "5bc9c29cd4351e003562b8a3" => 29,
            _ => -1,
        };

    public static int WageRate(int risk) => System.Math.Min(5, (risk + 1) / 2) * 10;

    public static int RiskXp(int n) =>
        n <= 10 ? n * 4
        : n <= 12 ? 40 + (n - 10) * 5 / 2
        : n <= 15 ? 45 + (n - 12) * 5 / 3
        : System.Math.Min(55, 50 + n - 15);

    public static readonly string[] Ids =
    [
        "69c3cd003ffdba4e68086bd7",
        "69c3cddcfb79911cf20022d6",
        "69c3d2acfe3c5632e4045fe8",
        "69c3d35feaf97663fb0bb367",
        "69c4116a383fc5c9ad03f3d1",
        "69c41632d7a7b2ca660e0c59",
        "69c411d8883efd5e3b09ccab",
        "69c412519b5263783d0fe520",
        "69c41111cd28c936320a7520",
        "69c3d036042c81ad9209eeae",
        "69c3ce913ffdba4e68086bdb",
        "69c3e8d8af28f094100fe130",
        "69c40c0f5e9ce5a8970f6be9",
        "69c3d21749d7d7c520026425",
        "69c3d43030f896ebef0ed357",
        "69c3d4e949d7d7c52002642a",
        "69c3d6a9af28f094100fe128",
        "69c3da8fc0e4deb02605f3c9",
        "69c405a9d7a7b2ca660e0c56",
        "69c406731d8aec4a2b0551bd",
        "69c40cb782362c4aff041510",
        "69c40e131f8903ce7a06984c",
        "69c40f9f9b5263783d0fe51d",
        "69ce62886e199f4bbe0ab19b",
        "69ce64fe6e199f4bbe0ab1a1",
        "6a578102e7737aa469066518",
        "6a5789f713792e2c7c0d2a5b",
        "6a578ac032cea863f505beed",
        "69c405332f253132020be099",
        "69c40ae21d8aec4a2b0551c2",
        "69c410831f8903ce7a06984f",
        "69ce64064e0a1c7ca20781d3",
        "6a578b8c5372fb646802e5fa",
        "69c3da13eaf97663fb0bb36d",
    ];
    public static readonly int[] Costs =
    [
        2,
        3,
        2,
        2,
        -2,
        -3,
        -2,
        -2,
        -3,
        2,
        5,
        -3,
        -5,
        10,
        2,
        1,
        3,
        10,
        -5,
        -2,
        -1,
        -2,
        -2,
        1,
        -12,
        -5,
        -1,
        1,
        -5,
        -2,
        -5,
        -12,
        4,
        6,
    ];
    public static readonly int[][] Exclusions =
    [
        [4],
        [5],
        [6],
        [7, 12],
        [0],
        [1],
        [2],
        [3, 12],
        [11, 23],
        [],
        [11, 12],
        [10, 8],
        [10, 3, 7],
        [31, 25],
        [23],
        [],
        [],
        [],
        [],
        [],
        [],
        [31],
        [],
        [8, 14],
        [],
        [31, 13],
        [27],
        [26],
        [],
        [],
        [31],
        [21, 30, 13, 25],
        [],
        [],
    ];

    public static bool Conflict(int i, int j) =>
        System.Array.IndexOf(Exclusions[i], j) >= 0 || System.Array.IndexOf(Exclusions[j], i) >= 0;

    public static readonly string[] Zh =

        [
            "出血 +25%",
            "骨折 +25% / 摔伤 +20%",
            "水分消耗 +20%",
            "能量消耗 +20%",
            "出血 −25%",
            "骨折 −25% / 摔伤 −20%",
            "水分消耗 −20%",
            "能量消耗 −20%",
            "冲刺 +5%",
            "医疗包消耗 +25%",
            "耐力 −10 / 恢复 −20%",
            "耐力消耗 −20%",
            "耐力 +10 / 能耗 −20%",
            "技能成长减速与等级上限",
            "冻结魅力 / 商人涨价",
            "新伤口持续到战局结束",
            "随机物品过敏",
            "限制跳蚤市场交易",
            "降低植被阻力与噪音",
            "果汁镇痛",
            "每周保护费邮件",
            "栓动步枪专精",
            "饮食消耗减半",
            "减速 / 医疗商折扣",
            "Kappa 邮件",
            "技能经验 +30%",
            "幸运",
            "厄运",
            "钥匙耐久保护",
            "鱼罐头回血",
            "力量与耐力预设",
            "固定技能等级",
            "额外起始点数",
            "安全箱物品限制",
        ],
        En =

        [
            "Bleed +25%",
            "Fracture +25% / fall +20%",
            "Thirst +20%",
            "Hunger +20%",
            "Bleed −25%",
            "Fracture −25% / fall −20%",
            "Thirst −20%",
            "Hunger −20%",
            "Sprint +5%",
            "Med use +25%",
            "Stamina −10 / regen −20%",
            "Stamina drain −20%",
            "Stamina +10 / hunger −20%",
            "Slower skills and level cap",
            "No charisma XP / price hike",
            "Fresh wounds persist",
            "Random allergies",
            "Restrict flea trading",
            "Reduced bush noise and drag",
            "Juice pain relief",
            "Weekly protection mail",
            "Bolt-action training",
            "Half food and drink use",
            "Slower / Therapist discount",
            "Kappa mail",
            "Skill XP +30%",
            "Lucky",
            "Unlucky",
            "Key durability protection",
            "Canned fish healing",
            "Strength and endurance preset",
            "Fixed skill levels",
            "Extra starting points",
            "Secure container limits",
        ];
    public static readonly string[][] Gifts =
    [
        ["6a91b07d0265fb6a1f061a8a"],
        ["6a42642fef6f4bbe8c0ccd4f", "6a91b4e323415d3f520ba458"],
        ["6a91b5142f7e57600b0a4ccc"],
        ["6a91b58214210be75a0260d8"],
        ["6a3935772db31ca1c800fe26", "6a91b5d5ca420f299d08e325"],
        ["6a91b61314210be75a0260db"],
        ["6a91b64352bb89bd3602742f"],
    ];
    public static readonly string[] RankZh =

        [
            "新兵浮雕",
            "海报 · 幸存者浮雕",
            "老兵浮雕 + 靶纸",
            "战士浮雕 + 红墙",
            "战斗刀 · 重生浮雕",
            "升格浮雕 + 狗牌",
            "升格浮雕 VII + 上衣及短裤",
        ],
        RankEn =

        [
            "Recruit relief",
            "Poster + Survivor",
            "Veteran relief + Target",
            "Warrior relief + Wall",
            "Knife + Rebirth",
            "Ascension relief + Dog tag",
            "Ascension relief VII + Outfit + shorts",
        ];
}
