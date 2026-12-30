// Resonance of Tarkov | Original author: Echo
// Copyright (c) 2026 Echo
// SPDX-License-Identifier: MIT
// https://github.com/MyosotiSylvatica/Resonance-of-Tarkov
using System;
using System.Text.Json;

namespace Echo;

internal static class Report
{
    const int Paper = 0xe6e6d9,
        Muted = 0xa1b3b6,
        Teal = 0x7ce1c0,
        Gold = 0xefc474,
        Line = 0x283c42;

    static string L(string cn, string en) => Language.English ? Language.Local(en) : cn;

    internal static int Count(int amount, float seconds)
    {
        double t = Math.Clamp(seconds / 2.2, 0, 1);
        return (int)(amount * t * (2 - t));
    }

    internal static int Tier(int points) => Math.Clamp(points / 500, 0, 6);

    public static bool Draw(JsonElement r, float seconds = 4, string honor = "")
    {
        int V(string key) => r.TryGetProperty(key, out var n) ? n.GetInt32() : 0;
        string T(string key) => r.GetProperty(key).GetString();
        string Signed(int n) => n.ToString("+0;-0;0");
        int xp = V("Xp"),
            rp = V("Rp"),
            earned = V("Earned"),
            delta = V("Delta"),
            tc = V("Coins");
        int gain = Count(earned, seconds),
            change = Count(delta, seconds);
        int shownXp = xp - earned + gain,
            shownRp = rp - delta + change;
        int tier = Tier(shownRp),
            oldTier = Tier(rp - delta);
        bool promoted = tier > oldTier;
        int accent =
            promoted ? Gold
            : delta < 0 ? 0xe9977b
            : Teal;
        string rank = (Language.English ? Market.English : Market.Titles)[tier];
        string map = T("Map").ToLowerInvariant() switch
        {
            "bigmap" => L("海关", "Customs"),
            "woods" => L("森林", "Woods"),
            "sandbox" or "sandbox_high" => L("零地", "Ground Zero"),
            "tarkovstreets" => L("塔科夫街区", "Streets of Tarkov"),
            "interchange" => L("立交桥", "Interchange"),
            "factory4_day" or "factory4_night" => L("工厂", "Factory"),
            "rezervbase" => L("储备站", "Reserve"),
            "lighthouse" => L("灯塔", "Lighthouse"),
            "shoreline" => L("海岸线", "Shoreline"),
            "laboratory" => L("实验室", "The Lab"),
            _ => T("Map"),
        };
        string result = T("Result") switch
        {
            "SURVIVED" => L("成功撤离", "Survived"),
            "DEAD" or "KILLED" => L("阵亡", "Killed"),
            "RUNNER" => L("匆匆撤离", "Run through"),
            "MISSINGINACTION" => L("失踪", "Missing in action"),
            "LEFT" => L("离开战局", "Left raid"),
            _ => T("Result"),
        };
        var mode = V("Event") switch
        {
            10 => L("重度感染区", "Heavy infection"),
            1 => L("感染区", "Infection"),
            2 => L("双倍通行证经验", "Double pass XP"),
            12 => Language.Russian ? "Охота на лиса" : L("黑狐猎杀", "Black Fox Hunt"),
            11 => L("双倍技能经验", "Double skill XP"),
            3 => L("联合清剿", "Sweep"),
            4 => L("斩首行动", "Decapitation"),
            5 => L("全员撤离", "All out"),
            6 => L("战地救援", "Field care"),
            7 => L("坚守阵地", "Hold out"),
            8 => L("后勤补给", "Logistics"),
            _ => L("普通战局", "Standard"),
        };
        string mark = r.TryGetProperty("Mark", out var mk) ? mk.GetString() : "";
        if (V("Event") == 4 && Hunt.Name(mark) != "")
            mode += " · " + Hunt.Name(mark);
        UI.Fill(-3200, -1600, 8000, 4000, 0x060d11);
        for (int y = 0; y < 810; y += 3)
            UI.Fill(0, y, 1440, 3, 0x234452, .44f * (810 - y) / 810);
        UI.Fill(100, 64, 5, 61, Teal);
        UI.Label(
            124,
            53,
            Language.Russian ? 576 : 800,
            35,
            "RESONANCE     /     " + CycleUI.Code + "     " + CycleUI.Title,
            16,
            Teal
        );
        UI.Label(
            122,
            82,
            Language.Russian ? 578 : 700,
            Language.Russian ? 49 : 54,
            L("战局结算", "Raid report") + (honor == "" ? "" : "   /   " + honor),
            34,
            Paper
        );
        if (
            r.TryGetProperty("Loot", out var loot)
            && loot.ValueKind == JsonValueKind.Array
            && loot.GetArrayLength() == 5
        )
        {
            int sum = 0;
            string detail = "";
            string[] labels = Language.English
                ? new[] { "Common", "Rare", "Epic", "Legendary", "Black Division" }
                : new[] { "普通", "稀有", "史诗", "传说", "黑色军团" };
            for (int i = 0; i < 5; i++)
            {
                int n = loot[i].GetInt32();
                sum += n;
                if (n > 0)
                    detail += "     " + Language.Local(labels[i]) + " ×" + n;
            }
            UI.Label(
                124,
                132,
                1216,
                30,
                L("感染者战利品", "Infected loot")
                    + "   /   "
                    + (
                        sum == 0
                            ? L("无掉落", "No drops")
                            : L("已邮寄", "Mailed") + " ×" + sum + detail
                    ),
                16,
                sum > 0 ? Gold : Muted
            );
        }
        UI.Label(710, 60, 630, 36, map + "     /     " + mode, 20, Paper, 2, true);
        UI.Label(
            710,
            99,
            630,
            30,
            result
                + "     ·     "
                + L("击杀 ", "Kills ")
                + V("Kills")
                + "     /     "
                + L("首领 ", "Bosses ")
                + V("Boss")
                + "     /     "
                + L("感染者 ", "Infected ")
                + V("Infected"),
            16,
            Muted,
            2
        );
        void Card(int x, int w, string title, int total, int tint)
        {
            UI.Fill(x, 170, w, 456, 0x101e25);
            UI.Fill(x, 170, w, 3, tint);
            UI.Label(x + 26, 187, w - 52, 40, title, 19, Paper);
            UI.Label(x + 24, 233, 32, 58, total < 0 ? "−" : "+", 32, tint);
            Dashboard.Number(x + 61, 245, Math.Abs(total), 7, tint);
            UI.Fill(x + 26, 305, w - 52, 1, Line);
        }
        void Row(int x, int w, int index, string label, int amount, int color = Paper)
        {
            int y = 317 + index * (x == 968 ? 32 : 48);
            int h = x == 968 ? 30 : 44;
            if (x == 968)
                y += 6;
            UI.Label(x + 26, y, w - 114, h, label, 16, Muted);
            UI.Label(x + w - 110, y, 84, h, Signed(amount), 19, color, 2);
        }
        Card(100, 456, L("通行证经验", "Pass experience") + "   /   XP", gain, Teal);
        Row(100, 456, 0, L("基础经验", "Base XP"), V("Baseline"));
        Row(
            100,
            456,
            1,
            L("减益与转生", "Risk + prestige") + "  " + V("Percent") + "%",
            V("Bonus")
        );
        Row(100, 456, 2, L("撤离奖励", "Extraction"), V("Survival"));
        Row(100, 456, 3, L("任务完成", "Missions"), V("Tasks"));
        Row(
            100,
            456,
            4,
            L("事件、卡牌与勋章", "Events, cards & ribbons"),
            V("EventXp") + V("FieldXp"),
            Teal
        );
        if (V("TeamXp") > 0)
            Row(100, 456, 5, L("小队与羁绊", "Team & bonds"), V("TeamXp"), Teal);
        Card(576, 372, L("段位分", "Rank points") + "   /   RP", change, accent);
        Row(576, 372, 0, L("击杀得分", "Combat"), V("Combat"));
        Row(576, 372, 1, L("战果", "Outcome"), V("Outcome"));
        int offset = delta - V("Combat") - V("Outcome");
        if (offset != 0 || V("Assist") > 0)
            Row(576, 372, 2, L("协助及上限修正", "Assist / cap"), offset);
        int pulse = 0;
        if (promoted)
        {
            double crossing =
                2.2 * (1 - Math.Sqrt(1.0 - (tier * 500 - (rp - delta)) / (double)delta));
            pulse = (int)(12 * Math.Sin(Math.PI * Math.Clamp((seconds - crossing) / .65, 0, 1)));
            UI.Fill(588, 477, 348, 137, Gold, .07f + pulse * .009f);
            UI.Fill(588, 477, 3, 137, Gold);
        }
        int size = 100 + pulse;
        UI.RankIcon(tier, 654 - size / 2, 545 - size / 2, size);
        UI.Label(
            718,
            483,
            206,
            28,
            promoted ? L("段位晋升", "RANK UP") : L("当前段位", "Current rank"),
            15,
            promoted ? Gold : Muted
        );
        UI.Label(718, 511, 206, 36, rank, 21, promoted ? Gold : Paper);
        UI.Label(718, 548, 206, 32, (rp - delta) + " → " + shownRp + " RP", 16, Paper);
        UI.Fill(718, 588, 196, 5, Line);
        UI.Fill(718, 588, tier == 6 ? 196 : 196 * (shownRp % 500) / 500, 5, accent);

        Card(968, 372, "TarCoin   /   TC", tc, Gold);
        Row(968, 372, 0, L("战局薪酬", "Raid pay"), V("Salary"));
        Row(968, 372, 1, L("风险津贴", "Risk pay"), V("RiskTc"));
        Row(968, 372, 2, L("地图悬赏", "Map bounty"), V("Bounty"));
        Row(
            968,
            372,
            3,
            L("事件、卡牌与勋章", "Events, cards & ribbons"),
            V("EventCoins") + V("FieldTc")
        );
        Row(
            968,
            372,
            4,
            L("首次晋升", "Promotion"),
            tc
                - V("FieldTc")
                - V("EventCoins")
                - V("Extra")
                - V("Salary")
                - V("RiskTc")
                - V("Bounty")
                - V("LuckyTc")
        );
        Row(968, 372, 5, L("满级奖励", "Max level"), V("Extra"));
        int status = V("TeamStatus");
        if (status > 0)
        {
            string hint =
                status == 1
                    ? L("等待队友结算", "Pending") + "  " + V("Returned") + "/" + V("Members")
                : status == 3 ? L("事件未达成", "Not completed")
                : V("Event") == 10 ? L("感染清剿已结算", "Infected bounty paid")
                : r.TryGetProperty("Crate", out var crate) && crate.GetBoolean()
                    ? L("物资箱已邮寄", "Crate mailed")
                : L("合作目标已达成", "Objective complete");
            UI.Label(994, 518, 320, 28, hint, 15, status == 2 ? Teal : Muted);
            string unit = V("Event") == 7 ? L(" 秒", " sec") : "";
            string detail =
                L("团队进度  ", "Progress  ") + V("Progress") + " / " + V("Target") + unit;
            if (V("Event") == 12)
                detail =
                    "Wedge  "
                    + V("Progress")
                    + " / 1     "
                    + (Language.Russian ? "Охрана" : L("护卫", "Guards"))
                    + "  "
                    + V("GuardKills")
                    + " / 3";
            if (V("Event") == 4 && mark != "")
            {
                detail = Hunt.Trio(mark)
                    ? (Language.Russian ? "Тройка" : L("三狗", "Goons"))
                        + "  "
                        + V("Progress")
                        + " / 3"
                    : (Language.Russian ? "Цель" : L("目标", "Target"))
                        + "  "
                        + V("Progress")
                        + " / 1"
                        + (
                            Hunt.GuardCap(mark) > 0
                                ? "    "
                                    + (Language.Russian ? "Охрана" : L("护卫", "Guards"))
                                    + " ×"
                                    + V("GuardKills")
                                : ""
                        );
                if (V("HuntBonus") > 0)
                    detail += "    +" + V("HuntBonus") + " TC";
            }
            UI.Label(994, 545, 320, 24, detail, 14, Muted, 0, true);
        }
        bool luckyBox = r.TryGetProperty("LuckyCrate", out var lucky) && lucky.GetBoolean();
        if (luckyBox || V("LuckyTc") > 0)
        {
            string reward =
                (Language.Russian ? "Удача" : L("幸运之人", "Lucky"))
                + (V("LuckyTc") > 0 ? "  +5 TC" : "")
                + (
                    luckyBox
                        ? (
                            Language.Russian
                                ? "  Ящик на почте"
                                : L("  补给箱已邮寄", "  Crate mailed")
                        )
                        : ""
                );
            UI.Label(994, 569, 320, 24, reward, 15, Gold);
        }
        UI.Label(
            994,
            593,
            320,
            27,
            L("角色经验  ", "Character XP  ") + V("RaidXp") + " XP",
            16,
            Muted
        );
        int progress = shownXp >= 100000 ? 1000 : shownXp % 1000;
        UI.Label(
            100,
            655,
            480,
            42,
            "LV  "
                + Math.Min(100, (xp - earned) / 1000)
                + "   →   "
                + Math.Min(100, shownXp / 1000),
            22,
            Paper
        );
        UI.Label(
            560,
            655,
            388,
            42,
            shownXp >= 100000 ? "MAX" : progress + " / 1000 XP",
            16,
            Muted,
            2
        );
        UI.Fill(100, 708, 848, 6, Line);
        UI.Fill(100, 708, 848 * progress / 1000, 6, Teal);
        if (seconds < 2.2f)
            UI.Label(100, 731, 848, 32, L("空格键跳过动画", "Space to skip animation"), 15, Muted);
        if (seconds >= 2.2f && (V("Card") > 0 || V("MedalMask") != 0 || V("NewSecrets") != 0))
        {
            var line = new System.Collections.Generic.List<string>();
            if (V("Card") > 0)
                line.Add(Dashboard.CardNames[V("Card")]);
            if (V("CardGift") > 0)
                line.Add(
                    Language.Russian ? "Награда на почте" : L("卡牌物资已邮寄", "Card loot mailed")
                );
            var labels = Dashboard.RibbonNames;
            for (int i = 0; i < 8; i++)
                if ((V("MedalMask") & (1 << i)) != 0)
                    line.Add(labels[i]);
            UI.Label(
                100,
                724,
                1240,
                30,
                string.Join("   /   ", line)
                    + "    +"
                    + V("FieldXp")
                    + " XP    +"
                    + V("FieldTc")
                    + " TC",
                15,
                Gold,
                0,
                true
            );
            string secrets = "";
            for (int i = 0; i < 5; i++)
                if ((V("NewSecrets") & (1 << i)) != 0)
                    secrets += "  " + Dashboard.Secret34(i);
            if (secrets != "")
                UI.Label(
                    100,
                    755,
                    1240,
                    32,
                    L("解锁隐藏称号", "Secret title unlocked") + secrets,
                    17,
                    Teal,
                    0,
                    true
                );
        }
        UI.Fill(1010, 668, 330, 58, UI.Hover(1010, 668, 330, 58) ? Paper : Teal);
        UI.Label(1010, 668, 330, 58, L("继续", "Continue") + "     [ ESC ]", 20, 0x0c191e, 1);
        return UI.Hit(1010, 668, 330, 58);
    }
}
