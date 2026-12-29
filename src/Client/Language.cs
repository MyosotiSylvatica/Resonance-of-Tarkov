// Resonance of Tarkov | Original author: Echo
// Copyright (c) 2026 Echo
// SPDX-License-Identifier: MIT
// https://github.com/MyosotiSylvatica/Resonance-of-Tarkov
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Echo;

static class CycleUI
{
    internal static int Index;
    internal static string Code => "S0" + (Index % 4 + 1);

    internal static string Name(int n) =>
        Language.Russian
            ? new[] { "Весна · Блокада", "Лето · Пепел", "Осень · Полярная ночь", "Зима · Финал" }[
                n % 4
            ]
        : Language.English
            ? new[]
            {
                "Spring · Blockade",
                "Summer · Aftermath",
                "Autumn · Polar Night",
                "Winter · Endgame Protocol",
            }[n % 4]
        : new[] { "春季 · 封锁线", "夏季 · 灰烬余温", "秋季 · 极夜行动", "冬季 · 终局协议" }[n % 4];

    internal static string Title => Name(Index);
}

static class Language
{
    public static bool English;
    public static bool Russian;
    public static Action<bool, bool> Persist { get; set; }

    public static void Toggle()
    {
        Russian = English && !Russian;
        English = Russian || !English;
        cache.Clear();
        Persist?.Invoke(English, Russian);
    }

    static readonly Dictionary<string, string> words = new()
    {
        ["卢布"] = "RUB",
        ["弹药箱"] = "Ammo case",
        ["医疗箱"] = "Med case",
        ["武器箱"] = "Weapon case",
        ["垃圾箱"] = "Junk box",
        ["发"] = "rd",
        ["盒"] = "pack",
        ["上锁的物资箱"] = "Locked supplies",
        ["稀有"] = "Rare",
        ["特等"] = "Epic",
        ["上锁的武器箱"] = "Locked weapons",
        ["上锁的装备箱"] = "Locked gear",
        ["上锁的贵重物品箱"] = "Locked valuables",
        ["通行证"] = "Pass",
        ["赛季"] = "Season",
        ["财务文件"] = "Finance files",
        ["个人档案"] = "File",
        ["项目文件"] = "Project files",
        ["蓝图与技术文档"] = "Tech drawings",
        ["测试文档"] = "Test files",
        ["员工文档"] = "Staff records",
        ["医疗文件"] = "Medical files",
        ["技术文档"] = "Tech files",
        ["万卢布"] = " × 10,000 RUB",
        ["汽车急救包"] = "Car kit",
        ["牛肉罐头"] = "Canned beef",
        ["火花口粮"] = "Iskra",
        ["普通箱"] = "Common",
        ["前握把"] = "grip",
        ["拾荒背包"] = "Scav pack",
        ["吗啡"] = "Morphine",
        ["瓶装水"] = "Water",
        ["能量饮料"] = "Energy drink",
        ["肾上腺素"] = "Adrenaline",
        ["士力架"] = "Slickers",
        ["全息"] = "Holo",
        ["铝夹板"] = "Alu splint",
        ["灰熊"] = "Grizzly",
        ["苹果汁"] = "Apple juice",
        ["净化水"] = "Aquamari",
        ["已密封的武器箱"] = "Sealed weapon case",
        ["秋刀鱼"] = "Saury",
        ["塔可乐"] = "TarCola",
        ["布洛芬"] = "Ibuprofen",
        ["牛肉干"] = "Jerky",
        ["扎古斯汀"] = "Zagustin",
        ["巧克力"] = "Chocolate",
        ["凡士林"] = "Vaseline",
        ["牛奶"] = "Milk",
        ["香肠"] = "Sausage",
        ["稀有箱"] = "Rare",
        ["米屈肼"] = "Meldonin",
        ["军用果汁"] = "Army juice",
        ["糖"] = "Sugar",
        ["朝圣者"] = "Pilgrim",
        ["史诗箱"] = "Epic",
        ["封锁线"] = "Blockade",
        ["战斗通行证"] = "Battle Pass",
        ["同步中"] = "Syncing",
        ["点击刷新"] = "Refresh",
        ["未开始"] = "Upcoming",
        ["已结束"] = "Ended",
        ["天"] = " days",
        ["等级进度"] = "Level",
        ["赛季剩余"] = "Time left",
        ["青铜"] = "Bronze",
        ["白银"] = "Silver",
        ["黄金"] = "Gold",
        ["铂金"] = "Platinum",
        ["钻石"] = "Diamond",
        ["精英"] = "Elite",
        ["自选"] = "Choice",
        ["商店"] = "Store",
        ["段位"] = "Rank",
        ["任务"] = "Tasks",
        ["词条"] = "Perks",
        ["刷新"] = "Refresh",
        ["返回"] = "Back",
        ["网页面板"] = "Web panel",
        ["等级奖励"] = "Rewards",
        ["普通"] = "Free",
        ["里程碑自选"] = "Choose one",
        ["已领"] = "Taken",
        ["可领"] = "Ready",
        ["定位当前"] = "My level",
        ["普通奖励"] = "Free reward",
        ["精英奖励"] = "Elite reward",
        ["奖励详情"] = "Reward details",
        ["在仓库开箱获得随机武器"] = "Open in stash for a weapon",
        ["另获"] = "Plus",
        ["任选一项"] = "Choose one",
        ["直接存入账户钱包"] = "Credited to your wallet",
        ["赛季物资箱"] = "Season crate",
        ["含武器"] = "Weapons",
        ["弹药等"] = "ammo and more",
        ["取件后在仓库开启"] = "Open in your stash",
        ["通过系统邮件领取"] = "Claim by mail",
        ["保留"] = "Expires in ",
        ["通行证等级"] = "Pass level",
        ["轨道已开放"] = "Track active",
        ["需要激活精英轨道"] = "Elite required",
        ["已选"] = "Selected",
        ["发装"] = " rd pack",
        ["已领取"] = "Claimed",
        ["达到"] = "Reach Lv. ",
        ["级后领取"] = " to claim",
        ["精英轨道未激活"] = "Elite locked",
        ["请先选择一项"] = "Choose a reward",
        ["领取奖励"] = "Claim reward",
        ["确认开通"] = "Confirm",
        ["开通精英"] = "Get Elite",
        ["免费"] = "Free",
        ["精英轨道已激活"] = "Elite active",
        ["精英合约"] = "Elite contracts",
        ["完成后免费开通"] = "Unlock Elite for free",
        ["裁判弹药"] = "Ref ammo",
        ["上锁箱"] = "Locked",
        ["补给"] = "Supply",
        ["官方文件"] = "Pass docs",
        ["毫米"] = "mm",
        ["上锁的"] = "Locked ",
        ["兑换详情"] = "Exchange",
        ["级解锁"] = " to unlock",
        ["邮件取件后"] = "Collect mail",
        ["前往官方通行证上交文件"] = "Submit in the official pass",
        ["通过系统邮件发放"] = "Sent by mail",
        ["需在藏身处使用对应配方解锁"] = "Unlock with a hideout craft",
        ["请在七天内领取"] = "Collect within 7 days",
        ["本赛季剩余"] = "Season stock",
        ["本周剩余"] = "Weekly stock",
        ["兑换后余额"] = "Balance after",
        ["还差"] = "Short by ",
        ["已兑换"] = "Redeemed",
        ["余额不足"] = "Low balance",
        ["确认扣除"] = "Spend ",
        ["兑换商品"] = "Redeem",
        ["出血概率"] = "Bleed chance",
        ["骨折"] = "Fracture",
        ["坠落伤害"] = "Fall damage",
        ["水分消耗"] = "Hydration drain",
        ["能量消耗"] = "Energy drain",
        ["冲刺速度"] = "Sprint speed",
        ["医疗包消耗"] = "Medkit use",
        ["四肢耐力"] = "Limb stamina",
        ["恢复速度"] = "Recovery",
        ["四肢耐力消耗"] = "Limb stamina use",
        ["耐力"] = "Stamina",
        ["击杀敌人"] = "Kills",
        ["成功撤离"] = "Extract",
        ["战局经验"] = "Raid XP",
        ["击杀首领"] = "Boss kills",
        ["完成战局"] = "Finish raids",
        ["击杀至少"] = "Kill ",
        ["人并撤离"] = " and extract",
        ["单局"] = "One raid",
        ["经验并撤离"] = " XP and extract",
        ["级"] = " Lv.",
        ["撤离"] = "Extract",
        ["次"] = " times",
        ["击杀"] = "Kills",
        ["人"] = " enemies",
        ["名首领"] = " bosses",
        ["张地图"] = " maps",
        ["完成"] = "Complete ",
        ["项日常"] = " dailies",
        ["每日任务"] = "Daily tasks",
        ["北京时间"] = "Beijing time",
        ["每周任务"] = "Weekly tasks",
        ["每"] = "Every ",
        ["个赛季日刷新"] = " season days",
        ["已结算"] = "Paid",
        ["完成五项即可免费开通"] = "Finish five for free Elite",
        ["待办"] = "Pending",
        ["减益"] = "Debuffs",
        ["获得点数"] = "Gain points",
        ["增益"] = "Buffs",
        ["消耗点数"] = "Spend points",
        ["与已选词条互斥"] = "Conflicting perk",
        ["已选择"] = "Selected",
        ["点击移除"] = "Remove",
        ["点击选择"] = "Select",
        ["配点结算"] = "Loadout",
        ["剩余点数"] = "Points left",
        ["减益经验加成"] = "Bonus XP",
        ["每选"] = "Each ",
        ["点减益"] = " debuff pt",
        ["基础通行证经验"] = "Base pass XP",
        ["上限"] = "Cap",
        ["选择增益不抵扣"] = "Buffs do not reduce XP",
        ["阵亡也计入"] = "Deaths count",
        ["保存后重启客户端加载角色词条"] = "Restart after saving to apply perks",
        ["保存费用"] = "Save cost",
        ["还原已保存"] = "Restore",
        ["清空选择"] = "Clear",
        ["已保存"] = "Saved",
        ["点数不足"] = "Need points",
        ["确认保存"] = "Confirm save",
        ["保存配点"] = "Save perks",
        ["个人段位"] = "My rank",
        ["单局最多"] = "Raid cap",
        ["首领"] = "Boss",
        ["阵亡击杀分减半"] = "Half kill RP on death",
        ["赛季排行榜"] = "Leaderboard",
        ["首局"] = "First ",
        ["结算后上榜"] = " raid to join",
        ["请升级服务端至"] = "Update server to ",
        ["战局结算"] = "Raid results",
        ["赛季未开放"] = "Season closed",
        ["请先退出战局"] = "Leave raid first",
        ["进度已变化"] = "Progress changed",
        ["请刷新"] = "Refresh",
        ["奖励不可领取"] = "Reward unavailable",
        ["请选择奖励"] = "Choose a reward",
        ["已开通"] = "Already active",
        ["本赛季已兑换"] = "Season limit reached",
        ["商品已下架"] = "Unavailable",
        ["通行证满级后解锁官方文件"] = "Pass docs unlock at level 100",
        ["本周已兑换"] = "Weekly limit reached",
        ["已有其他赛季词条"] = "Other seasonal perks detected",
        ["请使用独立测试档"] = "Use a test profile",
        ["配点无效"] = "Invalid perks",
        ["配点相同"] = "No changes",
        ["未知操作"] = "Unknown action",
        ["不足"] = " insufficient",
        ["请重新登录游戏加载词条"] = "Relog to apply perks",
        ["已发至系统邮件"] = "Sent by mail",
        ["等待首局"] = "Awaiting first ",
        ["结算"] = " results",
        ["基础"] = "Base",
        ["总计"] = "Total",
        ["战果"] = "Outcome",
        ["实际"] = "Net",
        ["单局上限"] = "Raid cap",
        ["按住左键旋转"] = "Drag to rotate",
        ["滚轮缩放"] = "Scroll to zoom",
        ["赛季配点"] = "Perks",
        ["排位段位"] = "Rank",
        ["任务中心"] = "Tasks",
        ["排行榜"] = "Leaderboard",
        ["关闭"] = "Close",
        ["版本不匹配"] = "Version mismatch",
        ["同步完成"] = "Synced",
        ["同步未确认"] = "Sync failed",
        ["请在角色主菜单刷新并核对余额"] = "Refresh in main menu and check balance",
        ["三选一"] = "Pick one",
        ["选定即领取"] = "Click to claim",
        ["奖励轨道"] = "Rewards",
        ["未解锁"] = "Locked",
        ["领取"] = "Claim",
        ["物资箱含武器"] = "Crates contain weapons",
        ["已激活"] = "Active",
        ["免费激活"] = "Activate free",
        ["支付"] = "Pay ",
        ["激活"] = "Activate",
        ["确认开通精英轨道"] = "Activate Elite",
        ["任选五项"] = "Complete any five",
        ["张图"] = " maps",
        ["个日常"] = " dailies",
        ["剩余"] = "Left",
        ["点"] = " pts",
        ["保存"] = "Save",
        ["仅在主菜单保存"] = "Save in main menu only",
        ["保存后重启游戏"] = "Restart after saving",
        ["确认"] = "Confirm",
        ["实验功能"] = "Experimental",
        ["先选减益获得点数"] = "Select debuffs to earn points",
        ["风险加成由服务器计算"] = "Server calculates risk XP",
        ["角色属性效果需进战局验证"] = "Check effects in raid",
        ["单局击杀至少"] = "Kills in one raid",
        ["每日"] = "Daily",
        ["每周"] = "Weekly",
        ["取件后在官方通行证上交"] = "Collect mail and submit in the official pass",
        ["常规收纳箱每季每种一次"] = "Cases once per season each",
        ["其他商品每周每种一次"] = "Others once per week each",
        ["系统邮件领取"] = "Collect by mail",
        ["确认兑换"] = "Redeem ",
        ["首局结算后上榜"] = "Finish a raid to join",
        ["最高段位"] = "Peak rank",
        ["普通击杀"] = "Normal kill",
        ["阵亡按当前段位扣分"] = "Death penalty varies by rank",
        ["首升"] = "First",
        ["阵亡"] = "Death",
        ["巅峰"] = "Prestige",
        ["导入游戏截图"] = "Import screenshot",
        ["原图"] = "Original",
        ["像素"] = "Pixels",
        ["网格"] = "Grid",
        ["压暗"] = "Dim",
        ["默认背景"] = "Reset background",
        ["刷新进度"] = "Refresh",
        ["战局后请刷新"] = "Refresh after raid",
        ["无法读取图片"] = "Cannot read image",
        ["请选择"] = "Choose ",
        ["或"] = "or",
        ["战局结算完成"] = "Raid settled",
        ["100 级解锁"] = "Unlocks at Lv. 100",
        ["通行证 100 级解锁。邮件取件后，前往官方通行证上交文件。"] =
            "Unlocks at pass level 100. Collect by mail, then submit in the official pass.",
        ["中"] = "中",
        ["感染区"] = "Infection zone",
        ["双倍经验"] = "Double XP",
        ["普通战局"] = "Standard raid",
        ["本局无特殊事件"] = "No special event this raid",
        ["事件同步失败"] = "Event sync failed",
        ["暂未收到服务器结果"] = "No server result received",
        ["击杀感染者并撤离"] = "Kill infected and extract",
        ["最多获得"] = "up to ",
        ["战局通行证经验"] = "Raid pass XP",
        ["任务奖励不翻倍"] = "task rewards unchanged",
        ["感染者"] = "Infected",
    };
    static readonly Dictionary<string, string> cache = new();
    static readonly Lazy<Dictionary<string, string>> translations = new(() =>
    {
        using var file = typeof(Language).Assembly.GetManifestResourceStream("rot.ru.json");
        return System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(file);
    });

    public static string Local(string s)
    {
        if (!Russian || string.IsNullOrEmpty(s))
            return s;
        var d = translations.Value;
        if (d.TryGetValue(s, out var exact))
            return exact;
        var key = s.Trim();
        if (key.Length > 0 && d.TryGetValue(key, out var word))
            return s.Replace(key, word);
        return s;
    }

    public static string Text(string value)
    {
        if (!English || string.IsNullOrEmpty(value))
            return value;
        if (cache.TryGetValue(value, out var found))
            return found;
        if (words.TryGetValue(value, out var exact))
            return Local(exact);
        var s = Regex.Replace(value, @"(\d+)\s*万卢布", "${1}0,000 RUB");
        s = Regex.Replace(
            s,
            @"[一-鿿]+",
            m => words.TryGetValue(m.Value, out var t) ? Local(t) : m.Value
        );
        if (cache.Count > 1024)
            cache.Clear();
        return cache[value] = Local(s).Replace("，", ", ").Replace("。", ". ").Replace("？", "?");
    }
}
