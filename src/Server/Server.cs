// Resonance of Tarkov | Original author: Echo
// Copyright (c) 2026 Echo
// SPDX-License-Identifier: MIT
// https://github.com/MyosotiSylvatica/Resonance-of-Tarkov
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using HarmonyLib;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers.Traders;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Hideout;
using SPTarkov.Server.Core.Models.Eft.Match;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Utils;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Services.Commerce;
using SPTarkov.Server.Core.Services.InRaid;
using SPTarkov.Server.Core.Utils;
using Hideout31 = SPTarkov.Server.Core.Controllers.HideoutController;
using Production31 = SPTarkov.Server.Core.Helpers.Profile.HideoutHelper;
using Profile26 = SPTarkov.Server.Core.Models.Eft.Profile.SptProfile;

[assembly: System.Reflection.AssemblyCopyright("Copyright (c) 2026 Echo")]
[assembly: System.Reflection.AssemblyVersion("1.1.6.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.1.6.0")]

namespace Echo;

public static class ArmoryMail
{
    public static bool Available(Armory.Kit kit, List<Item> rows, Func<MongoId, bool> exists)
    {
        if (
            rows == null
            || rows.Count != kit.Parts
            || rows[0]?.Template.ToString() != kit.Gun
            || !string.IsNullOrEmpty(rows[0].ParentId)
        )
            return false;
        var ids = new HashSet<string>();
        int mags = 0;
        foreach (var row in rows)
        {
            if (row == null || !exists(row.Template) || ids.Contains(row.Id.ToString()))
                return false;
            if (ids.Count > 0 && (!ids.Contains(row.ParentId) || string.IsNullOrEmpty(row.SlotId)))
                return false;
            if (row.SlotId == "mod_magazine")
            {
                if (row.Template.ToString() != kit.Mag || row.ParentId != rows[0].Id.ToString())
                    return false;
                mags++;
            }
            if (
                row.SlotId is "cartridges" or "patron_in_weapon"
                || row.SlotId?.StartsWith("patron_in_weapon_") == true
            )
                return false;
            ids.Add(row.Id.ToString());
        }
        return mags == 1;
    }

    public static List<Item> Create(Armory.Kit kit, List<Item> rows, JsonUtil json)
    {
        var copy = CopyTree(rows, json);
        for (int n = 0; n < kit.Spares; n++)
            copy.Add(
                new Item
                {
                    Id = new MongoId(),
                    Template = new MongoId(kit.Mag),
                    Upd = new Upd { StackObjectsCount = 1 },
                }
            );
        return copy;
    }

    public static List<Item> CopyTree(List<Item> rows, JsonUtil json)
    {
        // Preserve native durability and the entire mod tree. Never mutate a shared preset.
        var copy = json.Deserialize<List<Item>>(json.Serialize(rows, false));
        var ids = copy.ToDictionary(x => x.Id.ToString(), x => new MongoId());
        foreach (var part in copy)
        {
            part.Id = ids[part.Id.ToString()];
            if (!string.IsNullOrEmpty(part.ParentId))
                part.ParentId = ids[part.ParentId].ToString();
        }
        return copy;
    }

    public static bool CanBuy(State s, int index, int season, int week, int day)
    {
        return index >= 0
            && index < Armory.Kits.Length
            && CanBuy(s, Armory.Kits[index], season, week, day);
    }

    public static bool CanBuy(State s, Armory.Kit kit, int season, int week, int day)
    {
        return kit != null
            && day >= 0
            && day < Engine.SeasonLimit
            && season == s.SeasonIndex
            && week == s.Week
            && (kit.SeasonNumber == 0 || Armory.Active(kit, season))
            && s.Level >= kit.Level
            && !s.Receipts.Contains(kit.Ticket(season, week));
    }
}

public record Metadata : IModMetadata
{
    public string ModGuid { get; init; } = "sptecho.seasons";
    public string Name { get; init; } = "Resonance of Tarkov";
    public string Author { get; init; } = "SPTEcho";
    public List<string> Contributors { get; init; }
    public SemanticVersioning.Version Version { get; init; } = new("1.1.6", false);
    public SemanticVersioning.Range SptVersion { get; init; } = new("~5.0.0", false);
    public bool HasPrepatcher { get; init; }
    public List<string> Incompatibilities { get; init; }
    public Dictionary<string, SemanticVersioning.Range> ModDependencies { get; init; }
    public string Url { get; init; }
    public string License { get; init; } = "MIT";
}

public class Input : IRequestData
{
    public string PreviewRaid { get; set; } = "";
    public bool FoxSupport { get; set; }
    public bool SupportV1 { get; set; }
    public bool? LobbyRequired { get; set; }
    public bool AtMenu { get; set; }
    public int Humans { get; set; }
    public string Host { get; set; } = "";
    public string Room { get; set; } = "";
    public string Action { get; set; } = "view";
    public int Level { get; set; }
    public int Track { get; set; }
    public int Choice { get; set; } = -1;
    public int[] Picks { get; set; } = [];
    public int Revision { get; set; }
}

[Injectable(InjectionType.Transient)]
public class Api(JsonUtil json)
    : StaticRouter(
        json,
        new RouteAction[]
        {
            new RouteAction<Input>(
                "/echo/v17/pass",
                async (url, body, id, output, ct) => await Engine.RouteRequest(id, body)
            ),
        }
    );

[Injectable(InjectionType.Singleton)]
public class Engine(
    SPTarkov.Server.Core.Services.Profile.ProfileActivityService activity,
    SaveServer saves,
    TarcoinStoreService wallet,
    MailSendService mail,
    SPTarkov.Server.Core.Helpers.Items.ItemHelper helper,
    SPTarkov.Server.Core.Models.Spt.Tables.TemplateTable tables,
    SPTarkov.Server.Core.Models.Spt.Tables.LocaleTable locales,
    JsonUtil json,
    SPTarkov.Server.Core.Models.Spt.Config.SeasonalEventConfig events,
    SPTarkov.Server.Core.Models.Spt.Tables.GlobalTable globals,
    SPTarkov.Server.Core.Models.Spt.Tables.SeasonTable seasons = null,
    SPTarkov.Server.Core.Helpers.Server.NotificationSendHelper notifier = null,
    SPTarkov.Server.Core.Models.Spt.Tables.LocationTable locations = null,
    SPTarkov.Server.Core.Helpers.Ragfair.RagfairServerHelper ragfair = null,
    FenceService fenceService = null
) : IOnLoad
{
    static readonly (int Rank, string Id, string Type)[] Cosmetics =
    [
        (2, "6a3575e125f478c7a20f613d", "shootingRangeMark"),
        (3, "6a3bb5add4f941ec040cc3d9", "wall"),
        (5, "6a354c14bc8aada00006655f", "dogTag"),
        (6, "6a3d258c49fe4bef39034610", "suite"),
        (6, "6a3d251ed055f047a20fff5f", "suite"),
    ];
    static readonly (string Id, string Quest, int Level)[] Kord =
    [
        ("6a4dfeed8f8e957fd91ed127", "6a4f5c207368e70cae00e6ec", 0),
        ("6a4dff7d183eda81ef8525a2", "6a4f5fda45f72a73f3089a8a", 0),
        ("6a4e00acbda8fdbd37db7877", "6a4f7a63e41198323708563b", 30),
        ("6a4dffde4df0ac625d7a3db1", "6a4f602f02d214b87f065c40", 25),
        ("6a4e010dd8e65128452573bb", "6a4f82e11b7350af050b2e1c", 30),
    ];

    public static IEnumerable<string> Earned(PmcData pmc) =>
        Kord.Where(k =>
                pmc?.Info?.Level >= k.Level
                && pmc.Quests?.Any(q =>
                    q.QId.ToString() == k.Quest
                    && q.Status == SPTarkov.Server.Core.Models.Enums.QuestStatusEnum.Success
                ) == true
            )
            .Select(k => k.Id);

    static readonly System.Reflection.MethodInfo append = AccessTools.Method(
        typeof(BattlePassAssortHelper),
        "Append"
    );
    SPTarkov.Server.Core.Models.Eft.Seasons.Season Current => seasons?.Active?.Season;

    static void Offers(
        BattlePassAssortHelper __instance,
        PmcData __0,
        MongoId __1,
        TraderAssort __2
    )
    {
        try
        {
            if (active?.Current?.SeasonalRewards is not { } rows || __0 == null)
                return;
            foreach (var id in Earned(__0))
            {
                var row = rows.FirstOrDefault(x => x.Id.ToString() == id);
                if (row?.Rewards == null)
                    continue;
                foreach (var r in row.Rewards)
                    if (
                        r.TraderId?.ToString() == __1.ToString()
                        && r.Type == SPTarkov.Server.Core.Models.Enums.RewardType.AssortmentUnlock
                    )
                        append.Invoke(__instance, [__2, __1, r]);
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("[Resonance] KORD offer: " + ex.GetBaseException().Message);
        }
    }

    RaidEvents rolls;
    SaveServer Store => saves;
    static volatile Engine active;

    public static Task<string> RouteRequest(MongoId id, Input body)
    {
        var ready = active;
        if (ready == null)
            return Task.FromResult(
                body.Action is "event" or "lobby"
                    ? "{\"kind\":-1,\"reason\":\"server-starting\"}"
                    : "{\"error\":\"Server starting\"}"
            );
        return ready.Handle(id, body);
    }

    PerkRules rules = new();

    static bool Reject(
        ref SPTarkov.Server.Core.Models.Eft.ItemEvent.ItemEventRouterResponse response,
        string text
    )
    {
        response = new() { Warnings = [new() { ErrorMessage = text }], ProfileChanges = new() };
        return false;
    }

    static void QuoteTrader(MongoId __0, MongoId __1, ref TraderAssort __result)
    {
        if (
            __result?.BarterScheme == null
            || active?.rules?.Season != 2
            || Day < 0
            || Day >= SeasonLimit
        )
            return;
        try
        {
            var state = active.Read(__0);
            var rate = S2.BuyRate(state, __1.ToString());
            __result = S2.Quote(__result, rate);
        }
        catch (Exception ex)
        {
            Console.WriteLine("[Resonance] Trader price unchanged: " + ex.Message);
        }
    }

    static bool Repair(
        MongoId __0,
        ref SPTarkov.Server.Core.Models.Eft.ItemEvent.ItemEventRouterResponse __result
    )
    {
        if (active.rules.Season != 2)
            return true;
        var state = active.Read(__0);
        return state.PerkMode != 2
            || !state.Perks.Contains(35)
            || Reject(ref __result, "Resonance: 禁止商人维修 / No trader repairs");
    }

    static bool Insurance(
        ref SPTarkov.Server.Core.Models.Eft.ItemEvent.ItemEventRouterResponse __result
    ) =>
        !active.rules.DisableInsurance
        || Reject(ref __result, "Resonance: 禁止保险 / No insurance");

    static readonly SemaphoreSlim gate = new(1);
    static readonly string[] perks = Season.Ids;
    static readonly int[] prices = Prices();

    static int[] Prices()
    {
        int[] p =
        [
            0,
            5,
            30,
            60,
            150,
            250,
            17,
            42,
            75,
            17,
            34,
            84,
            50,
            33,
            0,
            0,
            65,
            120,
            100,
            85,
            120,
            150,
            0,
            10,
            10,
            10,
            10,
            10,
            10,
            10,
            10,
        ];
        Array.Resize(ref p, Catalog.Names.Length);
        foreach (int j in Market.Pages.SelectMany(x => x))
            p[j] = Market.Get(j).Price;
        Market.PartPrice.CopyTo(p, 132);
        return p;
    }

    static readonly int[] quantities =
    [
        1,
        1,
        1,
        1,
        1,
        1,
        1,
        5,
        5,
        1,
        5,
        10,
        5,
        1,
        0,
        0,
        1,
        1,
        1,
        1,
        1,
        1,
        0,
        5,
        5,
        5,
        5,
        5,
        5,
        5,
        5,
    ];

    public static void ClientBoot(MongoId __1, long __2) => active?.OnBoot(__1, __2);

    void OnBoot(MongoId id, long stamp) =>
        rolls?.GameStarted(id.ToString(), stamp, activity.IsInRaid(id));

    public static void RaidBoundary(MongoId __0) => active?.rolls?.ResetRecovery(__0.ToString());

    public static void Inherit(
        Profile26 __0,
        Profile26 __1,
        SPTarkov.Server.Core.Models.Eft.Profile.PendingPrestige __2
    )
    {
        var pending = __0.SptData?.PendingPrestige;
        if (
            pending == null
            || !ReferenceEquals(pending, __2)
            || pending.PrestigeLevel is not int rank
            || rank < 1
            || __0.ProfileInfo?.ProfileId is not MongoId account
            || !account.Equals(__1.ProfileInfo?.ProfileId)
            || __1.ExtensionData.ContainsKey(key)
        )
            return;
        var st = __0.ExtensionData.TryGetValue(key, out var raw)
            ? JsonSerializer.Deserialize<State>(raw.ToString())
            : new State();
        var old = __0.CharacterData.PmcData;
        var fresh = __1.CharacterData.PmcData;
        st.SkillBackup.Clear();
        if (
            SkillPresets.Plan(
                st,
                fresh.Skills?.Common,
                Day >= 0 && Day < SeasonLimit,
                out var applyFresh
            )
        )
            applyFresh?.Invoke();
        st.Revision++;
        st.FenceBackup = null;
        st.PendingReport = "";
        if (
            rank > st.Rebirth
            && st.Level >= 1
            && Day >= 0
            && Day < SeasonLimit
            && !st.Receipts.Contains("prestige-" + rank)
        )
            st.RebirthGifts.TryAdd(rank, st.Level);
        st.Rebirth = Math.Max(st.Rebirth, rank);
        __1.ExtensionData[key] = JsonSerializer.SerializeToElement(st);
        if (Day >= 0 && Day < SeasonLimit)
        {
            fresh.SeasonalPerks ??= new();
            foreach (var native in S2.Native(st.PerkMode, st.Perks))
            {
                var perk = new MongoId(native);
                if (!fresh.SeasonalPerks.Contains(perk))
                    fresh.SeasonalPerks.Add(perk);
            }
        }
        if (old.Quests != null)
            foreach (var quest in old.Quests.Where(q => Chain.Ids.Contains(q.QId.ToString())))
            {
                fresh.Quests ??= new();
                fresh.Quests.RemoveAll(q => q.QId == quest.QId);
                fresh.Quests.Add(quest);
            }
        if (old.TaskConditionCounters != null)
            foreach (var pair in old.TaskConditionCounters)
                if (Chain.Ids.Contains(pair.Value.SourceId.ToString()))
                    (fresh.TaskConditionCounters ??= new())[pair.Key] = pair.Value;
        if (__0.DialogueRecords == null)
            return;
        foreach (var pair in __0.DialogueRecords)
        {
            var dialog = pair.Value;
            if (dialog.Messages == null)
                continue;
            foreach (var m in dialog.Messages)
            {
                if (
                    m.RewardCollected == true
                    || m.Items?.Data?.Count is not > 0
                    || !(
                        m.Text?.StartsWith("Resonance / ") == true
                        || m.Text?.StartsWith("Resonance of Tarkov ") == true
                    )
                )
                    continue;
                __1.DialogueRecords ??= new();
                if (!__1.DialogueRecords.TryGetValue(pair.Key, out var dest))
                    __1.DialogueRecords[pair.Key] = dest = dialog with
                    {
                        Messages = new(),
                        AttachmentsNew = 0,
                        New = 0,
                    };
                dest.Messages ??= new();
                if (dest.Messages.Any(x => x.Id == m.Id))
                    continue;
                dest.Messages.Add(m);
                dest.AttachmentsNew = (dest.AttachmentsNew ?? 0) + 1;
                dest.New = (dest.New ?? 0) + 1;
            }
        }
    }

    public static List<Item> RebirthPack(int level)
    {
        var items = new List<Item>();
        void Add(string tpl, int n = 1) =>
            items.Add(
                new Item
                {
                    Id = new MongoId(),
                    Template = new MongoId(tpl),
                    Upd = new Upd { StackObjectsCount = n },
                }
            );
        if (level < 20)
        {
            Add(Catalog.Templates[0], 50000);
            Add(Catalog.Templates[1]);
        }
        else
        {
            string box = Market.TemplateFor(Market.Boxes[level < 60 ? 0 : 3]);
            Add(box);
            if (level is >= 40 and < 60 or >= 100)
                Add(box);
            if (level >= 80)
                Add(Market.Black100);
        }
        return items;
    }

    const string key = "echoSeason01";
    static DateTime epoch;
    static int Elapsed => (DateTime.UtcNow.AddHours(8).Date - epoch).Days;
    static SeasonSchedule schedule = new();
    internal static int SeasonLimit => schedule.Limit;
    static int Day => schedule.Resolve(Elapsed).Day;
    bool infection31;
    string calendarFile;

    static int[] Active31() => active?.calendarFile == null ? [] : active.Events(Elapsed);

    static void BeforeCraft(
        PmcData __0,
        HideoutSingleProductionStartRequestData __1,
        out object __state
    )
    {
        __state = __0?.Hideout?.Production?.GetValueOrDefault(__1.RecipeId);
    }

    static void AfterCraft(PmcData __0, HideoutSingleProductionStartRequestData __1, object __state)
    {
        var created = __0?.Hideout?.Production?.GetValueOrDefault(__1.RecipeId);
        if (
            created == null
            || ReferenceEquals(created, __state)
            || created.ProductionTime is not int seconds
        )
            return;
        created.ProductionTime = Calendar31.Craft(seconds, Active31());
    }

    static void ScavTime(ref double? __result)
    {
        if (__result > 5 && Active31().Contains(16))
            __result = Math.Max(5, Math.Ceiling(__result.Value * .4));
    }

    static void BeforeBuild(PmcData __0, HideoutUpgradeRequestData __1, out bool __state)
    {
        __state =
            __0.Hideout.Areas.FirstOrDefault(a => a.Type == __1.AreaType)?.Constructing == true;
    }

    static void AfterBuild(PmcData __0, HideoutUpgradeRequestData __1, bool __state)
    {
        if (__state || !Active31().Contains(17))
            return;
        var area = __0.Hideout.Areas.FirstOrDefault(a => a.Type == __1.AreaType);
        int now = (int)DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if (area?.Constructing == true && area.CompleteTime > now)
            area.CompleteTime = now + (area.CompleteTime.Value - now + 1) / 2;
    }

    readonly List<int[]> calendar = new();

    int[] Events(int days)
    {
        if (calendarFile == null || days < 0)
            return [];
        int index = Calendar31.EventWeek(days);
        lock (calendar)
        {
            while (calendar.Count <= index)
            {
                var rolled = Calendar31.Draw(
                    Random.Shared,
                    calendar.Count == 0 ? [] : calendar[^1],
                    infection31
                );
                File.WriteAllText(
                    calendarFile + ".tmp",
                    JsonSerializer.Serialize(calendar.Append(rolled))
                );
                File.Move(calendarFile + ".tmp", calendarFile, true);
                calendar.Add(rolled);
            }
            return calendar[index];
        }
    }

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        if (locales?.Global != null)
            Chain.InstallSkillLabels(locales);
        if (tables != null && locales != null && json != null)
        {
            int added = Chain.Install(tables, locales, json);
            Console.WriteLine("[Resonance of Tarkov] PvE tasks added: " + added);
        }
        var path = System.IO.Path.Combine(
            System.IO.Path.GetDirectoryName(typeof(Engine).Assembly.Location),
            "start.txt"
        );
        bool existingServer = File.Exists(path);
        var today = DateTime.UtcNow.AddHours(8).Date;
        epoch = existingServer ? Calendar31.LoadEpoch(path, today) : today;
        if (saves != null)
            schedule = SeasonSchedule.Load(
                System.IO.Path.GetDirectoryName(path),
                (today - epoch).Days,
                existingServer
            );
        // Validate new-server settings before creating start.txt so a retry still honors StartingSeason.
        if (!existingServer)
            Calendar31.LoadEpoch(path, today);
        rules = PerkRules.Load(System.IO.Path.GetDirectoryName(path));
        if (saves != null)
        {
            calendarFile = System.IO.Path.Combine(
                System.IO.Path.GetDirectoryName(path),
                "weekly-events.json"
            );
            if (File.Exists(calendarFile))
                calendar.AddRange(
                    JsonSerializer.Deserialize<List<int[]>>(File.ReadAllText(calendarFile))
                );
            else
            {
                var legacy = System.IO.Path.Combine(
                    System.IO.Path.GetDirectoryName(path),
                    "season-calendar.json"
                );
                int days = Elapsed;
                if (days >= 0 && File.Exists(legacy))
                {
                    var old = JsonSerializer.Deserialize<List<int[]>>(File.ReadAllText(legacy));
                    // Preserve the active set on upgrade. Never write to the old calendar.
                    if (old.Count > Calendar31.Index(days))
                    {
                        for (int w = 0; w <= Calendar31.EventWeek(days); w++)
                            calendar.Add(old[Calendar31.Index(Math.Min(days, w * 7 + 6))]);
                        File.WriteAllText(
                            calendarFile + ".tmp",
                            JsonSerializer.Serialize(calendar)
                        );
                        File.Move(calendarFile + ".tmp", calendarFile, true);
                    }
                }
            }
        }
        if (seasons?.Perks != null)
            S2.Initialize(seasons.Perks, json, rules.Season == 2);
        var odds = EventOdds.Load(
            System.IO.Path.Combine(System.IO.Path.GetDirectoryName(path), "events.json")
        );
        infection31 = odds.EnableInfectedZone || odds.EnableHeavyInfectedZone;
        Events(Elapsed);
        rolls = new RaidEvents(
            odds,
            events,
            System.IO.Path.Combine(System.IO.Path.GetDirectoryName(path), "rooms-s01.json"),
            locations?.FactoryEvent?.Base,
            locations?.LaboratoryEvent?.Base,
            locations?.LaboratoryDark?.Base
        );
        rolls.Prune();
        Console.WriteLine(
            $"[Resonance] Infected zone={odds.EnableInfectedZone}, heavy={odds.EnableHeavyInfectedZone}, manual={rolls.AllowSelection}"
        );
        if (globals?.Configuration?.SeasonActivity?.InfectionHalloween?.Enabled == true)
            Console.WriteLine(
                "[Resonance] External Halloween event enabled. Check other mods if map selection is empty."
            );
        // Infection is rolled on the local raid response only. Leave the map selector untouched.
        active = this;
        var h = new Harmony("sptecho.seasons");
        h.Patch(
            AccessTools.Method(
                typeof(SPTarkov.Server.Core.Controllers.GameController),
                "GameStart"
            ),
            prefix: new HarmonyMethod(typeof(Engine), nameof(ClientBoot))
        );
        h.Patch(
            AccessTools.Method(
                typeof(SPTarkov.Server.Core.Services.Profile.ProfileActivityService),
                "SetInRaid"
            ),
            prefix: new HarmonyMethod(typeof(Engine), nameof(RaidBoundary))
        );
        h.Patch(
            AccessTools.Method(
                typeof(SPTarkov.Server.Core.Helpers.Profile.PrestigeHelper),
                "ProcessPendingPrestige"
            ),
            postfix: new HarmonyMethod(typeof(Engine), nameof(Inherit))
        );
        h.Patch(
            AccessTools.Method(
                typeof(TraderAssortHelper),
                "GetAssort",
                [typeof(MongoId), typeof(MongoId), typeof(bool)]
            ),
            postfix: new HarmonyMethod(typeof(Engine), nameof(QuoteTrader))
        );
        if (append != null)
            h.Patch(
                AccessTools.Method(typeof(BattlePassAssortHelper), "AppendClaimedOffers"),
                postfix: new HarmonyMethod(typeof(Engine), nameof(Offers))
            );
        h.Patch(
            AccessTools.Method(
                typeof(Production31),
                "RegisterProduction",
                [typeof(PmcData), typeof(HideoutSingleProductionStartRequestData), typeof(MongoId)]
            ),
            prefix: new HarmonyMethod(typeof(Engine), nameof(BeforeCraft)),
            postfix: new HarmonyMethod(typeof(Engine), nameof(AfterCraft))
        );
        h.Patch(
            AccessTools.Method(typeof(Hideout31), "GetScavCaseTime"),
            postfix: new HarmonyMethod(typeof(Engine), nameof(ScavTime))
        );
        h.Patch(
            AccessTools.Method(typeof(Hideout31), "StartUpgrade"),
            prefix: new HarmonyMethod(typeof(Engine), nameof(BeforeBuild)),
            postfix: new HarmonyMethod(typeof(Engine), nameof(AfterBuild))
        );
        h.Patch(
            AccessTools.Method(typeof(LocationLifecycleService), "StartLocalRaidAsync"),
            postfix: new HarmonyMethod(typeof(Engine), nameof(Started))
        );
        h.Patch(
            AccessTools.Method(typeof(LocationLifecycleService), "EndLocalRaidAsync"),
            prefix: new HarmonyMethod(typeof(Engine), nameof(Before)),
            postfix: new HarmonyMethod(typeof(Engine), nameof(After))
        );
        h.Patch(
            AccessTools.Method(
                typeof(SPTarkov.Server.Core.Controllers.RepairController),
                "TraderRepair"
            ),
            prefix: new HarmonyMethod(typeof(Engine), nameof(Repair))
        );
        h.Patch(
            AccessTools.Method(
                typeof(SPTarkov.Server.Core.Controllers.InsuranceController),
                "Insure"
            ),
            prefix: new HarmonyMethod(typeof(Engine), nameof(Insurance))
        );
        var position = schedule.Resolve(Elapsed);
        string mode = schedule.Rotate ? $"{schedule.Duration} days" : "fixed";
        Console.WriteLine(
            $"[Echo] S0{1 + position.Index % 4} loaded, day {position.Day + 1}, {mode}"
        );
        return Task.CompletedTask;
    }

    static void Started(
        MongoId __0,
        StartLocalRaidRequestData __1,
        ref Task<StartLocalRaidResponseData> __result
    ) => __result = Prepare(__result, __0, __1);

    public async Task StartOperation(
        MongoId id,
        StartLocalRaidRequestData req,
        StartLocalRaidResponseData result
    )
    {
        await gate.WaitAsync();
        try
        {
            var full = Store.GetProfile(id);
            int day = Day;
            bool used = false;
            State state = null;
            bool Activate(int choice, bool room)
            {
                state = Read(id);
                if (state.OpRaid == result.ServerId)
                    return state.OpRaidChoice == choice;
                if (state.OpChoice != choice)
                    return false;
                if (state.OpDay != day || state.OpRoom && !room)
                    return false;
                if (state.OpFreeDay == day)
                {
                    if (wallet.GetBalance(id) < 15 || !wallet.TrySpend(id, 15))
                        return false;
                }
                else
                    state.OpFreeDay = day;
                state.OpRaidChoice = choice;
                state.OpRaid = result.ServerId;
                state.OpDay = -1;
                state.Revision++;
                used = true;
                full.ExtensionData[key] = JsonSerializer.SerializeToElement(state);
                return true;
            }
            rolls.Start(
                id.ToString(),
                full.CharacterData.PmcData.Id.ToString(),
                req,
                result,
                day >= 0 && day < Engine.SeasonLimit,
                room => Activate(1, room),
                room => Activate(2, room)
            );
            if (
                day >= 0
                && day < Engine.SeasonLimit
                && string.Equals(req.PlayerSide, "pmc", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrEmpty(req.Location)
                && !string.Equals(req.Location, "sandbox_start", StringComparison.OrdinalIgnoreCase)
                && result.LocationLoot != null
            )
            {
                state ??= Read(id);
                if (state.BindCard(result.ServerId))
                {
                    full.ExtensionData[key] = JsonSerializer.SerializeToElement(state);
                    used = true;
                }
            }
            if (used)
                await saves.SaveProfileAsync(id);
        }
        finally
        {
            gate.Release();
        }
    }

    static async Task<StartLocalRaidResponseData> Prepare(
        Task<StartLocalRaidResponseData> original,
        MongoId id,
        StartLocalRaidRequestData req
    )
    {
        var result = await original;
        try
        {
            var service = active;
            if (
                (service.rolls.AllowSelection || service.rolls.AllowFoxSelection)
                && req.PlayerSide?.Equals("pmc", StringComparison.OrdinalIgnoreCase) == true
                && service.Store.GetProfile(id)?.ExtensionData?.TryGetValue(key, out var saved)
                    == true
                && saved is JsonElement data
                && data.ValueKind == JsonValueKind.Object
                && data.TryGetProperty("OpDay", out var queued)
                && queued.GetInt32() == Day
                && data.TryGetProperty("OpRoom", out var needs)
                && needs.ValueKind == JsonValueKind.True
            )
            {
                // Allow a pending Fika lobby announcement to arrive without blocking other profiles.
                for (int retry = 0; retry < 12 && !service.rolls.LobbyReady(id.ToString()); retry++)
                    await Task.Delay(50);
            }
            await service.StartOperation(id, req, result);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("[Resonance] raid event: " + ex.Message);
        }
        return result;
    }

    static void Before(MongoId __0, EndLocalRaidRequestData __1, out Raid __state)
    {
        __state = null;
        try
        {
            var raidMap = active.rolls.PmcMap(__0.ToString(), __1.ServerId);
            var result = __1.Results;
            if (raidMap == null)
            {
                Console.WriteLine(
                    $"[Resonance] raid capture skipped (Scav or unmatched PMC) hasId={!string.IsNullOrWhiteSpace(__1.ServerId)}"
                );
                return;
            }
            if (result.Result.ToString().Contains("TRANS", StringComparison.OrdinalIgnoreCase))
                return;
            var pmc = active.Store.GetProfile(__0).CharacterData.PmcData;
            var stats = result.Profile.Stats.Eft;
            var skillState = active.Read(__0);
            double rate = active.rules.SkillBoost ? .25 : 0;
            if (active.rules.Season == 2 && active.rolls.Solo(__0.ToString(), __1.ServerId))
            {
                var state = active.Read(__0);
                if (state.PerkMode == 2)
                    rate += S2.SoloRate(state.Perks);
            }
            if (
                skillState.Global.Contains(0)
                || skillState.CardRaid == __1.ServerId && skillState.ActiveCard == 18
            )
                rate += .20;
            if (skillState.Global.Contains(2))
                rate += .50;
            bool athletics = skillState.Global.Contains(1),
                study = skillState.Global.Contains(18);
            bool training = active.rolls.SkillEvent(__0.ToString(), __1.ServerId);
            var leases = skillState.SkillBackup;
            if (
                (training || study || athletics || rate != 0 || leases.Count != 0)
                && result.Profile.Skills?.Common != null
                && pmc.Skills?.Common != null
            )
            {
                foreach (var skill in result.Profile.Skills.Common)
                {
                    if (
                        leases.TryGetValue(skill.Id.ToString(), out var preset)
                        && (preset.Frozen || skill.Progress < preset.Applied)
                    )
                    {
                        skill.Progress = preset.Applied;
                        continue;
                    }
                    var old = pmc.Skills.Common.FirstOrDefault(v => v.Id == skill.Id);
                    if (old != null && skill.Progress > old.Progress)
                        skill.Progress += RaidEvents.SkillExtra(
                            old.Progress,
                            skill.Progress,
                            rate
                                + (
                                    study
                                    && (
                                        skill.Id.ToString()
                                        is "Search"
                                            or "Perception"
                                            or "Attention"
                                    )
                                        ? .5
                                        : 0
                                )
                                + (
                                    athletics && (skill.Id.ToString() is "Strength" or "Endurance")
                                        ? .35
                                        : 0
                                ),
                            training
                        );
                }
            }
            long delta =
                Convert.ToInt64(result.Profile.Info.Experience)
                - Convert.ToInt64(pmc.Info.Experience);
            var xp = (int)
                Math.Clamp(
                    delta > 0 ? delta : Convert.ToInt64(stats.TotalSessionExperience),
                    0,
                    500000
                );
            int infected =
                stats.Victims?.Count(v =>
                    v.Role?.StartsWith("infected", StringComparison.OrdinalIgnoreCase) == true
                )
                ?? 0;
            var people = active
                .Store.GetProfiles()
                .Values.Select(p => p.CharacterData?.PmcData?.Id.ToString())
                .ToHashSet();
            int kills = Math.Max(
                0,
                (
                    stats.Victims?.Count(v =>
                        v.ProfileId == null || !people.Contains(v.ProfileId.ToString())
                    )
                    ?? 0
                ) - infected
            );
            int boss =
                stats.Victims?.Count(v =>
                    v.Role?.StartsWith("boss", StringComparison.OrdinalIgnoreCase) == true
                )
                ?? 0;
            int Ai(params string[] roles) =>
                stats.Victims?.Count(v =>
                    (v.ProfileId == null || !people.Contains(v.ProfileId.ToString()))
                    && roles.Contains(v.Role, StringComparer.OrdinalIgnoreCase)
                )
                ?? 0;
            int heads = 0,
                chain = 0,
                best = 0;
            double far = 0,
                head = 0;
            if (stats.Victims != null)
                foreach (var victim in stats.Victims)
                {
                    if (victim.ProfileId != null && people.Contains(victim.ProfileId.ToString()))
                    {
                        chain = 0;
                        continue;
                    }
                    double meters = Convert.ToDouble(victim.Distance);
                    far = Math.Max(far, meters);
                    if (
                        string.Equals(
                            victim.BodyPart.ToString(),
                            "Head",
                            StringComparison.OrdinalIgnoreCase
                        )
                    )
                    {
                        heads++;
                        best = Math.Max(best, ++chain);
                        head = Math.Max(head, meters);
                    }
                    else
                        chain = 0;
                }
            string mark = active.rolls.Mark(__0.ToString(), __1.ServerId);
            int mask = 0;
            var guards = new HashSet<string>();
            if (mark != "" && stats.Victims != null)
                foreach (var v in stats.Victims)
                {
                    var victim = v.ProfileId?.ToString();
                    if (victim != null && people.Contains(victim))
                        continue;
                    if (BlackFox.IsLeader(mark))
                    {
                        if (BlackFox.IsLeader(v.Role))
                            mask |= 1;
                        if (BlackFox.IsGuard(v.Role) && !string.IsNullOrWhiteSpace(victim))
                            guards.Add(victim);
                        continue;
                    }
                    mask |= Hunt.Member(mark, v.Role);
                    if (Hunt.Guard(mark, v.Role) && !string.IsNullOrWhiteSpace(victim))
                        guards.Add(victim);
                }
            __state = new(
                __1.ServerId,
                xp,
                kills,
                boss,
                result.Result.ToString().ToUpperInvariant(),
                raidMap,
                active.rolls.Lookup(__0.ToString(), __1.ServerId),
                infected,
                (int)Math.Clamp(result.PlayTime ?? 0, 0, 14400),
                Ai("pmcUSEC", "pmcBEAR"),
                Ai("assault", "marksman", "cursedAssault", "assaultGroup"),
                true,
                far,
                best,
                head,
                heads,
                mask,
                guards.ToArray()
            );
        }
        catch (Exception e)
        {
            Console.Error.WriteLine("[Resonance] raid capture failed " + e);
        }
    }

    static void After(MongoId __0, Raid __state, ref Task __result)
    {
        if (__state != null)
            __result = Finish(__result, __0, __state);
    }

    static async Task Finish(Task original, MongoId id, Raid raid)
    {
        await original;
        try
        {
            var reply = await active.Handle(id, new() { Action = "settleRaid" }, raid);
            if (reply == "{}")
                Console.WriteLine("[Resonance] raid settlement acknowledged");
            else
                Console.Error.WriteLine("[Resonance] raid settlement rejected " + reply);
        }
        catch (Exception e)
        {
            Console.Error.WriteLine("[Echo] " + e);
        }
    }

    static readonly int[] targets = Cycle.Targets;
    static readonly int[] payout = Cycle.Payout;
    long nextBadPeerLog;

    static bool UsableHistory(State entry) =>
        entry.Raids != null
        && entry.TeamLog != null
        && !entry.TeamLog.Any(x => x == null)
        && entry.Global != null
        && entry.BoostedActivity is { Length: >= 5 }
        && entry.ActivityAtStart is { Length: >= 5 };

    bool TryReadPeer(MongoId peer, out State entry)
    {
        try
        {
            entry = Read(peer);
            if (!UsableHistory(entry))
                throw new JsonException("Invalid peer history");
            return true;
        }
        catch (Exception ex)
            when (ex
                    is JsonException
                        or NullReferenceException
                        or ArgumentException
                        or IndexOutOfRangeException
                        or InvalidOperationException
                        or OverflowException
            )
        {
            entry = null;
            if (Environment.TickCount64 >= nextBadPeerLog)
            {
                nextBadPeerLog = Environment.TickCount64 + 60000;
                Console.Error.WriteLine(
                    "[Resonance] skipping unreadable peer in pass aggregation: " + ex.GetType().Name
                );
            }
            return false;
        }
    }

    IEnumerable<State> Records()
    {
        foreach (var pair in saves.GetProfiles().ToArray())
        {
            if (pair.Value?.ExtensionData?.ContainsKey(key) != true)
                continue;
            if (!TryReadPeer(pair.Key, out var st))
                continue;
            yield return st;
        }
    }

    static int[] Totals(IEnumerable<State> records)
    {
        var sums = new int[5];
        foreach (var st in records)
        {
            var v = st.Contribution;
            for (int i = 0; i < 5; i++)
                sums[i] += v[i];
        }
        return sums;
    }

    State Read(MongoId id)
    {
        var state = Stored(id);
        if (calendarFile == null)
            return state;
        int days = Elapsed,
            index = schedule.Resolve(days).Index;
        return state.Advance(index, Events(days));
    }

    State Stored(MongoId id)
    {
        var ext = saves.GetProfile(id).ExtensionData;
        return ext.TryGetValue(key, out var value)
            ? JsonSerializer.Deserialize<State>(value?.ToString() ?? "null")
                ?? throw new JsonException("Empty pass profile")
            : new State
            {
                SeasonIndex = calendarFile == null ? 0 : schedule.Resolve(Elapsed).Index,
            };
    }

    // Both the UI and the raid settlement path enter here. Validate the saved
    // revision before charging the wallet or delivering items to the profile.
    public async Task<string> Handle(MongoId id, Input req, Raid raid = null)
    {
        if (req.Action == "eventPreview")
        {
            var preview = rolls.Preview(
                id.ToString(),
                req.PreviewRaid,
                req.LobbyRequired == true,
                req.Host,
                req.Room,
                out var previewMark
            );
            return JsonSerializer.Serialize(new { preview, previewMark });
        }
        if (req.Action == "objective")
        {
            var progress = rolls.Objective(id.ToString(), req.Room, req.Level, req.Choice == 1);
            return JsonSerializer.Serialize(
                new
                {
                    count = progress.Count,
                    target = progress.Target,
                    seen = progress.Seen,
                }
            );
        }
        if (req.Action == "infectionProgress")
        {
            var progress = rolls.InfectionProgress(id.ToString(), req.Room, req.Level);
            return JsonSerializer.Serialize(
                new { count = progress.Count, target = progress.Target }
            );
        }
        if (req.Action == "aid")
            return JsonSerializer.Serialize(
                new { ok = rolls.Aid(id.ToString(), req.Room, req.Host) }
            );
        if (req.Action is "lobby" or "event" or "raidLoadout")
        {
            var loadout = req.Action == "raidLoadout";
            var kind = loadout
                ? 0
                : rolls.Sync(id.ToString(), req.Host, req.Room, req.Action == "lobby");
            if (req.Action == "lobby")
                return JsonSerializer.Serialize(new { kind });
            if (saves?.GetProfile(id) == null)
                return JsonSerializer.Serialize(
                    new
                    {
                        kind = -1,
                        reason = kind < 0 ? rolls.PendingReason(id.ToString()) : "profile-pending",
                    }
                );
            var picked = Read(id);
            bool activeSeason = Day >= 0 && Day < SeasonLimit;
            var selection = new
            {
                Card = activeSeason ? picked.ActiveCard : 0,
                Global = activeSeason ? picked.RaidGlobals() : Array.Empty<int>(),
                picked.SeasonIndex,
                PerkMode = rules.Season == 2 && activeSeason ? picked.PerkMode : 1,
                Perks = activeSeason ? picked.Perks : Array.Empty<int>(),
                Specialization = activeSeason && picked.Level >= 5 ? picked.Specialization : 0,
            };
            if (loadout)
                return JsonSerializer.Serialize(new { s = selection });
            if (kind < 0)
                return JsonSerializer.Serialize(
                    new
                    {
                        kind,
                        reason = rolls.PendingReason(id.ToString()),
                        s = selection,
                    }
                );
            rolls.Count(id.ToString(), req.Humans);
            bool uav = false;
            bool foxScan = kind == BlackFox.Event && req.FoxSupport;
            if (activeSeason && (foxScan || req.SupportV1 && kind is 1 or 10))
            {
                await gate.WaitAsync();
                try
                {
                    string raidId = rolls.BoundRaid(id.ToString(), kind);
                    if (raidId != "")
                    {
                        var state = Read(id);
                        uav = (foxScan ? state.FoxUavRaid : state.UavRaid) == raidId;
                        if (
                            !uav
                            && (foxScan ? state.FoxUavQueued : state.UavQueued)
                            && !state.Raids.Contains(raidId)
                            && !state.PreviousRaids.Contains(raidId)
                        )
                        {
                            int cost = foxScan ? 10 : 5;
                            uav = wallet.GetBalance(id) >= cost && wallet.TrySpend(id, cost);
                            if (foxScan)
                            {
                                state.FoxUavQueued = false;
                                if (uav)
                                    state.FoxUavRaid = raidId;
                            }
                            else
                            {
                                state.UavQueued = false;
                                if (uav)
                                    state.UavRaid = raidId;
                            }
                            state.Revision++;
                            saves.GetProfile(id).ExtensionData[key] =
                                JsonSerializer.SerializeToElement(state);
                            await saves.SaveProfileAsync(id);
                        }
                    }
                }
                finally
                {
                    gate.Release();
                }
            }
            string mark = rolls.Mark(id.ToString());
            Console.WriteLine($"[Resonance] event sync kind={kind} target={mark}");
            return JsonSerializer.Serialize(
                new
                {
                    kind,
                    mark,
                    managedInfection = rolls.ManagedInfection(id.ToString()),
                    token = rolls.Token(id.ToString()),
                    uav,
                    soloLimit = rolls.Limit(kind == 10, false),
                    squadLimit = rolls.Limit(kind == 10, true),
                    s = selection,
                }
            );
        }
        await gate.WaitAsync();
        try
        {
            var full = saves.GetProfile(id);
            if (full?.CharacterData?.PmcData == null || full.ExtensionData == null)
                return Error("Profile not ready / 角色档案尚未就绪");
            var pmc = full.CharacterData.PmcData;
            State original31;
            try
            {
                original31 = Stored(id);
            }
            catch (JsonException)
            {
                return Error("Invalid pass profile / 通行证档案异常，请检查服务端备份");
            }
            if (!UsableHistory(original31))
                return Error("Invalid pass history / 通行证历史数据异常，请检查服务端备份");
            int eventDay = Elapsed;
            var current = schedule.Resolve(eventDay);
            if (req.Action == "snapshot")
            {
                if (
                    calendarFile != null && original31.SeasonIndex != current.Index
                    || original31.PerkMode != rules.Season
                )
                    return Error("Refresh at main menu / 请返回主菜单刷新");
                return Reply(id, original31, current.Day, "");
            }
            var s =
                calendarFile == null
                    ? original31
                    : original31.Advance(current.Index, Events(eventDay));
            var priorSeason = original31;
            bool rollover = priorSeason.SeasonIndex < s.SeasonIndex;
            if (rollover && raid == null && req.Action != "view")
                return Error("新赛季，请刷新 / Refresh for new season");
            int existingRank = pmc.Info?.PrestigeLevel ?? 0;
            bool catchUp = existingRank > s.Rebirth;
            if (catchUp)
                s.Rebirth = existingRank;
            if (req.Action == "reportSeen")
            {
                if (
                    !string.IsNullOrEmpty(req.Room)
                    && req.Room == s.PendingReport
                    && !activity.IsInRaid(id)
                )
                {
                    s.PendingReport = "";
                    full.ExtensionData[key] = JsonSerializer.SerializeToElement(s);
                    await saves.SaveProfileAsync(id);
                }
                return "{}";
            }
            bool merge = rules.Unified && !s.Receipts.Contains("merged31");
            bool switching = raid == null && (merge || s.PerkMode != rules.Season);
            var owned = S2.Native(priorSeason.PerkMode, priorSeason.Perks);
            if (switching)
            {
                if (req.Action != "view" || activity.IsInRaid(id))
                    return Error("请返回主菜单刷新词条 / Refresh at main menu");
                if (merge)
                    s.MergePerks();
                else
                    s.Switch(rules.Season);
            }
            int day = current.Day;
            s.Roll(day);
            // Refresh today's pending reservation only. Older clients omit this field.
            bool refreshRoom =
                raid == null
                && req.Action == "view"
                && day >= 0
                && day < Engine.SeasonLimit
                && s.OpDay == day
                && req.LobbyRequired.HasValue
                && req.LobbyRequired.Value != s.OpRoom
                && !activity.IsInRaid(id)
                && (req.LobbyRequired.Value || rolls?.LobbyReady(id.ToString()) != true);
            if (refreshRoom)
                s.OpRoom = req.LobbyRequired.Value;
            string msg = "";
            List<Item> passItems = null,
                arenaItems = null;
            int claimed25 = 0;
            int units21 = 1,
                cost = 0,
                credit = 0,
                item = -1,
                count = 1;
            bool modified = raid != null || req.Action != "view";
            if (modified && (day < 0 || day >= SeasonLimit))
                return Error("赛季未开放");
            if (raid != null)
            {
                if (s.PreviousRaids.Contains(raid.Id) || s.Raids.Contains(raid.Id))
                {
                    Console.WriteLine("[Resonance] duplicate raid ignored");
                    return "{}";
                }
                s.RecordOffer(id.ToString());
                credit = s.Apply(raid);
                Console.WriteLine(
                    $"[Resonance] event result map={raid.Map} kind={raid.Event} bosses={raid.Boss} eventXp={s.Report.EventXp} totalXp={s.Report.Earned}"
                );
                var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                var entry = rolls?.Snapshot(id.ToString(), raid, s.Report.Delta, now);
                if (entry != null && s.TeamLog.Any(x => x.Group == entry.Group))
                    entry = null;
                bool registered = entry != null;
                if (!registered)
                    Console.WriteLine(
                        "[Resonance] missing or reused squad ticket, recording individual raid"
                    );
                entry ??= new SquadResult(
                    Guid.NewGuid().ToString("N"),
                    1,
                    raid.Event,
                    raid.Result,
                    raid.Kills,
                    raid.Event == 4 ? 0 : raid.Boss,
                    raid.Infected,
                    raid.Seconds,
                    false,
                    s.Report.Delta,
                    now
                );
                entry.Comeback = s.PerkMode == 2 && s.Perks.Contains(56);
                entry.BadLuck = s.Perks.Contains(27) && Random.Shared.Next(100) < 15;
                entry.BasePassXp = s.Report.Baseline;
                entry.PayDay = day;
                entry.ForfeitWage = s.Report.Card == 23 && entry.Dead;
                entry.ForfeitRp = s.Report.Card == 30 && s.Report.CardGift == 0;
                entry.PmcKills = raid.Pmc;
                entry.ScavKills = raid.Scav;
                entry.Rate = Economy.Rate(s.Risk);
                s.LatestGroup = entry.Group;
                int bounty = Economy.Bounty(s, raid);
                int wage = Economy.Salary(s, entry, [entry], false);
                credit += wage + bounty;
                s.Report = s.Report with { Bounty = bounty, Coins = s.Report.Coins + bounty };
                s.Last += $"   /   Pay +{wage} TC   Map +{bounty} TC";
                s.TeamLog.RemoveAll(x => x.Closed && now - x.At > 86400);
                if ((registered || entry.Kind == 10) && !s.TeamLog.Any(x => x.Group == entry.Group))
                    s.TeamLog.Add(entry);
            }
            else if (modified)
            {
                if (
                    activity.IsInRaid(id)
                    && rolls?.RecoverBooking(
                        id.ToString(),
                        req.AtMenu,
                        req.LobbyRequired,
                        req.Action
                    ) != true
                )
                    return Error("请先退出战局");
                if (req.Revision != s.Revision)
                    return Error("进度已变化，请刷新");
                int requestLevel = req.Level,
                    requestTrack = req.Track,
                    requestChoice = req.Choice;
                switch (req.Action)
                {
                    case "bazaar":
                        if (
                            !MarketStock.Trade(
                                s,
                                id.ToString(),
                                prices,
                                requestTrack,
                                requestLevel,
                                requestChoice,
                                out cost
                            )
                        )
                            return Error(
                                "黑市已更新、已售出或未解锁 / Refresh market or check rank"
                            );
                        if (MarketStock.Goods.TryGetValue(requestChoice, out var good))
                        {
                            if (!AvailableGood(good))
                                return Error("商品不可用 / Unavailable");
                            arenaItems =
                                good.Preset != ""
                                    ? ArmoryMail.CopyTree(GoodPreset(good), json)
                                    : new List<Item>
                                    {
                                        new Item
                                        {
                                            Id = new MongoId(),
                                            Template = new MongoId(good.Tpl),
                                            Upd = new Upd { StackObjectsCount = good.Qty },
                                        },
                                    };
                        }
                        else
                            item = requestChoice;
                        msg = "黑市已刷新 / Market refreshed";
                        break;
                    case "card":
                        if (Season.Quality(requestChoice) == 4 && req.Track != 1)
                            return Error("请确认诅咒风险 / Confirm curse");
                        if (!s.PickCard(id.ToString(), requestChoice))
                            return Error("卡牌已变化 / Refresh cards");
                        msg =
                            requestChoice == 0
                                ? "已取消 / Cancelled"
                                : "已选定 · 下一局 PMC / Next PMC raid";
                        break;
                    case "loadout":
                        if (!s.SaveLoadout(requestChoice, req.Picks))
                            return Error("预设无效 / Invalid preset");
                        msg = "预设已存储，当前配点未变 / Preset stored, active perks unchanged";
                        break;
                    case "summit":
                        if (!s.ClaimSummit(requestLevel, requestChoice, out credit, out item))
                            return Error("巅峰奖励不可领取 / Refresh summit rewards");
                        msg = $"巅峰 / Summit +{credit} TC";
                        break;
                    case "honor":
                        if (!s.ClaimStar(requestChoice))
                            return Error("星级奖励不可领取 / Star unavailable");
                        credit = 100;
                        item = Market.Boxes[0];
                        break;
                    case "medal":
                        if (
                            requestChoice < 0
                            || requestChoice >= Economy.Medals.Length
                            || s.Honors[requestChoice] < State.Threshold[requestChoice]
                            || !s.Receipts.Add("medal-" + requestChoice)
                        )
                            return Error("未解锁或已领取 / Locked or claimed");
                        credit = Economy.Medals[requestChoice];
                        msg = "成就奖励 / Achievement +" + credit + " TC";
                        break;
                    case "deliver":

                        break;
                    case "uav":
                        if (requestChoice is not (0 or 1))
                            return Error("Invalid support request");
                        if (
                            requestChoice == 1
                            && (
                                rolls?.AllowsUav != true
                                || requestLevel != 5
                                || wallet.GetBalance(id) < 5
                            )
                        )
                            return Error(
                                "支援不可用或余额不足 / UAV unavailable or insufficient TC"
                            );
                        s.UavQueued = requestChoice == 1;
                        msg = s.UavQueued
                            ? "已预约个人 UAV / Personal UAV queued"
                            : "已取消 UAV / UAV cancelled";
                        break;
                    case "foxUav":
                        if (
                            requestChoice is not (0 or 1)
                            || requestChoice == 1
                                && (
                                    rolls?.FoxAvailable != true
                                    || requestLevel != 10
                                    || wallet.GetBalance(id) < 10
                                )
                        )
                            return Error(
                                "支援不可用或余额不足 / UAV unavailable or insufficient TC"
                            );
                        s.FoxUavQueued = requestChoice == 1;
                        msg = s.FoxUavQueued
                            ? "已预约黑狐强化 UAV / Black Fox UAV queued"
                            : "已取消黑狐强化 UAV / Black Fox UAV cancelled";
                        break;
                    case "operation":
                        if (requestChoice is not (0 or 1 or 2))
                            return Error("Invalid operation");
                        if (requestChoice != 0)
                        {
                            if (s.OpDay == day && s.OpChoice != requestChoice)
                                return Error(
                                    "请先取消当前预约 / Cancel the existing operation first"
                                );
                            if (
                                requestChoice == 2
                                    ? rolls?.AllowFoxSelection != true
                                    : rolls?.AllowSelection != true
                            )
                                return Error("服务器未开放 / Disabled");
                            int price = s.OpFreeDay == day ? 15 : 0;
                            if (req.Level != price || wallet.GetBalance(id) < price)
                                return Error("余额不足或价格已变化 / Refresh balance and price");
                        }
                        s.OpChoice = requestChoice == 2 ? 2 : 1;
                        s.OpDay = requestChoice != 0 ? day : -1;
                        s.OpRoom = requestChoice != 0 && (req.LobbyRequired ?? (requestTrack == 1));
                        msg =
                            requestChoice != 0
                                ? "下一场有效战局已预约 / Operation queued"
                                : "已恢复随机模式 / Random mode";
                        break;
                    case "title":
                        if (requestChoice == 10 || requestChoice is >= 27 and <= 29)
                        {
                            if (!s.CanWearLegend(requestChoice))
                                return Error("称号未解锁 / Locked");
                            s.Title = requestChoice;
                            break;
                        }
                        if (s.CanWear34(requestChoice))
                        {
                            s.Title = requestChoice;
                            break;
                        }
                        if (requestChoice == 20 && s.Summit >= 50)
                        {
                            s.Title = 20;
                            break;
                        }
                        if (
                            requestChoice == 18 && s.TitleStars >= 5
                            || requestChoice == 19 && s.TitleStars >= 10
                        )
                        {
                            s.Title = requestChoice;
                            msg = "荣誉称号已佩戴 / Honor equipped";
                            break;
                        }
                        if (
                            requestChoice < -1
                            || requestChoice >= State.Threshold.Length
                            || requestChoice >= 0
                                && s.Honors[requestChoice] < State.Threshold[requestChoice]
                        )
                            return Error("称号未解锁 / Locked");
                        s.Title = requestChoice;
                        msg = "称号已更新 / Title updated";
                        break;
                    case "chapter":
                    {
                        if (requestChoice < 0 || requestChoice > 5 || s.Raids.Count == 0)
                            return Error("请先完成战局 / Complete a raid first");
                        int round = requestLevel == 0 ? 1 : requestLevel;
                        var totals = Totals(Records());
                        if (
                            round < 1
                            || round > Cycle.Completed(totals) + 1
                            || Enumerable
                                .Range(0, Math.Min(5, requestChoice + 1))
                                .Any(i => totals[i] < Cycle.Before(round + 1, i))
                            || !s.Receipts.Add(Cycle.Key(round, requestChoice))
                        )
                            return Error("章节未开放或已领取 / Locked or claimed");
                        if (requestChoice == 5)
                            item = Market.Boxes[3];
                        else
                        {
                            credit = Cycle.Reward(round, requestChoice);
                            if (requestChoice == 1 || requestChoice == 3)
                                item = Market.Boxes[requestChoice == 1 ? 0 : 2];
                        }
                        msg = $"战役第 {round} 轮 / Round {round}  +{credit} TC";
                        break;
                    }
                    case "supply32":
                        if (
                            requestTrack != s.Week
                            || requestChoice is < 168 or > 189
                            || requestLevel != 1
                        )
                            return Error("商品已更新，请刷新 / Refresh shop");
                        if (Market.Twitch(requestChoice) && !s.ReserveBox(requestChoice))
                            return Error("等级不足或已达周限购 / Locked or weekly limit reached");
                        cost = Market.Price(requestChoice, prices);
                        item = requestChoice;
                        break;
                    case "storage":
                        if (
                            requestChoice < 162
                            || requestChoice > 167
                            || s.Level < Market.StorageLevel[requestChoice - 162]
                            || !s.Receipts.Add("storage-" + requestChoice)
                        )
                            return Error("等级不足或已兑换 / Locked or claimed");
                        cost = Market.StorageCost[requestChoice - 162];
                        item = requestChoice;
                        break;
                    case "claimAll":
                    {
                        passItems = new();
                        for (int lv = 1; lv <= Math.Min(100, s.Level); lv++)
                        for (int track = 0; track <= (s.Elite ? 1 : 0); track++)
                        {
                            var gift25 = Route.At(lv, track);
                            if (
                                lv % 20 == 0
                                || gift25.Kind == 4
                                || !s.Receipts.Add($"c{track}-{lv}")
                            )
                                continue;
                            claimed25++;
                            credit += gift25.TC;
                            if (gift25.Id == 22)
                                continue;
                            for (int n = 0; n < (gift25.Id == 0 ? 1 : gift25.Count); n++)
                                passItems.Add(
                                    new Item
                                    {
                                        Id = new MongoId(),
                                        Template = new MongoId(Catalog.Templates[gift25.Id]),
                                        Upd = new Upd
                                        {
                                            StackObjectsCount = gift25.Id == 0 ? gift25.Count : 1,
                                        },
                                    }
                                );
                        }
                        if (claimed25 == 0)
                            return Error("暂无可批量领取的奖励 / Nothing to claim");
                        break;
                    }
                    case "claim":
                        if (
                            requestLevel < 1
                            || requestLevel > s.Level
                            || requestTrack < 0
                            || requestTrack > 1
                            || requestTrack == 1 && !s.Elite
                            || !s.Receipts.Add($"c{requestTrack}-{requestLevel}")
                        )
                            return Error("奖励不可领取");
                        var reward = Route.At(requestLevel, requestTrack);
                        credit = reward.TC;
                        if (requestLevel % 20 == 0)
                        {
                            if (requestChoice < 0 || requestChoice > 2)
                                return Error("请选择奖励");
                            item = Market.Boxes[requestTrack * 3 + requestChoice];
                            count = 1;
                        }
                        else
                        {
                            item = reward.Id == 22 ? -1 : reward.Id;
                            count = reward.Count;
                        }
                        break;
                    case "stipend":
                        if (
                            requestChoice != 20 && requestChoice != 24
                            || !s.Perks.Contains(requestChoice)
                            || !s.Receipts.Add(requestChoice == 20 ? "stipend-" + s.Week : "kappa")
                        )
                            return Error("Perk reward unavailable");
                        if (requestChoice == 24 && s.Level < 30)
                            return Error("Kappa: LV 30");
                        if (requestChoice == 24)
                            s.Receipts.Add("kappa-lock");
                        if (requestChoice == 20)
                        {
                            item = 0;
                            count = 150000;
                            credit += 10;
                        }
                        break;
                    case "rank":
                        if (
                            requestChoice < 0
                            || requestChoice >= Season.Gifts.Length
                            || requestChoice > s.Peak
                            || requestChoice == 0 && s.Raids.Count == 0
                            || !s.Receipts.Add("rank-" + requestChoice)
                        )
                            return Error("Rank reward unavailable");
                        break;
                    case "elite":
                        if (s.Elite)
                            return Error("已开通");
                        if (s.Contracts.Count(x => x) < 5)
                            cost = 500;
                        s.Elite = true;
                        break;
                    case "seasonGun":
                    case "armory":
                        var kit =
                            req.Action == "seasonGun"
                                ? Array.Find(Armory.Weapons, k => k.Sku == requestChoice)
                            : requestChoice >= 0 && requestChoice < Armory.Kits.Length
                                ? Armory.Kits[requestChoice]
                            : null;
                        if (!ArmoryMail.CanBuy(s, kit, requestLevel, requestTrack, day))
                            return Error("未解锁、已兑换或赛季已更新 / Locked, sold or outdated");
                        var preset = ArmoryPreset(kit);
                        if (preset == null)
                            return Error("整枪预设不完整，未扣费 / Kit unavailable, no charge");
                        arenaItems = ArmoryMail.Create(kit, preset, json);
                        s.Receipts.Add(kit.Ticket(requestLevel, requestTrack));
                        cost = kit.Price;
                        break;
                    case "gear":
                        if (
                            requestTrack != s.Week
                            || requestChoice < 156
                            || requestChoice > 161
                            || requestChoice == 161 && s.Level < 60
                            || !s.Receipts.Add(Market.Ticket(requestTrack, requestChoice))
                        )
                            return Error("未解锁或本周已兑换 / Locked or sold");
                        cost = Market.GearPrices[requestChoice - 156];
                        item = requestChoice;
                        break;
                    case "medical":
                    case "special":
                        if (requestTrack != s.Week)
                            return Error("本周商品已更新，请刷新 / Weekly offers changed");
                        if (req.Action == "special")
                        {
                            if (
                                requestChoice == 161 && s.Level < 60
                                || !Market.Deals(requestTrack).Contains(requestChoice)
                                || !s.Receipts.Add(Market.Ticket(requestTrack, requestChoice))
                            )
                                return Error("非本周特供或已兑换 / Invalid or claimed");
                            cost = Market.Sale(Market.Price(requestChoice, prices));
                        }
                        else
                        {
                            if (requestChoice < 140 || requestChoice > 155)
                                return Error("无效商品 / Invalid item");
                            if (
                                requestLevel < 0
                                || requestLevel > 5
                                || requestChoice >= 153 && requestLevel > 1
                            )
                                return Error("Invalid quantity");
                            units21 = Math.Max(1, requestLevel);
                            if (requestChoice == 150)
                            {
                                int used = s.Receipts.Count(x =>
                                    x.StartsWith($"obd:{requestTrack}:")
                                );
                                if (used + units21 > 5)
                                    return Error("本周额度不足 / Weekly limit");
                                for (int n = 0; n < units21; n++)
                                    s.Receipts.Add($"obd:{requestTrack}:{used + n}");
                            }
                            cost = Market.Fees[requestChoice - 140] * units21;
                        }
                        item = requestChoice;
                        break;
                    case "buy":
                        if (
                            requestChoice >= 2
                            && requestChoice <= 5
                            && s.Receipts.Any(r =>
                                r.StartsWith("b") && r.EndsWith("-" + requestChoice)
                            )
                        )
                            return Error("本赛季已兑换");
                        if (requestChoice is 1 or 14 or 15)
                            return Error("商品已下架");
                        if (Market.Ammo(requestChoice))
                        {
                            if (requestLevel < 0 || requestLevel > 5)
                                return Error("Invalid quantity");
                            item = requestChoice;
                            count = Market.Get(requestChoice).Count * Math.Max(1, requestLevel);
                            cost = prices[requestChoice] * Math.Max(1, requestLevel);
                            break;
                        }
                        if (Market.Part(requestChoice))
                        {
                            if (!s.Receipts.Add($"b{s.Week}-{requestChoice}"))
                                return Error("本周已兑换");
                            item = requestChoice;
                            count = 1;
                            cost = prices[requestChoice];
                            break;
                        }
                        if (requestChoice >= 47)
                            return Error("未知商品");
                        if (requestChoice >= 23 && s.Level < 100)
                            return Error("通行证满级后解锁官方文件");
                        if (
                            requestChoice < 1
                            || requestChoice == 22
                            || requestChoice >= prices.Length
                            || !s.Receipts.Add(
                                requestChoice == 13
                                    ? $"pack{s.Week}-13"
                                    : $"b{s.Week}-{requestChoice}"
                            )
                        )
                            return Error("本周已兑换");
                        item = requestChoice;
                        count = quantities[requestChoice];
                        cost = prices[requestChoice];
                        break;
                    case "specialization":
                        if (
                            !s.ChooseSpecialization(
                                requestChoice,
                                requestTrack,
                                requestLevel,
                                out cost
                            )
                        )
                            return Error(
                                "专精选择无效或价格已变化，请刷新 / Invalid specialization or stale quote"
                            );
                        msg = "专精已装备，下局 PMC 生效 / Equipped for your next PMC raid";
                        break;
                    case "perks":
                        if (
                            pmc.SeasonalPerks?.Any(p =>
                                perks.Contains(p.ToString()) && !owned.Contains(p.ToString())
                            ) == true
                        )
                            return Error("已有其他赛季词条，请使用独立测试档");
                        if (
                            !(
                                rules.Season == 2
                                    ? req.Picks != null && S2.Valid(req.Picks, s.Budget(req.Picks))
                                    : State.Valid(req.Picks, s.Boost)
                            )
                        )
                            return Error("配点无效");
                        if (s.Perks.Order().SequenceEqual(req.Picks.Order()))
                            return Error("配点相同");
                        if (s.Receipts.Contains("picked"))
                        {
                            cost = s.ResetCost;
                            if (s.FreeRespec)
                                s.FreeRespec = false;
                            else
                                s.Resets++;
                        }
                        s.Receipts.Add("picked");
                        s.Perks = req.Picks;
                        break;
                    default:
                        return Error("未知操作");
                }
            }
            var fenceId = new MongoId("579dc571d53a0658a154fbec");
            var fence = pmc.TradersInfo?.GetValueOrDefault(fenceId);
            bool disfavored =
                s.PerkMode == 2 && s.Perks.Contains(42) && day >= 0 && day < Engine.SeasonLimit;
            bool adjust = disfavored
                ? s.FenceBackup == null || fence?.Standing != -7
                : s.FenceBackup != null;
            if (adjust && fence?.Standing == null)
            {
                if (raid == null && req.Action != "view")
                    return Error("Fence 声望不可用 / Missing Fence standing");
                adjust = false;
                msg = "Fence 声望同步已推迟 / Fence sync deferred";
            }
            if (adjust && req.Action == "view" && activity.IsInRaid(id))
                adjust = false;
            var unlocks = Cosmetics
                .Where(x =>
                    s.Receipts.Contains("rank-" + x.Rank)
                    && full.CustomisationUnlocks?.Any(v => v.Id.ToString() == x.Id) != true
                    && (tables == null || tables.Customization.ContainsKey(x.Id))
                )
                .ToArray();
            bool grant =
                unlocks.Length > 0
                && (
                    req.Action == "rank"
                    || raid == null && req.Action == "view" && !activity.IsInRaid(id)
                );
            var extras =
                (
                    req.Action == "claim"
                    || raid == null && req.Action == "view" && !activity.IsInRaid(id)
                )
                    ? new[] { 80, 100 }
                        .Where(n => s.Receipts.Contains($"c1-{n}") && s.Receipts.Add($"bd-{n}"))
                        .Select(n => new Item
                        {
                            Id = new MongoId(),
                            Template = new MongoId(n == 80 ? Market.Black80 : Market.Black100),
                            Upd = new Upd { StackObjectsCount = 1 },
                        })
                        .ToList()
                    : new List<Item>();
            bool distribute =
                s.RebirthGifts.Count > 0
                && req.Action == "view"
                && raid == null
                && !activity.IsInRaid(id);
            Action applySkills = null;
            bool live = day >= 0 && day < Engine.SeasonLimit;
            if (
                raid == null
                && (req.Action == "perks" || req.Action == "view" && !activity.IsInRaid(id))
                && !SkillPresets.Plan(s, pmc.Skills?.Common, live, out applySkills)
            )
            {
                if (req.Action == "perks")
                    return Error("技能数据不完整，未扣费 / Incomplete skills, no charge");
                applySkills = null;
                msg = "技能数据不完整，已推迟同步 / Incomplete skills, sync deferred";
            }
            bool fixSource =
                req.Action == "view"
                && !activity.IsInRaid(id)
                && full.CustomisationUnlocks?.Any(u => u.Source == "Resonance") == true;
            // Reconcile only our synthetic IDs outside raids. Leave other mods' and stock perks alone.
            var wanted = live ? S2.Native(s.PerkMode, s.Perks) : Array.Empty<string>();
            bool repairList =
                s.PerkMode == 2
                && req.Action == "view"
                && !activity.IsInRaid(id)
                && !(
                    pmc.SeasonalPerks?.Select(x => x.ToString()).Where(S2.Managed).Order()
                    ?? Enumerable.Empty<string>()
                ).SequenceEqual(wanted.Order());
            if (
                refreshRoom
                || repairList
                || fixSource
                || rollover
                || applySkills != null
                || modified
                || switching
                || adjust
                || grant
                || extras.Count > 0
                || distribute
                || catchUp
            )
            {
                if (fixSource)
                    foreach (var u in full.CustomisationUnlocks.Where(u => u.Source == "Resonance"))
                        u.Source = "League";
                if (distribute)
                {
                    foreach (var pair in s.RebirthGifts)
                    {
                        if (!s.Receipts.Add("prestige-" + pair.Key))
                            continue;
                        mail.SendSystemMessageToPlayer(
                            id,
                            "Resonance / 转生补给 · Prestige " + pair.Key,
                            RebirthPack(pair.Value),
                            604800
                        );
                        msg = "转生补给已发放 / Prestige supplies mailed";
                    }
                    s.RebirthGifts.Clear();
                }
                if (req.Action == "deliver")
                {
                    if (!Economy.Deliver(s, pmc, req.Choice, req.Track, req.Level, out credit))
                        return Error("库存、订单或额度已变化，请刷新 / Refresh stock and orders");
                    msg =
                        $"已交付 / Submitted ×{req.Level}   +{credit} TC   请重登同步仓库 / Relog to refresh stash";
                }
                if (cost > 0 && (wallet.GetBalance(id) < cost || !wallet.TrySpend(id, cost)))
                    return Error("TarCoin 不足");
                if (arenaItems != null)
                {
                    try
                    {
                        mail.SendSystemMessageToPlayer(
                            id,
                            req.Action == "bazaar" ? "Resonance / 每日黑市 · Daily market"
                                : req.Action == "seasonGun"
                                    ? "Resonance / 赛季武器 · Season Weapons"
                                : "Resonance / 竞技场军械库 · Arena Armory",
                            arenaItems,
                            604800
                        );
                    }
                    catch (Exception ex)
                    {
                        Console.Error.WriteLine("[Resonance] Armory mail failed " + ex);
                        await wallet.CreditAsync(id, cost);
                        await saves.SaveProfileAsync(id);
                        return Error("套件发放失败，TC 已退回 / Kit delivery failed, TC refunded");
                    }
                    msg =
                        req.Action == "bazaar" ? "黑市商品已邮寄 / Market order mailed"
                        : req.Action == "seasonGun"
                            ? "武器已发送，请在 7 天内领取 / Weapon mailed, collect within 7 days"
                        : "套件已发送，请在 7 天内领取 / Kit mailed, collect within 7 days";
                }
                if (adjust)
                {
                    if (disfavored)
                    {
                        s.FenceBackup ??= fence.Standing;
                        fence.Standing = -7;
                    }
                    else
                    {
                        fence.Standing = s.FenceBackup;
                        s.FenceBackup = null;
                    }
                }
                bool initialPreset = applySkills != null && s.SkillBackup.Count == 0;
                applySkills?.Invoke();
                if (
                    repairList
                    || rollover
                    || req.Action == "perks"
                    || switching
                    || initialPreset
                    || !live && applySkills != null
                )
                {
                    pmc.SeasonalPerks ??= new();
                    pmc.SeasonalPerks.RemoveAll(p =>
                        owned.Contains(p.ToString()) || S2.Managed(p.ToString())
                    );
                    if (live)
                        pmc.SeasonalPerks.AddRange(wanted.Select(x => new MongoId(x)));
                    msg =
                        merge && s.ArchivedPerks.Length > 0
                            ? "S1 + S2 已合并，请核对配点后重新登录 / Review merged perks and relog"
                        : merge ? ""
                        : "已保存，请重新登录游戏加载词条";
                }
                if (req.Action == "rank" || req.Action == "stipend" && req.Choice == 24)
                {
                    var bundle = (
                        req.Action == "rank"
                            ? Season.Gifts[req.Choice]
                            : new[] { "5c093ca986f7740a1867ab12" }
                    )
                        .Select(tpl => new Item
                        {
                            Id = new MongoId(),
                            Template = new MongoId(tpl),
                            Upd = new Upd { StackObjectsCount = 1 },
                        })
                        .ToList();
                    mail.SendSystemMessageToPlayer(
                        id,
                        req.Action == "rank"
                            ? "Resonance of Tarkov / Rank " + (req.Choice + 1)
                            : "Resonance of Tarkov / Kappa",
                        bundle,
                        604800
                    );
                    msg = "已发至系统邮件";
                }
                if (raid != null)
                {
                    if (s.Report.CardGift is 184 or 188 or 189)
                    {
                        var gift = Market
                            .Shipment(s.Report.CardGift)
                            .Select(code => new Item
                            {
                                Id = new MongoId(),
                                Template = new MongoId(Market.TemplateFor(code)),
                                Upd = new Upd { StackObjectsCount = 1 },
                            })
                            .ToList();
                        mail.SendSystemMessageToPlayer(
                            id,
                            "Resonance / 战局卡牌 · Raid card · Карта рейда",
                            gift,
                            604800
                        );
                    }
                    if (
                        raid.Result == "SURVIVED"
                        && s.Perks.Contains(28)
                        && Random.Shared.Next(100) < 5
                    )
                    {
                        var key = new Item
                        {
                            Id = new MongoId(),
                            Template = new MongoId(S2.Keys[Random.Shared.Next(S2.Keys.Length)]),
                            Upd = new Upd { StackObjectsCount = 1 },
                        };
                        mail.SendSystemMessageToPlayer(
                            id,
                            "Resonance / 开锁大师 · Locksmith · Взломщик",
                            [key],
                            604800
                        );
                    }
                    int luck = Fortune.Modifier(s.Perks);
                    var (luckyTc, luckyBox) = Fortune.Draw(luck, raid.Result, Random.Shared);
                    if (luckyBox >= 0)
                    {
                        var gift = new Item
                        {
                            Id = new MongoId(),
                            Template = new MongoId(Market.TemplateFor(luckyBox)),
                            Upd = new Upd { StackObjectsCount = 1 },
                        };
                        mail.SendSystemMessageToPlayer(
                            id,
                            "Resonance / 幸运之人 · Lucky · Удача",
                            [gift],
                            604800
                        );
                    }
                    credit += luckyTc;
                    s.Report = s.Report with
                    {
                        LuckyTc = luckyTc,
                        LuckyCrate = luckyBox >= 0,
                        Coins = s.Report.Coins + luckyTc,
                    };
                }
                if (raid != null && raid.Event is 1 or 10 && raid.Infected > 0)
                {
                    var drops = InfectionLoot.Roll(
                        raid.Event,
                        raid.Infected,
                        Random.Shared,
                        out var tiers,
                        Fortune.Modifier(s.Perks),
                        s.Global.Contains(23)
                    );
                    if (drops.Count > 0)
                    {
                        var parcel = drops
                            .Select(tpl => new Item
                            {
                                Id = new MongoId(),
                                Template = new MongoId(tpl),
                                Upd = new Upd { StackObjectsCount = 1 },
                            })
                            .ToList();
                        mail.SendSystemMessageToPlayer(
                            id,
                            $"Resonance / 感染者战利品 · Infected loot ×{parcel.Count}",
                            parcel,
                            604800
                        );
                    }
                    s.Report = s.Report with { Loot = tiers };
                }
                if (passItems != null)
                {
                    foreach (var bundle25 in passItems.Chunk(16))
                        mail.SendSystemMessageToPlayer(
                            id,
                            "Resonance / 通行证奖励 · Pass rewards",
                            bundle25.ToList(),
                            604800
                        );
                    msg = $"已领取 / Claimed ×{claimed25}   +{credit} TC";
                }
                if (item >= 140)
                {
                    var meds = Enumerable
                        .Range(0, units21)
                        .SelectMany(_ => Market.Shipment(item))
                        .Select(code => new Item
                        {
                            Id = new MongoId(),
                            Template = new MongoId(Market.TemplateFor(code)),
                            Upd = new Upd { StackObjectsCount = 1 },
                        })
                        .ToList();
                    mail.SendSystemMessageToPlayer(
                        id,
                        Market.Twitch(item) ? "Resonance / Twitch"
                            : item is >= 156 and <= 167 ? "Resonance / Equipment"
                            : "Resonance / Medical supplies",
                        meds,
                        604800
                    );
                    msg = "物资已邮寄 / Supplies mailed ×" + meds.Count;
                }
                else if (item >= 0)
                {
                    var gifts = new List<Item>();
                    for (
                        int i = 0;
                        i
                            < (
                                item == 0 || req.Action == "buy" && item is >= 23 and <= 30
                                    ? 1
                                    : count
                            );
                        i++
                    )
                    {
                        var gift = new Item
                        {
                            Id = new MongoId(),
                            Template = new MongoId(Catalog.Templates[item]),
                            Upd = new Upd
                            {
                                StackObjectsCount =
                                    item == 0 || req.Action == "buy" && item is >= 23 and <= 30
                                        ? count
                                        : 1,
                            },
                        };
                        gifts.Add(gift);
                        if (req.Action == "buy" && Market.Ammo(item))
                        {
                            var pack = Market.Get(item);
                            for (int left = pack.Size; left > 0; left -= pack.Max)
                            {
                                int position = (left - 1) / pack.Max;
                                var child = helper.CreateCartridges(
                                    gift.Id,
                                    new MongoId(pack.Round),
                                    Math.Min(left, pack.Max),
                                    position
                                );
                                if (position == 0)
                                    child.Location = null;
                                gifts.Add(child);
                            }
                        }
                    }
                    gifts.AddRange(extras);
                    if (req.Action == "stipend" && req.Choice == 20)
                        foreach (
                            string currency in new[]
                            {
                                "5696686a4bdc2da3298b456a",
                                "569668774bdc2da2298b4568",
                            }
                        )
                            gifts.Add(
                                new Item
                                {
                                    Id = new MongoId(),
                                    Template = new MongoId(currency),
                                    Upd = new Upd { StackObjectsCount = 1000 },
                                }
                            );
                    mail.SendSystemMessageToPlayer(
                        id,
                        $"Resonance of Tarkov S{1 + s.SeasonIndex % 4:00}",
                        gifts,
                        604800
                    );
                    msg = "已发至系统邮件";
                }
                if (item < 0 && extras.Count > 0)
                {
                    mail.SendSystemMessageToPlayer(
                        id,
                        "Resonance / Black Division",
                        extras,
                        604800
                    );
                    msg = "黑色军团箱已补发 / Black Division crates mailed";
                }
                if (grant)
                {
                    full.CustomisationUnlocks ??= new();
                    foreach (var u in unlocks)
                        full.CustomisationUnlocks.Add(
                            new CustomisationStorage
                            {
                                Id = new MongoId(u.Id),
                                Type = u.Type,
                                Source = "League",
                            }
                        );
                    msg += "  外观已解锁 / Cosmetics unlocked ×" + unlocks.Length;
                }
                s.Revision++;
                full.ExtensionData[key] = JsonSerializer.SerializeToElement(s);
                if (credit > 0)
                    await wallet.CreditAsync(id, credit);
                await saves.SaveProfileAsync(id);
                if (raid != null)
                {
                    rolls?.FinishRaid(id.ToString(), raid.Id);
                    Console.WriteLine(
                        $"[Resonance] Report saved {s.Raids.Count} kills={raid.Kills} infected={raid.Infected}"
                    );
                }
                if (grant && notifier != null)
                {
                    try
                    {
                        await notifier.SendMessageAsync(
                            id,
                            new SPTarkov.Server.Core.Models.Eft.Ws.WsNotificationEvent
                            {
                                EventIdentifier = new MongoId(),
                                EventType = SPTarkov
                                    .Server
                                    .Core
                                    .Models
                                    .Eft
                                    .Ws
                                    .NotificationEventType
                                    .CustomizationUpdateRequired,
                            }
                        );
                    }
                    catch (Exception ex)
                    {
                        Console.Error.WriteLine("[Resonance] Cosmetic refresh: " + ex.Message);
                    }
                }
                if (raid != null)
                {
                    await Settle(id, s, true);
                    return "{}";
                }
            }
            if (req.Action == "view" && s.TeamLog.Any(x => !x.Closed) && !activity.IsInRaid(id))
                await Settle(id, s, false);
            return Reply(id, s, day, msg);
        }
        finally
        {
            gate.Release();
        }
    }

    BazaarCatalog market;

    // Only standalone Fence listings count. A weapon attachment is not a separate offer.
    // Snapshot once so a trader restock cannot reshuffle a paid shelf during play.
    BazaarCatalog MarketStock => market ??= BuildMarket();

    BazaarCatalog BuildMarket()
    {
        var fenceStock = new HashSet<string>();
        if (fenceService != null)
        {
            var stock = fenceService.GetMainFenceAssort();
            if (stock?.Items != null)
                foreach (var row in stock.Items)
                    if (row.ParentId == "hideout")
                        fenceStock.Add(row.Template.ToString());
        }
        return new BazaarCatalog(good =>
        {
            if (!AvailableGood(good))
                return false;
            var item = tables.Items[new MongoId(good.Tpl)];
            return fenceStock.Contains(good.Tpl)
                || (
                    item.Properties.CanSellOnRagfair == true
                    && (ragfair == null || ragfair.IsItemValidRagfairItem(new(true, item)))
                );
        });
    }

    List<Item> GoodPreset(BazaarGood good) =>
        globals?.ItemPresets?.GetValueOrDefault(new MongoId(good.Preset))?.Items;

    bool AvailableGood(BazaarGood good)
    {
        if (
            tables?.Items == null
            || !tables.Items.TryGetValue(new MongoId(good.Tpl), out var template)
            || string.IsNullOrWhiteSpace(template?.Properties?.Prefab?.Path)
            || template.Properties.QuestItem == true
            || template.Properties.Unlootable == true
        )
            return false;
        if (good.Preset == "")
            return true;
        var tree = GoodPreset(good);
        if (
            json == null
            || tree == null
            || tree.Count == 0
            || tree[0].Template.ToString() != good.Tpl
        )
            return false;
        var seen = new HashSet<string>();
        foreach (var row in tree)
        {
            if (
                !tables.Items.ContainsKey(row.Template)
                || (
                    seen.Count == 0
                        ? !string.IsNullOrEmpty(row.ParentId)
                        : !seen.Contains(row.ParentId)
                )
                || !seen.Add(row.Id.ToString())
            )
                return false;
        }
        return true;
    }

    List<Item> ArmoryPreset(Armory.Kit kit)
    {
        var rows = globals?.ItemPresets?.GetValueOrDefault(new MongoId(kit.Preset))?.Items;
        return
            tables?.Items != null
            && json != null
            && ArmoryMail.Available(kit, rows, tables.Items.ContainsKey)
            ? rows
            : null;
    }

    string Reply(MongoId id, State s, int day, string msg)
    {
        var full = saves.GetProfile(id);
        var pmc = full.CharacterData.PmcData;
        var records = new List<State>();
        var board = new List<object>();
        foreach (var pair in saves.GetProfiles().ToArray())
        {
            if (pair.Value?.ExtensionData?.ContainsKey(key) != true)
                continue;
            if (!TryReadPeer(pair.Key, out var entry))
                continue;
            records.Add(entry);
            board.Add(
                new
                {
                    Name = pair.Value.CharacterData?.PmcData?.Info?.Nickname,
                    Rp = entry.Rp,
                    entry.Title,
                    entry.Level,
                    entry.Wins,
                    entry.Boss,
                }
            );
        }
        var shelf = MarketStock.Shelf(s, id.ToString(), prices);
        bool expanded = MarketStock.Goods.Count >= 6;
        var contributions = Totals(records);
        return JsonSerializer.Serialize(
            new
            {
                version = 17,
                seasonWeapons = Armory
                    .Weapons.Where(k => Armory.Active(k, s.SeasonIndex))
                    .ToDictionary(k => k.Preset, k => ArmoryPreset(k) != null ? k.Price : 0),
                armory = Armory.Kits.Select(k => ArmoryPreset(k) != null).ToArray(),
                cards = s.Offer(id.ToString()),
                pmcId = pmc.Id.ToString(),
                eventRefresh = new DateTimeOffset(
                    DateTime.SpecifyKind(
                        epoch.AddDays((Calendar31.EventWeek(Elapsed) + 1) * 7),
                        DateTimeKind.Unspecified
                    ),
                    TimeSpan.FromHours(8)
                ).ToUnixTimeSeconds(),
                seasonEvents = s.Global.Select(i =>
                {
                    var e = Calendar31.Pool[i];
                    return new
                    {
                        id = i,
                        e.zh,
                        e.en,
                        e.ru,
                        e.tier,
                    };
                }),
                canRefresh = expanded || s.CanRefresh(id.ToString(), prices),
                bazaar = expanded ? shelf.Take(3).ToArray() : shelf,
                shelf,
                marketFee = expanded ? BazaarCatalog.Fee : 15,
                rareLimit = BazaarCatalog.WeeklyLimit,
                goods = shelf
                    .Where((sku, i) => i % 3 == 0 && MarketStock.Goods.ContainsKey(sku))
                    .Select(sku => MarketStock.Goods[sku])
                    .ToArray(),
                operation = rolls?.AllowSelection == true,
                foxOperation = rolls?.AllowFoxSelection == true,
                foxAvailable = rolls?.FoxAvailable == true,
                uavAvailable = rolls?.AllowsUav == true,
                store21 = true,
                supply32 = Enumerable
                    .Range(168, 22)
                    .Select(i => new
                    {
                        id = i,
                        zh = Market.SupplyZh[i - 168],
                        en = Market.SupplyEn[i - 168],
                        ru = Market.SupplyRu[i - 168],
                        price = Market.SupplyPrices[i - 168],
                        units = i < 183 ? Market.Packs[i - 168] : 1,
                        parts = i is >= 183 and <= 186
                            ? Market.AidKits[i - 183]
                            : Array.Empty<int>(),
                        gate = Market.Gate(i),
                        cap = Market.Limit(i),
                    }),
                weeklyEnd = new DateTimeOffset(
                    DateTime.SpecifyKind(
                        epoch.AddDays(Elapsed - day + Math.Min(SeasonLimit, (s.Week + 1) * 7)),
                        DateTimeKind.Unspecified
                    ),
                    TimeSpan.FromHours(8)
                ).ToUnixTimeSeconds(),
                deals = Market.Deals(s.Week),
                economy = Economy.View(s, pmc),
                operatorName = pmc.Info?.Nickname,
                side = Convert.ToString(pmc.Info?.Side),
                campaign = new
                {
                    targets,
                    payout,
                    total = contributions,
                    completed = Cycle.Completed(contributions),
                    players = records.Count(x => x.Raids.Count > 0),
                    threshold = State.Threshold,
                },
                kord = Earned(pmc)
                    .Where(id =>
                        append != null
                        && Current?.SeasonalRewards?.Any(r => r.Id.ToString() == id) == true
                    ),
                cosmetics = Cosmetics
                    .Where(x =>
                        full.CustomisationUnlocks?.Any(v => v.Id.ToString() == x.Id) == true
                    )
                    .Select(x => x.Id),
                rules,
                modifiers = rules.Season == 2 ? S2.Rows : null,
                played = s.Raids.Count > 0,
                s,
                day,
                seasonLimit = schedule.Rotate ? schedule.Duration : 0,
                balance = wallet.GetBalance(id),
                board,
                msg,
                prices,
                rewards = Route.All.Select(v => new
                {
                    v.Label,
                    v.Kind,
                    v.TC,
                }),
                goals = State.Goals,
                bonus = State.Bonuses,
            }
        );
    }

    async Task Settle(MongoId user, State current, bool finishing)
    {
        var keys = current.TeamLog.Where(x => !x.Closed).Select(x => x.Group).ToHashSet();
        if (keys.Count == 0)
            return;
        var players = new Dictionary<MongoId, State> { { user, current } };
        foreach (var p in saves.GetProfiles().ToArray())
        {
            if (p.Key.Equals(user) || p.Value?.ExtensionData?.ContainsKey(key) != true)
                continue;
            if (!TryReadPeer(p.Key, out var other))
                continue;
            if (other.TeamLog.Any(x => keys.Contains(x.Group)))
                players[p.Key] = other;
        }
        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        foreach (var pair in players)
        {
            var id = pair.Key;
            var st = pair.Value;
            if (!id.Equals(user) && (!finishing || activity.IsInRaid(id)))
                continue;
            int pay = 0;
            bool changed = false;
            foreach (var mine in st.TeamLog.Where(x => !x.Closed && keys.Contains(x.Group)))
            {
                var group = players
                    .Values.SelectMany(x => x.TeamLog)
                    .Where(x => x.Group == mine.Group)
                    .ToArray();
                foreach (var peer in players)
                {
                    if (peer.Key.Equals(id))
                        continue;
                    var other = peer.Value.TeamLog.FirstOrDefault(x => x.Group == mine.Group);
                    if (other != null)
                        changed |= st.Pair34(
                            mine,
                            other,
                            peer.Key.ToString(),
                            saves.GetProfile(peer.Key).CharacterData?.PmcData?.Info?.Nickname
                        );
                }
                var before = st.Report;
                var award = Coop.Evaluate(st, mine, group, now);
                int cash = award.Tc + award.Promotion + award.Wage;
                pay += cash;
                if (award.Box >= 0)
                {
                    var gifts = new[] { award.Box, award.SecondBox }
                        .Where(code => code >= 0)
                        .Select(code => new Item
                        {
                            Id = new MongoId(),
                            Template = new MongoId(Catalog.Templates[code]),
                            Upd = new Upd { StackObjectsCount = 1 },
                        })
                        .ToList();
                    mail.SendSystemMessageToPlayer(
                        id,
                        "Resonance / 后勤补给 · Logistics",
                        gifts,
                        604800
                    );
                }
                if (cash + award.Xp + award.Rp > 0 || award.Box >= 0)
                {
                    st.TeamVersion++;
                    st.TeamNotice =
                        $"TEAM   +{cash} TC   +{award.Xp} XP   +{award.Rp} RP"
                        + (
                            award.SecondBox >= 0 ? "   +2 BOX"
                            : award.Box >= 0 ? "   +1 BOX"
                            : ""
                        );
                    if (mine.Group == st.LatestGroup)
                        st.Summary += "\n" + st.TeamNotice;
                    changed = true;
                }
                changed |= before != st.Report || mine.Closed;
            }
            if (!changed)
                continue;
            st.Revision++;
            saves.GetProfile(id).ExtensionData[key] = JsonSerializer.SerializeToElement(st);
            if (pay > 0)
                await wallet.CreditAsync(id, pay);
            await saves.SaveProfileAsync(id);
        }
    }

    static string Error(string error) => JsonSerializer.Serialize(new { error });
}
