// Resonance of Tarkov | Original author: Echo
// Copyright (c) 2026 Echo
// SPDX-License-Identifier: MIT
// https://github.com/MyosotiSylvatica/Resonance-of-Tarkov
using System;
using System.Linq;
using System.Text.Json;

namespace Echo;

internal sealed class Dashboard
{
    static string L(string zh, string en) => Language.English ? Language.Local(en) : zh;

    const int Ink = 0x10161a,
        Text = 0xf2f3ee,
        Dim = 0xb0bcbf,
        Gold = 0xf4bd63,
        Edge = 0x394447;
    static int Sea => UI.Accent;
    int tab,
        page,
        slot,
        lane,
        product = 31,
        category = 8,
        confirm = -1,
        option = -1;
    bool located;
    JsonElement data,
        s;
    int level,
        balance;
    bool elite,
        busy;
    Action<string, int, int, int> send;
    static readonly string[] ruRanks =
    [
        "Новобранец I",
        "Выживший II",
        "Ветеран III",
        "Беспощадный IV",
        "Возрождённый V",
        "Посвящённый VI",
        "Проводник VII",
    ];
    internal static string[] ranks =>
        Language.Russian ? ruRanks
        : Language.English ? Market.English
        : Market.Titles;

    bool Got(string key) =>
        s.GetProperty("Receipts").EnumerateArray().Any(x => x.GetString() == key);

    bool gear,
        details;
    int qty = 1,
        lootPage;
    bool calendarOpen;

    public void Reset()
    {
        operationPage = 0;
        firstOperation = 0;
        warningCard = 0;
        foxPage = -1;
        summitOpen = false;
        summitChoice = save33 = -1;
        calendarOpen = false;
        qty = 1;
        details = false;
        lootPage = 0;
        confirm = -1;
        option = -1;
    }

    void Locate()
    {
        int n = Math.Max(0, level - 1);
        page = n / 5;
        railStart = page * 5;
        slot = n % 5;
        lane = 0;
        Reset();
    }

    string Amount(int n, int t)
    {
        var v = Route.At(n, t);
        return v.Kind == 4
            ? "自选 + " + v.TC + " TC"
            : v.Label + (t == 0 && v.TC > 0 ? " + " + v.TC + " TC" : "");
    }

    int foxPage = -1,
        bondPage;
    int warningCard;
    int nextCue;
    static readonly float[] paperTimes = { 1.21f, 3.76f, 4.37f, 4.98f, 6.43f, 6.77f, 7.11f };
    bool cursePlayed;
    static readonly int[] cardColors = [0xbdcbc9, 0x68b8ef, 0xc18afb, Gold, 0xff7368];
    float dealAt,
        highlightAt;
    int shownCard;
    string shownOffer;

    static string[] Words34(string zh, string en, string ru) => Tx(zh, en, ru).Split('|');

    internal static string[] CardNames =>
        Words34(
                "无|轻装上阵|钢铁之躯|稳如磐石|快速反应|热身|归途|猎手|黄金时代|斩首悬赏|十面埋伏|坚守阵地",
                "None|Light step|Ironclad|Steady aim|Quick draw|Warm-up|Homeward|Hunter|Golden hour|Bounty|Ambush|Hold out",
                "Нет|Лёгкий шаг|Броня|Упор|Реакция|Разминка|Домой|Охота|Золотой час|Награда|Засада|Оборона"
            )
            .Concat(
                Words34(
                    "荒野行者|战地医师|军火专家|战争机器|皇帝|恶魔契约|勤学者|赏金猎人|荣誉勋章|幸运女神|命运之轮|贪婪之债|无声行动|神枪手|幽灵狙击手|绝命速递|修罗场|死神|愚者的赌局",
                    "Trailblazer|Field medic|Armorer|War machine|The Emperor|Devil's pact|Scholar|Bounty hunter|Medal of honor|Lady Luck|Wheel of Fortune|Debt of greed|Silent run|Sharpshooter|Ghost sniper|Express run|Bloodbath|Death|Fool's wager",
                    "Следопыт|Полевой врач|Оружейник|Военная машина|Император|Договор с дьяволом|Ученик|Охотник за головами|Медаль чести|Госпожа удача|Колесо фортуны|Долг алчности|Тихий ход|Меткий стрелок|Призрак|Экспресс|Бойня|Смерть|Пари шута"
                )
            )
            .ToArray();
    internal static string[] RibbonNames =>
        Words34(
            "百步穿杨|一击毙命|清场专家|尸潮收割者|斩首行动|猎兵|无声撤离|坚守者",
            "Marksman|Triple tap|Sweeper|Reaper|Kingslayer|Hunter|Silent exit|Endurance",
            "Стрелок|Три в ряд|Зачистка|Жнец|Лидер|Егерь|Тихий выход|Стойкость"
        );

    internal static string Secret34(int i) =>
        Language.Russian
            ? ("Снайпер|Биоугроза|Заводской|Не считается|Беглец|Братство").Split('|')[i]
            : (Language.English ? en : cn)[21 + i];

    void Fox34(JsonElement cards)
    {
        string[] tabs34 = Words34(
            "战局卡牌|勋章墙|隐藏称号|小队羁绊",
            "Raid cards|Ribbons|Secret titles|Squad bonds",
            "Карты|Нашивки|Секреты|Связи"
        );
        for (int i = 0; i < 4; i++)
            if (UI.Small(44 + i * 176, 164, 170, tabs34[i], foxPage == i))
            {
                warningCard = 0;
                foxPage = i;
                bondPage = 0;
            }
        if (UI.Small(1246, 164, 148, Tx("关闭", "Close", "Закрыть")))
        {
            warningCard = 0;
            foxPage = -1;
            return;
        }
        void Label34(int x, int y, int w, string label, int color, int size = 17) =>
            UI.Label(x, y, w, 38, label, size, color, 0, true);
        if (foxPage == 0)
        {
            int selected = s.GetProperty("NextCard").GetInt32();
            Label34(
                748,
                164,
                332,
                Tx(
                    "下一局 PMC · 免费三选一，可跳过",
                    "Next PMC raid · pick one free or skip",
                    "Следующий рейд ЧВК · выбор по желанию"
                ),
                Dim,
                15
            );
            string[] type = Words34(
                "战术|收益|挑战",
                "Tactics|Bonus|Challenge",
                "Тактика|Бонус|Испытание"
            );
            string[] desc = Words34(
                    "—|移速 +5%，冲刺加成上限 15%|受到的直接伤害 −10%|后座强度 −10%|枪械人机功效 +15|基础通行证经验 +20%|成功撤离 +8 TC|击杀 5 名 AI（含感染者）+10 TC|基础通行证经验 +50%|击杀首领并成功撤离 +20 TC|击杀 10 名 AI（含感染者）并成功撤离 +25 TC|战局满 15 分钟并成功撤离 +1,000 通行证 XP",
                    "—|Movement +5%, sprint bonus capped at 15%|Direct damage taken −10%|Recoil −10%|Ergonomics +15|Base pass XP +20%|Survive for 8 TC|5 AI kills including infected for 10 TC|Base pass XP +50%|Kill a boss and survive for 20 TC|10 AI kills including infected and survive for 25 TC|Survive 15 min and extract for 1,000 pass XP",
                    "—|Скорость +5%, спринт до +15%|Прямой урон −10%|Отдача −10%|Эргономика +15|Базовый опыт пропуска +20%|Выжить за 8 TC|5 ИИ, включая заражённых, за 10 TC|Базовый опыт пропуска +50%|Убить босса и выжить за 20 TC|Убить 10 ИИ и выжить за 25 TC|Выжить 15 мин и выйти за 1 000 опыта пропуска"
                )
                .Concat(
                    Words34(
                        "耐力消耗 −25%，恢复 +20%|成功撤离获标准作战医疗包|压卸弹速度 +35%，射击耐久损耗 −30%|负重 +15 kg，直接减伤 10%，耐力恢复 +25%|直接减伤 15%，后坐 −15%，人机 +20，移速 +8%|后坐 −25%，人机 +25，移速 +10%。受到直接伤害和耐力消耗均 +20%|战局技能经验 +20%|每击杀 1 名 AI 得 2 TC，最多 24 TC|正向 RP +30%，最多额外 15 RP|撤离得 25 TC 和 Twitch 稀有箱|基础经验 +100%，撤离得 40 TC 和 Twitch 史诗箱|撤离基础经验 +150%、60 TC、稀有箱。阵亡失去本局基础经验与战斗工资|零击杀满 8 分钟并撤离 +15 TC|爆头击杀 5 名 AI 并撤离 +30 TC、500 XP|150 米以上击杀并撤离 +35 TC、500 XP|击杀 3 名 AI，10 分钟内撤离 +30 TC、800 XP|击杀 20 名 AI 并撤离 +50 TC、稀有箱|击杀 25 名 AI 或 2 名首领并撤离，得 80 TC、2000 XP、史诗箱|负重 −15 kg，承伤 +15%。击杀 12 名 AI 并撤离得 100 TC、3000 XP、史诗箱，失败无正 RP",
                        "Stamina cost −25%, recovery +20%|Extract for a Combat medical kit|Pack/unpack +35%, firing wear −30%|+15 kg, direct damage −10%, stamina regen +25%|Damage taken −15%, recoil −15%, ergo +20, speed +8%|Recoil −25%, ergo +25, speed +10%. Direct damage taken and stamina cost +20%|Raid skill XP +20%|2 TC per AI kill, max 24 TC|Positive RP +30%, up to 15 extra RP|Extract for 25 TC and a rare Twitch crate|Base pass XP +100%. Extract for 40 TC + epic Twitch crate|Extract: +150% base XP, 60 TC, rare crate. Death: no base XP or combat wage|Extract after 8 min with zero kills: 15 TC|5 AI headshot kills and extract: 30 TC + 500 XP|Kill at 150 m or more and extract: 35 TC + 500 XP|3 AI kills, extract within 10 min: 30 TC + 800 XP|20 AI kills and extract: 50 TC + rare crate|25 AI or 2 bosses, extract: 80 TC + 2000 XP + epic crate|−15 kg, damage taken +15%. 12 AI kills + extract: 100 TC, 3000 XP, epic crate. Fail: no RP gain",
                        "Расход выносливости −25%, восстановление +20%|Выйдите за боевым меднабором|Зарядка и разрядка +35%, износ при стрельбе −30%|+15 кг, прямой урон −10%, восст. выносливости +25%|Урон −15%, отдача −15%, эрго +20, скорость +8%|Отдача −25%, эрго +25, скорость +10%. Входящий прямой урон и расход выносливости +20%|Опыт навыков в рейде +20%|2 TC за бота, до 24 TC|Прирост RP +30%, до 15 доп. RP|Выход — 25 TC и редкий ящик Twitch|Базовый опыт +100%. Выход — 40 TC и эпический ящик Twitch|Выход: +150% баз. опыта, 60 TC, редкий ящик. Смерть: без баз. опыта и зарплаты|Выход после 8 мин без убийств: 15 TC|5 убийств в голову и выход: 30 TC + 500 XP|Убийство от 150 м и выход: 35 TC + 500 XP|3 бота и выход за 10 мин: 30 TC + 800 XP|20 ботов и выход: 50 TC + редкий ящик|25 ботов или 2 босса и выход: 80 TC + 2000 XP + эпический ящик|−15 кг, входящий урон +15%. 12 ботов и выход: 100 TC, 3000 XP, эпич. ящик. Провал: нет прироста RP"
                    )
                )
                .ToArray();
            var names = CardNames;
            float now = UnityEngine.Time.unscaledTime;
            string offer =
                (data.TryGetProperty("pmcId", out var owner) ? owner.GetString() : "")
                + "|"
                + cards.GetRawText();
            if (offer != shownOffer)
            {
                nextCue = 0;
                cursePlayed = false;
                warningCard = 0;
                shownOffer = offer;
                dealAt = selected == 0 ? now : now - 9;
                shownCard = selected;
                highlightAt = now - 1;
            }
            if (selected != shownCard)
            {
                shownCard = selected;
                highlightAt = now;
            }
            float elapsed = now - dealAt;
            bool running = elapsed < 7.44f;
            if (
                UI.Small(
                    1090,
                    164,
                    146,
                    running
                        ? Tx("跳过动画", "Skip", "Пропустить")
                        : Tx("重播动画", "Replay", "Повторить")
                )
            )
            {
                warningCard = 0;
                nextCue = 0;
                cursePlayed = running;
                dealAt = running ? now - 9 : now;
                return;
            }
            var rarities = Words34(
                "普通|稀有|史诗|传说|诅咒",
                "Common|Rare|Epic|Legendary|Cursed",
                "Обычная|Редкая|Эпическая|Легендарная|Проклятая"
            );
            if (warningCard != 0)
            {
                int risk = warningCard;
                Board(300, 272, 840, 348);
                UI.Fill(300, 272, 840, 4, 0xeb534b);
                UI.Label(320, 304, 800, 48, rarities[4] + "   /   " + names[risk], 26, 0xff8174, 1);
                UI.Label(340, 366, 760, 96, desc[risk], 20, Text, 1, false, true);
                UI.Label(
                    340,
                    470,
                    760,
                    38,
                    Tx(
                        "仅下一局 PMC 生效，出发前可取消",
                        "Next PMC raid only. Cancel before deployment.",
                        "Только следующий рейд ЧВК. Можно отменить до рейда."
                    ),
                    16,
                    Dim,
                    1,
                    true
                );
                ActionButton(
                    360,
                    534,
                    320,
                    Tx("返回", "Back", "Назад"),
                    true,
                    () => warningCard = 0
                );
                ActionButton(
                    760,
                    534,
                    320,
                    Tx("确认承担风险", "Accept risk", "Принять риск"),
                    true,
                    () =>
                    {
                        warningCard = 0;
                        send("card", risk, 1, 1);
                    },
                    0xef776c
                );
                return;
            }
            while (running && nextCue < paperTimes.Length && elapsed >= paperTimes[nextCue])
            {
                int cue = nextCue++;
                if (elapsed - paperTimes[cue] < .16f)
                    SoundFx.Paper(
                        cue == 0 ? 0
                        : cue < 4 ? 1
                        : 2
                    );
            }
            UI.Shuffle(elapsed);
            if (elapsed >= 3.37f && elapsed < 5.64f)
                Label34(
                    664,
                    675,
                    180,
                    Tx("抽取", "Draw", "Карты")
                        + "   "
                        + Math.Clamp(1 + (int)Math.Floor((elapsed - 3.76f) / .61f), 0, 3)
                        + " / 3",
                    Gold,
                    16
                );
            for (int i = 2; i >= 0; i--)
            {
                int id = cards[i].GetInt32(),
                    x = 321 + i * 399,
                    q = Season.Quality(id);
                if (q < 0)
                    continue;
                int c = cardColors[q];
                if (q == 4 && !cursePlayed && elapsed >= 6.43f + .34f * i)
                {
                    cursePlayed = true;
                    if (running)
                        SoundFx.Curse();
                }
                bool on = id == selected;
                UI.Deal(elapsed, i, on, now - highlightAt, q, id);
                if (elapsed < 6.64f + .34f * i)
                    continue;
                UI.Label(x - 190, 570, 380, 23, type[i] + "   /   " + rarities[q], 15, c, 1);
                UI.Label(x - 190, 594, 380, 30, names[id], 22, Text, 1, true);
                UI.Label(x - 194, 623, 388, 40, desc[id], 15, q == 4 ? c : Dim, 1, false, true);
                if (!running)
                    ActionButton(
                        x - 145,
                        664,
                        290,
                        on
                            ? Tx("已选定 · 取消", "Selected · cancel", "Выбрано · отменить")
                            : Tx("选择此牌", "Select", "Выбрать"),
                        true,
                        () =>
                        {
                            if (!on && q == 4)
                                warningCard = id;
                            else
                                send("card", on ? 0 : id, 0, 0);
                        },
                        on || q == 4 ? c : 0x88a6a8
                    );
            }
            Label34(
                48,
                710,
                1336,
                Tx(
                    "出发前可改选 · 进入有效 PMC 战局后消耗 · 仅成功撤离或阵亡结算 · 刷新不会换牌",
                    "Change before deployment. Consumed on PMC entry. Rewards on survival or death only. Refresh keeps the offer.",
                    "Можно сменить до рейда ЧВК. Награды при выходе или гибели. Обновление не меняет карты."
                ),
                Dim,
                15
            );
            return;
        }
        Board(44, 218, 1352, 504);
        if (foxPage == 1)
        {
            var labels = RibbonNames;
            var criteria = Words34(
                "150 米击杀|连续 3 次爆头|击杀 20 名非感染 AI|击杀 50 名感染者|击杀首领|击杀 3 名 AI PMC|零击杀生还 ≥5 分钟|生还 ≥30 分钟",
                "150 m kill|3 headshots in a row|20 non-infected AI|50 infected|Kill a boss|3 AI PMCs|Survive 5 min, no kills|Survive 30 min",
                "Убийство с 150 м|3 в голову подряд|20 ИИ без заражённых|50 заражённых|Убить босса|3 ЧВК ИИ|5 мин без убийств, выход|Выжить 30 мин"
            );
            for (int i = 0; i < 8; i++)
            {
                int x = 68 + i % 2 * 654,
                    y = 242 + i / 2 * 99,
                    n = s.GetProperty("Medals")[i].GetInt32();
                UI.Fill(x, y, 630, 88, 0x19292e);
                UI.Fill(x, y, 4, 88, n > 0 ? Gold : Edge);
                UI.Image(TitleArt(new[] { 2, 7, 1, 3, 2, 7, 0, 4 }[i]), x + 19, y + 14, 60, 60);
                Label34(x + 101, y + 5, 382, labels[i], n > 0 ? Gold : Text, 20);
                Label34(x + 101, y + 42, 390, criteria[i], Dim, 15);
                Label34(x + 512, y + 25, 107, "× " + n, Sea);
            }
            Label34(
                70,
                659,
                1260,
                Tx(
                    "撤离或阵亡时每枚 +100 XP、+2 TC · 单局最多奖励 3 枚，全部计入收藏",
                    "Survive or die · +100 XP and +2 TC each · first 3 paid per raid, all recorded",
                    "Выход или гибель · +100 XP и +2 TC за каждую из первых трёх, учитываются все"
                ),
                Dim
            );
        }
        if (foxPage == 2)
        {
            var hints = Words34(
                "再远一点，瞄准头部|尸潮里试着数到三位数|工厂是第二个家|这一局结束得有点早|连续几局试试不开杀戒|与同一名战友达到默契 5 级",
                "Aim for the head from afar|Triple digits in the horde|Factory feels like home|A very short raid|Try a peaceful streak|Reach bond level 5",
                "Дальний выстрел в голову|Три цифры в орде|Завод как дом|Короткий рейд|Мирная серия|Связь 5 уровня"
            );
            int mask = s.GetProperty("Secrets").GetInt32(),
                worn = s.GetProperty("Title").GetInt32();
            for (int i = 0; i < 6; i++)
            {
                bool unlocked =
                    i < 5
                        ? (mask & (1 << i)) != 0
                        : s.GetProperty("Bonds")
                            .EnumerateObject()
                            .Any(p => p.Value.GetProperty("Level").GetInt32() == 5);
                int y = 240 + 76 * i;
                UI.Fill(72, y, 1296, 66, 0x19292e);
                if (unlocked)
                    Tag(21 + i, 98, y + 18, 210);
                else
                    Label34(100, y + 14, 210, "?   ?   ?", Dim);
                Label34(355, y + 14, 720, hints[i], Text);
                if (
                    unlocked
                    && !busy
                    && UI.Small(
                        1140,
                        y + 15,
                        198,
                        worn == 21 + i
                            ? Tx("卸下", "Remove", "Снять")
                            : Tx("佩戴", "Equip", "Надеть")
                    )
                )
                    send("title", worn == 21 + i ? -1 : 21 + i, 0, 0);
            }
        }
        if (foxPage == 3)
        {
            var entries = s.GetProperty("Bonds")
                .EnumerateObject()
                .Select(p => p.Value)
                .OrderBy(p => p.GetProperty("Name").GetString())
                .ToArray();
            int pages = Math.Max(1, (entries.Length + 5) / 6);
            bondPage = Math.Clamp(bondPage, 0, pages - 1);
            var labels = Words34(
                "战友|默契|共同战局|共同撤离|合计击杀",
                "Partner|Bond|Raids|Both survived|Combined kills",
                "Напарник|Связь|Рейды|Вышли вместе|Убийства"
            );
            for (int i = 0; i < 5; i++)
                Label34(82 + i * 260, 240, 235, labels[i], Sea);
            if (entries.Length == 0)
                Label34(
                    82,
                    343,
                    1200,
                    Tx(
                        "与 Fika 队友完成战局后记录，提前撤离或阵亡也计入。",
                        "Complete a Fika raid with a teammate. Early extraction and death count.",
                        "Завершите рейд Fika с напарником. Ранний выход и гибель учитываются."
                    ),
                    Dim
                );
            int row = 0;
            foreach (var p in entries.Skip(bondPage * 6).Take(6))
            {
                int y = 291 + row++ * 56,
                    x = 82;
                UI.Fill(70, y, 1296, 50, 0x19292e);
                foreach (var key in new[] { "Name", "Level", "Runs", "Wins", "Kills" })
                {
                    Label34(x, y + 6, 233, p.GetProperty(key).ToString(), Text);
                    x += 260;
                }
            }
            Label34(
                82,
                621,
                1275,
                Tx(
                    "Lv.2 共同撤离 +3 TC   /   Lv.3 基础经验 +5%   /   Lv.4 双人合计击杀 20 并共同撤离 +5 TC   /   Lv.5 血盟 · 每档每局限一次",
                    "Lv.2 extract together +3 TC   /   Lv.3 base XP +5%   /   Lv.4 pair 20 kills & survive +5 TC   /   Lv.5 Blood Pact · once per tier",
                    "Ур.2 вместе +3 TC   /   Ур.3 +5% опыта   /   Ур.4 20 убийств вдвоём и выход +5 TC   /   Ур.5 Братство · один раз"
                ),
                Gold,
                14
            );
            Label34(
                82,
                658,
                830,
                Tx("默契等级 · 共同出战", "Bond levels · raids together", "Уровни · общие рейды")
                    + "   1 / 3 / 10 / 25 / 50",
                Dim
            );
            if (UI.Small(1040, 656, 74, "<"))
                bondPage = Math.Max(0, bondPage - 1);
            Label34(1151, 655, 103, (bondPage + 1) + " / " + pages, Text);
            if (UI.Small(1265, 656, 74, ">"))
                bondPage = Math.Min(pages - 1, bondPage + 1);
        }
    }

    int operationPage,
        firstOperation;
    const int VisibleOperations = 2;

    // IDs are reservation keys, never display indices. Keep new details and actions
    // behind their own callback so scrolling or reordering cannot change what is booked.
    sealed record OperationEntry(
        int Id,
        string Code,
        Func<string> Name,
        Func<string> Subtitle,
        int Accent,
        int Card,
        int Banner,
        UI.OperationBadge Badge,
        Action<Dashboard, OperationEntry, int, int> Draw
    );

    static readonly OperationEntry[] operationEntries =
    [
        new(
            1,
            "INFECTION",
            () => L("重度感染区", "Heavy infection"),
            () => Tx("多图 · 感染者清剿", "Maps / Infected", "Карты / Заражённые"),
            0xb7d880,
            129,
            131,
            UI.OperationBadge.Radiation,
            (ui, entry, day, reserved) => ui.OperationDetails(entry, day, reserved, false)
        ),
        new(
            2,
            "BLACK FOX",
            () => Tx("黑狐猎杀", "Black Fox Hunt", "Охота на лиса"),
            () => Tx("实验室 · 首领猎杀", "Labs / Boss hunt", "Лаборатория / Босс"),
            OpsGold,
            130,
            132,
            UI.OperationBadge.Alert,
            (ui, entry, day, reserved) => ui.OperationDetails(entry, day, reserved, true)
        ),
    ];

    const int OpsMint = 0x84ddcc,
        OpsGold = 0xebc57c,
        OpsLine = 0x37484a;

    static void OpsFrame(int x, int y, int w, int h, int color)
    {
        UI.Fill(x, y, w, 1, color);
        UI.Fill(x, y + h - 1, w, 1, color);
        UI.Fill(x, y, 1, h, color);
        UI.Fill(x + w - 1, y, 1, h, color);
    }

    static void OpsText(
        int x,
        int y,
        int w,
        int h,
        string text,
        int size = 16,
        int color = Text,
        int align = 0
    ) => UI.Label(x, y, w, h, text, size, color, align, true);

    static void OpsPanel(int x, int w, string title, string status, int statusColor = Dim)
    {
        UI.Fill(x, 154, w, 574, 0x101d20, .94f);
        OpsFrame(x, 154, w, 574, OpsLine);
        if (title == "")
            return;
        UI.Fill(x + 1, 155, w - 2, 50, 0xaecad0, .045f);
        UI.Fill(x, 205, w, 1, OpsLine);
        OpsText(x + 18, 155, w - 151, 50, title, 19);
        OpsText(x + w - 134, 155, 116, 50, status, 14, statusColor, 2);
    }

    void ScrollOperations()
    {
        int count = operationEntries.Length;
        int last = count - VisibleOperations;
        if (last <= 0)
        {
            firstOperation = 0;
            return;
        }
        var input = UnityEngine.Event.current;
        bool wheel = input.type == UnityEngine.EventType.ScrollWheel;
        if ((wheel || input.type == UnityEngine.EventType.Repaint) && UI.Hover(45, 206, 308, 337))
        {
            int frame = UnityEngine.Time.frameCount;
            float dy = wheel ? input.delta.y : -UnityEngine.Input.mouseScrollDelta.y;
            if (dy != 0 && wheelFrame != frame)
            {
                firstOperation += Math.Sign(dy);
                wheelFrame = frame;
            }
            if (wheel)
                input.Use();
        }
        // Snap to full cards. Keep the controls outside both hit boxes and the rules below.
        const int track = 304;
        int thumb = Math.Max(18, track * VisibleOperations / count);
        firstOperation = Math.Clamp(firstOperation, 0, last);
        int offset = (track - thumb) * firstOperation / last;
        if (offset > 0 && UI.Hit(342, 218, 11, offset))
            firstOperation--;
        if (offset + thumb < track && UI.Hit(342, 218 + offset + thumb, 11, track - offset - thumb))
            firstOperation++;
        UI.Fill(346, 218, 3, track, OpsLine);
        UI.Fill(346, 218 + (track - thumb) * firstOperation / last, 3, thumb, OpsMint);
    }

    void OperationList(int reserved)
    {
        int count = operationEntries.Length;
        OpsPanel(
            44,
            310,
            Tx("行动列表", "Operations", "Операции"),
            "OPS / " + count.ToString("00")
        );
        ScrollOperations();
        for (int row = 0; row < VisibleOperations && firstOperation + row < count; row++)
        {
            var entry = operationEntries[firstOperation + row];
            bool chosen = operationPage == entry.Id;
            int y = 218 + row * 158,
                accent = entry.Accent;
            bool hot = UI.Hover(57, y, 284, 146);
            UI.OperationArt(entry.Card, entry.Badge, 57, y, 284, 146, true);
            if (hot)
                UI.Fill(57, y, 284, 146, accent, .08f);
            OpsFrame(57, y, 284, 146, chosen || hot ? accent : OpsLine);
            if (chosen)
                UI.Fill(57, y, 4, 146, accent);
            if (reserved == entry.Id)
            {
                UI.Fill(74, y + 16, 100, 28, 0x0b191d, .94f);
                OpsFrame(74, y + 16, 100, 28, 0x43665f);
                OpsText(
                    77,
                    y + 16,
                    94,
                    28,
                    Tx("✓ 已预约", "✓ Queued", "✓ В очереди"),
                    14,
                    OpsMint,
                    1
                );
            }
            else
                OpsText(
                    74,
                    y + 14,
                    136,
                    26,
                    entry.Id.ToString("00") + "   /   " + entry.Code,
                    14,
                    chosen ? accent : Dim
                );
            OpsText(74, y + 52, 134, 41, entry.Name(), 24);
            OpsText(74, y + 95, 134, 30, entry.Subtitle(), 14, 0xc5cdca);
            if (!busy && UI.Hit(57, y, 284, 146))
            {
                operationPage = entry.Id;
                confirm = -1;
            }
        }
        UI.Fill(64, 544, 270, 1, OpsLine);
        UI.Image(97, 64, 564, 23, 23);
        OpsText(96, 557, 235, 36, Tx("组队预约规则", "Squad reservations", "Правила группы"), 17);
        UI.Label(
            64,
            595,
            271,
            53,
            Tx(
                "一次可预约一项行动。房主支付行动费，队员免费跟随。",
                "One reservation at a time. Only the host pays for the operation.",
                "Одна операция. Платит только лидер группы."
            ),
            15,
            Dim,
            0,
            false,
            true
        );
        UI.Label(
            64,
            650,
            271,
            59,
            Tx(
                "每日首次免费，之后每次 15 TC。\n每日 00:00 重置（UTC+8）。",
                "First daily entry free, then 15 TC.\nResets at 00:00 UTC+8.",
                "Первый раз бесплатно, далее 15 TC.\nСброс в 00:00 UTC+8."
            ),
            15,
            Dim,
            0,
            false,
            true
        );
    }

    static void OperationBrief(OperationEntry entry, bool fox)
    {
        OpsPanel(370, 616, "", "");
        int accent = entry.Accent;
        UI.OperationArt(entry.Banner, entry.Badge, 371, 155, 614, 242, false);
        OpsText(
            397,
            174,
            540,
            35,
            "OP. " + entry.Id.ToString("00") + "    /    " + entry.Code,
            16,
            accent
        );
        OpsText(397, 224, 265, 62, entry.Name(), 42);
        OpsText(
            397,
            287,
            267,
            34,
            fox
                ? Tx("普通实验室   /   PMC 战局", "Regular Labs   /   PMC", "Лаборатория   /   ЧВК")
                : Tx(
                    "支持感染的地图   /   PMC 战局",
                    "Supported maps   /   PMC",
                    "Карты с заражением   /   ЧВК"
                ),
            17
        );
        for (int i = 0; i < 3; i++)
            UI.Cut(397 + 13 * i, 365, 10, 9, accent);
        OpsText(
            447,
            350,
            342,
            38,
            fox
                ? Tx("高危  ·  首领猎杀", "High risk  /  Boss hunt", "Высокий риск  /  Босс")
                : Tx(
                    "高危  ·  浓雾  ·  仅感染者",
                    "High risk  /  Fog  /  Infected only",
                    "Высокий риск  /  Туман  /  Заражённые"
                ),
            16,
            accent
        );
        OpsText(790, 350, 168, 38, fox ? "LABS   /   WEDGE" : "PASS XP   /   +50%", 14, Text, 2);
        UI.Fill(370, 397, 616, 1, OpsLine);
        OpsText(395, 407, 308, 48, Tx("小队目标与奖励", "Squad objectives", "Задачи отряда"), 20);
        OpsText(
            703,
            407,
            255,
            48,
            fox
                ? Tx("每人最高 100 TC", "Up to 100 TC each", "До 100 TC каждому")
                : Tx("撤离 +15 TC", "Extract +15 TC", "Выход +15 TC"),
            19,
            OpsGold,
            2
        );
        void Row(int y, int icon, string name, string detail, string amount)
        {
            UI.Image(icon, 396, y + 18, 39, 39);
            OpsText(449, y + 6, 346, 31, name, 18);
            OpsText(449, y + 36, 510, 32, detail, 14, Dim);
            OpsText(798, y + 6, 160, 33, amount, 19, OpsGold, 2);
            UI.Fill(395, y + 76, 565, 1, OpsLine);
        }
        if (fox)
        {
            Row(
                455,
                90,
                Tx("击杀 Wedge", "Eliminate Wedge", "Убить Wedge"),
                Tx(
                    "小队任意一人击杀即可",
                    "Any squad member can secure the kill.",
                    "Засчитывается убийство любым членом отряда."
                ),
                "60 TC"
            );
            Row(
                532,
                97,
                Tx("清除 3 名直属护卫", "Eliminate all 3 guards", "Убить 3 охранников"),
                Tx(
                    "须击杀 Wedge，其他黑狐成员不计入",
                    "Requires Wedge. Other Black Division kills do not count.",
                    "Требуется убить Wedge. Прочие бойцы не учитываются."
                ),
                "+40 TC"
            );
        }
        else
        {
            Row(
                455,
                93,
                Tx("清剿感染者", "Eliminate infected", "Убить заражённых"),
                Tx(
                    "单人每只 4 TC，小队每人每只 2 TC",
                    "4 TC per kill solo, 2 TC each in a squad.",
                    "4 TC за убийство в одиночку, 2 TC каждому в группе."
                ),
                Tx("上限 120 TC", "Cap 120 TC", "До 120 TC")
            );
            Row(
                532,
                95,
                Tx("完成清剿目标", "Full sweep", "Зачистка"),
                Tx(
                    "单人 30 只或小队 60 只，另获 Twitch 普通箱、稀有箱各一件",
                    "30 solo or 60 in a squad, plus common and rare Twitch crates.",
                    "30 в одиночку или 60 группой и два ящика Twitch."
                ),
                "1,500 XP"
            );
        }
        UI.Fill(395, 625, 565, 78, OpsMint, .055f);
        UI.Fill(395, 625, 2, 78, OpsMint);
        OpsText(
            410,
            633,
            535,
            30,
            fox
                ? Tx(
                    "撤离和阵亡队员均可获得小队奖励，中途退出不计。",
                    "Extracted and killed members earn rewards. Leavers do not.",
                    "Награды за выход или гибель. Покинувшим рейд не платят."
                )
                : Tx(
                    "阵亡时击杀奖励减半，成功撤离额外获得 15 TC。",
                    "Half kill rewards on death. Extract for another 15 TC.",
                    "При гибели половина награды. Выход даёт ещё 15 TC."
                ),
            15,
            0xc1ccc9
        );
        OpsText(
            410,
            664,
            535,
            30,
            fox
                ? Tx(
                    "仅普通实验室消耗预约，其他地图保留。",
                    "Only regular Labs consumes this reservation.",
                    "Бронь действует только в обычной Лаборатории."
                )
                : Tx(
                    "工厂、实验室和不支持感染的地图保留预约。",
                    "Factory, Labs and unsupported maps keep your reservation.",
                    "Завод, Лаборатория и карты без заражения сохраняют бронь."
                ),
            15,
            0xc1ccc9
        );
    }

    bool OperationFlag(string key) =>
        data.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.True;

    void Operations()
    {
        int day = data.GetProperty("day").GetInt32();
        bool live = SeasonClock.Active(data, day);
        int reserved =
            live && s.TryGetProperty("OpDay", out var d) && d.GetInt32() == day
                ? (
                    s.TryGetProperty("OpChoice", out var choice) && choice.GetInt32() > 0
                        ? choice.GetInt32()
                        : 1
                )
                : 0;
        if (operationPage == 0)
        {
            int initial =
                reserved != 0 ? reserved
                : OperationFlag("operation") || !OperationFlag("foxAvailable") ? 1
                : 2;
            int index = Array.FindIndex(operationEntries, entry => entry.Id == initial);
            operationPage = operationEntries[Math.Max(0, index)].Id;
            firstOperation = Math.Max(0, index + 1 - VisibleOperations);
        }
        OperationList(reserved);
        foreach (var entry in operationEntries)
            if (entry.Id == operationPage)
            {
                entry.Draw(this, entry, day, reserved);
                return;
            }
    }

    void OperationDetails(OperationEntry entry, int day, int reserved, bool fox)
    {
        bool live = SeasonClock.Active(data, day);
        bool queued = reserved == entry.Id,
            blocked = reserved != 0 && !queued;
        OperationBrief(entry, fox);
        bool enabled = OperationFlag(fox ? "foxOperation" : "operation");
        int fee = s.TryGetProperty("OpFreeDay", out var free) && free.GetInt32() == day ? 15 : 0;
        bool paid =
            s.TryGetProperty(fox ? "FoxUavQueued" : "UavQueued", out var q)
            && q.ValueKind == JsonValueKind.True;
        int cost = fox ? 10 : 5,
            supportConfirm = fox ? 37 : 36;
        int total = fee + (paid ? cost : 0);
        bool ready =
            live
            && OperationFlag(fox ? "foxAvailable" : "uavAvailable")
            && balance >= cost + (reserved != 0 ? fee : 0);
        bool canBook = live && enabled && !blocked && balance >= fee;
        OpsPanel(
            1002,
            394,
            Tx("行动预约", "Reservation", "Бронирование"),
            queued ? Tx("已预约", "Queued", "В очереди")
                : blocked ? Tx("另有预约", "Other queued", "Занято")
                : !enabled ? L("不可用", "Unavailable")
                : Tx("未预约", "Not queued", "Свободно"),
            OpsMint
        );
        UI.Image(89, 1022, 220, 36, 36);
        OpsText(1069, 217, 299, 42, Tx("个人 UAV 支援", "Personal UAV", "Личный БПЛА"), 18);
        OpsText(
            1022,
            259,
            354,
            34,
            fox
                ? Tx(
                    "仅标记 Wedge、直属护卫和其他黑狐成员。",
                    "Only Wedge, guards and Black Division.",
                    "Только Wedge, охрана и Black Division."
                )
                : Tx(
                    "仅标记感染者，侦查手的全目标扫描独立生效。",
                    "Infected only. Recon scans all AI separately.",
                    "Только заражённые. Разведка работает отдельно."
                ),
            14,
            Dim
        );
        UI.Fill(1022, 300, 354, 110, 0x060e12, .4f);
        UI.Fill(1022, 300, 354, 1, OpsLine);
        UI.Fill(1022, 410, 354, 1, OpsLine);
        void Mode(int y, string name, string timing, int color = Text)
        {
            OpsText(1033, y, 147, 35, name, 15, color);
            OpsText(1181, y, 184, 35, timing, 15, color, 2);
        }
        string Timing(int duration, int interval) =>
            Tx(
                $"每 {interval} 秒标记 {duration} 秒",
                $"{duration}s every {interval}s",
                $"{duration} с каждые {interval} с"
            );
        if (fox)
        {
            Mode(302, Tx("基础 · 免费", "Free", "Бесплатно"), Timing(5, 30));
            Mode(338, Tx("强化", "Enhanced", "Усиление"), Timing(7, 15));
            Mode(374, Tx("侦查手 · 强化", "Recon +", "Разведчик +"), Timing(8, 12), OpsMint);
        }
        else
        {
            Mode(
                302,
                Tx("扫描间隔", "Interval", "Интервал"),
                Tx("每 30 秒", "Every 30s", "Каждые 30 с")
            );
            Mode(
                338,
                Tx("普通", "Base", "Обычный"),
                Tx("100 米 / 2.5 秒", "100 m / 2.5 s", "100 м / 2,5 с")
            );
            Mode(
                374,
                Tx("侦查手", "Recon", "Разведчик"),
                Tx("125 米 / 3.5 秒", "125 m / 3.5 s", "125 м / 3,5 с"),
                OpsMint
            );
        }
        bool hot = !busy && (paid || ready) && UI.Hover(1022, 424, 354, 43);
        UI.Fill(1022, 424, 354, 43, OpsMint, hot ? .18f : .05f);
        OpsFrame(1022, 424, 354, 43, hot ? OpsMint : 0x517873);
        string supportLabel =
            paid ? Tx("已预约  /  取消付费支援", "Cancel paid support", "Отменить поддержку")
            : !ready
                ? Tx(
                    "支援不可用或余额不足",
                    "Unavailable or insufficient TC",
                    "Недоступно или мало TC"
                )
            : (
                confirm == supportConfirm ? Tx("确认预约 UAV", "Confirm UAV", "Подтвердить БПЛА")
                : fox ? Tx("预约强化 UAV", "Queue enhanced UAV", "Усилить БПЛА")
                : Tx("预约感染区 UAV", "Queue infected UAV", "БПЛА для заражённых")
            )
                + "   +"
                + cost
                + " TC";
        OpsText(1030, 424, 338, 43, supportLabel, 16, paid || ready ? OpsMint : Dim, 1);
        if (hot && UI.Hit(1022, 424, 354, 43))
        {
            if (!paid && confirm != supportConfirm)
            {
                confirm = supportConfirm;
                return;
            }
            confirm = -1;
            send(fox ? "foxUav" : "uav", paid ? 0 : 1, cost, 0);
            return;
        }
        UI.Fill(1022, 484, 354, 1, OpsLine);
        void Price(int y, string name, string value, int size = 15, int color = Text)
        {
            OpsText(1022, y, 220, 32, name, size);
            OpsText(1244, y, 132, 32, value, size, color, 2);
        }
        Price(
            493,
            fee == 0
                ? Tx("行动费 · 今日首次", "First entry today", "Первый вход")
                : Tx("行动费 · 房主支付", "Entry · Host only", "Вход · Лидер"),
            fee == 0 ? Tx("免费", "Free", "Бесплатно") : fee + " TC"
        );
        Price(
            524,
            Tx("个人 UAV", "Personal UAV", "Личный БПЛА"),
            paid ? cost + " TC"
                : fox ? Tx("基础免费", "Free", "Бесплатно")
                : Tx("未预约", "Not queued", "Не заказан")
        );
        Price(
            561,
            Tx("预计入局扣费", "Estimated entry", "Итого"),
            blocked || !enabled && !queued ? "—" : total + " TC",
            19,
            OpsGold
        );
        string label =
            queued ? L("取消预约", "Cancel operation")
            : blocked
                ? Tx(
                    "请先取消另一项行动",
                    "Cancel the other operation first",
                    "Отмените другую операцию"
                )
            : !enabled ? L("服务器未开放", "Disabled")
            : !canBook ? L("余额不足或赛季未开放", "Insufficient TC or inactive season")
            : fee > 0 && confirm == 28 ? L("确认预约    15 TC", "Confirm    15 TC")
            : Tx("预约", "Queue ", "Заказать ") + entry.Name() + "   ›";
        ActionButton(
            1022,
            607,
            354,
            label,
            queued || canBook,
            () =>
            {
                if (!queued && fee > 0 && confirm != 28)
                {
                    confirm = 28;
                    return;
                }
                confirm = -1;
                send("operation", queued ? 0 : entry.Id, fee, EventHud.UsesFika ? 1 : 0);
            },
            queued ? OpsMint : OpsGold
        );
        OpsText(
            1015,
            658,
            368,
            29,
            paid && balance < total
                    ? Tx(
                        "余额不足时自动取消付费支援",
                        "Low balance cancels paid support",
                        "Без средств поддержка отменяется"
                    )
                : paid
                    ? Tx(
                        "付费支援独立预约，取消行动后仍保留",
                        "Paid support stays if you cancel the operation.",
                        "Отмена операции сохраняет поддержку."
                    )
                : Tx(
                    "进入对应战局时扣费，可提前取消",
                    "Charged at raid creation. Cancel before start.",
                    "Оплата при создании рейда."
                ),
            14,
            Dim,
            1
        );
        OpsText(
            1015,
            685,
            368,
            28,
            EventHud.UsesFika
                ? L(
                    "Fika 需同步房间，未同步时保留预约。",
                    "Fika requires a synced lobby. Otherwise kept."
                )
                : Tx(
                    "侦查手独立扫描 · 每 60 秒探测 50 米内敌对 AI",
                    "Recon · All hostile AI within 50 m every 60s",
                    "Разведчик · Враги в 50 м каждые 60 с"
                ),
            13,
            OpsMint,
            1
        );
    }

    void ActionButton(
        int x,
        int y,
        int w,
        string label,
        bool allowed,
        Action click,
        int color = Gold
    )
    {
        bool hot = UI.Hover(x, y, w, 46) && allowed && !busy;
        UI.Cut(
            x,
            y,
            w,
            46,
            !allowed || busy ? 0x2b3438
                : hot ? Text
                : color
        );
        UI.Label(x + 10, y, w - 20, 46, label, 17, !allowed || busy ? Dim : Ink, 1, true);
        if (UI.Hit(x, y, w, 46) && allowed && !busy)
            click();
    }

    public void Paint(
        JsonElement json,
        string status,
        bool waiting,
        Action<string, int, int, int> call,
        Action close
    )
    {
        UI.PassTypography = true;
        try
        {
            PaintDashboard(json, status, waiting, call, close);
        }
        finally
        {
            UI.PassTypography = false;
        }
    }

    void PaintDashboard(
        JsonElement json,
        string status,
        bool waiting,
        Action<string, int, int, int> call,
        Action close
    )
    {
        data = json;
        send = call;
        busy = waiting;

        UI.Image(106 + UI.SeasonSlot, 0, 0, 1440, 810);
        UI.Fill(0, 0, 1440, 810, 0x080d11, .42f);
        UI.Fill(0, 0, 1440, 87, 0x0c1216, .87f);
        UI.Fill(44, 86, 1352, 1, Edge);
        UI.Fill(44, 95, 1352, 52, 0x11191c, .82f);
        UI.Fill(44, 95, 3, 52, Sea);
        UI.Fill(0, 745, 1440, 65, 0x090e11, .87f);
        UI.Fill(44, 745, 1352, 1, Edge);
        UI.Wordmark(43, 14, 190, 35);
        UI.Label(46, 46, 206, 30, CycleUI.Code + "   /   " + CycleUI.Title, 14, Sea, 0, true);
        string[] tabs =
        [
            "通行证",
            "商店",
            "段位",
            "任务",
            "词条",
            L("战役", "Campaign"),
            L("档案", "Dossier"),
            L("委托", "Orders"),
            L("特殊行动", "Special Ops"),
        ];
        bool showOps =
            json.ValueKind == JsonValueKind.Object
            && (
                json.TryGetProperty("operation", out var opEnabled)
                    && opEnabled.ValueKind == JsonValueKind.True
                || json.TryGetProperty("foxAvailable", out var foxAccess)
                    && foxAccess.ValueKind == JsonValueKind.True
                || json.TryGetProperty("uavAvailable", out var support)
                    && support.ValueKind == JsonValueKind.True
            );
        if (!showOps && tab == 8)
        {
            tab = 0;
            Reset();
        }
        const int navTop = 0,
            navHeight = 86,
            navWidth = 108;
        for (int i = 0; i < (showOps ? tabs.Length : tabs.Length - 1); i++)
        {
            int x = 264 + i * 111;
            bool hot = UI.Hover(x, navTop, navWidth, navHeight);
            if (tab == i || hot)
                UI.Fill(
                    x,
                    navTop,
                    navWidth,
                    navHeight,
                    tab == i ? Sea : Text,
                    tab == i ? .055f : .09f
                );
            if (tab == i)
                UI.Fill(x + 9, navTop + navHeight - 3, navWidth - 18, 3, Sea);
            UI.NavLabel(x, tabs[i], tab == i, hot);
            if (UI.Hit(x, navTop, navWidth, navHeight))
            {
                Inspect.Close();
                tab = i;
                Reset();
            }
        }
        UI.Label(
            1280,
            30,
            112,
            36,
            "返回",
            23,
            UI.Hover(1280, navTop, 112, navHeight) ? Sea : Text,
            2
        );
        if (UI.Hit(1280, navTop, 112, navHeight))
        {
            close();
            return;
        }
        UI.Label(44, 746, 90, 36, "中 / EN / RU", 13, Dim);
        if (UI.Hit(44, 746, 90, 36))
            Language.Toggle();
        UI.Label(150, 746, 96, 36, "刷新", 16, UI.Hover(150, 746, 96, 36) ? Sea : Dim);
        if (UI.Hit(150, 746, 96, 36) && !busy)
        {
            Reset();
            send("view", -1, 0, 0);
        }
        if (tab != 6)
        {
            UI.Label(248, 746, 840, 36, status, 15, Dim);
            UI.Label(1115, 746, 277, 36, "Ctrl + F6    网页面板", 15, Sea, 2);
        }
        if (json.ValueKind != JsonValueKind.Object)
        {
            UI.Label(0, 370, 1440, 48, status, 21, Text, 1);
            return;
        }
        s = json.GetProperty("s");
        level = s.GetProperty("Level").GetInt32();
        balance = json.GetProperty("balance").GetInt32();
        elite = s.GetProperty("Elite").GetBoolean();
        if (!located)
        {
            Locate();
            located = true;
        }

        bool has33 = s.TryGetProperty("Summit", out var summit);
        int xp = s.GetProperty("Xp").GetInt32(),
            cap = level == 100 ? (has33 ? 5000 : 2000) : 1000;
        UI.RankIcon(Math.Clamp(s.GetProperty("Rp").GetInt32() / 500, 0, 6), 51, 99, 44);
        Identity(
            s,
            100,
            106,
            189,
            data.TryGetProperty("operatorName", out var player) ? player.GetString() : null,
            true
        );
        UI.Fill(292, 109, 1, 24, Edge);
        UI.Label(310, 104, 32, 35, "LV", 13, Dim);
        Number(338, 112, level, 4, Sea);
        UI.Fill(395, 119, 168, 4, Edge);
        UI.Fill(395, 119, 168 * (xp % cap) / cap, 4, Sea);
        bool Shortcut(int x, int symbol, string caption, bool open, int accent)
        {
            const int y = 102,
                w = 158,
                h = 36;
            bool hot = UI.Hover(x, y, w, h);
            int color = open || hot ? accent : 0x98afb4;
            UI.Fill(
                x,
                y,
                w,
                h,
                open ? Sea
                    : hot ? 0x30383b
                    : 0x1d2528,
                open ? .21f : .93f
            );
            UI.Fill(x, y, w, 1, open ? Sea : Edge);
            UI.Fill(x, y + h - 2, w, 2, open || hot ? Sea : Edge);
            UI.Fill(x + 1, y + 1, 34, 33, 0x081216, .44f);
            UI.Symbol(symbol, x + 6, y + 6, 24, accent);
            UI.Label(x + 39, y, 103, h, caption, 14, open ? accent : Text, 1, true);
            for (int i = 0; i < 5; i++)
                UI.Fill(x + 149 - i, y + 16 + (open ? i : 4 - i), 1 + 2 * i, 1, color);
            return UI.Hit(x, y, w, h);
        }
        if (has33 && level == 100)
        {
            if (
                Shortcut(
                    574,
                    125,
                    Tx("巅峰 ", "Summit ", "Вершина ") + summit.GetInt32(),
                    summitOpen,
                    Gold
                )
            )
            {
                Inspect.Close();
                foxPage = -1;
                summitOpen = !summitOpen;
                calendarOpen = false;
                summitChoice = -1;
            }
        }
        else
            UI.Label(574, 103, 158, 36, (xp % cap) + " / " + cap + " XP", 14, Dim);
        int step = balance > 999999 ? 3 : 4,
            bx = 1354 - balance.ToString().Length * 4 * step;
        int sep = Math.Min(1218, bx - 64);
        UI.Label(
            1074,
            103,
            sep - 1081,
            36,
            SeasonClock.Limit(data) == 0
                ? Language.Russian
                    ? "Без срока"
                    : L("固定赛季", "Fixed season")
                : L("赛季剩余  ", "Remaining  ")
                    + Math.Max(0, SeasonClock.Limit(data) - data.GetProperty("day").GetInt32())
                    + (
                        Language.Russian
                            ? " дн."
                            : L(
                                " 天",
                                data.GetProperty("day").GetInt32() == SeasonClock.Limit(data) - 1
                                    ? " day"
                                    : " days"
                            )
                    ),
            14,
            Dim,
            2,
            true
        );
        UI.Fill(sep, 108, 1, 27, Edge);
        Inspect.Icon(22, 3, bx - 43, 104, 35, 35);
        Number(bx, 121 - 5 * step / 2, balance, step, Gold);
        UI.Label(1358, 103, 40, 36, "TC", 16, Gold);
        if (data.TryGetProperty("cards", out var offer34))
        {
            string deck =
                Tx("战局卡牌", "Raid cards", "Карты")
                + (s.GetProperty("NextCard").GetInt32() > 0 ? "  ✓" : "");
            if (Shortcut(906, 126, deck, foxPage >= 0, 0xbda6e8))
            {
                Inspect.Close();
                warningCard = 0;
                foxPage = foxPage < 0 ? 0 : -1;
                calendarOpen = summitOpen = false;
            }
        }
        if (data.TryGetProperty("seasonEvents", out var effects) && effects.GetArrayLength() > 0)
        {
            string label = Language.Russian ? "События" : L("全服事件", "Global events");
            if (Shortcut(740, 124, label, calendarOpen, Sea))
                calendarOpen = !calendarOpen;
            if (calendarOpen)
            {
                foxPage = -1;
                summitOpen = false;
                void Caption(int x, int y, int w, string str, int size, int col) =>
                    UI.Label(x, y, w, 38, str, size, col);
                Board(44, 160, 1352, 565);
                Caption(
                    82,
                    184,
                    805,
                    CycleUI.Code + "   /   " + CycleUI.Title + "      ·      " + label,
                    25,
                    Text
                );
                if (data.TryGetProperty("eventRefresh", out var resetAt))
                {
                    var left = TimeSpan.FromSeconds(
                        Math.Max(0, resetAt.GetInt64() - DateTimeOffset.UtcNow.ToUnixTimeSeconds())
                    );
                    UI.Label(
                        895,
                        184,
                        453,
                        38,
                        Tx("每周刷新", "Weekly reset", "Еженедельное обновление")
                            + "  /  "
                            + left.ToString(@"d\.hh\:mm\:ss"),
                        16,
                        Sea,
                        2,
                        true
                    );
                }
                int row = 0;
                foreach (var f in effects.EnumerateArray())
                {
                    int yy = 254 + row * 86;
                    int tier = f.GetProperty("tier").GetInt32();
                    UI.Fill(78, yy, 1278, 74, 0x19282d);
                    UI.Fill(
                        78,
                        yy,
                        4,
                        74,
                        tier == 2 ? Gold
                            : tier == 1 ? Sea
                            : Dim
                    );
                    int hue =
                        tier == 2 ? Gold
                        : tier == 1 ? Sea
                        : 0xadc1c5;
                    UI.Fill(93, yy + 9, 56, 56, 0x0f1c20);
                    UI.Symbol(
                        f.TryGetProperty("id", out var evId) ? 100 + evId.GetInt32() : 100,
                        99,
                        yy + 15,
                        44,
                        hue
                    );
                    for (int d = 0; d <= tier; d++)
                        UI.Fill(171 + 14 * d, yy + 56, 10, 2, hue);
                    Caption(
                        170,
                        yy + 11,
                        148,
                        (
                            row == 0
                                ? (Language.Russian ? "Основное" : L("主要事件", "Primary"))
                                : (Language.Russian ? "Доп." : L("次要事件", "Secondary"))
                        ),
                        17,
                        row == 0 ? Gold : Dim
                    );
                    Caption(
                        322,
                        yy + 16,
                        1010,
                        f.GetProperty(
                                Language.Russian ? "ru"
                                : Language.English ? "en"
                                : "zh"
                            )
                            .GetString(),
                        20,
                        Text
                    );
                    row++;
                }
                Caption(
                    82,
                    533,
                    1100,
                    Language.Russian ? "Архив сезонов" : L("往季档案", "Season history"),
                    17,
                    Sea
                );
                int y = 575;
                foreach (var rec in s.GetProperty("History").EnumerateArray().Reverse().Take(3))
                {
                    int peak33 = Math.Max(0, rec.GetProperty("Xp").GetInt32() - 100000) / 5000;
                    if (peak33 >= 100)
                        SummitBadge(1310, y);
                    Caption(
                        82,
                        y,
                        1210,
                        CycleUI.Name(rec.GetProperty("Index").GetInt32())
                            + "     /     "
                            + rec.GetProperty("Xp")
                            + " XP   "
                            + Tx("巅峰 ", "Summit ", "Вершина ")
                            + peak33
                            + "    "
                            + rec.GetProperty("Rp")
                            + " RP      "
                            + rec.GetProperty("Wins")
                            + " / "
                            + rec.GetProperty("Raids")
                            + L(" 撤离", " extracts"),
                        16,
                        Dim
                    );
                    y += 40;
                }
                return;
            }
        }
        if (summitOpen && has33 && level == 100)
        {
            SummitPanel(summit.GetInt32(), xp);
            return;
        }
        if (foxPage >= 0 && offer34.ValueKind == JsonValueKind.Array)
        {
            Fox34(offer34);
            return;
        }
        if (tab == 8)
        {
            Operations();
            return;
        }
        if (tab == 7)
        {
            if (data.TryGetProperty("economy", out var eco))
                Desk(eco);
            else
                UI.Label(50, 240, 900, 50, "Server 0.19.0 required", 23, Gold);
            return;
        }
        if (data.TryGetProperty("campaign", out var campaign))
        {
            if (tab == 5)
            {
                Campaign(campaign);
                return;
            }
            if (tab == 6)
            {
                Archive(campaign, status);
                return;
            }
        }
        else if (tab > 4)
        {
            UI.Label(48, 200, 900, 52, "Server 0.18.0 required", 24, Gold);
            return;
        }
        if (tab >= 2)
        {
            if (tab == 2)
                Rank();
            else if (tab == 3)
                Tasks();
            else
                Perks();
            return;
        }
        if (tab == 1)
        {
            Shop();
            return;
        }
        UI.Fill(46, 156, 842, 576, Ink, .72f);
        UI.Fill(904, 156, 490, 576, Ink, .72f);
        Pass();
    }

    static readonly string[] cn =
    [
        "归来者",
        "清道夫",
        "猎头者",
        "感染终结者",
        "不死之人",
        "协同先锋",
        "远行者",
        "先遣队员",
        "破围者",
        "战役骨干",
        "封锁线传奇",
        "涅槃者",
        "轮回老兵",
        "不朽传奇",
        "疫区幸存者",
        "清道夫·零号",
        "末日行者",
        "最后的生还者",
        "星火先驱",
        "永夜之冠",
        "登峰者",
        "我没有开挂",
        "生化危机",
        "工厂原住民",
        "这把不算",
        "跑路大神",
        "血盟",
        "余烬不灭",
        "极夜猎手",
        "终局裁决",
    ];
    static readonly string[] en =
    [
        "Returnee",
        "Scavenger",
        "Head Hunter",
        "Containment",
        "Unbroken",
        "Vanguard",
        "Pathfinder",
        "Point Man",
        "Breaker",
        "Veteran",
        "Blockade Ace",
        "Reborn",
        "Old Guard",
        "Immortal",
        "Survivor",
        "Cleaner Zero",
        "Doomwalker",
        "Last Alive",
        "Starforged",
        "Night Crown",
        "Ascendant",
        "Deadeye",
        "Biohazard",
        "Factory Local",
        "Do-over",
        "Pacifist",
        "Blood Pact",
        "Unburnt",
        "Night Stalker",
        "Final Verdict",
    ];
    static readonly int[] hue =
    [
        0x87e6c4,
        0xf2c477,
        0xff9481,
        0xbbea70,
        0xc8a4ff,
        0x80caff,
        0x7be2f1,
        0xffabda,
        0x90f7d8,
        0xffcf77,
        0xff98ab,
        0xff9340,
        0x97b5ff,
        0xffdf62,
        0x81e59a,
        0xc8a1ff,
        0xffb65d,
        0xff7373,
        0xffdb84,
        0xcbbcff,
        0xffcb72,
        0x9ee8ff,
        0xa7ee72,
        0xe5b18f,
        0xf2a0ae,
        0x97efcd,
        0xffc86a,
    ];
    static readonly int[] endHue =
    [
        0x32878b,
        0xac6825,
        0xd83235,
        0x45aa56,
        0x8852ec,
        0x416eee,
        0x398ba6,
        0xb03884,
        0x176d67,
        0xb26315,
        0x9e2239,
        0xca3224,
        0x5644ba,
        0xc18a1a,
        0x287846,
        0x7440c3,
        0xc45314,
        0xa41632,
        0xb95c20,
        0x7150db,
        0xb95829,
        0x368ebb,
        0x648927,
        0x994020,
        0x9e2647,
        0x248571,
        0xc24a32,
    ];
    static int badgeStyle;
    bool showcase;

    static int Scene(int i) =>
        i switch
        {
            19 => 0,
            10 => 1,
            20 => 2,
            17 => 3,
            27 => 4,
            28 => 5,
            29 => 6,
            18 => 7,
            _ => -1,
        };

    static readonly int[] legendIds = [10, 27, 28, 29];
    static readonly int[] sceneTint =
    [
        0xe9cfff,
        0xffb467,
        0xaaebff,
        0xddfc8a,
        0xffba57,
        0x79ffe0,
        0xd7eeff,
        0xffbd71,
    ];

    static string TitleName(int i) =>
        i switch
        {
            27 => Tx("余烬不灭", "Unburnt", "Неугасимый"),
            28 => Tx("极夜猎手", "Night Stalker", "Ночной охотник"),
            29 => Tx("终局裁决", "Final Verdict", "Приговор"),
            >= 21 and <= 26 => Secret34(i - 21),
            _ => Language.Local((Language.English ? en : cn)[i]),
        };

    static int TitleArt(int i) =>
        i == 18 ? 105
        : Scene(i) >= 0 ? 65 + 7 * badgeStyle + Scene(i)
        : i switch
        {
            14 => 22,
            15 => 25,
            16 => 32,
            17 => 26,
            18 => 32,
            19 => 35,
            20 => 32,
            21 => 24,
            22 => 25,
            23 => 28,
            24 => 26,
            25 => 22,
            26 => 35,
            _ => 22 + i,
        };

    static int TabOf(int i) =>
        i < 11 ? 0
        : i < 14 ? 1
        : 2;

    static void Tag(int i, int x, int y, int w)
    {
        int scene = Scene(i);
        if (scene >= 0)
        {
            UI.Image(scene == 7 ? 104 : 58 + scene, x, y, w, 30);
            UI.Fill(x, y, w, 30, 0x050b10, .49f);
            UI.Label(x + 3, y, w - 6, 30, TitleName(i), 14, Text, 1, true);
            return;
        }
        UI.Band(i, x, y, w, hue[i], endHue[i]);
        UI.Fill(x, y, 2, 30, hue[i]);
        string title = i >= 21 ? Secret34(i - 21) : Language.Local((Language.English ? en : cn)[i]);
        int size = Math.Clamp(
            (int)((w - 12) / (title.Length * (Language.English ? .64 : 1.08))),
            11,
            15
        );
        UI.Label(x + 4, y, w - 8, 30, title, size, hue[i], 1);
    }

    static void Identity(JsonElement row, int x, int y, int w, string name, bool compact = false)
    {
        if (
            row.TryGetProperty("Title", out var t)
            && t.TryGetInt32(out var i)
            && i >= 0
            && i < cn.Length
        )
        {
            int tw = compact ? 106 : 116;
            Tag(i, x, y, tw);
            x += tw + 8;
            w -= tw + 8;
        }
        if (string.IsNullOrWhiteSpace(name))
            return;
        double units = 0;
        foreach (char ch in name)
            units += ch > 127 ? 1.04 : .75;
        int size = Math.Clamp((int)((w - 10) / units), 11, 17);
        if (units * size > w - 10)
            name = name.Substring(0, Math.Min(name.Length, Math.Max(1, (w - 20) / 12))) + "…";
        UI.Label(x, y, w, 30, name, size, Text);
    }

    internal static string Honor(JsonElement state) =>
        state.ValueKind == JsonValueKind.Object
        && state.TryGetProperty("Title", out var v)
        && v.GetInt32() is >= 0 and < 30
            ? TitleName(v.GetInt32())
            : "";

    int viewed;

    void Board(int x, int y, int w, int h)
    {
        UI.Fill(x, y, w, h, Ink, .84f);
        UI.Fill(x, y, w, 1, Edge);
        UI.Fill(x, y + h - 1, w, 1, Edge);
        UI.Fill(x, y, 1, h, Edge);
        UI.Fill(x + w - 1, y, 1, h, Edge);
    }

    void LineText(int x, int y, int w, string v, int color, int size = 15, int align = 0) =>
        UI.Label(x, y - 15, w, 30, v, size, color, align);

    void Meter(int x, int y, int w, int n, int g, int c)
    {
        UI.Fill(x, y, w, 4, Edge);
        if (g > 0 && n > 0)
            UI.Fill(x, y, w * Math.Min(n, g) / g, 4, c);
    }

    void Campaign(JsonElement c)
    {
        bool cycles = c.TryGetProperty("completed", out var completed);
        int currentRound = cycles ? completed.GetInt32() + 1 : 1;
        if (viewed >= currentRound)
            viewed = 0;
        int round = viewed == 0 ? currentRound : viewed;
        string[] names = Language.English
            ? ["Breakthrough", "Reclaim", "Threat removal", "Containment", "First light"]
            : ["突破封锁", "夺回要地", "清除威胁", "感染控制", "最后的曙光"];
        string[] goals = Language.English
            ? ["Scav kills", "Extractions", "Boss kills", "Infected kills", "Objectives"]
            : ["击杀 Scav", "成功撤离", "击杀首领", "消灭感染者", "完成事件目标"];
        int Progress(int i) =>
            (int)
                Math.Clamp(
                    c.GetProperty("total")[i].GetInt32() - Cycle.Before(round, i),
                    0L,
                    (long)Cycle.Goal(round, i)
                );
        int chapter = 0;
        while (chapter < 5 && Progress(chapter) == Cycle.Goal(round, chapter))
            chapter++;
        bool open = chapter == 5;
        int focus = Math.Min(chapter, 4);
        LineText(44, 180, 460, L("全服战役", "Server campaign"), Text, 23);
        LineText(
            700,
            180,
            696,
            L("已完成  ", "Rounds cleared  ")
                + (currentRound - 1)
                + L("  轮     /     参战人数  ", "     /     Players  ")
                + c.GetProperty("players").GetInt32(),
            Sea,
            16,
            2
        );
        UI.Image(42, 44, 217, 1352, 168);
        UI.Fill(44, 217, 4, 168, Sea);
        LineText(
            73,
            251,
            650,
            L("第 ", "Round ")
                + round
                + L(" 轮   /   ", "   /   ")
                + (
                    open
                        ? L("已完成", "Cleared")
                        : L("第 ", "Chapter ") + (focus + 1) + L(" 章", "")
                ),
            Sea,
            17
        );
        LineText(
            72,
            296,
            730,
            open ? L("全章达标", "All chapters complete") : names[focus],
            Text,
            28
        );
        int goalNow = Cycle.Goal(round, focus);
        LineText(73, 352, 230, goals[focus] + "   " + Progress(focus) + " / " + goalNow, Text, 16);
        Meter(310, 350, 320, Progress(focus), goalNow, open ? Sea : Gold);
        if (UI.Small(958, 238, 46, "<") && round > 1)
            viewed = round - 1;
        LineText(1006, 256, 86, round + " / " + currentRound, Text, 15, 1);
        if (UI.Small(1094, 238, 46, ">") && round < currentRound)
            viewed = round + 1;
        if (UI.Small(1146, 238, 102, L("当前轮", "Current")))
            viewed = 0;
        if (UI.Small(1254, 238, 125, L("查找未领", "Unclaimed")))
        {
            var keys = s.GetProperty("Receipts")
                .EnumerateArray()
                .Select(v => v.GetString())
                .ToHashSet();
            viewed = 0;
            for (int r = 1; r < currentRound; r++)
                if (Enumerable.Range(0, 6).Any(k => !keys.Contains(Cycle.Key(r, k))))
                {
                    viewed = r;
                    break;
                }
        }
        Board(44, 399, 986, 329);
        Board(1045, 399, 351, 329);
        LineText(68, 425, 190, L("战役章节", "Chapter"), Dim);
        LineText(277, 425, 240, L("全服进度", "Server progress"), Dim);
        LineText(578, 425, 150, L("赛季贡献", "Contribution"), Dim, 14, 1);
        LineText(742, 425, 146, L("章节奖励", "Reward"), Dim);
        LineText(897, 425, 119, L("状态", "Status"), Dim, 15, 1);
        for (int i = 0; i < 5; i++)
        {
            int y = 474 + i * 55,
                goal = Cycle.Goal(round, i),
                tc = Cycle.Reward(round, i),
                n = Progress(i);
            bool got = Got(Cycle.Key(round, i)),
                ready = i < chapter;
            int tint =
                ready ? Sea
                : i == chapter ? Gold
                : Dim;
            UI.Fill(45, y - 25, 984, 50, ready ? 0x1d3234 : 0x16242a);
            if (i == chapter)
            {
                UI.Fill(45, y - 27, 984, 54, Gold, .08f);
                UI.Fill(45, y - 27, 3, 54, Gold);
            }
            UI.Fill(60, y - 27, 952, 1, Edge);
            UI.Image(
                i switch
                {
                    0 => 90,
                    1 => 91,
                    2 => 92,
                    3 => 93,
                    _ => 94,
                },
                64,
                y - 16,
                32,
                32
            );
            LineText(104, y, 170, names[i], tint, 16);
            LineText(277, y - 7, 155, goals[i], Text, 14);
            LineText(431, y - 7, 129, n + " / " + goal, tint, 14, 2);
            Meter(277, y + 12, 283, n, goal, tint);
            LineText(
                578,
                y,
                150,
                s.GetProperty("Contribution")[i].GetInt32().ToString(),
                tint,
                15,
                1
            );
            UI.Label(
                742,
                y - 24,
                150,
                48,
                tc > 0 ? tc + " TC" : (Language.English ? Market.En : Market.Zh)[i == 1 ? 0 : 2],
                14,
                Gold
            );
            if (ready && !got)
                ActionButton(
                    897,
                    y - 23,
                    119,
                    L("领取", "Claim"),
                    data.GetProperty("played").GetBoolean(),
                    () => send("chapter", i, round, 0),
                    Sea
                );
            else
                LineText(
                    897,
                    y,
                    119,
                    got ? L("已领取", "Claimed")
                        : i == chapter ? L("进行中", "In progress")
                        : L("待开放", "Locked"),
                    tint,
                    14,
                    1
                );
        }
        bool box = Got(Cycle.Key(round, 5));
        LineText(1065, 429, 247, L("本轮奖励", "Round reward"), Text, 17);
        LineText(1310, 429, 66, chapter + " / 5", Sea, 16, 2);
        Inspect.Icon(17, 4, 1088, 452, 265, 144);
        LineText(1060, 613, 321, L("特等物资箱  × 1", "Epic supplies × 1"), Gold, 17, 1);
        UI.Label(
            1058,
            631,
            325,
            37,
            L(
                "全章达标自动换轮 · 完成一局 PMC 可补领",
                "Auto-advances. Play a PMC raid to claim past rewards."
            ),
            13,
            Dim,
            1
        );
        if (cycles)
            ActionButton(
                1065,
                670,
                311,
                box ? L("本轮物资箱已领", "Crate claimed")
                    : open ? L("领取本轮特等物资箱", "Claim epic supplies")
                    : L("完成全部章节后领取", "Finish all chapters"),
                open && !box && data.GetProperty("played").GetBoolean(),
                () => send("chapter", 5, round, 0)
            );
    }

    int batch,
        quotedWeek,
        quotedRevision,
        orderId = -1;

    void Desk(JsonElement e)
    {
        int N(JsonElement obj, string k) => obj.GetProperty(k).GetInt32();
        string Name(JsonElement v) => v.GetProperty(Language.English ? "En" : "Zh").GetString();
        int week = N(s, "Week"),
            revision = N(s, "Revision");
        if (week != quotedWeek || revision != quotedRevision)
            confirm = -1;
        LineText(44, 180, 420, L("委托中心", "Orders"), Text, 23);
        LineText(
            635,
            180,
            761,
            L("每周回收额度已占用    ", "Weekly payout reserved    ")
                + N(e, "reserved")
                + " / 100 TC",
            Sea,
            16,
            2
        );
        Board(44, 217, 291, 511);
        Board(349, 217, 599, 511);
        Board(962, 217, 434, 511);
        UI.Image(43, 45, 218, 289, 137);
        LineText(64, 248, 260, L("战局薪酬", "Daily raid pay"), Text, 18);
        int wage = N(e, "wage"),
            cap = 50 + 5 * Boost26;
        Number(65, 289, wage, 6, Sea);
        LineText(150, 305, 166, "/ " + cap + " TC", Text, 18);
        Meter(64, 336, 250, wage, cap, Sea);
        LineText(64, 383, 253, L("单局基础上限   15 TC", "Base cap   15 TC / raid"), Dim);
        LineText(64, 412, 253, L("风险加成  +", "Risk  +") + N(e, "risk") + "%", Dim);
        UI.Label(
            64,
            424,
            252,
            43,
            L("阵亡减半，匆匆撤离无薪酬", "Half on death. No pay for run-throughs."),
            14,
            Dim
        );
        UI.Fill(64, 471, 250, 1, Edge);
        LineText(64, 503, 250, L("今日悬赏", "Daily bounties"), Text, 18);
        LineText(64, 534, 250, L("每张地图首次成功撤离", "First extraction per map"), Dim, 14);
        int y = 561;
        foreach (var z in e.GetProperty("zones").EnumerateArray())
        {
            bool paid = z.GetProperty("done").GetBoolean();
            UI.Image(y == 561 ? 44 : 45, 64, y, 250, 52);
            LineText(75, y + 26, 145, Name(z), Text, 15);
            LineText(
                218,
                y + 26,
                87,
                paid ? L("已完成", "Done") : "+" + N(z, "Pay") + " TC",
                paid ? Sea : Gold,
                14,
                2
            );
            y += 60;
        }
        LineText(64, 700, 255, L("北京时间 00:00 刷新", "Daily reset  00:00 UTC+8"), Dim, 13);
        LineText(367, 248, 215, L("每周回收", "Weekly supplies"), Text, 17);
        LineText(
            582,
            248,
            348,
            L("战局拾取 · 含仓库内的容器", "FIR · Stash incl. containers"),
            Dim,
            14,
            2
        );
        var rows = e.GetProperty("orders");
        int index = 0;
        JsonElement chosen = default;
        foreach (var row in rows.EnumerateArray())
        {
            int id = N(row, "i"),
                x = 364 + index % 3 * 192,
                top = 277 + index / 3 * 156;
            if (index++ == 0 && !rows.EnumerateArray().Any(v => N(v, "i") == orderId))
                orderId = id;
            if (UI.Hit(x, top, 184, 147) && !busy)
            {
                orderId = id;
                confirm = -1;
            }
            bool active = orderId == id;
            if (active)
                chosen = row;
            int need = N(row, "Need"),
                done = N(row, "done"),
                stock = N(row, "stock");
            UI.Fill(x, top, 184, 147, UI.Hover(x, top, 184, 147) ? 0x303739 : 0x1b2226);
            if (active)
                UI.Fill(x, top, 184, 147, Sea, .12f);
            UI.Fill(x, top, 184, active ? 3 : 1, active ? Sea : Edge);
            Inspect.Icon(20000 + id, 0, x + 48, top + 6, 88, 55);
            UI.Label(x + 5, top + 61, 174, 23, Name(row), 15, Text, 1, true);
            UI.Label(x + 9, top + 85, 105, 22, done + " / " + need, 14, Dim);
            UI.Label(x + 92, top + 85, 82, 22, N(row, "Pay") + " TC", 14, Gold, 2);
            UI.Label(
                x + 9,
                top + 106,
                166,
                22,
                done == need ? L("已结清", "Paid") : L("仓库可交   ", "Available   ") + stock,
                13,
                stock > 0 ? Sea : Dim
            );
            Meter(x + 9, top + 134, 166, done, need, Sea);
        }
        if (chosen.ValueKind == JsonValueKind.Object)
        {
            int id = N(chosen, "i"),
                left = N(chosen, "Need") - N(chosen, "done"),
                amount = Math.Min(left, N(chosen, "stock"));
            bool open = chosen.GetProperty("open").GetBoolean(),
                asking = confirm == id && batch == amount;
            LineText(368, 620, 171, Name(chosen) + " × " + amount, Text, 16);
            LineText(
                540,
                620,
                191,
                L("交齐奖励   +", "Full payout   +") + N(chosen, "Pay") + " TC",
                Gold,
                14
            );
            ActionButton(
                738,
                597,
                191,
                left == 0 ? L("已结清", "Paid")
                    : !open ? L("额度不足", "Over cap")
                    : amount == 0 ? L("物资不足", "No stock")
                    : (asking ? L("确认扣除 ×", "Confirm ×") : L("提交 ×", "Submit ×")) + amount,
                open && amount > 0,
                () =>
                {
                    if (asking)
                    {
                        Reset();
                        send("deliver", id, amount, week);
                    }
                    else
                    {
                        confirm = id;
                        batch = amount;
                        quotedRevision = revision;
                        quotedWeek = week;
                    }
                },
                asking ? Gold : Sea
            );
        }
        UI.Fill(367, 659, 563, 1, Edge);
        UI.Label(
            367,
            666,
            563,
            54,
            L(
                "分批提交将预留整单额度，交齐后发奖。赛季周切换时进度清零。\n提交后请重新登录，同步仓库。",
                "Partial orders reserve full payout. Complete before the weekly reset.\nRelog after submitting to refresh your stash."
            ),
            14,
            confirm >= 0 ? Gold : Dim
        );
        bool Ready(int i) =>
            s.GetProperty("Honors")[i].GetInt32()
            >= data.GetProperty("campaign").GetProperty("threshold")[i].GetInt32();
        int count = 0;
        for (int i = 0; i < 8; i++)
            if (Ready(i) && !Got("medal-" + i))
                count++;
        LineText(981, 248, 240, L("成就奖励", "Achievements"), Text, 17);
        LineText(1215, 248, 162, count + L(" 项可领取", " available"), Sea, 14, 2);
        string[] labels = Language.English
            ?
            [
                "Extract",
                "Scav kills",
                "Boss kills",
                "Infected kills",
                "Survival streak",
                "Event objectives",
                "Maps survived",
                "AI PMC kills",
            ]
            :
            [
                "成功撤离",
                "击杀 Scav",
                "击杀首领",
                "击杀感染者",
                "连续撤离",
                "完成事件目标",
                "撤离地图数",
                "击杀 AI PMC",
            ];
        for (int i = 0; i < 8; i++)
        {
            int cy = 298 + 56 * i;
            bool got = Got("medal-" + i),
                ready = Ready(i);
            UI.Fill(980, cy - 27, 399, 1, Edge);
            UI.Image(TitleArt(i), 980, cy - 26, 52, 52);
            LineText(1044, cy - 10, 154, (Language.English ? en : cn)[i], Text, 15);
            LineText(1044, cy + 11, 156, labels[i], Dim, 12);
            LineText(1199, cy, 75, "+" + e.GetProperty("medals")[i] + " TC", Gold, 14, 2);
            if (ready && !got)
                ActionButton(
                    1283,
                    cy - 23,
                    94,
                    L("领取", "Claim"),
                    true,
                    () => send("medal", i, 0, 0),
                    Sea
                );
            else
                LineText(
                    1283,
                    cy,
                    94,
                    got ? L("已领取", "Claimed") : L("未达成", "Locked"),
                    got ? Sea : Dim,
                    14,
                    1
                );
        }
    }

    int selected = -2;

    static void CallingCard(int id, int x, int y, int w)
    {
        int j = Scene(id),
            h = w * 264 / 960;
        if (j < 0)
            return;
        UI.Image(j == 7 ? 104 : 58 + j, x, y, w, h);
        int tint = sceneTint[j],
            size = h * 3 / 5,
            mid = y + h / 2;
        float t = UnityEngine.Time.unscaledTime;
        UI.Glow(x + w * 73 / 100, mid, h, tint, .12f + .09f * UnityEngine.Mathf.Sin(t * 1.6f + j));
        for (int n = 0; n < 9; n++)
        {
            float f = (t * (.13f + n * .009f) + n * .383f) % 1;
            int px = x + (int)(w * (.50f + .045f * n + .046f * f)),
                py = y + (int)(h * (j is 2 or 6 ? f : 1 - f));
            UI.Glow(px, py, 7, tint, .87f * UnityEngine.Mathf.Sin(f * 3.14159f));
        }
        UI.Image(TitleArt(id), x + w / 26, mid - size / 2, size, size);
        int left = x + w * 23 / 100;
        UI.Label(
            left,
            mid - h / 5,
            w * 42 / 100,
            h / 3,
            TitleName(id),
            Math.Min(30, h / 5),
            Text,
            0,
            true
        );
        UI.Label(
            left,
            mid + h / 8,
            w * 43 / 100,
            h / 5,
            en[id].ToUpperInvariant(),
            Math.Min(14, h / 8),
            tint,
            0,
            true
        );
    }

    void Collection(int worn)
    {
        int current = CycleUI.Index % 4;
        int bits = s.TryGetProperty("Legends", out var b) ? b.GetInt32() : 0;
        UI.Label(
            47,
            157,
            430,
            38,
            Tx("赛季典藏", "Season collection", "Сезонная коллекция"),
            23,
            Text
        );
        for (int j = 0; j < 3; j++)
        {
            var styleName =
                j == 0 ? Tx("金属章", "Metal", "Металл")
                : j == 1 ? Tx("瞄准环", "Reticle", "Прицел")
                : Tx("战术框", "Tactical", "Тактика");
            if (UI.Small(763 + j * 145, 157, 139, styleName, badgeStyle == j))
                badgeStyle = j;
        }
        if (UI.Small(1212, 157, 182, L("个人赛季档案", "Season dossier")))
            showcase = false;
        for (int j = 0; j < 4; j++)
        {
            int id = legendIds[j],
                x = 46 + j % 2 * 684,
                y = 209 + j / 2 * 263;
            bool ready = (bits & (1 << j)) != 0;
            CallingCard(id, x, y, 662);
            UI.Fill(x, y + 182, 662, 59, Ink, .86f);
            UI.Label(
                x + 14,
                y + 192,
                241,
                36,
                "S0" + (1 + j) + "   " + CycleUI.Name(j),
                16,
                current == j ? Sea : Text,
                0,
                true
            );
            string req = ready
                ? Tx("已解锁", "Unlocked", "Открыто")
                : Tx("当季领取 5 次战役箱", "5 campaign crates", "5 ящиков за сезон");
            UI.Label(x + 261, y + 192, 235, 36, req, 14, ready ? Sea : Dim, 0, true);
            bool active = worn == id;
            if (ready)
            {
                if (
                    UI.Small(
                        x + 509,
                        y + 193,
                        141,
                        active ? L("卸下", "Unequip") : L("佩戴", "Equip"),
                        active
                    ) && !busy
                )
                    send("title", active ? -1 : id, 0, 0);
            }
            else
                UI.Label(x + 509, y + 193, 141, 36, L("尚未解锁", "Locked"), 15, Dim, 1);
        }
    }

    int Boost26 => s.TryGetProperty("Boost", out var plus) ? plus.GetInt32() : 0;

    void Archive(JsonElement c, string status)
    {
        int V(string key) => s.GetProperty(key).GetInt32();
        void T(int x, int y, int w, string text, int size = 16, int color = 0xd5d2be, int a = 0) =>
            UI.Label(x, y, w, 36, text, size, color, a);
        if (showcase)
        {
            Collection(V("Title"));
            return;
        }
        void Frame(int x, int w, string title)
        {
            UI.Fill(x, 154, w, 572, 0x070a0b, .45f);
            UI.Fill(x, 154, w, 1, Edge);
            UI.Fill(x, 726, w, 1, Edge);
            UI.Fill(x, 154, 1, 572, Edge);
            UI.Fill(x + w, 154, 1, 572, Edge);
            UI.Fill(x, 155, w, 46, 0xbfcabd, .07f);
            UI.Label(
                x + 14,
                160,
                x == 44 ? 164
                    : x == 903 ? 116
                    : w - 30,
                36,
                title,
                19,
                0xbdbba9,
                0,
                true
            );
        }
        Frame(44, 842, L("个人赛季档案", "Season dossier"));
        Frame(903, 493, L("成就称号", "Titles"));
        int title = V("Title"),
            rp = V("Rp"),
            tier = Report.Tier(rp),
            raids = s.GetProperty("Raids").GetArrayLength();
        if (UI.Small(227, 159, 126, Tx("赛季典藏", "Collection", "Коллекция")))
            showcase = true;
        if (selected == -2)
            selected = title >= 0 ? title : 0;
        string name = data.TryGetProperty("operatorName", out var nick) ? nick.GetString() : null;
        T(
            65,
            206,
            261,
            string.IsNullOrWhiteSpace(name) ? "PMC" : name,
            name?.Length > 11 ? 17 : 24,
            Text
        );
        T(
            332,
            206,
            74,
            data.TryGetProperty("side", out var side)
                ? side.GetString()?.ToUpperInvariant() ?? ""
                : "",
            16,
            Dim
        );
        if (title >= 0 && title < cn.Length)
            Tag(title, 426, 209, 155);
        else
            T(426, 206, 195, L("未佩戴称号", "No title equipped"), 16, Dim);
        T(675, 206, 188, "LV. " + level, 19, Text, 2);
        int featured =
            Scene(selected) >= 0 ? selected
            : Scene(title) >= 0 ? title
            : legendIds[CycleUI.Index % 4];
        CallingCard(featured, 63, 253, 804);
        if (UI.Hit(63, 253, 804, 221))
            showcase = true;
        string[] rows = Language.English
            ?
            [
                "Raids",
                "Survival",
                "AI kills",
                "Current streak",
                "Maps survived",
                "Time (min)",
                "Objective clears",
            ]
            :
            [
                "战局次数",
                "生还率",
                "AI 击杀",
                "连续撤离",
                "撤离地图数",
                "战局时长（分钟）",
                "完成事件目标",
            ];
        int[] nums =
        [
            raids,
            100 * V("Wins") / Math.Max(1, raids),
            V("Kills"),
            V("Streak"),
            s.GetProperty("Maps").GetArrayLength(),
            V("SecondsPlayed") / 60,
            V("Missions"),
        ];
        for (int i = 0; i < 7; i++)
        {
            int x = 66 + (i % 4) * 202,
                y = 485 + i / 4 * 66;
            UI.Label(x, y, 192, 26, rows[i], 14, Dim, 0, true);
            UI.Label(x, y + 24, 192, 35, nums[i] + (i == 1 ? "%" : ""), 21, Text);
        }
        // The eighth cell alongside the seven season stats is reserved for attribution.
        UI.Label(672, 551, 192, 26, "RESONANCE", 14, Dim);
        UI.Label(672, 575, 192, 30, "© 2026 Echo · MIT", 14, Dim);
        UI.Fill(64, 620, 800, 1, Edge);
        UI.RankIcon(tier, 62, 634, 75);
        T(145, 647, 220, ranks[tier], 21, Text);
        bool max = tier == 6;
        int next = (tier + 1) * 500;
        T(365, 639, 490, max ? rp + " RP" : rp + " / " + next + " RP", 16, Sea, 2);
        Meter(366, 681, 488, max ? 500 : rp % 500, 500, Sea);
        T(
            378,
            739,
            510,
            max
                ? L("已达最高段位", "Highest rank")
                : L("距离下一段位还需 ", "Next rank in ") + (next - rp) + " RP",
            16,
            Dim,
            1
        );
        T(44, 779, 840, status, 13, Dim);
        string[] kinds = Language.English
            ?
            [
                "Extractions",
                "Scav kills",
                "Boss kills",
                "Infected",
                "Best streak",
                "Objectives",
                "Maps survived",
                "AI PMC kills",
            ]
            :
            [
                "成功撤离",
                "击杀 Scav",
                "击杀首领",
                "击杀感染者",
                "最高连续撤离",
                "完成事件目标",
                "撤离地图数",
                "击杀 AI PMC",
            ];
        int count = 0;
        var scores = s.GetProperty("Honors");
        var goals = c.GetProperty("threshold");
        int titles = Math.Min(cn.Length, Math.Min(scores.GetArrayLength(), goals.GetArrayLength()));
        if (selected >= titles)
            selected = 0;
        if (titles > 11)
        {
            if (UI.Small(1040, 160, 76, L("成就", "Honors"), selected < 11))
                selected = 0;
            if (UI.Small(1119, 160, 81, L("转生", "Prestige"), TabOf(selected) == 1))
                selected = 11;
            if (titles > 14 && UI.Small(1203, 160, 82, L("感染", "Outbreak"), selected >= 14))
                selected = 14;
        }
        for (int i = 0; i < titles; i++)
        {
            int y = 205 + (i >= 14 ? i - 14 : i % 11) * 47,
                n = scores[i].GetInt32(),
                goal = goals[i].GetInt32();
            if (
                i == 10
                && s.TryGetProperty("Legends", out var unlocked)
                && (unlocked.GetInt32() & 1) == 0
                && CycleUI.Index % 4 != 0
            )
                n = 0;
            bool ready = n >= goal,
                active = i == title;
            if (ready)
                count++;
            if (TabOf(selected) != TabOf(i))
                continue;
            if (UI.Hit(913, y, 473, 45) && !busy)
                selected = i;
            bool focus = selected == i;
            UI.Fill(
                913,
                y,
                473,
                45,
                focus ? Sea : 0x879291,
                focus ? .16f
                    : UI.Hover(913, y, 473, 45) ? 0.15f
                    : .045f
            );
            if (focus)
                UI.Fill(913, y, 3, 45, Sea);
            UI.Image(TitleArt(i), 919, y + 2, 41, 41);
            if (ready)
                Tag(i, 967, y + 7, 137);
            else
                T(974, y + 5, 133, (Language.English ? en : cn)[i], 17, Dim);
            T(
                1114,
                y - 2,
                128,
                i < 8 ? kinds[i]
                    : i < 11 ? L("战役箱领取", "Cycle crates")
                    : i < 14 ? L("转生次数", "Prestiges")
                    : i == 14 ? L("重度撤离", "Extract")
                    : i == 15 ? L("个人击杀", "Own kills")
                    : i == 16 ? L("满档撤离", "Full clear")
                    : L("单人满档撤离", "Solo clear"),
                14,
                Dim
            );
            T(
                1242,
                y - 2,
                99,
                active ? L("已佩戴", "Equipped") : Math.Min(n, goal) + " / " + goal,
                14,
                active ? Sea : Text,
                2
            );
            if (!ready)
            {
                UI.Fill(1355, y + 22, 14, 11, Dim);
                UI.Fill(1357, y + 16, 10, 7, Dim);
                UI.Fill(1359, y + 18, 6, 4, Ink);
                UI.Fill(1361, y + 25, 2, 5, Ink);
            }
            UI.Fill(1115, y + 35, 216, 3, Edge);
            UI.Fill(
                1115,
                y + 35,
                (int)(216 * Math.Min(1, n / (double)goal)),
                3,
                ready ? Sea : 0xb5a983
            );
        }
        if (selected >= 14)
        {
            T(
                928,
                540,
                442,
                L("重度感染区   /   单人 · 小队", "Infection   /   Solo · squad"),
                16,
                Gold
            );
            T(928, 575, 442, "5 / 10    +500 XP           10 / 20    +1,000 XP", 15, Text);
            T(
                928,
                609,
                442,
                L(
                    "20 / 40   Twitch 普通箱     30 / 60   Twitch 稀有箱",
                    "20 / 40   Twitch common     30 / 60   Twitch rare"
                ),
                14,
                Text
            );
            T(
                928,
                655,
                442,
                L(
                    "满档击杀 120 TC，阵亡减半，撤离另加 15 TC",
                    "120 TC cap, half on death. Extract +15 TC."
                ),
                15,
                Sea
            );
        }
        else if (selected >= 11)
        {
            T(
                933,
                353,
                427,
                L("转生加成", "Prestige bonuses") + "   " + Boost26 + " / 5",
                19,
                Gold
            );
            T(
                933,
                405,
                427,
                L("每日薪酬上限", "Daily wage cap") + "    " + (50 + Boost26 * 5) + " TC",
                17,
                Text
            );
            T(933, 450, 427, L("增益点数", "Perk points") + "    +" + Boost26, 17, Text);
            T(
                933,
                495,
                427,
                L("战局基础通行证经验", "Base raid pass XP") + "    +" + (Boost26 * 3) + "%",
                17,
                Text
            );
            T(
                933,
                570,
                427,
                L("转生补给请在系统邮件中领取", "Collect prestige supplies by mail"),
                15,
                Dim
            );
        }
        T(1290, 160, 83, count + " / " + titles, 16, Dim, 2);
        bool available =
            selected == 10 && s.TryGetProperty("Legends", out var flags)
                ? (flags.GetInt32() & 1) != 0
                : scores[selected].GetInt32() >= goals[selected].GetInt32();
        UI.Cut(
            903,
            739,
            493,
            36,
            !available || busy ? Ink
                : UI.Hover(903, 739, 493, 36) ? Text
                : Sea
        );
        T(
            903,
            739,
            493,
            !available ? L("尚未解锁", "Locked")
                : selected == title ? L("卸下称号", "Remove title")
                : L("佩戴称号", "Equip title"),
            19,
            available && !busy ? Ink : Dim,
            1
        );
        if (UI.Hit(903, 739, 493, 36) && available && !busy)
            send("title", selected == title ? -1 : selected, 0, 0);
    }

    void Cell(
        int tpl,
        int x,
        int y,
        int w,
        int h,
        int id,
        string caption,
        string badge,
        bool selected,
        int color
    )
    {
        bool hot = UI.Hover(x, y, w, h);
        UI.Fill(
            x,
            y,
            w,
            h,
            selected ? color
                : hot ? Dim
                : Edge
        );
        UI.Fill(x + 1, y + 1, w - 2, h - 2, hot ? 0x30383b : 0x192125);
        if (selected)
            UI.Fill(x + 1, y + 1, w - 2, h - 2, color, .12f);
        if (tab == 1)
        {
            UI.Fill(x + 1, y + h - 29, w - 2, 28, selected ? 0x29433f : 0x10191d);
            Inspect.Icon(tpl, id, x + (w - 96) / 2, y + 19, 96, h - 48);
        }
        else if (h < 100)
            Inspect.Icon(tpl, id, x + (w - 72) / 2, y + 3, 72, 56);
        else
            Inspect.Icon(tpl, id, x + (w - 90) / 2, y + 18, 90, 70);
        UI.Label(x + 3, y + h - 28, w - 6, 24, caption, 14, Text, 1);
        if (badge != "")
            UI.Label(x + 5, y + 2, w - 10, 18, badge, 12, color, 2);
        if (selected)
            UI.Fill(x, y, 3, h, color);
    }

    void Hero(int icon, string code, string name, int accent)
    {
        UI.Label(470, tab == 1 ? 200 : 192, 500, 32, code, 15, accent, 1);
        Inspect.Hero(
            tab == 1 ? (product is >= 153 and <= 155 ? Market.Kits[product - 153][0] : product)
                : icon == 4 ? Market.Boxes[lane * 3 + Math.Max(0, option)]
                : Route.At(page * 5 + slot + 1, lane).Id,
            icon
        );
        UI.Label(467, 591, 506, 52, name, 25, Text, 1);
        UI.Fill(670, 660, 100, 3, accent);
    }

    JsonElement countedPass;
    int available25,
        choices25;
    bool summitOpen;
    int summitChoice = -1,
        sub33,
        save33 = -1,
        presetPage;

    static void SummitBadge(int x, int y)
    {
        for (int i = 0; i < 17; i++)
        {
            UI.Fill(x + 16 - i, y + i, 2 * i + 1, 1, Gold);
            UI.Fill(x + 16 - i, y + 32 - i, 2 * i + 1, 1, Gold);
            if (i >= 3)
            {
                UI.Fill(x + 19 - i, y + i, 2 * i - 5, 1, Ink);
                UI.Fill(x + 19 - i, y + 32 - i, 2 * i - 5, 1, Ink);
            }
        }
        for (int i = 0; i < 10; i++)
        {
            UI.Fill(x + 15 - i, y + 10 + i, 3, 2, Gold);
            UI.Fill(x + 15 + i, y + 10 + i, 3, 2, Gold);
        }
        UI.Fill(x + 13, y + 21, 7, 2, Sea);
    }

    static string Tx(string zh, string en, string ru) => Language.Russian ? ru : L(zh, en);

    void SummitPanel(int n, int xp)
    {
        int taken = s.GetProperty("SummitClaimed").GetInt32(),
            target = Math.Min(n, taken + 5 - taken % 5);
        bool pending = target > taken,
            choose = pending && target % 25 == 0;
        Board(44, 160, 615, 565);
        Board(678, 160, 716, 565);
        UI.Label(78, 189, 510, 50, Tx("赛季巅峰", "Season summit", "Вершина сезона"), 25, Text);
        Number(82, 262, n, 9, Gold);
        UI.Label(80, 325, 525, 40, (xp % 5000) + " / 5000 XP", 18, Sea);
        Meter(80, 375, 526, xp % 5000, 5000, Sea);
        UI.Label(
            80,
            403,
            540,
            44,
            Tx(
                "每级 5 TC · 箱子按最高档发放",
                "5 TC per level · highest crate tier only",
                "5 TC за уровень · один лучший ящик"
            ),
            16,
            Text,
            0,
            true
        );
        UI.Label(
            80,
            453,
            535,
            90,
            Tx(
                "原有满级战局奖励独立计算\n每 2,000 XP 获 10 TC，今日已获 ",
                "Raid bonus is separate\n10 TC per 2,000 XP. Today ",
                "Отдельный бонус рейда\n10 TC за 2 000 XP. Сегодня "
            )
                + s.GetProperty("PrestigeToday")
                + " / 50 TC",
            16,
            Dim,
            0,
            false,
            true
        );
        UI.Label(
            80,
            551,
            530,
            38,
            Tx(
                "奖励请在赛季结束前领取",
                "Claim rewards before season end",
                "Заберите награды до конца сезона"
            ),
            15,
            Gold
        );
        if (UI.Small(80, 641, 245, Tx("返回通行证", "Back to pass", "К пропуску")))
            Reset();
        if (UI.Small(1150, 182, 210, Tx("关闭", "Close", "Закрыть")))
            Reset();
        UI.Label(710, 178, 426, 45, Tx("里程碑", "Milestones", "Этапы"), 22, Text);
        string[] labels =
        [
            Tx("随机补给箱", "Random supply crate", "Случайный ящик"),
            Tx("Twitch 稀有箱", "Rare Twitch crate", "Редкий ящик Twitch"),
            Tx("高级箱三选一", "Choose a premium crate", "Один из трёх ящиков"),
            Tx("动态称号 · 登峰者", "Title · Ascendant", "Звание · Вершитель"),
            Tx("赛季纪念徽章", "Season badge", "Знак сезона"),
        ];
        int[] gates = [5, 10, 25, 50, 100];
        for (int i = 0; i < 5; i++)
        {
            int y = 241 + 48 * i;
            UI.Fill(710, y, 647, 44, 0x1b292e);
            UI.Label(
                724,
                y,
                95,
                44,
                (i < 3 ? "× " : "LV ") + gates[i],
                16,
                n >= gates[i] ? Gold : Dim
            );
            UI.Label(820, y, 340, 44, labels[i], 16, Text, 0, true);
            if (
                i == 3
                && n >= 50
                && !busy
                && UI.Small(
                    1170,
                    y + 4,
                    170,
                    s.GetProperty("Title").GetInt32() == 20
                        ? Tx("卸下", "Remove", "Снять")
                        : Tx("佩戴", "Equip", "Надеть")
                )
            )
                send("title", s.GetProperty("Title").GetInt32() == 20 ? -1 : 20, 0, 0);
            if (i == 4 && n >= 100)
                SummitBadge(1280, y + 5);
        }
        if (choose)
            for (int i = 0; i < 3; i++)
            {
                int x = 710 + i * 216,
                    id = Market.Boxes[3 + i];
                Inspect.Icon(id, 0, x + 40, 488, 126, 72);
                if (
                    UI.Small(
                        x,
                        562,
                        208,
                        (Language.English ? Market.En : Market.Zh)[3 + i],
                        summitChoice == i
                    )
                )
                    summitChoice = i;
            }
        string hint = pending
            ? "LV " + (taken + 1) + " – " + target + "    /    +" + 5 * (target - taken) + " TC"
            : Tx("已领取至 ", "Claimed through ", "Получено до ") + taken;
        UI.Label(710, 610, 330, 70, hint, 17, Sea, 0, true);
        ActionButton(
            1060,
            623,
            290,
            Tx("领取巅峰奖励", "Claim rewards", "Забрать"),
            pending && (!choose || summitChoice >= 0),
            () =>
            {
                send("summit", choose ? summitChoice : 0, target, 0);
                summitChoice = -1;
            }
        );
    }

    bool horizontalTrack = true;
    int wheelFrame = -1;
    float railStart,
        railAt;

    float RailPosition(float now)
    {
        float t = Math.Clamp((now - railAt) / .26f, 0f, 1f);
        return railStart + (page * 5 - railStart) * (1f - (1f - t) * (1f - t) * (1f - t));
    }

    void TurnPage(int delta)
    {
        int target = Math.Clamp(page + delta, 0, 19);
        if (page == target)
            return;
        float now = UnityEngine.Time.unscaledTime;
        railStart = RailPosition(now);
        railAt = now;
        page = target;
        Reset();
    }

    void Pass()
    {
        var input = UnityEngine.Event.current;
        bool wheel = input.type == UnityEngine.EventType.ScrollWheel;
        if ((wheel || input.type == UnityEngine.EventType.Repaint) && UI.Hover(46, 150, 1348, 585))
        {
            bool zoom =
                UI.Hover(1016, 193, 266, 190)
                && (
                    input.shift
                    || UnityEngine.Input.GetKey(UnityEngine.KeyCode.LeftShift)
                    || UnityEngine.Input.GetKey(UnityEngine.KeyCode.RightShift)
                );
            if (!zoom)
            {
                int frame = UnityEngine.Time.frameCount;
                float dy = wheel ? input.delta.y : -UnityEngine.Input.mouseScrollDelta.y;
                if (dy != 0 && wheelFrame != frame)
                {
                    wheelFrame = frame;
                    TurnPage(Math.Sign(dy));
                }
                if (wheel)
                    input.Use();
            }
        }
        if (
            UI.Small(
                62,
                168,
                106,
                horizontalTrack ? Tx("横向", "Rows", "Ряды") : Tx("纵向", "List", "Список"),
                horizontalTrack
            )
        )
        {
            horizontalTrack = !horizontalTrack;
            railStart = page * 5;
        }
        UI.Label(
            188,
            168,
            280,
            36,
            "LV  " + (page * 5 + 1).ToString("00") + "   —   " + (page * 5 + 5).ToString("00"),
            20,
            Text
        );
        if (UI.Small(520, 168, 48, "<"))
            TurnPage(-1);
        if (UI.Small(578, 168, 229, "定位当前   " + (page + 1) + " / 20"))
            Locate();
        if (UI.Small(817, 168, 48, ">"))
            TurnPage(1);
        for (int i = 0; i < 20; i++)
            UI.Fill(
                63 + i * 40,
                216,
                36,
                i == page ? 4 : 2,
                i * 5 < level || i == page ? Sea : Edge,
                i != page && i * 5 < level ? .43f : 1
            );
        // Only the reward cells and their level numbers move. The labels stay outside the clip.
        for (int t = 0; t < 2; t++)
        {
            int tint = t == 0 ? Sea : Gold;
            string track = t == 0 ? "普通" : "精英";
            if (horizontalTrack)
            {
                int y = 273 + t * 180;
                UI.Fill(62, y, 74, 169, tint, .09f);
                UI.Fill(62, y, 3, 169, tint);
                UI.Label(66, y, 68, 169, track, 16, tint, 1, true);
            }
            else
                UI.Label(147 + t * 364, 227, 353, 31, track, 16, tint, 1);
        }
        float first = RailPosition(UnityEngine.Time.unscaledTime);
        bool moving = Math.Abs(first - page * 5) > .001f;
        if (!moving)
            first = page * 5;
        var viewport = horizontalTrack
            ? new UnityEngine.Rect(146, 228, 716, 394)
            : new UnityEngine.Rect(61, 262, 803, 369);
        bool inside = viewport.Contains(input.mousePosition);
        UnityEngine.GUI.BeginGroup(viewport);
        try
        {
            int begin = Math.Clamp((int)Math.Floor(first), 0, 95);
            for (int i = begin; i < Math.Min(100, begin + 6); i++)
            {
                int offset = (int)Math.Round((i - first) * (horizontalTrack ? 145 : 75));
                if (offset >= (horizontalTrack ? 716 : 369))
                    break;
                int n = i + 1;
                if (horizontalTrack)
                    UI.Label(
                        offset,
                        4,
                        136,
                        35,
                        "LV  " + n.ToString("00"),
                        17,
                        n == level ? Gold
                            : n <= level ? Sea
                            : Dim,
                        1
                    );
                else
                    UI.Label(0, offset, 83, 69, n.ToString("00"), 20, n <= level ? Sea : Dim, 1);
                for (int t = 0; t < 2; t++)
                {
                    int tint = t == 0 ? Sea : Gold;
                    int x = horizontalTrack ? offset : 86 + t * 364,
                        y = horizontalTrack ? 45 + t * 180 : offset;
                    int w = horizontalTrack ? 136 : 353,
                        h = horizontalTrack ? 169 : 69;
                    var gift = Route.At(n, t);
                    bool active = page * 5 + slot == i && lane == t,
                        claimed = Got($"c{t}-{n}"),
                        ready = n <= level && (t == 0 || elite);

                    UI.Fill(x, y, w, h, UI.Hover(x, y, w, h) ? 0x30383d : 0x1c2529, .91f);
                    if (active)
                        UI.Fill(x, y, w, h, Sea, .14f);
                    UI.Fill(x, y, w, active ? 3 : 1, active ? Sea : Edge);
                    if (active)
                    {
                        UI.Fill(x, y + h - 3, w, 3, Sea);
                        for (int px = 0; px < 10; px++)
                            UI.Fill(x + w - 10 + px, y + px, 10 - px, 1, Sea);
                    }
                    Inspect.Icon(
                        gift.Kind == 4 ? Market.Boxes[t * 3] : gift.Id,
                        gift.Kind,
                        x + 10,
                        y + (horizontalTrack ? 12 : 6),
                        horizontalTrack ? 116 : 76,
                        horizontalTrack ? 85 : 57
                    );
                    UI.Label(
                        x + (horizontalTrack ? 5 : 94),
                        y + (horizontalTrack ? 99 : 7),
                        horizontalTrack ? 126 : 248,
                        horizontalTrack ? 38 : 28,
                        gift.Kind == 4 ? "里程碑自选" : gift.Label,
                        15,
                        Text,
                        horizontalTrack ? 1 : 0,
                        false,
                        true
                    );
                    UI.Label(
                        x + (horizontalTrack ? 5 : 94),
                        y + (horizontalTrack ? 137 : 36),
                        horizontalTrack ? 126 : 248,
                        24,
                        claimed ? "已领"
                            : ready ? "可领"
                            : "—",
                        13,
                        claimed || !ready ? Dim : tint,
                        horizontalTrack ? 1 : 0
                    );
                    if (!moving && UI.Hit(x, y, w, h) && inside)
                    {
                        slot = i % 5;
                        lane = t;
                        Reset();
                    }
                }
            }
        }
        finally
        {
            UnityEngine.GUI.EndGroup();
        }
        int l = page * 5 + slot + 1,
            k = Route.At(l, lane).Kind,
            color = lane == 0 ? Sea : Gold;
        bool got = Got($"c{lane}-{l}"),
            open = lane == 0 || elite;
        UI.Fill(904, 156, 490, 3, Sea);
        UI.Label(
            924,
            162,
            450,
            30,
            "LV. " + l.ToString("00") + "    /    " + (lane == 0 ? "普通奖励" : "精英奖励"),
            16,
            color,
            1
        );
        Inspect.Hero(
            k == 4 ? Market.Boxes[lane * 3 + Math.Max(0, option)] : Route.At(l, lane).Id,
            k,
            false,
            true
        );
        UI.Label(
            924,
            382,
            450,
            24,
            Tx(
                "拖动旋转   /   Shift + 滚轮缩放",
                "Drag to rotate   /   Shift + wheel to zoom",
                "Вращение мышью   /   Shift + колесо для масштаба"
            ),
            13,
            Dim,
            1
        );
        UI.Label(924, 409, 450, 42, Amount(l, lane), 22, Text, 1, false, true);
        if (!countedPass.Equals(s))
        {
            countedPass = s;
            var taken = s.GetProperty("Receipts")
                .EnumerateArray()
                .Select(x => x.GetString())
                .ToHashSet();
            available25 = choices25 = 0;
            for (int n = 1; n <= Math.Min(100, level); n++)
            for (int tr = 0; tr <= (elite ? 1 : 0); tr++)
            {
                if (taken.Contains($"c{tr}-{n}"))
                    continue;
                if (n % 20 == 0 || Route.At(n, tr).Kind == 4)
                    choices25++;
                else
                    available25++;
            }
        }
        ActionButton(
            650,
            662,
            215,
            L("一键领取", "Claim all") + "  ×" + available25,
            available25 > 0,
            () => send("claimAll", -1, 0, 0),
            Sea
        );
        UI.Label(
            64,
            646,
            192,
            30,
            Tx("滚轮翻页", "Scroll to turn pages", "Колесо мыши для смены страниц"),
            15,
            Dim
        );
        if (choices25 > 0)
            UI.Label(
                380,
                681,
                259,
                36,
                L("自选奖励需手动领取", "Choose manually at milestones") + "  ×" + choices25,
                15,
                Gold,
                1,
                true
            );
        UI.Fill(928, 454, 442, 1, Edge);
        UI.Label(
            928,
            458,
            222,
            32,
            "通行证等级     " + level + " / " + l,
            15,
            level >= l ? Sea : Text
        );
        UI.Label(
            1150,
            458,
            220,
            32,
            open ? "轨道已开放" : "需要激活精英轨道",
            15,
            open ? Sea : Gold,
            2
        );
        UI.Label(
            928,
            490,
            442,
            48,
            k == 4
                    ? (option == 1 ? "在仓库开箱获得随机武器。另获 " : "任选一项，另获 ")
                        + Route.At(l, lane).TC
                        + " TC。"
                : k == 3 ? "直接存入账户钱包。"
                : k == 7 ? "Twitch 2026 赛季物资箱\n含武器、弹药等，取件后在仓库开启。"
                : "通过系统邮件领取，保留 7 天。",
            15,
            Dim,
            0,
            false,
            true
        );
        bool bonusCrate = lane == 1 && l is 80 or 100;
        int choiceHeight = bonusCrate ? 29 : 36;
        if (k == 4)
            for (int i = 0; i < 3; i++)
            {
                if (
                    UI.Small(
                        928,
                        542 + i * (choiceHeight + 4),
                        442,
                        (option == i ? "[已选]  " : "")
                            + (Language.English ? Market.En : Market.Zh)[lane * 3 + i],
                        height: choiceHeight
                    ) && !got
                )
                    option = i;
            }
        bool ok = !got && open && l <= level && (k != 4 || option >= 0);
        ActionButton(
            928,
            670,
            442,
            got ? L("已领取", "Claimed")
                : level < l ? L("等级 ", "LV ") + l + L(" 解锁", " required")
                : !open ? L("精英未激活", "Elite locked")
                : !ok ? L("请先选择", "Select first")
                : Tx("领取所选", "Claim selected", "Забрать выбранное"),
            ok,
            () => send("claim", option, l, lane),
            Sea
        );
        int done = s.GetProperty("Contracts").EnumerateArray().Count(v => v.GetBoolean());
        if (bonusCrate)
            UI.Label(
                928,
                640,
                442,
                26,
                Tx(
                    "额外赠送 · 黑色军团装备箱 ×1",
                    "Bonus · Black Division crate ×1",
                    "Бонус · ящик Black Division ×1"
                ),
                15,
                Gold,
                1,
                true
            );
        if (!elite)
            ActionButton(
                64,
                681,
                308,
                (confirm == 0 ? "确认开通" : "开通精英")
                    + "   /   "
                    + (done >= 5 ? "免费" : "500 TC"),
                done >= 5 || balance >= 500,
                () =>
                {
                    if (confirm == 0)
                        send("elite", -1, 0, 0);
                    else
                        confirm = 0;
                }
            );
        UI.Label(
            265,
            646,
            368,
            30,
            elite ? "精英轨道已激活" : "精英合约   " + done + " / 5    ·    完成后免费开通",
            14,
            Dim,
            1
        );
    }

    int ammoPage;

    enum Shelf
    {
        Arena,
        Weapons,
        Ammo,
    }

    Shelf shelf;
    int selectedWeapon;
    JsonElement lastWeapons;
    Armory.Kit[] seasonGuns = [];

    void AmmoShop()
    {
        var prices = data.GetProperty("prices");
        string[] groups =
        [
            "5.56/5.45/.300",
            "7.62 / 9×39",
            Tx("短弹与特种", "PDW / Special", "Прочие"),
        ];
        for (int g = 0; g < 3; g++)
            if (UI.Small(55 + g * 123, 261, 120, groups[g], ammoPage == g, 32) && !busy)
            {
                ammoPage = g;
                product = Market.Pages[g][0];
                Reset();
            }
        var list = Market.Pages[ammoPage];
        if (!list.Contains(product))
        {
            product = list[0];
            Reset();
        }
        for (int p = 0; p < list.Length; p++)
        {
            int j = list[p],
                x = 55 + p % 2 * 185,
                y = 300 + p / 2 * 105;
            var a = Market.Get(j);
            UI.Fill(
                x,
                y,
                181,
                100,
                product == j ? Sea
                    : UI.Hover(x, y, 181, 100) ? Dim
                    : Edge
            );
            UI.Fill(x + 1, y + 1, 179, 98, product == j ? 0x214139 : 0x122126);
            Inspect.Icon(j, 9, x + 5, y + 2, 78, 48);
            UI.Label(x + 82, y + 6, 87, 36, prices[j] + " TC", 16, Gold, 2);
            UI.Label(x + 10, y + 47, 163, 25, Catalog.Names[j].Split('·')[0], 15, Text);
            UI.Label(
                x + 10,
                y + 71,
                163,
                24,
                a.Size
                    + " × "
                    + a.Count
                    + "   /   "
                    + (a.Size * a.Count)
                    + Tx(" 发", " rd", " шт."),
                13,
                Sea
            );
            if (!busy && UI.Hit(x, y, 181, 100))
            {
                product = j;
                Reset();
            }
        }
        var pack = Market.Get(product);
        string title = Catalog.Names[product].Split('·')[0].Trim();
        UI.Label(
            470,
            231,
            380,
            24,
            Tx("军火库    /    弹药", "Armory    /    Ammo", "Арсенал    /    Патроны"),
            14,
            Sea
        );
        UI.Label(
            910,
            231,
            86,
            24,
            (Array.IndexOf(list, product) + 1).ToString("00") + " / " + list.Length.ToString("00"),
            14,
            Dim,
            2
        );
        UI.Label(470, 257, 520, 41, title, 29, Text);
        Inspect.Hero(product, 9, arsenal: true);
        UI.Fill(470, 634, 526, 1, Edge);
        void Stat(int x, string label, int value)
        {
            UI.Label(x, 646, 160, 24, label, 14, Dim);
            UI.Label(x, 675, 160, 34, value.ToString(), 19, Text);
        }
        Stat(470, Tx("每盒发数", "Rounds per box", "В коробке"), pack.Size);
        Stat(640, Tx("每份盒数", "Boxes per set", "Коробок в наборе"), pack.Count);
        Stat(806, Tx("每份总发数", "Rounds per set", "Всего в наборе"), pack.Size * pack.Count);
        int unit = prices[product].GetInt32(),
            count = Quantity(5, 382),
            cost = unit * count;
        void Row(int y, string label, string value, int tint)
        {
            UI.Label(1056, y, 151, 32, label, 15, Dim);
            UI.Label(1207, y, 168, 32, value, 16, tint, 2);
        }
        UI.Label(1056, 231, 318, 36, title, 21, Text);
        Row(283, Tx("每份单价", "Unit price", "Цена"), unit + " TC", Gold);
        Row(322, Tx("兑换限制", "Limit", "Лимит"), Tx("不限购", "Unlimited", "Без лимита"), Text);
        UI.Fill(1056, 368, 318, 1, Edge);
        UI.Label(1056, 382, 151, 36, Tx("兑换份数", "Quantity", "Количество"), 15, Dim);
        Row(
            434,
            Tx("邮件领取", "By mail", "Почтой"),
            count * pack.Count
                + Tx(" 盒 / ", " boxes / ", " кор. / ")
                + count * pack.Count * pack.Size
                + Tx(" 发", " rd", " шт."),
            Sea
        );
        UI.Fill(1056, 483, 318, 1, Edge);
        Row(504, Tx("当前余额", "Balance", "Баланс"), balance + " TC", Text);
        Row(
            551,
            balance < cost ? L("还差", "Short by") : L("兑换后余额", "Remaining"),
            Math.Abs(balance - cost) + " TC",
            Gold
        );
        ActionButton(
            1056,
            633,
            318,
            balance < cost
                ? L("余额不足", "Insufficient")
                : (
                    confirm == product
                        ? Tx("确认扣除", "Confirm", "Подтвердить")
                        : Tx("兑换弹药", "Redeem ammo", "Получить")
                )
                    + "   "
                    + cost
                    + " TC",
            balance >= cost && !busy,
            () =>
            {
                if (confirm == product)
                    send("buy", product, count, 0);
                else
                    confirm = product;
            },
            Gold
        );
    }

    int Icon(int j) =>
        Market.Part(j) ? 6
        : Market.Ammo(j) ? 9
        : j >= 23 ? 5
        : j == 1 ? 1
        : j < 6 ? 4
        : j < 13 ? 9 + j % 2
        : j < 16 ? 11
        : j == 17 ? 7
        : j == 21 ? 8
        : 5 + j % 2;

    int drugPage,
        shopWeek = -1,
        kitPart;
    int aidPage;
    bool aidBundle,
        twitchPage;

    string Tr32(string zh, string en, string ru) => Language.Russian ? ru : L(zh, en);

    string SupplyName(int id, bool pack = true)
    {
        if (id == 190)
            return "xTG-12";
        if (id < 168)
            return Market.DrugNames[id - 140];
        var name = (
            Language.Russian ? Market.SupplyRu
            : Language.English ? Market.SupplyEn
            : Market.SupplyZh
        )[id - 168];
        return name
            + (pack && id < 183 && Market.Packs[id - 168] > 1 ? " ×" + Market.Packs[id - 168] : "");
    }

    int BoxLeft(int id)
    {
        string key = Market.BoxKey(s.GetProperty("Week").GetInt32(), id);
        int left = Market.Limit(id);
        for (int n = 0; n < Market.Limit(id); n++)
            if (Got(key + n))
                left--;
        return left;
    }

    void Supplies(int start, int size)
    {
        if (product < start || product >= start + size)
        {
            Reset();
            product = start;
            kitPart = 0;
        }
        bool box = start == 187,
            bundle = start == 183;
        int stride = size > 8 ? 86 : 108;
        for (int k = 0; k < size; k++)
        {
            int id = start + k,
                x = 60 + k % 2 * 182,
                y = 285 + k / 2 * stride;
            bool active = id == product;
            int tint = box
                ? (
                    id == 187 ? Sea
                    : id == 188 ? 0x7dcafa
                    : 0xcd98ff
                )
                : Gold;
            UI.Fill(x, y, 176, stride - 4, active ? Sea : Edge);
            UI.Fill(
                x + 1,
                y + 1,
                174,
                stride - 6,
                active ? 0x214139
                    : UI.Hover(x, y, 176, stride - 4) ? 0x233237
                    : Ink
            );
            if (bundle)
            {
                var parts = Market.AidKits[id - 183];
                for (int a = 0; a < parts.Length; a++)
                    Inspect.Icon(
                        parts[a],
                        1,
                        x + 5 + a * (166 / parts.Length),
                        y + 24,
                        166 / parts.Length,
                        50
                    );
            }
            else
                Inspect.Icon(id, box ? 7 : 1, x + 4, y + 3, 90, stride - 32);
            UI.Label(x + 52, y + 2, 117, 24, Market.SupplyPrices[id - 168] + " TC", 14, tint, 2);
            if (box)
                UI.Label(
                    x + 92,
                    y + 32,
                    77,
                    25,
                    level < Market.Gate(id)
                        ? "LV " + Market.Gate(id)
                        : BoxLeft(id) + " / " + Market.Limit(id),
                    13,
                    Dim,
                    2
                );
            UI.Label(x + 3, y + stride - 32, 170, 26, SupplyName(id), 14, Text, 1, true);
            if (UI.Hit(x, y, 176, stride - 4) && !busy)
            {
                Reset();
                product = id;
                kitPart = 0;
            }
        }
        int j = product,
            cost = Market.SupplyPrices[j - 168],
            gate = Market.Gate(j);
        var contents = bundle ? Market.AidKits[j - 183] : new[] { j };
        if (kitPart >= contents.Length)
            kitPart = 0;
        int focus = contents[kitPart];
        UI.Label(
            470,
            210,
            500,
            30,
            box
                ? Tr32(
                    "外观示例 · 随机同品质",
                    "Sample • Random within tier",
                    "Пример • Случайный набор"
                )
                : SupplyName(focus, false),
            16,
            Sea,
            1
        );
        Inspect.Hero(focus, box ? 7 : 1);
        UI.Label(466, 587, 506, 44, SupplyName(j), 23, Text, 1);
        UI.Label(1032, 162, 336, 38, L("兑换详情", "Details"), 18, Gold);
        UI.Label(1032, 225, 336, 54, SupplyName(j), 21, Text);
        if (bundle)
        {
            int step = 490 / contents.Length;
            for (int a = 0; a < contents.Length; a++)
            {
                string name = SupplyName(contents[a], false);
                if (UI.Small(475 + a * step, 667, step - 4, name, kitPart == a))
                    kitPart = a;
                UI.Label(1032, 281 + 25 * a, 335, 25, name + " ×1", 15, Dim);
            }
        }
        else
            UI.Label(
                1032,
                286,
                336,
                124,
                box
                    ? "LV "
                        + gate
                        + "   /   1 "
                        + Tr32(
                            "箱，同品质随机抽取。仓库直接开启。与每日黑市共用周限购。",
                            "random crate. Open in stash. Weekly limit shared with daily market.",
                            "случайный ящик. Открыть в схроне. Общий недельный лимит с рынком."
                        )
                    : Tr32(
                        "整组通过系统邮件发放，七天内领取。",
                        "Collect the full pack by mail within seven days.",
                        "Заберите набор по почте в течение семи дней."
                    ),
                16,
                Dim,
                0,
                false,
                true
            );
        if (j == 186)
            UI.Label(
                1032,
                434,
                336,
                48,
                Tr32(
                    "xTG-12 清除感染 · 蓝血暂停 120 秒（另备）",
                    "xTG-12 cures infection. Perfotoran pauses it for 120s (not included).",
                    "xTG-12 лечит инфекцию. Перфторан приостанавливает её на 120 с (отдельно)."
                ),
                14,
                Sea,
                0,
                false,
                true
            );
        bool sold = box && BoxLeft(j) == 0;
        if (j != 186)
            UI.Label(
                1032,
                438,
                336,
                40,
                box
                    ? L("本周剩余  ", "Weekly remaining  ") + BoxLeft(j) + " / " + Market.Limit(j)
                    : L("不限购", "Unlimited"),
                17,
                Text
            );
        UI.Fill(1032, 490, 336, 1, Edge);
        Number(1032, 518, cost, 6, Gold);
        UI.Label(1040 + cost.ToString().Length * 24, 506, 80, 55, "TC", 18, Gold);
        UI.Label(
            1032,
            563,
            336,
            50,
            (balance >= cost ? L("兑换后余额  ", "Balance after  ") : L("还差 ", "Short by "))
                + Math.Abs(balance - cost)
                + " TC",
            16,
            Dim
        );
        ActionButton(
            1032,
            650,
            336,
            level < gate ? "LV " + gate
                : sold ? L("已售出", "Sold")
                : balance < cost ? L("余额不足", "Insufficient")
                : confirm == j ? L("确认扣除 ", "Confirm ") + cost + " TC"
                : L("兑换商品", "Redeem"),
            level >= gate && !sold && balance >= cost,
            () =>
            {
                if (confirm != j)
                {
                    confirm = j;
                    return;
                }
                Reset();
                send("supply32", j, 1, s.GetProperty("Week").GetInt32());
            }
        );
    }

    string MedName(int j)
    {
        if (j >= 168)
            return SupplyName(j);
        if (j >= 16 && j <= 21)
            return j switch
            {
                16 => L("稀有物资箱", "Rare supplies"),
                17 => L("特等物资箱", "Epic supplies"),
                18 => L("稀有武器箱", "Rare weapons"),
                19 => L("稀有装备箱", "Rare gear"),
                20 => L("稀有贵重物品箱", "Rare valuables"),
                _ => L("装备箱（S0）", "S0 gear"),
            };
        if (j < 140)
            return Catalog.Names[j].Replace("上锁的", "").Replace("通行证 0 赛季", "S0");
        if (j >= 156)
            return j switch
            {
                156 => L("普通 · 上锁", "Common · Locked"),
                157 => L("特等 · 上锁", "Epic · Locked"),
                158 => L("普通 · 已解锁", "Common · Open"),
                159 => L("稀有 · 已解锁", "Rare · Open"),
                160 => L("特等 · 已解锁", "Epic · Open"),
                _ => L("黑色军团", "Black Division"),
            };
        if (j < 153)
            return (
                    j == 140 ? L("吗啡", "Morphine")
                    : j == 141 ? L("肾上腺素", "Adrenaline")
                    : Market.DrugNames[j - 140]
                )
                + " ×"
                + Market.Units[j - 140];
        return j == 153 ? L("跑图套餐", "Endurance kit")
            : j == 154 ? L("急救套餐", "Trauma kit")
            : L("重装套餐", "Heavy kit");
    }

    bool store21 => data.TryGetProperty("store21", out var enabled) && enabled.GetBoolean();

    int Quantity(int max, int y = 515)
    {
        if (!store21)
            return 1;
        qty = Math.Min(qty, Math.Max(max, 1));
        if (UI.Small(1220, y, 42, "-") && qty > 1)
        {
            qty--;
            confirm = -1;
        }
        if (UI.Small(1324, y, 42, "+") && qty < max)
        {
            qty++;
            confirm = -1;
        }
        UI.Label(1263, y, 60, 36, "×" + qty, 17, Text, 1);
        return qty;
    }

    void Showcase(int focus, bool kit)
    {
        int group = focus switch
        {
            156 or 158 => 0,
            159 or 19 => 1,
            157 or 160 => 2,
            161 => 3,
            _ => -1,
        };
        bool drug = focus is >= 140 and <= 152;
        if (drug || group >= 0)
        {
            if (
                UI.Small(
                    kit ? 843 : 603,
                    667,
                    kit ? 123 : 234,
                    details ? L("返回模型", "Back to model")
                        : drug ? L("查看效果", "Effects")
                        : L("预览奖池", "Loot pool")
                )
            )
            {
                details = !details;
                lootPage = 0;
                Inspect.Close();
            }
        }
        if (!details)
        {
            Inspect.Hero(focus, focus >= 140 ? 1 : Icon(focus));
            return;
        }
        if (drug)
        {
            int y = 242;
            foreach (var row in Info21.Effects[focus - 140])
            {
                UI.Label(483, y, 247, 34, L(row[0], row[1]), 16, Text);
                UI.Label(730, y, 220, 34, row[2], 16, Sea, 2);
                y += 37;
            }
        }
        else if (group >= 0)
        {
            var ids = Info21.Pools[group];
            int last = (ids.Length - 1) / 20;
            if (UI.Small(479, 545, 64, "<") && lootPage > 0)
                lootPage--;
            if (UI.Small(898, 545, 64, ">") && lootPage < last)
                lootPage++;
            string hint =
                L("悬停查看物品", "Hover for item") + "    " + (lootPage + 1) + " / " + (last + 1);
            for (int n = 0; n < 20 && lootPage * 20 + n < ids.Length; n++)
            {
                int index = ids[lootPage * 20 + n],
                    x = 480 + n % 5 * 97,
                    y = 234 + n / 5 * 76;
                UI.Fill(x, y, 93, 72, Ink);
                Inspect.Icon(10000 + index, 4, x + 2, y + 2, 89, 68);
                if (UI.Hover(x, y, 93, 72))
                    hint = Info21.Loot[index][Language.English ? 2 : 1];
            }
            UI.Label(545, 539, 351, 52, hint, 14, Text, 1);
        }
    }

    void Clinic(string categoryName, int[] deals)
    {
        bool offer = category == 7;
        int week = s.GetProperty("Week").GetInt32();
        int Fee(int n) =>
            n >= 156 ? Market.GearPrices[n - 156]
            : n >= 140 ? Market.Fees[n - 140]
            : data.GetProperty("prices")[n].GetInt32();
        int Used(int n) =>
            offer || n >= 156 ? (Got(Market.Ticket(week, n)) ? 1 : 0)
            : n == 150
                ? s.GetProperty("Receipts")
                    .EnumerateArray()
                    .Count(v => v.GetString().StartsWith("obd:" + week + ":"))
            : 0;
        if (category == 5 && !data.TryGetProperty("supply32", out _))
            for (int k = 0; k < 2; k++)
            {
                if (
                    UI.Small(
                        60 + k * 181,
                        241,
                        178,
                        k == 0 ? "01  /  02" : "02  /  02",
                        drugPage == k
                    )
                )
                {
                    drugPage = k;
                    Reset();
                    product = 140 + k * 8;
                }
            }
        int[] ids =
            category == 1 ? [156, 157, 158, 159, 160, 161]
            : offer ? deals
            : category == 6 ? [153, 154, 155]
            : Enumerable.Range(140 + drugPage * 8, drugPage == 0 ? 8 : 5).ToArray();
        if (!ids.Contains(product) || week != shopWeek)
        {
            product = ids[0];
            shopWeek = week;
            Reset();
            kitPart = 0;
        }
        for (int k = 0; k < ids.Length; k++)
        {
            int id = ids[k],
                x = category == 6 ? 60 : 60 + k % 2 * 182,
                y = category == 6 ? 282 + k * 145 : (category is 1 or 5 ? 285 : 251) + k / 2 * 110;
            int price = Fee(id);
            bool sold = offer || id >= 156 ? Used(id) > 0 : id == 150 && Used(id) >= 5;
            string badge =
                sold ? L("已兑换", "Sold")
                : offer ? price + " → " + Market.Sale(price) + " TC"
                : price + " TC";
            if (id is >= 153 and <= 155)
            {
                if (category == 6)
                {
                    UI.Fill(x, y, 358, 141, id == product ? Sea : Edge);
                    UI.Fill(x + 1, y + 1, 356, 139, id == product ? 0x203738 : Ink);
                    UI.Label(x + 12, y + 4, 222, 29, MedName(id), 16, Text, 0, true);
                    UI.Label(x + 236, y + 4, 110, 29, badge, 15, Gold, 2);
                    for (int z = 0; z < 3; z++)
                    {
                        int part = Market.Kits[id - 153][z];
                        Inspect.Icon(part, 1, x + 19 + z * 118, y + 34, 84, 76);
                        UI.Label(
                            x + 3 + z * 118,
                            y + 110,
                            116,
                            25,
                            Market.DrugNames[part - 140],
                            13,
                            Dim,
                            1,
                            true
                        );
                    }
                    if (UI.Hit(x, y, 358, 141))
                    {
                        product = id;
                        Reset();
                        kitPart = 0;
                    }
                    continue;
                }
                UI.Fill(x, y, 175, 104, id == product ? Sea : Edge);
                UI.Fill(x + 1, y + 1, 173, 102, Ink);
                for (int z = 0; z < 3; z++)
                    Inspect.Icon(Market.Kits[id - 153][z], 1, x + 5 + z * 55, y + 23, 54, 48);
                UI.Label(x + 5, y + 2, 162, 22, badge, 13, Gold, 2);
                UI.Label(x, y + 75, 175, 26, MedName(id), 15, Text, 1);
            }
            else
                Cell(
                    id,
                    x,
                    y,
                    175,
                    104,
                    id >= 140 ? 1 : Icon(id),
                    MedName(id),
                    badge,
                    id == product,
                    sold ? Dim
                        : id is 157 or 160 ? 0xcd98ff
                        : id == 159 ? 0x7dcafa
                        : Gold
                );
            if (sold)
                UI.Fill(x, y, 175, 104, Ink, 0.45f);
            if (UI.Hit(x, y, 175, 104))
            {
                product = id;
                Reset();
                kitPart = 0;
            }
        }
        int j = product,
            normal = Fee(j),
            cost = offer ? Market.Sale(normal) : normal,
            cap = offer || j >= 156 ? 1
            : j == 150 ? 5
            : 0;
        bool gated = j == 161 && level < 60,
            kit = j is >= 153 and <= 155,
            empty = cap > 0 && Used(j) >= cap;
        int[] contents = Market.Shipment(j);
        int focus = kit ? contents[kitPart] : j;
        UI.Label(
            470,
            207,
            500,
            26,
            categoryName + "   /   " + (kit ? Market.DrugNames[focus - 140] : MedName(j)),
            16,
            Sea,
            1
        );
        Showcase(focus, kit);
        UI.Label(466, 587, 506, 44, MedName(j), 24, Text, 1);
        if (kit)
            for (int z = 0; z < 3; z++)
                if (
                    UI.Small(
                        474 + z * 121,
                        667,
                        116,
                        Market.DrugNames[contents[z] - 140],
                        kitPart == z
                    )
                )
                    kitPart = z;
        UI.Label(
            1032,
            162,
            336,
            38,
            offer ? L("每周特供", "Weekly specials") : L("兑换详情", "Details"),
            18,
            Gold
        );
        UI.Label(1032, 225, 336, 56, MedName(j), 22, Text);
        string desc =
            j >= 158
                ? L("仓库直接开启 · 随机获得 ", "Open in stash · Random items ×")
                    + new[] { 2, 4, 8, 5 }[j - 158]
                    + (
                        j == 161
                            ? L("\n60 级解锁 · 与特供共用额度", "\nLV 60 · Shared weekly limit")
                            : L("\n含防具、头盔、胸挂等", "\nArmor, helmets, rigs and more")
                    )
            : j >= 156 ? L("藏身处解锁后开启", "Unlock at hideout first")
            : kit
                ? string.Join("  +  ", contents.Select(n => Market.DrugNames[n - 140]))
                    + L("\n每种一支，同封邮件发放", "\nOne each, one mail")
            : j < 23 ? L("上锁箱，需藏身处配方解锁", "Locked case. Requires hideout craft.")
            : L("通过系统邮件发放，七天内领取。", "Collect by mail within seven days.");
        UI.Label(1032, 290, 336, 88, desc, 16, Dim);
        if (kit && !offer)
        {
            double separate = contents.Sum(n => (double)Fee(n) / Market.Units[n - 140]);
            UI.Label(
                1032,
                389,
                336,
                42,
                L("按单支折算 ", "Per-dose total ")
                    + separate.ToString("0.0")
                    + " TC  /  "
                    + L("省 ", "Save ")
                    + (separate - cost).ToString("0.0"),
                16,
                Sea
            );
        }
        if (offer && data.TryGetProperty("weeklyEnd", out var expiry))
        {
            var span = TimeSpan.FromSeconds(
                Math.Max(0, expiry.GetInt64() - DateTimeOffset.UtcNow.ToUnixTimeSeconds())
            );
            UI.Label(
                60,
                610,
                360,
                42,
                L("刷新倒计时 ", "Refresh ") + span.ToString(@"d\.hh\:mm\:ss") + "   /   -25%",
                16,
                Sea
            );
        }
        if (!offer && !kit && j < 156)
            cost *= Quantity(j == 150 ? 5 - Used(j) : 5);
        if (offer)
            UI.Label(
                1032,
                389,
                336,
                42,
                L("原价 ", "Regular ")
                    + normal
                    + L(" TC    节省 ", " TC    Save ")
                    + (normal - cost)
                    + " TC",
                17,
                Sea
            );
        UI.Label(
            1032,
            438,
            336,
            40,
            cap == 0
                ? L("不限购", "Unlimited")
                : L("本周剩余  ", "Weekly remaining  ") + (cap - Used(j)) + " / " + cap,
            17,
            Text
        );
        UI.Fill(1032, 490, 336, 1, Edge);
        Number(1032, 518, cost, 6, Gold);
        UI.Label(1040 + cost.ToString().Length * 24, 506, 80, 55, "TC", 18, Gold);
        UI.Label(
            1032,
            563,
            336,
            50,
            balance >= cost
                ? L("兑换后余额  ", "Balance after  ") + (balance - cost) + " TC"
                : L("还差 ", "Short by ") + (cost - balance) + " TC",
            16,
            Dim
        );
        ActionButton(
            1032,
            650,
            336,
            gated ? L("60 级解锁", "LV 60 required")
                : empty ? L("已兑换", "Sold")
                : balance < cost ? L("余额不足", "Insufficient")
                : confirm == j ? L("确认扣除 ", "Confirm ") + cost + " TC"
                : L("兑换商品", "Redeem"),
            !gated && !empty && balance >= cost,
            () =>
            {
                if (confirm == j)
                {
                    int amount = qty;
                    Reset();
                    send(
                        offer ? "special"
                            : j >= 156 ? "gear"
                            : "medical",
                        j,
                        amount,
                        week
                    );
                }
                else
                    confirm = j;
            }
        );
    }

    bool storage;

    void Storage()
    {
        string[] names = Language.English
            ?
            [
                "Magazine case",
                "Documents case",
                "Injector case",
                "Keycard holder",
                "Plate case",
                "SICC pouch",
            ]
            : ["弹匣箱", "文件包", "注射器收纳盒", "钥匙卡收纳盒", "防弹插板箱", "SICC 收纳包"];
        if (product < 162 || product > 167)
            product = 162;
        for (int k = 0; k < 6; k++)
        {
            int id = k + 162,
                x = 60 + k % 2 * 182,
                y = 285 + k / 2 * 120;
            bool sold = Got("storage-" + id);
            Cell(
                id,
                x,
                y,
                175,
                115,
                5,
                names[k],
                sold
                    ? L("已兑换", "Sold")
                    : "LV " + Market.StorageLevel[k] + "   /   " + Market.StorageCost[k] + " TC",
                product == id,
                sold ? Dim
                    : level < Market.StorageLevel[k] ? Dim
                    : Gold
            );
            if (UI.Hit(x, y, 175, 115))
            {
                Reset();
                product = id;
            }
        }
        int n = product - 162,
            cost = Market.StorageCost[n],
            need = Market.StorageLevel[n];
        bool got = Got("storage-" + product);
        Hero(5, L("补给   /   收纳容器", "Supply   /   Storage"), names[n], Gold);
        UI.Label(1032, 162, 336, 38, L("兑换详情", "Details"), 18, Gold);
        UI.Label(1032, 246, 336, 80, names[n], 23, Text);
        UI.Label(
            1032,
            330,
            336,
            68,
            L(
                "每赛季限购一次，系统邮件发放。请在 7 天内领取。",
                "Once per season. Collect by mail within seven days."
            ),
            16,
            Dim
        );
        UI.Label(
            1032,
            426,
            336,
            40,
            L("通行证等级 ", "Pass level ") + level + " / " + need,
            17,
            level >= need ? Sea : Dim
        );
        Number(1032, 518, cost, 6, Gold);
        UI.Label(1140, 506, 80, 55, "TC", 18, Gold);
        UI.Label(
            1032,
            565,
            336,
            48,
            balance >= cost
                ? L("兑换后余额 ", "Remaining ") + (balance - cost) + " TC"
                : L("还差 ", "Short by ") + (cost - balance) + " TC",
            16,
            Dim
        );
        ActionButton(
            1032,
            650,
            336,
            got ? L("已兑换", "Sold")
                : level < need ? L("未解锁", "Locked")
                : balance < cost ? L("余额不足", "Insufficient")
                : confirm == product ? L("确认扣除 ", "Confirm ") + cost + " TC"
                : L("兑换商品", "Redeem"),
            !got && level >= need && balance >= cost,
            () =>
            {
                if (confirm == product)
                    send("storage", product, 0, 0);
                else
                    confirm = product;
            }
        );
    }

    int dailyDay = -1,
        dailyRoll = -1;

    int marketGroup;

    void DailyShop(JsonElement offers)
    {
        int day = data.GetProperty("day").GetInt32(),
            roll = s.GetProperty("BazaarRoll").GetInt32(),
            peak = s.GetProperty("Peak").GetInt32();
        bool expanded = data.TryGetProperty("goods", out var goods) && goods.GetArrayLength() > 0;
        if (day != dailyDay || roll != dailyRoll)
        {
            Reset();
            Inspect.ClearStock();
            marketGroup = expanded ? s.GetProperty("BazaarGroup").GetInt32() : 0;
            dailyDay = day;
            dailyRoll = roll;
            product = offers[0].GetInt32();
        }
        UI.Image(38, 44, 222, 556, 498);
        UI.Image(36, 615, 222, 416, 498);
        UI.Image(38, 1046, 222, 350, 498);
        UI.Image(39, 1047, 223, 348, 48);
        if (!expanded || peak < 1)
            UI.Label(60, 231, 230, 32, L("今日货架", "Daily stock"), 18, Text);
        UI.Label(1067, 231, 230, 32, L("兑换详情", "Offer details"), 18, Text);
        var time = DateTime.UtcNow.AddHours(8);
        UI.Label(
            1070,
            163,
            322,
            40,
            L("距离刷新    ", "Resets in    ")
                + (time.Date.AddDays(1) - time).ToString(@"hh\:mm\:ss"),
            15,
            Sea,
            2
        );
        if (peak < 1)
        {
            UI.RankIcon(1, 751, 348, 144);
            UI.Label(
                624,
                510,
                399,
                58,
                L("达到幸存者 II 解锁每日黑市", "Reach Survivor II to unlock"),
                20,
                Gold,
                1
            );
            UI.Label(
                60,
                290,
                350,
                54,
                L("每天六件商品，首次刷新免费。", "Six daily offers. First reroll free."),
                15,
                Dim
            );
            UI.Label(
                1067,
                294,
                307,
                60,
                L("在段位页查看黑市权益", "See Rank for market perks"),
                16,
                Dim
            );
            return;
        }
        JsonElement Good(int sku) =>
            expanded && sku >= 100000
                ? goods.EnumerateArray().FirstOrDefault(g => g.GetProperty("Sku").GetInt32() == sku)
                : default;
        string Name(int sku, bool brief = false)
        {
            var g = Good(sku);
            if (g.ValueKind != JsonValueKind.Object)
                return MedName(sku);
            string name = Tr32(
                g.GetProperty("Zh").GetString(),
                g.GetProperty("En").GetString(),
                g.GetProperty("Ru").GetString()
            );
            int amount = g.GetProperty("Qty").GetInt32();
            if (brief && name.Length > 14)
                name = name.Substring(0, 13) + "…";
            return name + (amount > 1 ? " ×" + amount : "");
        }
        int rareLeft = expanded
            ? data.GetProperty("rareLimit").GetInt32() - s.GetProperty("BazaarRare").GetInt32()
            : 0;
        bool Rare(int sku) =>
            Good(sku) is { ValueKind: JsonValueKind.Object } entry
            && entry.GetProperty("Rare").GetBoolean();
        if (expanded)
        {
            foreach (var g in goods.EnumerateArray())
                Inspect.Stock(
                    g.GetProperty("Sku").GetInt32(),
                    g.GetProperty("Tpl").GetString(),
                    g.GetProperty("Preset").GetString() != ""
                );
            string[] groups =
            {
                L("随机", "Any"),
                L("弹药", "Ammo"),
                L("日用品", "Goods"),
                L("医疗", "Meds"),
                L("装备", "Gear"),
            };
            UI.Label(57, 223, 151, 41, L("下次刷新偏好", "Next reroll"), 15, Dim);
            for (int j = 0; j < groups.Length; j++)
            {
                int left = 202 + j * 76;
                bool chosen = marketGroup == j;
                UI.Fill(left, 227, 72, 34, chosen ? Sea : Edge, chosen ? .22f : .45f);
                UI.Label(left, 227, 72, 34, groups[j], 15, chosen ? Sea : Text, 1);
                if (!busy && UI.Hit(left, 227, 72, 34))
                {
                    marketGroup = j;
                    confirm = -1;
                }
            }
            UI.Label(
                57,
                636,
                520,
                21,
                L(
                    "偏好影响两个货位   ·   稀有商品本周剩余 ",
                    "Two preferred slots   ·   Rare left this week "
                ) + rareLeft,
                13,
                Sea
            );
        }
        var sold = s.GetProperty("BazaarSold");
        bool Taken(int id) =>
            Rare(id) && rareLeft <= 0
            || Market.Twitch(id) && BoxLeft(id) == 0
            || sold.EnumerateArray().Any(v => v.GetInt32() == id);
        int selectedDay = -1,
            remaining = 0,
            count = offers.GetArrayLength() / 3;
        for (int i = 0; i < count * 3; i += 3)
        {
            int id = offers[i].GetInt32();
            if (id == product)
                selectedDay = i;
            if (!Taken(id))
                remaining++;
        }
        if (selectedDay < 0)
        {
            selectedDay = 0;
            product = offers[0].GetInt32();
            Reset();
        }
        if (!expanded)
            UI.Label(460, 232, 125, 32, "0" + remaining + "   /   0" + count, 14, Dim, 2);
        for (int k = 0; k < count; k++)
        {
            int i = k * 3,
                id = offers[i].GetInt32(),
                x = 57 + k % 3 * 178,
                y = 274 + k / 3 * 188;
            bool taken = Taken(id),
                focus = id == product,
                hot = UI.Hover(x, y, 169, 178);
            UI.Fill(x, y, 169, 178, hot ? 0x2d3537 : 0x1b2226);
            if (focus)
                UI.Fill(x, y, 169, 178, Sea, .12f);
            UI.Fill(x, y, 169, focus ? 3 : 1, focus ? Sea : Edge);
            UI.Label(
                x + 10,
                y + 5,
                80,
                23,
                offers[i + 1].GetInt32() > 0 ? "-" + offers[i + 1] + "%" : L("原价", "Base"),
                14,
                Gold
            );
            if (Rare(id))
                UI.Label(x + 80, y + 5, 78, 23, L("稀有", "Rare"), 14, Gold, 2);
            Inspect.Icon(
                id is >= 153 and <= 155 ? Market.Kits[id - 153][0] : id,
                Icon(id),
                x + 10,
                y + 28,
                149,
                89
            );
            UI.Label(
                x + 6,
                y + 117,
                157,
                28,
                Name(id, true),
                expanded ? 13 : 15,
                taken ? Dim : Text,
                1,
                true
            );
            UI.Label(
                x + 6,
                y + 144,
                157,
                28,
                Rare(id) && rareLeft <= 0 ? L("本周已达上限", "Weekly limit")
                    : taken ? L("已售出", "Sold")
                    : offers[i + 2] + " TC",
                15,
                taken ? Dim : Gold,
                1
            );
            if (UI.Hit(x, y, 169, 178) && !busy)
            {
                Reset();
                product = id;
                selectedDay = i;
            }
        }
        int cost = offers[selectedDay + 2].GetInt32(),
            fee = roll == 0 ? 0
            : expanded ? data.GetProperty("marketFee").GetInt32()
            : 15;
        int original =
            Good(product) is { ValueKind: JsonValueKind.Object } offer
                ? offer.GetProperty("Tc").GetInt32()
            : product >= 140 ? Market.Price(product, Array.Empty<int>())
            : data.GetProperty("prices")[product].GetInt32();
        bool gone = Taken(product);
        string index = (selectedDay / 3 + 1).ToString("00");
        UI.Label(632, 251, 205, 30, "SUPPLY    /    " + index, 13, Sea);
        UI.Label(844, 251, 166, 30, L("物品预览", "Preview"), 13, Dim, 2);
        Inspect.Hero(
            product is >= 153 and <= 155 ? Market.Kits[product - 153][0] : product,
            Icon(product),
            true
        );
        UI.Label(622, 623, 402, 37, Name(product), 20, Text, 1, true);
        UI.Label(1270, 231, 103, 32, index + "   /   06", 13, Dim, 2);
        UI.Label(1069, 285, 302, 58, Name(product), 17, Text, 0, false, true);
        UI.Label(
            1069,
            342,
            302,
            29,
            L("个人黑市   /   ", "Daily market   /   ") + ranks[Math.Min(6, peak)],
            14,
            Sea
        );
        UI.Fill(1069, 384, 302, 1, Edge);
        if (Market.Twitch(product))
            UI.Label(
                1069,
                397,
                302,
                83,
                Tr32(
                    "随机同品质 · 共享周额度 ",
                    "Random crate • Weekly left ",
                    "Случайный ящик • На неделе "
                )
                    + BoxLeft(product)
                    + " / "
                    + Market.Limit(product),
                14,
                Dim,
                0,
                false,
                true
            );
        else if (product is >= 153 and <= 155)
        {
            var bundle = Market.Kits[product - 153];
            for (int i = 0; i < bundle.Length; i++)
                UI.Label(
                    1069,
                    395 + i * 26,
                    302,
                    25,
                    Market.DrugNames[bundle[i] - 140] + " ×1",
                    14,
                    Sea
                );
        }
        else
            UI.Label(
                1069,
                397,
                302,
                83,
                L(
                    "通过系统邮件发放，请在 7 天内领取。\n每种商品每日限购一次。\n刷新货架不会重置限购。",
                    "Collect by mail within 7 days. Each item is limited to one per day, including rerolls."
                ),
                14,
                Dim
            );
        UI.Label(1069, 499, 220, 32, L("今日剩余", "Daily stock"), 15, Text);
        UI.Label(1290, 499, 81, 32, gone ? "0 / 1" : "1 / 1", 15, Sea, 2);
        UI.Fill(1069, 539, 302, 1, Edge);
        Inspect.Icon(22, 3, 1069, 564, 36, 36);
        Number(1120, 565, cost, 7, Gold);
        UI.Label(1124 + 28 * cost.ToString().Length, 565, 45, 36, "TC", 16, Gold);
        string old = original + " TC";
        UI.Label(1280, 565, 91, 36, old, 14, Dim, 2);
        UI.Fill(1371 - old.Length * 8, 584, old.Length * 8, 1, Dim);
        UI.Label(
            1069,
            614,
            190,
            32,
            balance < cost ? L("还差", "Short by") : L("兑换后余额", "Remaining"),
            14,
            Dim
        );
        UI.Label(1254, 614, 117, 32, Math.Abs(balance - cost) + " TC", 14, Text, 2);
        bool refresh =
            !data.TryGetProperty("canRefresh", out var available) || available.GetBoolean();
        ActionButton(
            57,
            659,
            525,
            !refresh ? Tx("暂无新商品", "No new items", "Нет новых товаров")
                : fee == 0 ? L("换一批    /    今日免费 1 次", "Reroll   /   1 free today")
                : confirm == -2 ? L("确认扣除 ", "Confirm ") + fee + " TC"
                : L("刷新   /   ", "Reroll   /   ") + fee + " TC",
            refresh && balance >= fee,
            () =>
            {
                if (fee > 0 && confirm != -2)
                {
                    confirm = -2;
                    return;
                }
                Reset();
                send("bazaar", expanded ? -1 - marketGroup : -1, roll, day);
            },
            Sea
        );
        ActionButton(
            1069,
            659,
            302,
            Rare(product) && rareLeft <= 0 ? L("本周已达上限", "Weekly limit")
                : gone ? L("已售出", "Sold")
                : balance < cost ? L("余额不足", "Insufficient")
                : confirm == product ? L("确认扣除 ", "Confirm ") + cost + " TC"
                : L("兑换商品", "Redeem"),
            !gone && balance >= cost,
            () =>
            {
                if (confirm != product)
                {
                    confirm = product;
                    return;
                }
                Reset();
                send("bazaar", product, roll, day);
            }
        );
    }

    int selectedKit;

    // The original arena array uses an index. Season weapons use permanent SKUs
    // so a filtered or reordered list cannot change the requested item.
    void ArmoryShop(JsonElement available, bool weapons)
    {
        int week = s.GetProperty("Week").GetInt32(),
            season = s.GetProperty("SeasonIndex").GetInt32(),
            revision = s.GetProperty("Revision").GetInt32();
        if (week != quotedWeek || revision != quotedRevision)
            confirm = -1;
        var offers = weapons ? seasonGuns : Armory.Kits;
        string Name(int offerIndex) =>
            weapons
                ? L(offers[offerIndex].Zh, offers[offerIndex].En)
                : offerIndex switch
                {
                    0 => L("雷电 Model 1 FA", "Radian Model 1 FA"),
                    1 => L("Saiga-12K 红线", "Saiga-12K Redline"),
                    _ => L("P90 灾厄", "P90 Scourge"),
                };
        int Preview(int i) =>
            weapons
                ? Armory.WeaponPreview + 2 * Array.IndexOf(Armory.Weapons, offers[i])
                : Armory.Preview + 2 * i;
        bool Ready(int i) =>
            weapons
                ? available.GetProperty(offers[i].Preset).GetInt32() == offers[i].Price
                : available[i].GetBoolean();
        ref int selectedIndex = ref (weapons ? ref selectedWeapon : ref selectedKit);
        int firstRow = selectedIndex / 3 * 3;
        if (offers.Length > 3)
        {
            bool back = UI.Small(813, 224, 40, "<"),
                forward = UI.Small(956, 224, 40, ">");
            if (!busy && (back || forward))
            {
                int pages = (offers.Length + 2) / 3;
                firstRow = selectedIndex =
                    (selectedIndex / 3 + pages + (back ? -1 : 1)) % pages * 3;
                Reset();
            }
        }

        for (int i = firstRow; i < Math.Min(firstRow + 3, offers.Length); i++)
        {
            var row = offers[i];
            int y = 265 + (i - firstRow) * 152;
            if (!busy && UI.Hit(55, y, 366, 141))
            {
                selectedIndex = i;
                Reset();
            }
            bool active = selectedIndex == i;
            UI.Fill(
                55,
                y,
                366,
                141,
                active ? 0x2a4135
                    : UI.Hover(55, y, 366, 141) ? Edge
                    : 0x1a292e
            );
            UI.Fill(55, y, 3, 141, active ? Sea : Edge);
            UI.Label(73, y + 6, 197, 26, Name(i), 16, Text);
            UI.Label(330, y + 6, 78, 26, row.Price + " TC", 16, Gold, 2);
            Inspect.Icon(Preview(i), 0, 90, y + 32, 296, 79);
            UI.Label(
                73,
                y + 110,
                130,
                25,
                row.Level > 0 ? "LV. " + row.Level : row.Caliber,
                14,
                Dim
            );
            bool sold = Got(row.Ticket(season, week));
            string stock =
                !Ready(i) ? Tx("暂不可用", "Unavailable", "Недоступно")
                : sold ? Tx("已兑换", "Redeemed", "Получено")
                : row.Seasonal
                    ? Tx(weapons ? "本赛季限 1 把" : "本赛季限 1 套", "1 per season", "1 за сезон")
                : Tx(weapons ? "本周限 1 把" : "本周限 1 套", "1 per week", "1 в неделю");
            UI.Label(204, y + 110, 204, 25, stock, 13, sold ? Gold : Dim, 2);
        }
        int offerIndex = selectedIndex,
            previewId = Preview(offerIndex);
        var kit = offers[offerIndex];
        UI.Label(
            470,
            231,
            336,
            24,
            weapons
                ? Tx(
                    "军火库    /    赛季武器",
                    "Armory    /    Season weapons",
                    "Арсенал    /    Оружие сезона"
                )
                : Tx(
                    "军火库    /    竞技场套件",
                    "Armory    /    Arena kits",
                    "Арсенал    /    Наборы Арены"
                ),
            14,
            Sea
        );
        UI.Label(
            offers.Length > 3 ? 858 : 910,
            231,
            86,
            24,
            $"{offerIndex + 1:00} / {offers.Length:00}",
            14,
            Dim,
            2
        );
        UI.Label(470, 257, 520, 41, Name(offerIndex), 29, Text);
        string type = weapons
            ? Tx("游戏初始预设", "Default preset", "Стандартная сборка")
            : offerIndex switch
            {
                0 => Tx("突击步枪", "Assault rifle", "Автомат"),
                1 => Tx("自动霰弹枪", "Auto shotgun", "Автодробовик"),
                _ => Tx("冲锋枪", "Submachine gun", "Пистолет-пулемёт"),
            };
        UI.Label(470, 294, 520, 24, type, 15, Dim);
        Inspect.Hero(previewId, 0);
        UI.Fill(470, 634, 526, 1, Edge);
        void Stat(int x, string label, string value)
        {
            UI.Label(x, 646, 183, 24, label, 14, Dim);
            UI.Label(x, 675, 183, 34, value, 19, Text);
        }
        Stat(
            470,
            Tx("口径", "Caliber", "Калибр"),
            weapons
                ? kit.Caliber
                : offerIndex switch
                {
                    0 => "5.56 × 45",
                    1 => "12 × 70",
                    _ => "5.7 × 28",
                }
        );
        Stat(640, Tx("整枪数量", "Weapon", "Оружие"), "× 1");
        if (weapons)
            Stat(806, Tx("随枪弹匣", "Fitted magazine", "Магазин"), "× 1");
        else
            Stat(806, Tx("备用弹匣", "Spare magazines", "Запасные магазины"), "× 2");
        UI.Label(
            1056,
            231,
            318,
            32,
            Tx(
                weapons ? "兑换内容" : "套件内容",
                weapons ? "Contents" : "Kit contents",
                "Содержимое"
            ),
            20,
            Text
        );
        for (int i = 0; i < (weapons ? 1 : 2); i++)
        {
            int y = 272 + i * 78;
            UI.Fill(1056, y, 319, 72, 0x1a292e);
            UI.Fill(1056, y, 2, 72, i == 0 ? Sea : Edge);
            Inspect.Icon(previewId + i, 0, 1063, y + 6, 96, 60);
            UI.Label(
                1169,
                y + 8,
                170,
                26,
                i == 0
                    ? Name(offerIndex)
                    : offerIndex switch
                    {
                        0 => "PMAG 30 GEN M3",
                        1 => "SAI-02",
                        _ => "FN P90",
                    },
                15,
                Text
            );
            int capacity = offerIndex switch
            {
                0 => 30,
                1 => 10,
                _ => 50,
            };
            UI.Label(
                1169,
                y + 34,
                198,
                27,
                i == 0
                    ? Tx("原厂整枪 · 含 1 个弹匣", "Includes 1 magazine", "С магазином")
                    : Tx(
                        "备用弹匣 · 容量 " + capacity + " 发",
                        capacity + "-round spare",
                        "Магазин на " + capacity
                    ),
                13,
                Dim
            );
            UI.Label(1330, y + 9, 35, 26, i == 0 ? "× 1" : "× 2", 15, Sea, 2);
        }
        UI.Label(
            1056,
            424,
            323,
            36,
            Tx(
                "空弹匣 · 请在 7 天内领取系统邮件",
                "Empty mags · Claim mail within 7 days",
                "Без патронов · Почта на 7 дней"
            ),
            14,
            Dim
        );
        UI.Fill(1056, 460, 318, 1, Edge);
        UI.Fill(1056, 545, 318, 1, Edge);
        void Row(int y, string label, string value, int tint)
        {
            UI.Label(1056, y, 170, 30, label, 14, Dim);
            UI.Label(1226, y, 149, 30, value, 16, tint, 2);
        }
        bool alreadyPurchased = Got(kit.Ticket(season, week)),
            availableNow = Ready(offerIndex),
            locked = level < kit.Level,
            shortage = balance < kit.Price;
        Row(
            472,
            Tx("通行证等级", "Pass level", "Уровень"),
            kit.Level == 0 ? Tx("不限", "Any", "Любой") : "LV. " + kit.Level,
            locked ? Gold : Sea
        );
        Row(
            505,
            kit.Seasonal
                ? Tx("赛季剩余", "Season stock", "На сезон")
                : Tx("本周剩余", "Weekly stock", "На неделю"),
            alreadyPurchased ? "0 / 1" : "1 / 1",
            Text
        );
        Row(555, Tx("当前余额", "Balance", "Баланс"), balance + " TC", Text);
        Row(
            588,
            shortage ? L("还差", "Short by") : L("兑换后余额", "Remaining"),
            Math.Abs(balance - kit.Price) + " TC",
            Gold
        );
        var label =
            !availableNow ? Tx("预设不可用", "Unavailable", "Недоступно")
            : alreadyPurchased ? Tx("已兑换", "Redeemed", "Получено")
            : locked ? Tx("等级不足", "Locked", "Закрыто")
            : shortage ? L("余额不足", "Insufficient")
            : (
                confirm == previewId
                    ? Tx("确认扣除", "Confirm", "Подтвердить")
                    : Tx(
                        weapons ? "兑换武器" : "兑换套件",
                        weapons ? "Redeem weapon" : "Redeem kit",
                        "Получить"
                    )
            )
                + "   "
                + kit.Price
                + " TC";
        ActionButton(
            1056,
            633,
            318,
            label,
            availableNow && !alreadyPurchased && !locked && !shortage,
            () =>
            {
                if (confirm != previewId)
                {
                    confirm = previewId;
                    quotedWeek = week;
                    quotedRevision = revision;
                    return;
                }
                Reset();
                send(
                    weapons ? "seasonGun" : "armory",
                    weapons ? kit.Sku : offerIndex,
                    season,
                    week
                );
            },
            Sea
        );
    }

    void Shop()
    {
        bool modern = data.TryGetProperty("supply32", out _);
        int[] first = [6, 16, modern ? 2 : 1, 23, 132],
            end = [14, 22, 6, 31, 140];
        string[] cats =
        [
            Tx("军火库", "Armory", "Арсенал"),
            L("箱子", "Cases"),
            L("补给", "Supply"),
            L("文件", "Docs"),
            L("配件", "Mods"),
            modern ? Tr32("医疗", "Medical", "Медицина") : L("针剂", "Stims"),
            L("组合包", "Kits"),
            L("特供", "Deals"),
            L("每日黑市", "Market"),
        ];
        bool supported =
            data.TryGetProperty("deals", out var specials) && specials.GetArrayLength() == 6;
        bool daily =
            (
                data.TryGetProperty("shelf", out var offers)
                || data.TryGetProperty("bazaar", out offers)
            )
            && offers.GetArrayLength() is > 0 and <= 18
            && offers.GetArrayLength() % 3 == 0;
        bool armory =
            data.TryGetProperty("armory", out var kits)
            && kits.ValueKind == JsonValueKind.Array
            && kits.GetArrayLength() == 3;
        if (!daily && category == 8 || !supported && category >= 5)
        {
            category = 0;
            product = Market.Pages[ammoPage][0];
            Reset();
        }
        for (
            int slot29 = 0;
            slot29
                < (
                    supported
                        ? daily
                            ? 9
                            : 8
                        : 5
                );
            slot29++
        )
        {
            int i = daily && supported ? (slot29 + 8) % 9 : slot29;
            int x = 44 + 106 * slot29;
            bool active = category == i;
            int tint = i == 7 ? Gold : Sea;
            UI.Fill(
                x,
                163,
                103,
                39,
                active ? tint
                    : UI.Hover(x, 163, 103, 39) ? Edge
                    : 0x1c292d,
                active ? .19f : 1f
            );
            UI.Label(x, 163, 103, 39, cats[i], 17, active || i == 7 ? tint : Text, 1);
            if (active)
                UI.Fill(x, 201, 103, 2, tint);
            if (!UI.Hit(x, 163, 103, 39) || busy)
                continue;
            category = i;
            Reset();
            kitPart = 0;
            product =
                i == 8 ? offers[0].GetInt32()
                : i == 0 ? Market.Pages[ammoPage][0]
                : i < 5 ? first[i]
                : i == 5 ? 140 + 8 * drugPage
                : i == 6 ? 153
                : specials[0].GetInt32();
        }
        if (category == 8)
        {
            DailyShop(offers);
            return;
        }
        if (category == 0)
        {
            UI.Image(38, 44, 208, 388, 522);
            UI.Image(36, 446, 208, 575, 522);
            UI.Image(38, 1035, 208, 361, 522);
            UI.Fill(1035, 163, 361, 39, 0x101b1f);
            UI.Fill(1035, 208, 361, 3, Sea);
            UI.Label(
                1056,
                163,
                318,
                39,
                Tx("兑换详情", "Exchange details", "Детали обмена"),
                18,
                Gold
            );
            if (armory)
            {
                data.TryGetProperty("seasonWeapons", out var weapons);
                if (!lastWeapons.Equals(weapons))
                {
                    lastWeapons = weapons;
                    seasonGuns =
                        weapons.ValueKind == JsonValueKind.Object
                            ? Armory
                                .Weapons.Where(k => weapons.TryGetProperty(k.Preset, out _))
                                .ToArray()
                            : Array.Empty<Armory.Kit>();
                    if (selectedWeapon >= seasonGuns.Length)
                        selectedWeapon = 0;
                    if (shelf == Shelf.Weapons && seasonGuns.Length == 0)
                        shelf = Shelf.Arena;
                }
                bool extra = seasonGuns.Length != 0;
                void Switch(Shelf which, int x, int width, string text)
                {
                    if (UI.Small(x, 218, width, text, shelf == which) && !busy && shelf != which)
                    {
                        shelf = which;
                        if (which == Shelf.Ammo)
                            product = Market.Pages[ammoPage][0];
                        Reset();
                    }
                }
                Switch(
                    Shelf.Arena,
                    55,
                    extra ? 121 : 181,
                    Tx("竞技场套件", "Arena kits", "Арена") + "   " + Armory.Kits.Length
                );
                if (extra)
                    Switch(
                        Shelf.Weapons,
                        180,
                        134,
                        Tx("赛季武器", "Season guns", "Оружие") + "   " + seasonGuns.Length
                    );
                Switch(
                    Shelf.Ammo,
                    extra ? 318 : 240,
                    extra ? 103 : 181,
                    Tx("弹药", "Ammo", "Патроны") + "   " + Market.Pages.Sum(page => page.Length)
                );
                if (shelf != Shelf.Ammo)
                {
                    bool seasonal = shelf == Shelf.Weapons;
                    ArmoryShop(seasonal ? weapons : kits, seasonal);
                    return;
                }
            }
            else
                UI.Label(59, 218, 350, 36, Tx("弹药", "Ammo", "Патроны"), 17, Text);
            AmmoShop();
            return;
        }
        UI.Image(38, 48, 205, 384, 528);
        UI.Image(38, 1008, 156, 384, 577);
        UI.Image(36, 450, 205, 540, 528);
        UI.Image(39, 1008, 156, 384, 50);
        UI.Label(61, 201, 155, 37, cats[category], 17, Text);
        UI.Label(213, 201, 205, 37, L("可用  ", "Available  ") + balance + " TC", 16, Gold, 2);
        UI.Fill(60, 237, 360, 1, Edge);
        if (
            category == 2
            && data.TryGetProperty("campaign", out var campaign23)
            && campaign23.TryGetProperty("completed", out _)
        )
        {
            if (UI.Small(60, 241, 178, L("常规补给", "Standard"), !storage))
            {
                storage = false;
                product = first[2];
                Reset();
            }
            if (UI.Small(241, 241, 178, L("收纳容器", "Storage"), storage))
            {
                storage = true;
                product = 162;
                Reset();
            }
            if (storage)
            {
                Storage();
                return;
            }
        }
        if (modern && category == 5)
        {
            if (UI.Small(60, 241, 113, Tr32("基础医疗", "First aid", "Аптечки"), aidPage == 0))
            {
                aidPage = 0;
                Reset();
            }
            if (UI.Small(177, 241, 113, Tr32("创伤处理", "Trauma", "Травмы"), aidPage == 1))
            {
                aidPage = 1;
                Reset();
            }
            if (
                UI.Small(
                    294,
                    241,
                    125,
                    L("针剂", "Stims") + " " + (drugPage + 1) + "/2",
                    aidPage == 2
                )
            )
            {
                if (aidPage == 2)
                    drugPage = 1 - drugPage;
                aidPage = 2;
                Reset();
            }
            if (aidPage != 2)
            {
                if (aidPage == 0)
                    Supplies(168, 6);
                else
                    Supplies(174, 9);
                return;
            }
        }
        if (modern && category == 6)
        {
            if (UI.Small(60, 241, 178, Tr32("针剂组合", "Stim kits", "Стимуляторы"), !aidBundle))
            {
                aidBundle = false;
                Reset();
            }
            if (UI.Small(241, 241, 178, Tr32("医疗组合", "Medical kits", "Меднаборы"), aidBundle))
            {
                aidBundle = true;
                Reset();
            }
            if (aidBundle)
            {
                Supplies(183, 4);
                return;
            }
        }
        if (category == 1 && modern)
        {
            if (UI.Small(60, 241, 116, L("上锁箱", "Locked"), !twitchPage && !gear))
            {
                gear = twitchPage = false;
                product = 16;
                Reset();
            }
            if (UI.Small(180, 241, 116, Tr32("防具军需", "Equipment", "Броня"), gear))
            {
                gear = true;
                twitchPage = false;
                product = 156;
                Reset();
            }
            if (UI.Small(300, 241, 119, "Twitch", twitchPage))
            {
                gear = false;
                twitchPage = true;
                Reset();
            }
            if (twitchPage)
            {
                Supplies(187, 3);
                return;
            }
        }
        else if (category == 1 && store21)
        {
            if (UI.Small(60, 241, 178, L("上锁箱", "Locked"), !gear))
            {
                gear = false;
                product = 16;
                Reset();
            }
            if (UI.Small(241, 241, 178, L("防具军需", "Equipment"), gear))
            {
                gear = true;
                product = 156;
                Reset();
            }
        }
        if (category >= 5 || category == 1 && gear && store21)
        {
            Clinic(cats[category], specials.EnumerateArray().Select(v => v.GetInt32()).ToArray());
            return;
        }
        var prices = data.GetProperty("prices");
        var list = Enumerable.Range(first[category], end[category] - first[category]).ToArray();
        for (int p = 0; p < list.Length; p++)
        {
            int j = list[p],
                x = 61 + p % 2 * 182,
                y = (category is 1 or 2 ? 285 : 245) + p / 2 * 120;
            string name = Catalog
                .Names[j]
                .Replace("毫米", "")
                .Replace("上锁的", "")
                .Replace("通行证 0 赛季", "S0");
            Cell(j, x, y, 174, 116, Icon(j), name, prices[j] + " TC", product == j, Gold);
            if (UI.Hit(x, y, 174, 116))
            {
                product = j;
                Reset();
            }
        }
        int cost = prices[product].GetInt32();
        bool locked = category == 3 && level < 100;
        bool limited = product >= 2 && product <= 5;
        bool sold = limited
            ? s.GetProperty("Receipts")
                .EnumerateArray()
                .Any(x => x.GetString().StartsWith("b") && x.GetString().EndsWith("-" + product))
            : Got((product == 13 ? "pack" : "b") + s.GetProperty("Week") + "-" + product);
        if (product == 19 && category == 1)
        {
            Showcase(product, false);
            UI.Label(467, 591, 506, 52, Catalog.Names[product], 25, Text, 1);
        }
        else
            Hero(Icon(product), "TC   /   " + cats[category], Catalog.Names[product], Gold);
        UI.Label(1032, 162, 336, 38, "兑换详情", 18, Gold);
        UI.Label(1032, 246, 336, 80, Catalog.Names[product], 22, Text);
        UI.Label(
            1032,
            330,
            336,
            68,
            category == 4
                    ? L(
                        "裁判配件 · 邮件领取。FC1 需配基座，Y 为黄色，R 为红色。",
                        "Ref parts by mail. FC1 needs its base. Y = yellow, R = red."
                    )
                : category == 3 ? "通行证 100 级解锁。邮件取件后，前往官方通行证上交文件。"
                : category == 1 ? "通过系统邮件发放。需在藏身处使用对应配方解锁。"
                : "通过系统邮件发放，请在七天内领取。",
            16,
            Dim
        );
        UI.Label(
            1032,
            439,
            336,
            36,
            (limited ? "本赛季剩余    " : "本周剩余    ") + (sold ? "0" : "1") + " / 1",
            17,
            Text
        );
        UI.Fill(1032, 490, 336, 1, Edge);
        Number(1032, 519, cost, 6, Gold);
        UI.Label(1040 + cost.ToString().Length * 24, 505, 80, 60, "TC", 18, Gold);
        UI.Label(
            1032,
            566,
            336,
            48,
            balance >= cost
                ? "兑换后余额    " + (balance - cost) + " TC"
                : "还差 " + (cost - balance) + " TC",
            16,
            Dim
        );
        ActionButton(
            1032,
            650,
            336,
            locked ? "100 级解锁"
                : sold ? "已兑换"
                : balance < cost ? "余额不足"
                : confirm == product ? "确认扣除 " + cost + " TC"
                : "兑换商品",
            !locked && !sold && balance >= cost,
            () =>
            {
                if (confirm == product)
                    send("buy", product, 0, 0);
                else
                    confirm = product;
            }
        );
    }

    static int Template(int kind) =>
        kind switch
        {
            1 => 1,
            2 => 0,
            3 => 22,
            _ => -1,
        };

    public int[] Picks = [];
    int revision = -1;
    string draftProfile;

    internal void StoredDraft(int rev)
    {
        if (rev == revision + 1)
            revision = rev;
    }

    int lastMode;
    int[] perkPage = [0, 0];

    static readonly string[] digits =
    [
        "75557",
        "26227",
        "71747",
        "71717",
        "55711",
        "74717",
        "74757",
        "71111",
        "75757",
        "75717",
    ];

    internal static void Number(int x, int y, int value, int step, int color)
    {
        if (UI.PassTypography)
        {
            string text = value.ToString();
            UI.Label(x, y - step, text.Length * 4 * step, 7 * step, text, 6 * step, color, 1, true);
            return;
        }
        foreach (char ch in value.ToString())
        {
            var rows = digits[ch - '0'];
            for (int r = 0; r < 5; r++)
            for (int c = 0; c < 3; c++)
                if (((rows[r] - '0') & (4 >> c)) != 0)
                    UI.Fill(x + c * step, y + r * step, step - 1, step - 1, color);
            x += 4 * step;
        }
    }

    void Tasks()
    {
        string[] names = Language.English
            ?
            [
                "Kills",
                "Extractions",
                "Raid XP",
                "Kills",
                "Extractions",
                "Raid XP",
                "Boss kills",
                "Raids completed",
                "Extract with 3+ kills",
                "Extract with 3000+ XP",
            ]
            :
            [
                "击杀敌人",
                "成功撤离",
                "战局经验",
                "击杀敌人",
                "成功撤离",
                "战局经验",
                "击杀首领",
                "完成战局",
                "击杀至少 3 人并撤离",
                "单局 3000 经验并撤离",
            ];
        string[] goals = Language.English
            ?
            [
                "Reach level 10",
                "Extract 10 times",
                "Get 60 kills",
                "Kill 2 bosses",
                "Survive 4 maps",
                "Finish 15 dailies",
            ]
            :
            [
                "达到 10 级",
                "撤离 10 次",
                "击杀 60 人",
                "击杀 2 名首领",
                "撤离 4 张地图",
                "完成 15 项日常",
            ];
        LineText(44, 180, 400, L("任务中心", "Tasks"), Text, 23);
        int daily = 0,
            weekly = 0;
        for (int k = 0; k < 2; k++)
        {
            int x = k == 0 ? 44 : 707,
                w = k == 0 ? 647 : 689;
            Board(x, 219, w, 509);
            LineText(
                x + 20,
                249,
                242,
                k == 0 ? L("每日任务", "Daily tasks") : L("每周任务", "Weekly tasks"),
                Sea,
                18
            );
            LineText(
                x + 264,
                249,
                w - 284,
                k == 0
                    ? L("北京时间 00:00 刷新", "Resets at 00:00 UTC+8")
                    : L("每 7 个赛季日刷新", "Resets every 7 season days"),
                Dim,
                14,
                2
            );
            UI.Fill(x + 18, 276, w - 36, 1, Edge);
            for (int j = 0; j < (k == 0 ? 3 : 7); j++)
            {
                int i = j + k * 3,
                    y = 303 + j * 62;
                int val = s.GetProperty(k == 0 ? "Daily" : "Weekly")[j].GetInt32(),
                    goal = data.GetProperty("goals")[i].GetInt32();
                bool done = val >= goal;
                if (done)
                {
                    if (k == 0)
                        daily++;
                    else
                        weekly++;
                }
                UI.Fill(x + 10, y - 23, w - 20, 57, done ? 0x223638 : 0x17262c);
                UI.Fill(x + 10, y - 23, 3, 57, done ? 0xb7ed72 : Edge);
                UI.Image(
                    i switch
                    {
                        0 or 3 => 90,
                        1 or 4 => 91,
                        2 or 5 => 101,
                        6 => 92,
                        7 => 94,
                        8 => 103,
                        _ => 99,
                    },
                    x + 16,
                    y - 16,
                    32,
                    32
                );
                LineText(x + 55, y, w - 405, names[i], done ? Sea : Text, 16);
                LineText(x + w - 348, y, 148, val + " / " + goal, done ? Sea : Text, 15, 2);
                LineText(
                    x + w - 198,
                    y,
                    178,
                    (done ? L("已结算  ", "Paid  ") : "")
                        + "+"
                        + data.GetProperty("bonus")[i]
                        + " XP",
                    done ? Sea : Gold,
                    15,
                    2
                );
                Meter(x + 55, y + 22, w - 255, val, goal, Sea);
            }
        }
        LineText(
            660,
            180,
            736,
            L("每日任务   ", "Daily   ")
                + daily
                + " / 3     ·     "
                + L("每周任务   ", "Weekly   ")
                + weekly
                + " / 7",
            Sea,
            16,
            2
        );
        UI.Image(41, 45, 471, 645, 88);
        LineText(
            65,
            498,
            590,
            CycleUI.Title + L("   /   赛季任务", "   /   Season quests"),
            Text,
            19
        );
        LineText(
            65,
            532,
            590,
            L("前往 Prapor 接取   ·   共 20 节", "Visit Prapor   ·   20 quests"),
            Text,
            14
        );
        LineText(64, 592, 205, L("精英合约", "Elite contracts"), Gold, 18);
        int total = 0;
        for (int i = 0; i < 6; i++)
        {
            bool done = s.GetProperty("Contracts")[i].GetBoolean();
            int x = 65 + i % 3 * 207,
                y = 640 + i / 3 * 46;
            UI.Fill(x, y - 8, 16, 16, done ? Sea : Dim);
            UI.Fill(x + 1, y - 7, 14, 14, Ink);
            if (done)
            {
                total++;
                UI.Fill(x + 4, y - 4, 8, 8, Sea);
            }
            LineText(x + 25, y, 179, goals[i], done ? Sea : Dim, 14);
        }
        LineText(
            270,
            592,
            400,
            Math.Min(total, 5)
                + " / 5    "
                + (
                    elite
                        ? L("精英轨道已激活", "Elite active")
                        : L("完成五项免费开通", "Complete five to unlock Elite")
                ),
            Gold,
            15,
            2
        );
    }

    int pinned = -1;
    bool specialization;
    int previewRole = -1,
        foxRevision = -1,
        foxQuote;

    void BlackFox()
    {
        bool supported = s.TryGetProperty("Specialization", out var saved);
        int current = supported ? saved.GetInt32() : 0,
            price = current == 0 ? 0 : 30,
            rev = s.GetProperty("Revision").GetInt32();
        bool unlocked =
            supported && level >= 5 && SeasonClock.Active(data, data.GetProperty("day").GetInt32());
        if (foxRevision != rev)
        {
            foxRevision = rev;
            previewRole = current - 1;
            confirm = -1;
        }
        LineText(
            363,
            181,
            1032,
            !supported ? L("请更新服务端至 0.30.1", "Requires server 0.30.1")
                : !unlocked
                    ? L("赛季期间通行证 5 级解锁", "Available at pass level 5 during the season")
                : current == 0
                    ? L(
                        "首次选择免费   /   之后每次切换 30 TC   /   下局 PMC 生效",
                        "First choice free   /   Changes cost 30 TC   /   Next PMC raid"
                    )
                : L(
                    "仅可装备一项   /   战局外切换   /   下局 PMC 生效",
                    "One active role   /   Switch outside raids   /   Next PMC raid"
                ),
            Sea,
            15,
            2
        );
        for (int i = 0; i < 3; i++)
        {
            int x = 44 + 457 * i;
            if (UI.Hit(x, 225, 437, 425) && !busy)
            {
                previewRole = i;
                confirm = -1;
            }
        }
        for (int i = 0; i < 3; i++)
        {
            int x = 44 + 457 * i,
                c = i == 0 ? Gold
                : i == 1 ? 0xf58d72
                : Sea;
            bool active = previewRole == i,
                hot = UI.Hover(x, 225, 437, 497);
            Board(x, 225, 437, 497);
            UI.FoxPortrait(i, x + 1, 226, 435, 227);
            UI.Fill(x + 1, 431, 435, 22, Ink, .28f);
            LineText(
                x + 24,
                347,
                215,
                Language.English ? "BLACK FOX   /   0" + (i + 1)
                    : i == 0 ? "BREACHER"
                    : i == 1 ? "ASSAULT"
                    : "RECON",
                c,
                14
            );
            UI.Label(
                x + 22,
                359,
                290,
                55,
                Language.English
                        ? (
                            i == 0 ? "Breacher"
                            : i == 1 ? "Assault"
                            : "Recon"
                        )
                    : i == 0 ? "破障手"
                    : i == 1 ? "突击手"
                    : "侦查手",
                33,
                Text
            );
            LineText(
                x + 24,
                429,
                245,
                i == 0 ? L("重装突破", "Heavy entry")
                    : i == 1 ? L("机动作战", "Mobile assault")
                    : L("敌情感知", "Threat detection"),
                c,
                16
            );
            void Stat(int row, string name, string value, int color)
            {
                int y = 482 + 49 * row;
                LineText(x + 24, y, 260, name, Text, 16);
                LineText(x + 280, y, 133, value, color, 18, 2);
                UI.Fill(x + 24, y + 25, 389, 1, Edge);
            }
            string note;
            if (i == 0)
            {
                Stat(0, L("最大负重", "Maximum carry weight"), "+20 kg", c);
                Stat(1, L("全部位直接伤害", "Direct damage taken"), "−15%", c);
                Stat(2, L("移动速度", "Movement speed"), "−8%", 0xfa876f);
                note = L(
                    "仓库和战局上限同步，超重起点不变。与重量级合计最高 +35 kg。",
                    "Stash and raid cap only. Normal threshold. Max +35 kg with Heavyweight."
                );
            }
            else if (i == 1)
            {
                Stat(0, L("压弹与卸弹速度", "Magazine packing / unpacking"), "+15%", c);
                Stat(1, L("水平与垂直后座", "Horizontal and vertical recoil"), "−15%", c);
                Stat(2, L("移动速度", "Movement speed"), "+8%", c);
                note = L(
                    "与词条叠加后，移速加成最高 15%。",
                    "Speed bonus capped at 15% including perks."
                );
            }
            else
            {
                Stat(0, L("枪械人机功效", "Weapon ergonomics"), "+20", c);
                Stat(1, L("感知半径", "Detection range"), "50 m", c);
                Stat(
                    2,
                    L("每 60 秒自动感知", "Auto scan every 60 s"),
                    Tx("持续 2.5 秒", "2.5 s", "2,5 с"),
                    c
                );
                note = L(
                    "全目标侦察独立生效。感染 UAV 125 米，强化黑狐 UAV 每 12 秒标记 8 秒。",
                    "Independent recon. Infected UAV 125 m. Black Fox+ 8 s every 12 s."
                );
            }
            UI.Label(x + 24, 607, 389, 47, note, 14, Dim);
            UI.Fill(x + 23, 662, 391, 40, active || hot ? c : Edge);
            UI.Fill(x + 24, 663, 389, 38, active ? Ink : 0x243338);
            bool equipped = current == i + 1,
                asking = confirm == 70 + i && foxQuote == price;
            bool allowed = unlocked && !equipped && balance >= price && !busy;
            if (asking)
                UI.Fill(x + 23, 662, 391, 40, c);
            string caption =
                equipped ? L("当前已装备", "Equipped")
                : !supported ? L("需要更新服务端", "Server update required")
                : !unlocked ? L("未解锁", "Locked")
                : balance < price ? L("余额不足   /   30 TC", "Insufficient funds   /   30 TC")
                : asking
                    ? (
                        price == 0
                            ? L("确认免费装备", "Confirm free selection")
                            : L("确认扣除 30 TC", "Confirm 30 TC")
                    )
                : price == 0 ? L("免费装备", "Equip free")
                : L("切换专精", "Switch role");
            if (allowed && !asking && price > 0)
            {
                LineText(x + 60, 682, 140, caption, Text, 15, 2);
                Inspect.Icon(22, 3, x + 210, 669, 26, 26);
                LineText(x + 242, 682, 120, "30 TC", Gold, 15);
            }
            else
                LineText(
                    x + 23,
                    682,
                    391,
                    caption,
                    asking ? Ink
                        : equipped ? c
                        : allowed ? Text
                        : Dim,
                    16,
                    1
                );
            if (UI.Hit(x + 23, 662, 391, 40) && !busy)
            {
                previewRole = i;
                if (asking && allowed)
                {
                    confirm = -1;
                    send("specialization", i + 1, price, current);
                    return;
                }
                foxQuote = price;
                confirm = allowed ? 70 + i : -1;
            }
            if (active || hot)
            {
                UI.Fill(x, 225, 437, 2, c);
                UI.Fill(x, 720, 437, 2, c);
                UI.Fill(x, 225, 2, 497, c);
                UI.Fill(x + 435, 225, 2, 497, c);
            }
        }
    }

    void Overview33(int[] current, bool second, Func<int, string> name)
    {
        string profile = data.TryGetProperty("pmcId", out var pid) ? pid.GetString() : null;
        int role =
            level >= 5 && s.TryGetProperty("Specialization", out var spec) ? spec.GetInt32() : 0;
        var events = s.GetProperty("Global").EnumerateArray().Select(x => x.GetInt32()).ToArray();
        bool heavy = second && current.Contains(52),
            runner = current.Contains(8);
        float run = runner ? (second ? 1.15f : 1.05f) : 1f;
        float walk = RoleEffects.Movement(role, false, runner, second, false),
            sprint = RoleEffects.Movement(role, true, runner, second, heavy) * run;
        if (events.Contains(3))
        {
            walk *= 1.05f;
            sprint = Math.Min(1.15f, sprint * 1.05f);
        }
        Board(44, 216, 896, 510);
        Board(955, 216, 441, 510);
        void Cell33(int x, int y, int w, string text, int color) =>
            UI.Label(x, y, w, 36, text, 16, color, 0, true);
        Cell33(67, 226, 300, Tx("属性", "Attribute", "Параметр"), Text);
        Cell33(372, 226, 207, Tx("配置加成", "Configured", "Настройка"), Sea);
        Cell33(
            597,
            226,
            321,
            Tx(
                "最近战局采样 · 前 → 后",
                "Last raid sample · before → after",
                "Последний рейд · до → после"
            ),
            Gold
        );
        int row = 0;
        void Stat(int bit, string label, string value)
        {
            int y = 270 + row++ * 42;
            UI.Fill(60, y, 863, 39, row % 2 == 0 ? 0x152126 : 0x1a292e);
            Cell33(70, y, 291, label, Text);
            Cell33(372, y, 217, value, Sea);
            var actual = RaidPerks.Observation(profile, bit);
            Cell33(
                597,
                y,
                310,
                actual ?? Tx("未采样", "No sample", "Нет данных"),
                actual == null ? Dim : Gold
            );
        }
        string P(float f) => (100 * (f - 1)).ToString("+0.#;-0.#;0") + "%";
        Stat(
            8,
            Tx("最大负重", "Carry limit", "Предел веса"),
            "+" + RoleEffects.CarryBonus(role, heavy, events.Contains(4)) + " kg"
        );
        Stat(
            10,
            Tx("超重起点", "Overweight threshold", "Порог перегруза"),
            "+" + RoleEffects.WeightDelta(role, heavy, false) + " kg"
        );
        Stat(3, Tx("移动速度", "Movement", "Скорость"), P(walk));
        Stat(2, Tx("冲刺速度", "Sprint", "Спринт"), P(sprint));
        Stat(
            1,
            Tx("受到直接伤害", "Direct damage taken", "Прямой урон"),
            P(1 - (role == 1 ? .15f : 0) - (events.Contains(19) ? .1f : 0))
        );
        Stat(
            4,
            Tx("后座强度", "Recoil strength", "Отдача"),
            P(1 - (role == 2 ? .15f : 0) - (events.Contains(20) ? .1f : 0))
        );
        Stat(
            5,
            Tx("人机功效", "Ergonomics", "Эргономика"),
            "+" + ((role == 3 ? 20 : 0) + (events.Contains(5) ? 15 : 0))
        );
        Stat(6, Tx("压弹技能系数", "Packing buff", "Зарядка"), role == 2 ? "+15%" : "0%");
        Stat(7, Tx("卸弹技能系数", "Unpacking buff", "Разрядка"), role == 2 ? "+15%" : "0%");
        Stat(
            9,
            Tx("侦查范围 → 目标数", "Range → targets", "Радиус → цели"),
            role == 3 ? "50 m" : "—"
        );
        Cell33(979, 232, 390, Tx("已保存配置", "Saved loadout", "Сохранено"), Sea);
        string[] names =
        [
            Tx("无专精", "None", "Нет"),
            Tx("破障手", "Breacher", "Штурмовик"),
            Tx("突击手", "Assault", "Боец"),
            Tx("侦查手", "Recon", "Разведчик"),
        ];
        Cell33(979, 278, 390, names[role], Text);
        int risk = s.GetProperty("Risk").GetInt32();
        Cell33(
            979,
            319,
            390,
            "XP +"
                + (Boost26 * 3 + Season.RiskXp(risk))
                + "%   /   "
                + Tx("薪资", "Pay", "Оплата")
                + " +"
                + Season.WageRate(risk)
                + "%",
            Gold
        );
        UI.Label(
            979,
            363,
            389,
            140,
            string.Join("  ·  ", current.Select(name)),
            15,
            Text,
            0,
            false,
            true
        );
        if (data.TryGetProperty("seasonEvents", out var global33))
            UI.Label(
                979,
                505,
                392,
                97,
                string.Join(
                    "\n",
                    global33
                        .EnumerateArray()
                        .Select(e =>
                            e.GetProperty(
                                    Language.Russian ? "ru"
                                    : Language.English ? "en"
                                    : "zh"
                                )
                                .GetString()
                        )
                ),
                14,
                Sea,
                0,
                false,
                true
            );
        UI.Label(
            979,
            611,
            389,
            96,
            Tx(
                "显示本模组加成。采样为本次启动后最近一局 PMC 首次触发的原始值，换配点后需再进战局。",
                "Mod bonuses only. Samples show first raw values in the last PMC raid this session. Raid again after changing perks.",
                "Бонусы мода. Первые значения последнего рейда ЧВК в этом сеансе. После смены нужен новый рейд."
            ),
            14,
            Dim,
            0,
            false,
            true
        );
    }

    void Perks()
    {
        if (UI.Small(44, 163, 148, L("词条配置", "Modifiers"), !specialization && sub33 == 0))
        {
            sub33 = 0;
            specialization = false;
            confirm = -1;
        }
        if (UI.Small(196, 163, 148, L("战术专精", "Specialization"), specialization))
        {
            sub33 = 0;
            specialization = true;
            confirm = -1;
        }
        bool slots = s.TryGetProperty("Loadouts", out var saved33);
        if (slots && UI.Small(348, 163, 148, Tx("配装预设", "Presets", "Наборы"), sub33 == 1))
        {
            sub33 = 1;
            save33 = -1;
            specialization = false;
            confirm = -1;
        }
        if (UI.Small(500, 163, 148, Tx("属性总览", "Stats", "Параметры"), sub33 == 2))
        {
            sub33 = 2;
            specialization = false;
            confirm = -1;
        }
        UI.Fill(
            sub33 == 2 ? 500
                : sub33 == 1 ? 348
                : specialization ? 196
                : 44,
            198,
            148,
            2,
            Sea
        );
        if (specialization)
        {
            BlackFox();
            return;
        }
        int hover = -1;
        bool second =
            data.TryGetProperty("modifiers", out var mods) && mods.ValueKind == JsonValueKind.Array;
        var rows = second ? mods.EnumerateArray().ToArray() : Array.Empty<JsonElement>();
        var costs = second
            ? rows.Select(r => r.GetProperty("cost").GetInt32()).ToArray()
            : Season.Costs;
        int WeightOf(int i) =>
            second && rows[i].TryGetProperty("risk", out var value)
                ? value.GetInt32()
                : Math.Max(0, costs[i]);
        string riskName = Language.Russian ? "Риск" : L("风险", "Risk");
        var perks =
            second
                ? rows.Select(r =>
                        Language.Local(r.GetProperty(Language.English ? "en" : "zh").GetString())
                    )
                    .ToArray()
            : Language.English ? Season.En
            : Season.Zh;
        bool Custom(int i) => second && (i == 32 || i >= 34);
        string Name(int i) =>
            Custom(i)
                ? perks[i].Split('·')[0]
                : PerkBook.Get(i, Language.English)?.Name ?? perks[i];
        string Summary(int i) =>
            i is 26 or 27
                ? (Language.Russian ? "Добыча с заражённых" : L("感染者随机掉落", "Infected drops"))
                    + (i == 26 ? " +15%" : " −15%")
            : Custom(i) ? perks[i].Split('·').Last()
            : Language.Local(perks[i]);
        bool Conflict(int i, int j) =>
            second
                ? rows[i].GetProperty("conf").EnumerateArray().Any(t => t.GetInt32() == j)
                : Season.Conflict(i, j);
        int Status(int i) =>
            second ? rows[i].GetProperty("status").GetInt32()
            : i == 20 || i == 24 || i == 32 ? 2
            : 1;

        void Icon(int i, int x, int y, int size)
        {
            if (second && i == 56)
                UI.PerkIcon(32, x, y, size, 56);
            else if (!Custom(i))
                UI.PerkIcon(i, x, y, size);
            else
                UI.Symbol(i, x + 3, y + 3, size - 6, 0xa9b2b0);
        }
        if (lastMode != (second ? 2 : 1))
        {
            lastMode = second ? 2 : 1;
            pinned = -1;
            perkPage[0] = perkPage[1] = 0;
            revision = -1;
        }
        var current = s.GetProperty("Perks")
            .EnumerateArray()
            .Select(v => v.GetInt32())
            .Order()
            .ToArray();
        int rev = s.GetProperty("Revision").GetInt32();
        string who = data.TryGetProperty("pmcId", out var account33) ? account33.GetString() : null;
        if (revision != rev || draftProfile != who)
        {
            draftProfile = who;
            revision = rev;
            Picks = current;
            confirm = save33 = -1;
        }
        int price = Got("picked") ? s.GetProperty("ResetCost").GetInt32() : 0;
        int points =
            Boost26 - (Got("kappa-lock") && !Picks.Contains(24) ? 6 : 0) + Picks.Sum(i => costs[i]);
        if (sub33 == 2)
        {
            Overview33(current, second, Name);
            return;
        }
        if (slots && sub33 == 1)
        {
            int slots33 = s.GetProperty("SlotCount").GetInt32();
            if (UI.Small(660, 163, 104, "01 – 03", presetPage == 0))
            {
                presetPage = 0;
                save33 = -1;
            }
            if (UI.Small(768, 163, 104, "04 – 05", presetPage == 1))
            {
                presetPage = 1;
                save33 = -1;
            }
            UI.Label(
                882,
                163,
                497,
                36,
                Tx(
                    "加载只更改草稿，保存配点后才生效 · 不含职业",
                    "Load into draft, then save modifiers. Specialization stays separate.",
                    "Загрузка в черновик. Сохраните модификаторы. Класс не меняется."
                ),
                15,
                Dim,
                2,
                true
            );
            for (int i = presetPage * 3; i < Math.Min(5, 3 + 3 * presetPage); i++)
            {
                int x = 44 + (i % 3) * 456;
                Board(x, 217, 436, 508);
                var row = saved33[i];
                bool empty = row.ValueKind != JsonValueKind.Array;
                var ids = empty
                    ? Array.Empty<int>()
                    : row.EnumerateArray().Select(p => p.GetInt32()).ToArray();
                bool ok =
                    !empty
                    && ids.All(id => id >= 0 && id < costs.Length && Status(id) > 0)
                    && !ids.Any(a => ids.Any(b => Conflict(a, b)));
                UI.Fill(x + 1, 218, 434, 55, 0x1b2b30);
                UI.Label(
                    x + 20,
                    220,
                    385,
                    50,
                    Tx("预设  0", "Preset  0", "Набор  0") + (i + 1),
                    20,
                    Sea
                );
                if (i >= slots33)
                {
                    UI.Label(
                        x + 25,
                        421,
                        385,
                        45,
                        Tx("通行证永久解锁", "Permanent unlock", "Навсегда")
                            + "   LV "
                            + (i == 3 ? 50 : 100),
                        18,
                        Gold,
                        1
                    );
                    continue;
                }
                string desc =
                    empty ? Tx("空槽位", "Empty slot", "Пусто")
                    : !ok ? Tx("词条已变更，请覆盖", "Outdated preset", "Устаревший набор")
                    : ids.Length == 0 ? Tx("无词条", "No perks", "Нет черт")
                    : string.Join("   /   ", ids.Select(Name));
                UI.Label(x + 22, 280, 390, 206, desc, 16, Text, 0, false, true);
                if (ok)
                {
                    int left =
                        Boost26
                        + ids.Sum(id => costs[id])
                        - (Got("kappa-lock") && !ids.Contains(24) ? 6 : 0);
                    UI.Label(
                        x + 22,
                        491,
                        390,
                        38,
                        Tx("剩余点数 ", "Points left ", "Остаток ")
                            + left
                            + "    /    "
                            + riskName
                            + " "
                            + ids.Sum(WeightOf),
                        16,
                        left < 0 ? Gold : Sea
                    );
                }
                ActionButton(
                    x + 22,
                    548,
                    390,
                    Tx("加载至草稿", "Load draft", "Загрузить"),
                    ok,
                    () =>
                    {
                        Picks = ids.Order().ToArray();
                        sub33 = 0;
                        confirm = save33 = -1;
                    },
                    Sea
                );
                ActionButton(
                    x + 22,
                    609,
                    390,
                    save33 == i
                        ? Tx("确认覆盖", "Confirm overwrite", "Подтвердить")
                        : Tx("存入当前草稿", "Store current draft", "Записать черновик"),
                    points >= 0,
                    () =>
                    {
                        if (!empty && save33 != i)
                        {
                            save33 = i;
                            return;
                        }
                        save33 = -1;
                        send("loadout", i, 0, 0);
                    }
                );
            }
            UI.Label(
                63,
                668,
                1270,
                38,
                Tx("当前草稿", "Draft", "Черновик")
                    + "   /   "
                    + string.Join("  ·  ", Picks.Select(Name)),
                14,
                Dim,
                0,
                true
            );
            return;
        }
        for (int k = 0; k < 2; k++)
        {
            int x = 48 + k * 458,
                tone = k == 0 ? 0xb7ed72 : 0xff8973;
            Board(x, 210, 442, 523);
            UI.Label(
                x + 20,
                211,
                246,
                42,
                k == 0 ? "增益    /    消耗点数" : "减益    /    获得点数",
                19,
                tone
            );
            var list = Enumerable
                .Range(0, costs.Length)
                .Where(i => Status(i) > 0 && (costs[i] < 0) == (k == 0))
                .ToArray();
            int pages = Math.Max(1, (list.Length + 6) / 7);
            perkPage[k] = Math.Clamp(perkPage[k], 0, pages - 1);
            UI.Fill(x + 16, 251, 410, 2, tone);
            if (UI.Small(x + 273, 214, 36, "<"))
                perkPage[k] = (perkPage[k] + pages - 1) % pages;
            if (UI.Small(x + 388, 214, 36, ">"))
                perkPage[k] = (perkPage[k] + 1) % pages;
            UI.Label(x + 311, 214, 74, 36, (perkPage[k] + 1) + " / " + pages, 14, Dim, 1);
            int row = 0;
            foreach (int i in list.Skip(7 * perkPage[k]).Take(7))
            {
                int y = 255 + row++ * 68;
                bool has = Picks.Contains(i),
                    blocked = Status(i) == 0 || Picks.Any(j => Conflict(i, j));
                UI.Fill(x + 16, y, 410, 64, has ? (k == 0 ? 0x2a4035 : 0x472f32) : 0x18262b);
                UI.Fill(x + 16, y, 3, 64, has ? tone : Edge);
                if (UI.Hover(x + 16, y, 410, 64))
                    hover = i;
                if (UI.Hit(x + 16, y, 64, 64))
                    pinned = pinned == i ? -1 : i;
                UI.Fill(x + 23, y + 6, 52, 52, pinned == i ? tone : Edge);
                UI.Fill(x + 24, y + 7, 50, 50, 0x0d191b);
                Icon(i, x + 26, y + 9, 46);
                string brief = i switch
                {
                    14 when second => Language.Russian
                        ? "Харизма заморожена · цены +50%"
                        : L("魅力冻结 · 商人购买价 +50%", "No Charisma XP · Buy prices +50%"),
                    20 => Language.Russian
                        ? "Еженедельно: ₽, $, € и 10 TC"
                        : L("每周领取三种货币和 10 TC", "Weekly RUB, USD, EUR and 10 TC"),
                    33 => Language.Russian
                        ? "Только разрешённые предметы"
                        : L("安全箱仅可放指定物品", "Restricted secure container"),
                    _ => Summary(i),
                };
                UI.Label(x + 85, y + 1, 266, 30, Name(i), 16, blocked ? Dim : Text, 0, true);
                UI.Label(
                    x + 85,
                    y + 28,
                    266,
                    36,
                    brief,
                    13,
                    blocked ? Dim
                        : has ? tone
                        : 0xabbebf,
                    0,
                    false,
                    true
                );
                UI.Label(
                    x + 356,
                    y,
                    65,
                    64,
                    Status(i) == 0 ? (L("锁", "Off"))
                        : blocked ? "×"
                        : (has ? "✓ " : "") + (k == 1 ? "+" : "") + costs[i],
                    17,
                    blocked ? Dim : tone,
                    1
                );
                if (UI.Hit(x + 80, y, 346, 64) && !busy && !blocked)
                {
                    Picks = has
                        ? Picks.Where(j => j != i).ToArray()
                        : Picks.Append(i).Order().ToArray();
                    confirm = -1;
                    return;
                }
            }
        }
        Board(964, 210, 428, 523);
        int focus =
            pinned >= 0 ? pinned
            : hover >= 0 ? hover
            : 0;
        var info = second ? null : PerkBook.Get(focus, Language.English);
        UI.Label(
            984,
            211,
            386,
            28,
            pinned < 0
                ? L(
                    "悬停查看 · 点图标固定 · 点文字配点",
                    "Hover for details · icon pins · text selects"
                )
                : L("已固定 · 再点图标取消固定", "Pinned · click icon to release"),
            14,
            Dim
        );
        Icon(focus, 984, 242, 48);
        UI.Label(1050, 236, 320, 32, Name(focus), 20, Text);
        UI.Label(
            1050,
            266,
            320,
            24,
            (costs[focus] > 0 ? L("减益  +", "Debuff  +") : L("增益  ", "Buff  "))
                + costs[focus]
                + L(" 点", " pts")
                + (costs[focus] > 0 ? "    /    " + riskName + " " + WeightOf(focus) : ""),
            15,
            costs[focus] > 0 ? 0xff8973 : 0xb7ed72,
            0,
            true
        );
        int extraHeight = focus == 42 || Language.Russian ? 30 : 0;
        string details = focus switch
        {
            42 => Language.Russian
                ? "Скупщик −7. Снятие вернёт репутацию.\nЗа Дикого другие Дикие враждебны.\nХуже снаряжение, 1 выход, ожидание ×6.\nЯщик Диких ×9 по времени. Выходы за плату ×4.\nЦены Скупщика ×1,2. БТР недоступен."
                : L(
                    "Fence 声望设为 −7，卸下恢复原值。\nScav 遭同阵营攻击，仅 1 个撤离点，装备变差。\n出击冷却 ×6，Scav 宝箱耗时 ×9。\n付费撤离 ×4，黑商价格 ×1.2，无法使用 BTR。",
                    "Fence rep −7. Removing restores prior rep.\nScav AI attacks you as a Scav. Worse kit, 1 exit.\nScav cooldown ×6. Scav Case time ×9.\nPaid exits ×4. Fence prices ×1.2. No BTR."
                ),
            26 => Language.Russian
                ? "Шанс добычи с заражённых ×1,15. Выход или гибель: 15% на 5 TC и отдельно 3% на ящик по почте."
                : L(
                    "感染者随机掉率 ×1.15。成功撤离或阵亡时独立抽取：15% 获得 5 TC，3% 邮寄随机补给箱。",
                    "Infected drop chance ×1.15. Survive or die: 15% for 5 TC and a separate 3% for a mailed supply crate."
                ),
            27 => Language.Russian
                ? "Шанс добычи с заражённых ×0,85. Шанс 15% потерять до 5 TC из оплаты рейда. Гарантированные награды и шанс ящика Black Division не меняются."
                : L(
                    "感染者随机掉率 ×0.85。15% 概率本局薪资减少最多 5 TC。保底奖励与黑色军团箱概率不变。",
                    "Infected drop chance ×0.85. 15% chance to lose up to 5 TC from raid pay. Guaranteed rewards and Black Division odds stay the same."
                ),
            _ => info?.Detail ?? Summary(focus),
        };
        UI.Label(
            985,
            291,
            384,
            72 + extraHeight,
            details,
            focus == 42 ? 13 : 15,
            Text,
            0,
            false,
            true
        );
        var conflicts = Enumerable
            .Range(0, costs.Length)
            .Where(j => Conflict(focus, j))
            .Select(j => Name(j))
            .ToArray();
        UI.Label(
            985,
            364 + extraHeight,
            384,
            58,
            conflicts.Length == 0
                ? L("无互斥词条", "No conflicts")
                : L("互斥 · ", "Conflicts · ") + string.Join(" / ", conflicts),
            14,
            Gold
        );
        UI.Fill(986, 429 + extraHeight, 382, 1, Edge);
        int risk = Picks.Sum(i => WeightOf(i));
        UI.Label(
            990,
            434 + extraHeight,
            380,
            34,
            L("剩余点数  ", "Points left  ") + points + "    /    " + riskName + " " + risk,
            17,
            points < 0 ? Gold : Sea,
            0,
            true
        );
        UI.Label(
            990,
            469 + extraHeight,
            228,
            32,
            "XP +"
                + (Boost26 * 3 + Season.RiskXp(risk))
                + "%   "
                + (Language.Russian ? "Оплата" : L("薪资", "Pay"))
                + " +"
                + Season.WageRate(risk)
                + "%",
            15,
            Sea,
            0,
            true
        );
        UI.Label(
            1220,
            469 + extraHeight,
            150,
            32,
            "保存费用    " + price + " TC",
            15,
            Gold,
            2,
            true
        );
        if (!busy && UI.Small(990, 538, 172, "还原已保存"))
        {
            Picks = current;
            confirm = -1;
            return;
        }
        if (!busy && UI.Small(1175, 538, 184, "清空选择"))
        {
            Picks = [];
            confirm = -1;
            return;
        }
        foreach (int idx in new[] { 20, 24 })
        {
            bool weekly = idx == 20,
                eligible =
                    (weekly || s.GetProperty("Level").GetInt32() >= 30)
                    && current.Contains(idx)
                    && !Got(weekly ? "stipend-" + s.GetProperty("Week") : "kappa");
            if (
                eligible
                && UI.Small(
                    weekly ? 990 : 1175,
                    588,
                    172,
                    weekly
                        ? (Language.Russian ? "Забрать" : L("领取保护费", "Claim stipend"))
                        : L("赛季 Kappa", "Season Kappa")
                )
                && !busy
            )
                send("stipend", idx, 0, 0);
        }
        bool same = current.SequenceEqual(Picks);
        ActionButton(
            990,
            639,
            369,
            same ? "已保存"
                : points < 0 ? "点数不足"
                : balance < price ? "余额不足"
                : confirm == 42 ? "确认保存   /   " + price + " TC"
                : "保存配点",
            !same && points >= 0 && balance >= price,
            () =>
            {
                if (confirm == 42)
                {
                    send("perks", -1, 0, 0);
                    confirm = -1;
                }
                else
                    confirm = 42;
            }
        );
    }

    int rankSection = 1;

    void Rank()
    {
        int rp = s.GetProperty("Rp").GetInt32(),
            r = Math.Clamp(rp / 500, 0, 6),
            peak = Math.Clamp(s.GetProperty("Peak").GetInt32(), 0, 6);
        bool has = s.TryGetProperty("HonorStars", out var earned);
        int stars = has ? earned.GetInt32() : 0;
        int titleStars31 = s.TryGetProperty("TitleStars", out var permanent31)
            ? permanent31.GetInt32()
            : stars;
        if (!has && rankSection == 1)
            rankSection = 0;
        UI.Fill(44, 163, 1352, 43, 0x152126);
        for (int i = 0; i < 3; i++)
        {
            if (i == 1 && !has)
                continue;
            int x = 44 + i * 151;
            bool active = i == rankSection;
            if (active || UI.Hover(x, 163, 151, 43))
                UI.Fill(x, 163, 151, 43, Sea, active ? .15f : .07f);
            if (active)
                UI.Fill(x, 204, 151, 2, Sea);
            UI.Label(
                x,
                163,
                151,
                42,
                i == 0 ? L("排位等级", "Rank levels")
                    : i == 1 ? L("荣誉与权益", "Honor & perks")
                    : L("赛季排行榜", "Leaderboard"),
                15,
                active ? Sea : Dim,
                1
            );
            if (UI.Hit(x, 163, 151, 43))
                rankSection = i;
        }
        UI.Label(
            978,
            163,
            397,
            43,
            L("最高段位     /     ", "Peak rank     /     ") + ranks[peak],
            15,
            Sea,
            2
        );
        UI.Image(37, 44, 223, 872, 497);
        UI.Image(38, 932, 223, 464, 497);
        UI.Image(39, 933, 224, 462, 48);
        UI.Label(79, 249, 325, 30, CycleUI.Code + "    /    SEASON RANK", 13, Dim);
        UI.Label(614, 249, 265, 30, L("当前段位", "Current rank"), 14, Dim, 2);
        for (int k = 0; k < 7; k++)
        {
            int x = 61 + k * 120;
            UI.Fill(x, 299, 113, 213, k == r ? 0x2d4145 : Ink, k == r ? .96f : .66f);
            UI.Fill(x, 299, 113, k == r ? 3 : 1, k == r ? Sea : Edge);
            UI.RankIcon(k, x + 1, 316, 111);
            UI.Label(x + 4, 433, 105, 35, ranks[k], 15, k == r ? Text : Dim, 1, true);
            UI.Label(x, 468, 113, 28, (k * 500) + " RP", 14, k <= r ? Sea : Dim, 1);
        }
        UI.Label(200, 539, 560, 42, ranks[r], 28, Text, 1);
        if (r == 6 && stars > 0)
            UI.Label(
                180,
                580,
                600,
                37,
                stars > 10 ? "★  × " + stars : string.Join("   ", Enumerable.Repeat("★", stars)),
                19,
                Gold,
                1
            );
        else
            UI.Label(
                170,
                580,
                620,
                37,
                r == 6
                    ? L("每 2,000 RP 获得一颗荣誉星", "One star per 2,000 RP")
                    : L("小段位   ", "Division   ")
                        + new[] { "III", "II", "I" }[rp % 500 * 3 / 500],
                16,
                Gold,
                1
            );
        int next = r == 6 ? 3000 + 2000 * (stars + 1) : (r + 1) * 500;
        UI.Label(
            112,
            625,
            275,
            31,
            rp.ToString("N0") + " / " + next.ToString("N0") + " RP",
            15,
            Sea
        );
        UI.Label(
            395,
            625,
            453,
            31,
            (
                r == 6
                    ? L("距离下一颗荣誉星还需  ", "Next star in  ")
                    : L("距离下一段位还需  ", "Next rank in  ")
            )
                + (next - rp)
                + " RP",
            14,
            Dim,
            2
        );
        float progress = Math.Clamp(1f - (next - rp) / (r == 6 ? 2000f : 500f), 0f, 1f);
        for (int i = 0; i < 40; i++)
            UI.Fill(112 + i * 738 / 40, 666, 16, 6, i < (int)(40 * progress) ? Sea : Edge);
        if (rankSection == 1)
        {
            int claimed = s.GetProperty("HonorClaimed").GetInt32();
            UI.Label(956, 232, 220, 32, L("赛季荣誉", "Season honors"), 18, Text);
            UI.Label(
                1170,
                232,
                202,
                32,
                L("荣誉星    ★  ", "Stars    ★  ") + stars.ToString("00"),
                15,
                Gold,
                2
            );
            UI.Label(956, 288, 224, 32, L("星级奖励", "Star rewards"), 16, Text);
            UI.Label(
                1180,
                288,
                191,
                32,
                L("待领取    ", "Pending    ") + (stars - claimed),
                14,
                Sea,
                2
            );
            for (int i = 0; i < 2; i++)
            {
                int x = 956 + i * 213;
                UI.Fill(x, 330, 202, 101, Edge);
                UI.Fill(x + 1, 331, 200, 99, 0x19272b);
                Inspect.Icon(i == 0 ? 22 : Market.Boxes[0], i == 0 ? 3 : 5, x + 49, 336, 104, 64);
                UI.Label(
                    x,
                    399,
                    202,
                    29,
                    i == 0 ? "100 TC" : L("稀有物资箱  ×1", "Rare supplies ×1"),
                    14,
                    Text,
                    1
                );
            }
            ActionButton(
                956,
                445,
                415,
                stars > claimed
                    ? L("领取星级奖励", "Claim star reward")
                    : L("暂无待领奖励", "No rewards pending"),
                stars > claimed,
                () => send("honor", claimed + 1, 0, 0)
            );
            UI.Fill(956, 512, 415, 1, Edge);
            UI.Label(956, 521, 370, 32, L("专属称号", "Exclusive titles"), 16, Text);
            for (int i = 0; i < 2; i++)
            {
                int id = 18 + i,
                    need = 5 + i * 5,
                    y = 563 + i * 55;
                UI.Fill(956, y, 415, 47, 0x192529);
                Tag(id, 956, y + 8, 136);
                bool worn = s.GetProperty("Title").GetInt32() == id;
                UI.Label(1105, y, 140, 47, "★   " + need + L("  解锁", "  required"), 14, Dim);
                bool hot = UI.Hover(1240, y, 131, 47);
                UI.Label(
                    1240,
                    y,
                    117,
                    47,
                    worn ? (hot ? L("卸下", "Unequip") : L("已佩戴", "Equipped"))
                        : titleStars31 >= need ? L("佩戴", "Equip")
                        : L("未解锁", "Locked"),
                    14,
                    titleStars31 >= need ? Sea : Dim,
                    2
                );
                if (titleStars31 >= need && !busy && UI.Hit(1240, y, 131, 47))
                    send("title", worn ? -1 : id, 0, 0);
            }
            UI.Label(
                956,
                674,
                415,
                33,
                L(
                    "达到 3,000 RP 后，每增加 2,000 RP 获得一颗星。",
                    "Earn a star per 2,000 RP beyond 3,000 RP."
                ),
                13,
                Dim
            );
            return;
        }
        if (rankSection == 0)
        {
            UI.Label(
                956,
                232,
                419,
                32,
                L("段位奖励   /   黑市权益", "Rank rewards   /   Market perks"),
                18,
                Text
            );
            string[] perks = Language.English
                ?
                [
                    "Base shop",
                    "Daily market",
                    "Medical kits",
                    "Arena mods",
                    "Equipment",
                    "Black Division LV 60",
                    "Elite cases",
                ]
                :
                [
                    "基础商店",
                    "每日黑市",
                    "医疗组合包",
                    "竞技场配件",
                    "防具箱",
                    "黑色军团 LV 60",
                    "特等箱",
                ];
            for (int i = 0; i < 7; i++)
            {
                int y = 280 + i * 56;
                UI.Fill(945, y, 438, 53, i == r ? Sea : 0x192125, i == r ? .17f : 1f);
                UI.RankIcon(i, 950, y + 4, 44);
                UI.Label(
                    1001,
                    y,
                    272,
                    26,
                    ranks[i] + "   " + i * 500 + " RP   /   " + perks[i],
                    12,
                    i <= peak ? Sea : Dim
                );
                UI.Label(
                    1001,
                    y + 24,
                    272,
                    26,
                    Language.Local((Language.English ? Season.RankEn : Season.RankZh)[i])
                        + (
                            i == 0 ? "" : "   +" + new[] { 0, 30, 50, 80, 120, 200, 200 }[i] + " TC"
                        ),
                    12,
                    Dim
                );
                bool taken = Got("rank-" + i),
                    ready = i <= peak && (i > 0 || data.GetProperty("played").GetBoolean());
                if (!taken && ready)
                    ActionButton(
                        1278,
                        y + 3,
                        99,
                        L("领取", "Claim"),
                        !busy,
                        () => send("rank", i, 0, 0),
                        Sea
                    );
                else
                    UI.Label(
                        1278,
                        y,
                        99,
                        52,
                        taken ? L("已领取", "Claimed") : L("未解锁", "Locked"),
                        13,
                        Dim,
                        1
                    );
            }
            UI.Label(
                951,
                677,
                430,
                34,
                L(
                    "普通 +2   首领 +10   撤离 +20   单局上限 +60 RP",
                    "Kill +2   Boss +10   Extract +20   Cap +60 RP"
                ),
                13,
                Dim
            );
            return;
        }
        UI.Label(956, 232, 420, 32, L("赛季排行榜", "Season leaderboard"), 18, Text);
        int n = 0;
        foreach (
            var row in data.GetProperty("board")
                .EnumerateArray()
                .OrderByDescending(z => z.GetProperty("Rp").GetInt32())
                .Take(8)
        )
        {
            int y = 278 + n * 44;
            UI.Label(944, y, 33, 43, (++n).ToString("00"), 14, n <= 3 ? Gold : Dim, 1);
            UI.RankIcon(Math.Clamp(row.GetProperty("Rp").GetInt32() / 500, 0, 6), 979, y + 4, 34);
            Identity(row, 1017, y + 6, 262, row.GetProperty("Name").ToString());
            UI.Label(1282, y, 94, 43, row.GetProperty("Rp") + " RP", 14, Sea, 2);
            UI.Fill(946, y + 43, 432, 1, Edge);
        }
        if (n == 0)
            UI.Label(
                950,
                287,
                418,
                43,
                L("首局 PMC 结算后上榜", "Complete a PMC raid first"),
                15,
                Dim,
                1
            );
        if (s.TryGetProperty("Summary", out var summary))
            UI.Label(950, 635, 425, 79, summary.GetString(), 12, Sea);
    }
}

static class Info21
{
    public static readonly string[][][] Effects =
    [
        [
            ["镇痛", "Pain", "300s"],
            ["缓解震荡", "Contusion", ""],
        ],
        [
            ["镇痛", "Pain", "60s"],
            ["缓解震荡", "Contusion", "60s"],
            ["耐力", "Endurance", "+10 1s → 60s"],
            ["力量", "Strength", "+10 1s → 60s"],
            ["抗压", "Stress Resistance", "-10 1s → 60s"],
            ["生命恢复", "Health Rate", "+4 1s → 15s"],
            ["水分变化", "Hydration Rate", "-1 50s → 30s"],
            ["能量变化", "Energy Rate", "-0.8 50s → 30s"],
        ],
        [
            ["镇痛", "Pain", "240s"],
            ["缓解震荡", "Contusion", "240s"],
            ["生命恢复", "Health Rate", "+1 1s → 300s"],
            ["代谢", "Metabolism", "+20 1s → 300s"],
            ["健康", "Health", "+20 1s → 300s"],
            ["活力", "Vitality", "+20 1s → 300s"],
            ["手部震颤", "Hands Tremor", "270s → 30s"],
            ["隧道视野", "Quantum Tunnelling", "270s → 30s"],
        ],
        [
            ["最大体力", "Max Stamina", "+30 1s → 240s"],
            ["体力恢复", "Stamina Rate", "+2 1s → 240s"],
            ["手部震颤", "Hands Tremor", "200s → 40s"],
            ["隧道视野", "Quantum Tunnelling", "200s → 40s"],
        ],
        [
            ["止轻出血", "Light Bleeding", "180s"],
            ["止重出血", "Heavy Bleeding", "180s"],
            ["活力", "Vitality", "+20 1s → 180s"],
            ["代谢", "Metabolism", "-5 1s → 180s"],
            ["止血", "Remove All Blood Losses", "180s"],
            ["手部震颤", "Hands Tremor", "170s → 40s"],
            ["水分变化", "Hydration Rate", "-1.4 170s → 40s"],
        ],
        [
            ["止轻出血", "Light Bleeding", "60s"],
            ["止重出血", "Heavy Bleeding", "60s"],
            ["健康", "Health", "+5 1s → 60s"],
            ["止血", "Remove All Blood Losses", "1s → 60s"],
            ["水分变化", "Hydration Rate", "-0.3 1s → 120s"],
        ],
        [
            ["镇痛", "Pain", "120s"],
            ["耐力", "Endurance", "+10 1s → 120s"],
            ["力量", "Strength", "+20 1s → 120s"],
            ["最大体力", "Max Stamina", "+30 1s → 120s"],
            ["水分变化", "Hydration Rate", "-0.45 1s → 60s"],
            ["能量变化", "Energy Rate", "-0.45 1s → 60s"],
        ],
        [
            ["力量", "Strength", "+10 1s → 900s"],
            ["耐力", "Endurance", "+20 1s → 900s"],
            ["体力恢复", "Stamina Rate", "+0.5 1s → 900s"],
            ["水分变化", "Hydration Rate", "-0.1 30s → 900s"],
            ["能量变化", "Energy Rate", "-0.1 30s → 900s"],
        ],
        [
            ["负重上限", "Weight Limit", "+50% 1s → 900s"],
            ["生命恢复", "Health Rate", "-0.1 1s → 900s"],
        ],
        [
            ["缓解震荡", "Contusion", ""],
            ["生命恢复", "Health Rate", "+6.5 1s → 60s"],
            ["能量变化", "Energy Rate", "+0.5 1s → 60s"],
            ["代谢", "Metabolism", "+20 1s → 90s"],
            ["免疫力", "Immunity", "+20 1s → 90s"],
            ["能量变化", "Energy Rate", "-3 65s → 20s"],
            ["耐力", "Endurance", "-5 65s → 60s"],
            ["健康", "Health", "-5 65s → 60s"],
        ],
        [
            ["耐力", "Endurance", "+20 1800s"],
            ["力量", "Strength", "+20 1800s"],
            ["专注", "Attention", "+20 1800s"],
            ["感知", "Perception", "+20 1800s"],
            ["负重上限", "Weight Limit", "+45% 1800s"],
            ["最大体力", "Max Stamina", "-20 1800s"],
            ["体力恢复", "Stamina Rate", "-1 1800s"],
            ["生命恢复", "Health Rate", "-1 1800s"],
        ],
        [
            ["抗压", "Stress Resistance", "+30 1s → 60s"],
            ["健康", "Health", "+30 1s → 60s"],
            ["活力", "Vitality", "+30 1s → 60s"],
            ["耐力", "Endurance", "-10 65s → 60s"],
            ["体力恢复", "Stamina Rate", "-0.8 65s → 60s"],
        ],
        [
            ["体温", "Body Temperature", "-4 1s → 600s"],
            ["能量变化", "Energy Rate", "+0.05 1s → 600s"],
            ["水分变化", "Hydration Rate", "+0.05 1s → 600s"],
            ["感知", "Perception", "+30 1s → 600s"],
            ["体温", "Body Temperature", "+6 606s → 300s"],
        ],
    ];
    public static readonly int[][] Pools =
    [
        [
            0,
            1,
            2,
            3,
            4,
            5,
            6,
            7,
            8,
            9,
            10,
            11,
            12,
            13,
            14,
            15,
            16,
            17,
            18,
            19,
            20,
            21,
            22,
            23,
            24,
            25,
            26,
            27,
            28,
            29,
            30,
            31,
            32,
            33,
            34,
            35,
            36,
            37,
            38,
            39,
            40,
            41,
            42,
            43,
            44,
            45,
            46,
            47,
            48,
            49,
            50,
            51,
            52,
            53,
            54,
            55,
            56,
            57,
            58,
            59,
            60,
            61,
            62,
            63,
            64,
            65,
            66,
            67,
            68,
            69,
            70,
            71,
            72,
            73,
            74,
            75,
            76,
            77,
            78,
            79,
            80,
            81,
            82,
            83,
            84,
            85,
            86,
            87,
            88,
            89,
            90,
            91,
            92,
            93,
            94,
            95,
            96,
            97,
            98,
            99,
            100,
            101,
            102,
            103,
            104,
            105,
            106,
            107,
            108,
            109,
            110,
            111,
            112,
            113,
            114,
            115,
            116,
            117,
            118,
            119,
            120,
            121,
            122,
            123,
        ],
        [
            0,
            1,
            2,
            3,
            4,
            5,
            6,
            7,
            8,
            9,
            10,
            11,
            12,
            13,
            14,
            15,
            16,
            17,
            18,
            19,
            20,
            21,
            22,
            23,
            24,
            25,
            26,
            27,
            28,
            29,
            30,
            31,
            32,
            33,
            34,
            35,
            36,
            37,
            38,
            39,
            40,
            41,
            42,
            43,
            44,
            45,
            46,
            47,
            48,
            49,
            50,
            51,
            52,
            53,
            54,
            55,
            56,
            57,
            58,
            59,
            60,
            61,
            62,
            63,
            64,
            65,
            66,
            67,
            68,
            69,
            70,
            71,
            72,
            73,
            74,
            75,
            76,
            77,
            78,
            79,
            80,
            81,
            82,
            83,
            84,
            85,
            86,
            87,
            88,
            89,
            90,
            91,
            92,
            93,
            94,
            95,
            96,
            97,
            98,
            99,
            100,
            101,
            102,
            103,
            104,
            105,
            106,
            107,
            108,
            109,
            110,
            111,
            112,
            113,
            114,
            115,
            116,
            117,
            118,
            119,
            120,
            121,
            122,
            123,
        ],
        [
            0,
            1,
            2,
            3,
            4,
            5,
            6,
            7,
            8,
            9,
            10,
            11,
            12,
            13,
            14,
            15,
            16,
            17,
            18,
            19,
            20,
            21,
            22,
            23,
            24,
            25,
            26,
            27,
            28,
            29,
            30,
            31,
            32,
            33,
            34,
            35,
            36,
            37,
            38,
            39,
            40,
            41,
            42,
            43,
            44,
            45,
            46,
            47,
            48,
            49,
            50,
            51,
            52,
            53,
            54,
            55,
            56,
            57,
            58,
            59,
            60,
            61,
            62,
            63,
            64,
            65,
            66,
            67,
            68,
            69,
            70,
            71,
            72,
            73,
            74,
            75,
            76,
            77,
            78,
            79,
            80,
            81,
            82,
            83,
            84,
            85,
            86,
            87,
            88,
            89,
            90,
            91,
            92,
            93,
            94,
            95,
            96,
            97,
            98,
            99,
            100,
            101,
            102,
            103,
            104,
            105,
            106,
            107,
            108,
            109,
            110,
            111,
            112,
            113,
            114,
            115,
            116,
            117,
            118,
            119,
            120,
            121,
            122,
            123,
        ],
        [
            124,
            125,
            126,
            127,
            128,
            66,
            129,
            130,
            34,
            131,
            132,
            133,
            134,
            135,
            136,
            137,
            138,
            139,
            140,
            141,
            142,
            143,
            144,
            145,
            146,
            147,
            113,
            148,
            149,
            150,
            151,
            68,
        ],
    ];
    public static readonly string[][] Loot =
    [
        [
            "545cdb794bdc2d3a198b456a",
            "6B43 屏障-Sh 防弹衣（数码丛林迷彩）",
            "6B43 Zabralo-Sh body armor (EMR)",
        ],
        ["5648a7494bdc2d9d488b4583", "PACA 软质防弹背心", "PACA Soft Armor"],
        ["5ab8e4ed86f7742d8e50c7fa", "MF-UNTAR防弹背心", "MF-UNTAR body armor"],
        ["5ab8e79e86f7742d8b372e78", "BNTI Gzhel-K（彩瓷-K）防弹衣", "BNTI Gzhel-K body armor"],
        [
            "5b44cd8b86f774503d30cba2",
            "IOTV Gen4 防弹衣（全面防护型，复合迷彩）",
            "IOTV Gen4 body armor (Full Protection Kit, MultiCam)",
        ],
        [
            "5b44cf1486f77431723e3d05",
            "IOTV Gen4 防弹衣（突击型，复合迷彩）",
            "IOTV Gen4 body armor (Assault Kit, MultiCam)",
        ],
        [
            "5b44d0de86f774503d30cba8",
            "IOTV Gen4 防弹衣（高机动型，复合迷彩）",
            "IOTV Gen4 body armor (High Mobility Kit, MultiCam)",
        ],
        ["5b44d22286f774172b0c9de8", "BNTI Kirasa-N（胸甲-N）防弹衣", "BNTI Kirasa-N body armor"],
        ["5c0e51be86f774598e797894", "6B13 突击甲（丛林迷彩）", "6B13 assault armor (Flora)"],
        ["5c0e53c886f7747fa54205c7", "6B13 突击甲（数码丛林迷彩）", "6B13 assault armor (EMR)"],
        [
            "5c0e541586f7747fa54205c9",
            "6B13 M 突击甲（Killa 版）",
            "6B13 M assault armor (Killa Edition)",
        ],
        [
            "5c0e57ba86f7747fa141986d",
            "6B23-2 防弹衣（山地丛林迷彩）",
            "6B23-2 body armor (Mountain Flora)",
        ],
        ["5c0e5bab86f77461f55ed1f3", "6B23-1 防弹衣（数码丛林迷彩）", "6B23-1 body armor (EMR)"],
        [
            "5c0e5edb86f77461f55ed1f7",
            "BNTI Zhuk（甲虫）防弹衣（战地记者版）",
            "BNTI Zhuk body armor (Press)",
        ],
        [
            "5c0e625a86f7742d77340f62",
            "BNTI Zhuk（甲虫）防弹衣（数码丛林迷彩）",
            "BNTI Zhuk body armor (EMR)",
        ],
        [
            "5c0e655586f774045612eeb2",
            "HighCom Trooper TFO 防弹背心（复合迷彩）",
            "HighCom Trooper TFO body armor (MultiCam)",
        ],
        ["5ca2151486f774244a3b8d30", "FORT Redut-M（堡垒-M）防弹衣", "FORT Redut-M body armor"],
        [
            "5ca21c6986f77479963115a7",
            "FORT Redut-T5（堡垒-T5）防弹衣（烟雾迷彩）",
            "FORT Redut-T5 body armor (Smog)",
        ],
        ["5df8a2ca86f7740bfe6df777", "6B2 防弹衣（丛林迷彩）", "6B2 body armor (Flora)"],
        [
            "5e4abb5086f77406975c9342",
            "LBT-6094A Slick 插板背心（黑色）",
            "LBT-6094A Slick Plate Carrier (Black)",
        ],
        ["5e9dacf986f774054d6b89f4", "FORT Defender-2 防弹衣", "FORT Defender-2 body armor"],
        [
            "5f5f41476bdad616ad46d631",
            "NPP KlASS Korund-VM（刚玉-VM）防弹衣（黑色）",
            "NPP KlASS Korund-VM body armor (Black)",
        ],
        [
            "5fd4c474dd870108a754b241",
            "5.11 Hexgrid 插板背心",
            "5.11 Tactical Hexgrid plate carrier",
        ],
        [
            "6038b4b292ec1c3103795a0b",
            "LBT 6094A Slick 插板背心（黄褐色）",
            "LBT-6094A Slick Plate Carrier (Coyote Tan)",
        ],
        [
            "6038b4ca92ec1c3103795a0d",
            "LBT 6094A Slick 插板背心（橄榄绿）",
            "LBT-6094A Slick Plate Carrier (Olive Drab)",
        ],
        [
            "609e8540d5c319764c2bc2e9",
            "NFM THOR 隐蔽型强化防弹背心",
            "NFM THOR Concealable Reinforced Vest body armor",
        ],
        [
            "60a283193cb70855c43a381d",
            "NFM THOR 一体式防弹护甲",
            "NFM THOR Integrated Carrier body armor",
        ],
        ["62a09d79de7ac81993580530", "DRD防弹衣", "DRD body armor"],
        [
            "63737f448b28897f2802b874",
            "Hexatac HPC 插板背心（黑系复合迷彩）",
            "Hexatac HPC Plate Carrier (MultiCam Black)",
        ],
        [
            "64abd93857958b4249003418",
            "Interceptor OTV防弹衣（通用迷彩）",
            "Interceptor OTV body armor (UCP)",
        ],
        [
            "64be79c487d1510151095552",
            "NPP KlASS Kora-Kulon防弹衣",
            "NPP KlASS Kora-Kulon body armor (Black)",
        ],
        [
            "64be79e2bf8412471d0d9bcc",
            "NPP KlASS Kora-Kulon防弹衣（数码迷彩）",
            "NPP KlASS Kora-Kulon body armor (EMR)",
        ],
        ["5645bc214bdc2d363b8b4571", "FORT Kiver-M 防弹头盔", "FORT Kiver-M bulletproof helmet"],
        ["59e7711e86f7746cae05fbe1", "Kolpak -1S防暴头盔", "Kolpak-1S riot helmet"],
        [
            "5a154d5cfcdbcb001a3b00da",
            "Ops-Core FAST MT 超级高切头盔（黑色）",
            "Ops-Core FAST MT Super High Cut helmet (Black)",
        ],
        [
            "5a7c4850e899ef00150be885",
            "6B47 Ratnik-BSh 头盔（橄榄绿）",
            "6B47 Ratnik-BSh helmet (Olive Drab)",
        ],
        ["5aa2a7e8e5b5b00016327c16", "USEC 棒球帽（灰褐色）", "USEC baseball cap (Coyote)"],
        ["5aa2b9ede5b5b000137b758b", "Kinda牛仔帽", "Kinda cowboy hat"],
        ["5aa2ba46e5b5b000137b758d", "UX PRO无檐小便帽", "UX PRO beanie"],
        [
            "5aa7cfc0e5b5b00015693143",
            "6B47 Ratnik-BSh 头盔（数码迷彩盔罩）",
            "6B47 Ratnik-BSh helmet (EMR cover)",
        ],
        ["5aa7d03ae5b5b00016327db5", "UNTAR头盔", "UNTAR helmet"],
        ["5aa7d193e5b5b000171d063f", "SSSh-94 SFERA-S 头盔", "SSSh-94 SFERA-S helmet"],
        [
            "5aa7e276e5b5b000171d0647",
            "Altyn 突击头盔（橄榄绿）",
            "Altyn assault helmet (Olive Drab)",
        ],
        ["5aa7e454e5b5b0214e506fa2", "ZSh-1-2M 头盔（橄榄绿）", "ZSh-1-2M helmet (Olive Drab)"],
        ["5aa7e4a4e5b5b000137b76f2", "ZSh-1-2M 头盔（黑色盔罩）", "ZSh-1-2M helmet (Black cover)"],
        [
            "5ac8d6885acfc400180ae7b0",
            "Ops-Core FAST MT 超级高切 头盔（城市褐）",
            "Ops-Core FAST MT Super High Cut helmet (Urban Tan)",
        ],
        [
            "5b40e1525acfc4771e1c6611",
            "HighCom Striker ULACH IIIA 头盔（黑色）",
            "HighCom Striker ULACH IIIA helmet (Black)",
        ],
        [
            "5b40e2bc5acfc40016388216",
            "HighCom Striker ULACH IIIA 头盔（沙漠黄）",
            "HighCom Striker ULACH IIIA helmet (Desert Tan)",
        ],
        [
            "5b40e3f35acfc40016388218",
            "HighCom Striker ACHHC IIIA 头盔（黑色）",
            "HighCom Striker ACHHC IIIA helmet (Black)",
        ],
        [
            "5b40e4035acfc47a87740943",
            "HighCom Striker ACHHC IIIA 头盔（橄榄绿）",
            "HighCom Striker ACHHC IIIA helmet (Olive Drab)",
        ],
        ["5b43271c5acfc432ff4dce65", "头巾", "Bandana"],
        ["5b4327aa5acfc400175496e0", "军用科技奔尼帽", "MIL-TEC boonie hat"],
        ["5b4329075acfc400153b78ff", "绒球毛线帽", "Pompon hat"],
        [
            "5b432d215acfc4771e1c6624",
            "LZSh 轻型头盔（橄榄绿）",
            "LShZ lightweight helmet (Olive Drab)",
        ],
        ["5c06c6a80db834001b735491", "SSh-68钢盔（橄榄绿）", "SSh-68 steel helmet (Olive Drab)"],
        [
            "5c091a4e0db834001d5addc8",
            "Maska-1SCh 防弹头盔（橄榄绿）",
            "Maska-1SCh bulletproof helmet (Olive Drab)",
        ],
        ["5c0d2727d174af02a012cf58", "PSH-97 \"Jeta\"头盔", "PSh-97 DJETA riot helmet"],
        [
            "5c0e874186f7745dc7616606",
            "Maska-1SCh 防弹头盔（Killa 版）",
            "Maska-1SCh bulletproof helmet (Killa Edition)",
        ],
        [
            "5c17a7ed2e2216152142459c",
            "Crye Precision AirFrame 头盔（黄褐色）",
            "Crye Precision AirFrame helmet (Tan)",
        ],
        [
            "5ca20ee186f774799474abc2",
            "Vulkan-5 (火神) LShZ-5 重型防弹头盔 (黑色)",
            "Vulkan-5 LShZ-5 bulletproof helmet (Black)",
        ],
        [
            "5d5e7d28a4b936645d161203",
            "MSA ACH TC-2001 MICH系列头盔",
            "MSA ACH TC-2001 MICH Series helmet (Olive Drab)",
        ],
        [
            "5d5e9c74a4b9364855191c40",
            "MSA ACH TC-2002 MICH系列头盔",
            "MSA ACH TC-2002 MICH Series helmet (Olive Drab)",
        ],
        [
            "5d6d3716a4b9361bc8618872",
            "BNTI LShZ-2DTM 头盔（黑色）",
            "BNTI LShZ-2DTM helmet (Black)",
        ],
        ["5d96141523f0ea1b7f2aacab", "Door Kicker 奔尼帽", "Door Kicker boonie hat"],
        [
            "5e00c1ad86f774747333222c",
            "Team Wendy EXFIL 防弹头盔（黑色）",
            "Team Wendy EXFIL Ballistic Helmet (Black)",
        ],
        [
            "5e01ef6886f77445f643baa4",
            "Team Wendy EXFIL 防弹头盔（狼棕色）",
            "Team Wendy EXFIL Ballistic Helmet (Coyote Brown)",
        ],
        [
            "5e4bfc1586f774264f7582d3",
            "MSA Gallet TC 800 High Cut 作战头盔",
            "MSA Gallet TC 800 High Cut combat helmet (Black)",
        ],
        [
            "5ea05cf85ad9772e6624305d",
            "Tac-Kek Fast MT 头盔（不防弹的仿制品）",
            "Tac-Kek FAST MT helmet (Replica)",
        ],
        [
            "5ea17ca01412a1425304d1c0",
            "Diamond Age Bastion 头盔（黑色）",
            "Diamond Age Bastion helmet (Black)",
        ],
        [
            "5f60b34a41e30a4ab12a6947",
            "Galvion 凯门鳄 复合防弹头盔（灰色）",
            "Galvion Caiman Hybrid helmet (Grey)",
        ],
        ["5f60c74e3b85f6263c145586", "Rys-T 防弹头盔（黑色）", "Rys-T assault helmet (Black)"],
        ["61bca7cda0eae612383adf57", "NFM \"HJELM\" 头盔", "NFM HJELM helmet (Hellhound Grey)"],
        [
            "65719f0775149d62ce0a670b",
            "NPP KlASS Tor-2 头盔（橄榄绿）",
            "NPP KlASS Tor-2 helmet (Olive Drab)",
        ],
        [
            "544a5caa4bdc2d1a388b4568",
            "Crye Precision AVS 插板胸挂（丛林绿）",
            "Crye Precision AVS plate carrier (Ranger Green)",
        ],
        ["5648a69d4bdc2ded0b8b457b", "BlackRock胸挂", "BlackRock chest rig (Gray)"],
        ["572b7adb24597762ae139821", "Scav背心", "Scav Vest"],
        [
            "5929a2a086f7744f4b234d43",
            "UMTBS 6Sh112 Scout-Sniper胸挂（数码丛林迷彩）",
            "UMTBS 6Sh112 Scout-Sniper chest rig (EMR)",
        ],
        [
            "592c2d1a86f7746dbe2af32a",
            "ANA Tactical Alpha胸挂",
            "ANA Tactical Alpha chest rig (Olive Drab)",
        ],
        [
            "59e7643b86f7742cbf2c109a",
            "WARTECH TV-109 + TV-106 胸挂（A-TACS 橄榄绿迷彩）",
            "WARTECH TV-109 + TV-106 chest rig (A-TACS FG)",
        ],
        [
            "5ab8dab586f77441cd04f2a2",
            "WARTECH MK3 TV-104 胸挂 (复合迷彩)",
            "WARTECH MK3 TV-104 chest rig (MultiCam)",
        ],
        [
            "5ab8dced86f774646209ec87",
            "ANA Tactical M2 插板胸挂（橄榄绿）",
            "ANA Tactical M2 plate carrier (OD Green)",
        ],
        [
            "5b44c8ea86f7742d1627baf1",
            "Blackhawk! Commando胸挂（Desert Tan）",
            "BlackHawk! Commando chest harness (Desert Tan)",
        ],
        [
            "5b44cad286f77402a54ae7e5",
            "5.11 Tactical TacTec 插板胸挂（丛林绿）",
            "5.11 Tactical TacTec plate carrier (Ranger Green)",
        ],
        [
            "5c0e3eb886f7742015526062",
            "6B5-16 Zh-86 Uley 防弹胸挂（卡其色）",
            "6B5-16 Zh-86 Uley armored rig (Khaki)",
        ],
        [
            "5c0e446786f7742013381639",
            "6B5-15 Zh-86 Uley 防弹胸挂（丛林迷彩）",
            "6B5-15 Zh-86 Uley armored rig (Flora)",
        ],
        ["5c0e6a1586f77404597b4965", "Poyas-A + Poyas-B 复合胸挂", "Poyas-A + Poyas-B gear rig"],
        [
            "5c0e722886f7740458316a57",
            "ANA Tactical M1 插板胸挂（橄榄绿）",
            "ANA Tactical M1 plate carrier (OD Green)",
        ],
        [
            "5c0e746986f7741453628fe5",
            "WARTECH TV-110 插板胸挂（灰褐色）",
            "WARTECH TV-110 plate carrier (Coyote)",
        ],
        [
            "5c0e9f2c86f77432297fe0a3",
            "Blackhawk! Commando胸挂（黑）",
            "BlackHawk! Commando chest harness (Black)",
        ],
        [
            "5ca20abf86f77418567a43f2",
            "Triton M43-A胸挂",
            "Dynaforce Triton M43-A chest harness (Black)",
        ],
        ["5d5d646386f7742797261fd9", "6B3TM-01 防弹胸挂（卡其色）", "6B3TM-01 armored rig (Khaki)"],
        [
            "5d5d85c586f774279a21cbdb",
            "Haley Strategic D3CRX 胸挂（丛林绿）",
            "Haley Strategic D3CRX Chest Harness (Ranger Green)",
        ],
        [
            "5d5d87f786f77427997cfaef",
            "Ars Arma A18 Skanda 插板胸挂（复合迷彩）",
            "Ars Arma A18 Skanda plate carrier (MultiCam)",
        ],
        ["5d5d8ca986f7742798716522", "SOE微型胸挂", "SOE Micro Rig (MultiCam)"],
        [
            "5df8a42886f77412640e2e75",
            "Velocity Systems多用途巡逻背心",
            "Velocity Systems MPPV Multi-Purpose Patrol Vest (Wolf Grey)",
        ],
        [
            "5e4abc1f86f774069619fbaa",
            "Spiritus Systems Bank Robber 胸挂",
            "Spiritus Systems Bank Robber chest rig (MultiCam Black)",
        ],
        ["5e4abfed86f77406a2713cf7", "Splav Tarzan M22 胸挂", "Splav Tarzan M22 chest rig (Smog)"],
        [
            "5e4ac41886f77406a511c9a8",
            "Ars Arma CPC MOD.1 插板胸挂（A-TACS FG 迷彩）",
            "Ars Arma CPC MOD.1 plate carrier (A-TACS FG)",
        ],
        [
            "5e9db13186f7742f845ee9d3",
            "LBT-1961A 承重胸挂（MAS 灰色）",
            "LBT-1961A Load Bearing Chest Rig (MAS Grey)",
        ],
        [
            "5f5f41f56760b4138443b352",
            "Direct Action Thunderbolt 紧凑型胸挂",
            "Direct Action Thunderbolt compact chest rig (Shadow Grey)",
        ],
        ["5fd4c4fa16cac650092f6771", "IDEA DIY胸挂", "DIY IDEA chest rig"],
        [
            "5fd4c60f875c30179f5d04c2",
            "Gear Craft GC-BSS-MK1 胸挂 (A-TACS 橄榄绿迷彩)",
            "Gear Craft GC-BSS-MK1 chest rig (A-TACS FG)",
        ],
        ["6034d0230ca681766b6a0fb5", "CSA 胸挂（黑色）", "CSA chest rig (Black)"],
        [
            "603648ff5a45383c122086ac",
            "Azimut SS \"Zhuk\"胸挂（黑）",
            "Azimut SS Zhuk chest harness (Black)",
        ],
        [
            "6040dd4ddcf9592f401632d2",
            "Azimut SS \"Zhuk\"胸挂（SURPAT）",
            "Azimut SS Zhuk chest harness (SURPAT)",
        ],
        [
            "609e860ebd219504d8507525",
            "Crye Precision AVS 插板胸挂（Tagilla 版）",
            "Crye Precision AVS plate carrier (Tagilla Edition)",
        ],
        [
            "60a3c68c37ea821725773ef5",
            "CQC 鱼鹰 MK4A 防弹胸挂（防护型，多地形迷彩）",
            "CQC Osprey MK4A plate carrier (Protection, MTP)",
        ],
        [
            "60a3c70cde5f453f634816a3",
            "CQC 鱼鹰 MK4A 防弹胸挂（突击型，多地形迷彩）",
            "CQC Osprey MK4A plate carrier (Assault, MTP)",
        ],
        [
            "60a621c49c197e4e8c4455e6",
            "Stich Profi MK2胸挂（突击型，A-TACS FG迷彩）",
            "Stich Profi Chest Rig MK2 (Assault, A-TACS FG)",
        ],
        [
            "60a6220e953894617404b00a",
            "Stich Profi MK2胸挂（侦察型，A-TACS FG迷彩）",
            "Stich Profi Chest Rig MK2 (Recon, A-TACS FG)",
        ],
        [
            "61bc85697113f767765c7fe7",
            "Eagle Industries MMAC 插板胸挂 （丛林绿）",
            "Eagle Industries MMAC plate carrier (Ranger Green)",
        ],
        [
            "61bcc89aef0f505f0c6cd0fc",
            "FirstSpear Strandhogg 插板胸挂（丛林绿）",
            "First Spear Strandhogg plate carrier (Ranger Green)",
        ],
        [
            "628b9784bcf6e2659e09b8a2",
            "S&S Precision PlateFrame 插板胸挂（Goons 特别版）",
            "S&S Precision PlateFrame plate carrier (Goons Edition)",
        ],
        [
            "628b9c7d45122232a872358f",
            "Crye Precision CPC 插板胸挂（Goons 特别版）",
            "Crye Precision CPC plate carrier (Goons Edition)",
        ],
        [
            "628baf0b967de16aab5a4f36",
            "LBT-1961A 承重胸挂（Goons特别版）",
            "LBT-1961A Load Bearing Chest Rig (Goons Edition)",
        ],
        [
            "628cd624459354321c4b7fa2",
            "Tasmanian Tiger SK 插板胸挂（黑系复合迷彩）",
            "Tasmanian Tiger SK plate carrier (MultiCam Black)",
        ],
        [
            "628d0618d1ba6e4fa07ce5a4",
            "NPP KlASS Bagariy 防弹胸挂（数码丛林迷彩）",
            "NPP KlASS Bagariy plate carrier (EMR)",
        ],
        [
            "628dc750b910320f4c27a732",
            "ECLiPSE RBAV-AF 插板胸挂（丛林绿）",
            "ECLiPSE RBAV-AF plate carrier (Ranger Green)",
        ],
        [
            "63611865ba5b90db0c0399d1",
            "Azimut SS \"Khamelion\"胸挂（橄榄色）",
            "Azimut SS \"Khamelion\" chest harness (Olive)",
        ],
        [
            "639343fce101f4caa40a4ef3",
            "Shellback Tactical Banshee 插板胸挂（A-TACS AU 迷彩）",
            "Shellback Tactical Banshee plate carrier (A-TACS AU)",
        ],
        [
            "64a536392d2c4e6e970f4121",
            "WARTECH TV-115 插板胸挂（橄榄绿）",
            "WARTECH TV-115 plate carrier (Olive Drab)",
        ],
        [
            "64a5366719bab53bd203bf33",
            "Eagle Allied Industries MBSS 插板胸挂（狼棕色）",
            "Eagle Allied Industries MBSS plate carrier (Coyote Brown)",
        ],
        [
            "64be7095047e826eae02b0c1",
            "Zulu Nylon Gear M4 低特征胸挂（丛林绿）",
            "Zulu Nylon Gear M4 Reduced Signature Chest Rig (Ranger Green)",
        ],
        ["64be7110bf597ba84a0a41ea", "56式胸挂", "Type 56 Chicom chest harness"],
        [
            "66b5f6985891c84aab75ca76",
            "Peltor ComTac VI 耳机（狼棕色）",
            "Peltor ComTac VI headset (Coyote Brown)",
        ],
        [
            "69c1632ca078dbb51e0e31b5",
            "Peltor ComTac VI 耳机（黑色）",
            "Peltor ComTac VI headset (Black)",
        ],
        [
            "69c163b17c7040819b086502",
            "Peltor ComTac VI 耳机（丛林绿）",
            "Peltor ComTac VI headset (Ranger Green)",
        ],
        [
            "66b5f693acff495a294927e3",
            "Peltor ComTac V 耳机（橄榄绿）",
            "Peltor ComTac V headset (OD Green)",
        ],
        [
            "69413241b1ce1e5fbb09ed0a",
            "CENS ProFlex DX5 战术耳塞",
            "CENS ProFlex DX5 tactical earplug",
        ],
        [
            "65709d2d21b9f815e208ff95",
            "Diamond Age NeoSteel 高切头盔 (黑色)",
            "Diamond Age NeoSteel High Cut helmet (Black)",
        ],
        [
            "6759655674aa5e0825040d62",
            "MTEK FLUX 防弹头盔（橄榄绿）",
            "MTEK FLUX Ballistic helmet (Olive Drab)",
        ],
        ["689b880fff8b4adc420f5b56", "Avon M53A1 防毒面具", "Avon M53A1 gas mask"],
        [
            "689b404db49f27df1c0873f6",
            "Gentex Ops-Core SOTR 面罩",
            "Gentex Ops-Core SOTR respirator",
        ],
        ["62a61c988ec41a51b34758d5", "Oakley SI Batwolf 墨镜", "Oakley SI Batwolf glasses"],
        [
            "689b3fffa1295e322207a677",
            "Gatorz Specter 军规防弹眼镜",
            "Gatorz Specter MILSPEC ballistic glasses",
        ],
        [
            "5c1a1cc52e221602b3136e3d",
            "Oakley SI M Frame 护目镜",
            "Oakley SI M Frame safety glasses",
        ],
        ["62a09e410b9d3c46de5b6e78", "JohnB \"Liquid DNB\"墨镜", "JohnB Liquid DNB glasses"],
        ["68bede896b0736bebc012ad7", "大佬墨镜", "Sunglasses (Deal With It)"],
        [
            "68947a8ce4bf255d1b0ca759",
            "Tasmanian Tiger Modular Pack 45 Plus 模块化背包 (黑系复合迷彩)",
            "Tasmanian Tiger Modular Pack 45 Plus (MultiCam Black)",
        ],
        [
            "68947ad3e4bf255d1b0ca75c",
            "Mystery Ranch NICE 框架式承重系统",
            "Mystery Ranch NICE Frame Load Sling",
        ],
        [
            "68947ab5a733b1602007e2fe",
            "Mystery Ranch 2 日突击包 (黑色)",
            "Mystery Ranch 2 Day Assault Pack (Black)",
        ],
        [
            "5df8a4d786f77412672a1e3b",
            "6Sh118 突击背包（数码丛林迷彩）",
            "6Sh118 raid backpack (EMR)",
        ],
        [
            "5ab8ebf186f7742d8b372e80",
            "SSO Attack 2 突击背包（卡其色）",
            "SSO Attack 2 raid backpack (Khaki)",
        ],
        [
            "5c0e774286f77468413cc5b2",
            "Mystery Ranch Blackjack 50 背包（复合迷彩）",
            "Mystery Ranch Blackjack 50 backpack (MultiCam)",
        ],
        [
            "689479cb47e5acd1e10be986",
            "Ferro Concepts FCPC V5 插板胸挂 (黑色军团)",
            "Ferro Concepts FCPC V5 Plate Carrier (Black Division)",
        ],
        [
            "689479eb30cc5ba7be00f5ff",
            "Spiritus Systems LV-119 插板胸挂 (黑色军团 V2)",
            "Spiritus Systems LV-119 Plate Carrier (Black Division V2)",
        ],
        [
            "68947a4be4bf255d1b0ca746",
            "First Spear Siege-R Optimized M.A.S.S. 插板胸挂 (黑色军团)",
            "First Spear Siege-R Optimized M.A.S.S. Plate Carrier (Black Division)",
        ],
        [
            "689479a4a733b1602007e2eb",
            "Spiritus Systems LV-119 插板胸挂 (黑色军团 V1)",
            "Spiritus Systems LV-119 Plate Carrier (Black Division V1)",
        ],
        ["6a461aed7391ab085a093760", "BD 狗牌 •| 铁灰", "BD dogtag •| Ferrum"],
        ["6a461bf82b2264dbe10d0ee6", "BD 狗牌 •| 绿色", "BD dogtag •|| Green"],
        ["6a461c41ec88c6b9a509fb17", "BD 狗牌 •| 红色", "BD dogtag •||| Red"],
        ["5d6d2e22a4b9361bd5780d05", "Oakley SI Gascan 墨镜", "Oakley SI Gascan glasses"],
    ];
}
