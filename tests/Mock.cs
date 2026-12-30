using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Echo;
using HarmonyLib;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Profile;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Services.Commerce;
using SPTarkov.Server.Core.Services.Profile;

static class Mock
{
    static bool kitMailFailure;
    static int messages;
    static string[] sent20;

    static bool Save(ref Task<long> __result)
    {
        __result = Task.FromResult(1L);
        return false;
    }

    static bool No()
    {
        return false;
    }

    static bool Notify(ref Task __result)
    {
        __result = Task.CompletedTask;
        return false;
    }

    static string rootTpl;
    static int stack,
        boxes;
    static int lootLetters,
        lootUnits;

    static bool Mail(
        string __1,
        System.Collections.Generic.List<SPTarkov.Server.Core.Models.Eft.Common.Tables.Item> __2
    )
    {
        if (kitMailFailure)
            throw new InvalidOperationException("test mail failure");
        if (
            __2.Any(x => x.SlotId != null && !__2.Any(y => y.Id.Equals(x.ParentId)))
            || __2.Select(x => x.Id).Distinct().Count() != __2.Count
        )
            throw new Exception("attachment tree");
        if (__1.Contains("Infected loot"))
        {
            lootLetters++;
            lootUnits += __2.Count;
            return false;
        }
        if (
            __2[0].Upd?.StackObjectsCount == 150000
            && __2.Count(x =>
                (
                    x.Template.ToString() == "5696686a4bdc2da3298b456a"
                    || x.Template.ToString() == "569668774bdc2da2298b4568"
                )
                && x.Upd?.StackObjectsCount == 1000
            ) != 2
        )
            throw new Exception("stipend currencies");
        sent20 = __2.Select(x => x.Template.ToString()).ToArray();
        rootTpl = __2[0].Template.ToString();
        var ammo = __2.Where(v => v.SlotId == "cartridges").ToArray();
        boxes = __2.Count - ammo.Length;
        if (ammo.Any(v => !__2.Any(p => p.Id.Equals(v.ParentId))))
            throw new Exception("parent");
        stack =
            ammo.Length == 0
                ? Convert.ToInt32(__2[0].Upd.StackObjectsCount)
                : ammo.Sum(v => Convert.ToInt32(v.Upd.StackObjectsCount));
        messages++;
        return false;
    }

    static T Empty<T>() =>
        (T)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(T));

    public static void Run()
    {
        var h = new Harmony("echo.test");
        void Patch(Type t, string n, string patch) =>
            h.Patch(AccessTools.Method(t, n), prefix: new HarmonyMethod(typeof(Mock), patch));
        Patch(typeof(SaveServer), "SaveProfileAsync", "Save");
        Patch(typeof(ProfileActivityService), "IsInRaid", "No");
        Patch(typeof(MailSendService), "SendSystemMessageToPlayer", "Mail");
        Patch(typeof(TarcoinStoreService), "NotifyAsync", "Notify");
        var saves = new SaveServer(null, null, null, null, null, null, null, null);
        var id = new MongoId();
        var profile = new SptProfile
        {
            CharacterData = new()
            {
                PmcData = new()
                {
                    Info = new() { Nickname = "A" },
                    TarCoinBalance = 700,
                },
            },
        };
        var profiles =
            (ConcurrentDictionary<MongoId, SptProfile>)
                AccessTools.Field(typeof(SaveServer), "profiles").GetValue(saves);
        profiles[id] = profile;
        var wallet = new TarcoinStoreService(null, saves, null, null, null, null, null, null, null);
        var engine = new Engine(
            Empty<ProfileActivityService>(),
            saves,
            wallet,
            Empty<MailSendService>(),
            Empty<SPTarkov.Server.Core.Helpers.Items.ItemHelper>(),
            null,
            null,
            null,
            null,
            null
        );
        var loaded = AccessTools.Field(typeof(Engine), "active");
        var original = loaded.GetValue(null);
        var sessions = new RaidEvents(
            new EventOdds
            {
                DoubleXpPercent = 100,
                SkillXpSharePercent = 0,
                InfectionPercent = 0,
            },
            null
        );
        AccessTools.Field(typeof(Engine), "rolls").SetValue(engine, sessions);
        loaded.SetValue(null, engine);
        var field31 = AccessTools.Field(typeof(Engine), "calendarFile");
        var cal31 = (System.Collections.Generic.List<int[]>)
            AccessTools.Field(typeof(Engine), "calendar").GetValue(engine);
        field31.SetValue(engine, "test-no-write");
        cal31.Add([15, 0, 6]);
        try
        {
            var recipe31 = new MongoId();
            var req31 =
                new SPTarkov.Server.Core.Models.Eft.Hideout.HideoutSingleProductionStartRequestData
                {
                    RecipeId = recipe31,
                };
            foreach (int raw in new[] { 3600, 1200 })
            {
                var owner31 = new SPTarkov.Server.Core.Models.Eft.Common.PmcData
                {
                    Hideout = new() { Production = new() },
                };
                object[] args31 = [owner31, req31, null];
                var begin31 = AccessTools.Method(typeof(Engine), "BeforeCraft");
                var end31 = AccessTools.Method(typeof(Engine), "AfterCraft");
                begin31.Invoke(null, args31);
                owner31.Hideout.Production[recipe31] = new() { ProductionTime = raw };
                end31.Invoke(null, args31);
                begin31.Invoke(null, args31);
                end31.Invoke(null, args31);
                if (owner31.Hideout.Production[recipe31].ProductionTime != raw / 4)
                    throw new Exception("craft applied twice");
            }
            Console.WriteLine("Two PMC crafting and unchanged queue passed");
        }
        finally
        {
            cal31.Clear();
            field31.SetValue(engine, null);
        }
        try
        {
            string uid = id.ToString();
            JsonElement Query(string action) =>
                JsonSerializer.Deserialize<JsonElement>(
                    Engine
                        .RouteRequest(
                            id,
                            new Input
                            {
                                Action = action,
                                Host = uid,
                                Room = "ABC123",
                            }
                        )
                        .GetAwaiter()
                        .GetResult()
                );
            Query("lobby");
            sessions.Start(
                uid,
                uid,
                new() { Location = "sandbox", PlayerSide = "Pmc" },
                new()
                {
                    ServerId = "sandbox.pmc",
                    LocationLoot = new SPTarkov.Server.Core.Utils.JsonUtil([
                        new SPTarkov.Server.Core.Utils.Json.SptJsonConverterRegistrator(),
                    ]).DeserializeFromFile<SPTarkov.Server.Core.Models.Eft.Common.LocationBase>(
                        System.Environment.GetEnvironmentVariable("ROT_RUNTIME")
                            + @"/SPT_Data/database/locations/sandbox/base.json"
                    ),
                },
                true
            );
            var response = Query("event");
            if (
                response.GetProperty("kind").GetInt32() != 2
                || !response.GetProperty("s").TryGetProperty("Perks", out _)
            )
                throw new Exception("event response");
            Console.WriteLine("Ground Zero lobby -> raid -> event with profile passed");
        }
        finally
        {
            loaded.SetValue(null, original);
        }
        string Call(Input req) => engine.Handle(id, req).GetAwaiter().GetResult();
        {
            var parserKit = new SPTarkov.Server.Core.Utils.JsonUtil([
                new SPTarkov.Server.Core.Utils.Json.SptJsonConverterRegistrator(),
            ]);
            var kitDir = Environment.GetEnvironmentVariable("ROT_RUNTIME") + "/SPT_Data/database/";
            using var kitDoc = JsonDocument.Parse(
                System.IO.File.ReadAllText(kitDir + "globals.json")
            );
            using var itemDoc = JsonDocument.Parse(
                System.IO.File.ReadAllText(kitDir + "templates/items.json")
            );
            var kitTable = Empty<SPTarkov.Server.Core.Models.Spt.Tables.TemplateTable>();
            var kitGlobals = Empty<SPTarkov.Server.Core.Models.Spt.Tables.GlobalTable>();
            var templatesKit = new System.Collections.Generic.Dictionary<
                MongoId,
                SPTarkov.Server.Core.Models.Eft.Common.Tables.TemplateItem
            >();
            var allKit = new System.Collections.Generic.Dictionary<
                MongoId,
                SPTarkov.Server.Core.Models.Spt.Tables.Preset
            >();
            kitTable.GetType().GetProperty("Items").SetValue(kitTable, templatesKit);
            kitGlobals.GetType().GetProperty("ItemPresets").SetValue(kitGlobals, allKit);
            if (Armory.Weapons.Select(k => k.Sku).Distinct().Count() != Armory.Weapons.Length)
                throw new Exception("duplicate SKU");
            foreach (var kit in Armory.Kits.Concat(Armory.Weapons))
            {
                var pKit = parserKit.Deserialize<SPTarkov.Server.Core.Models.Spt.Tables.Preset>(
                    kitDoc
                        .RootElement.GetProperty("ItemPresets")
                        .GetProperty(kit.Preset)
                        .GetRawText()
                );
                allKit.Add(pKit.Id, pKit);
                foreach (var node in pKit.Items)
                {
                    itemDoc.RootElement.GetProperty(node.Template.ToString());
                    templatesKit[node.Template] =
                        Empty<SPTarkov.Server.Core.Models.Eft.Common.Tables.TemplateItem>();
                }
                var frozen = parserKit.Serialize(pKit.Items, false);
                var kitCopy = ArmoryMail.Create(kit, pKit.Items, parserKit);
                int spareCount = kit.SeasonNumber == 0 ? 2 : 0;
                if (
                    kitCopy.Count != kit.Parts + spareCount
                    || kitCopy.Count(v => string.IsNullOrEmpty(v.ParentId)) != 1 + spareCount
                    || kitCopy.Count(v => v.Template.ToString() == kit.Mag) != 1 + spareCount
                    || kitCopy.Any(v => pKit.Items.Any(o => o.Id == v.Id))
                    || kitCopy[0].Upd?.Repairable?.Durability != 100
                    || parserKit.Serialize(pKit.Items, false) != frozen
                    || !ArmoryMail.Available(
                        kit,
                        kitCopy.Take(kit.Parts).ToList(),
                        templatesKit.ContainsKey
                    )
                )
                    throw new Exception("kit clone " + kit.Gun);
            }
            var storeKit = new Engine(
                Empty<ProfileActivityService>(),
                saves,
                wallet,
                Empty<MailSendService>(),
                Empty<SPTarkov.Server.Core.Helpers.Items.ItemHelper>(),
                kitTable,
                null,
                parserKit,
                null,
                kitGlobals
            );
            AccessTools.Field(typeof(Engine), "rolls").SetValue(storeKit, sessions);
            var kitState = new State { Xp = 100000 };
            kitState.Roll(0);
            profile.ExtensionData["echoSeason01"] = JsonSerializer.SerializeToElement(kitState);
            int oldMessages = messages,
                kitOldBalance = wallet.GetBalance(id);
            string BuyKit(int sku, int revision) =>
                storeKit
                    .Handle(
                        id,
                        new()
                        {
                            Action = "armory",
                            Choice = sku,
                            Revision = revision,
                            Level = 0,
                            Track = 0,
                        }
                    )
                    .GetAwaiter()
                    .GetResult();
            profile.CharacterData.PmcData.TarCoinBalance = 219;
            if (
                !BuyKit(0, 0).Contains("error")
                || wallet.GetBalance(id) != 219
                || messages != oldMessages
            )
                throw new Exception("kit insufficient");
            profile.CharacterData.PmcData.TarCoinBalance = 1000;
            var magId = new MongoId(Armory.Kits[0].Mag);
            var savedMag = templatesKit[magId];
            templatesKit.Remove(magId);
            if (
                !BuyKit(0, 0).Contains("error")
                || wallet.GetBalance(id) != 1000
                || messages != oldMessages
            )
                throw new Exception("missing mag");
            templatesKit[magId] = savedMag;
            kitMailFailure = true;
            try
            {
                if (
                    !BuyKit(0, 0).Contains("refunded")
                    || wallet.GetBalance(id) != 1000
                    || messages != oldMessages
                )
                    throw new Exception("kit refund");
            }
            finally
            {
                kitMailFailure = false;
            }
            for (int k = 0; k < 3; k++)
            {
                var kit = Armory.Kits[k];
                int money = wallet.GetBalance(id);
                var replyKit = BuyKit(k, k);
                if (
                    replyKit.Contains("error")
                    || !BuyKit(k, k + 1).Contains("error")
                    || !BuyKit(k, k).Contains("error")
                    || messages != oldMessages + k + 1
                    || wallet.GetBalance(id) != money - kit.Price
                    || rootTpl != kit.Gun
                    || sent20.Count(x => x == kit.Mag) != 3
                )
                    throw new Exception(
                        "armory redemption "
                            + k
                            + " "
                            + replyKit.Substring(0, Math.Min(130, replyKit.Length))
                    );
            }
            string BuyWeapon(int sku, int revision, int season = 0, int week = 0) =>
                storeKit
                    .Handle(
                        id,
                        new()
                        {
                            Action = "seasonGun",
                            Choice = sku,
                            Revision = revision,
                            Level = season,
                            Track = week,
                        }
                    )
                    .GetAwaiter()
                    .GetResult();
            if (!BuyWeapon(101, 3, 1).Contains("error") || !BuyWeapon(-1, 3).Contains("error"))
                throw new Exception("season weapon request");
            int weaponRev = 3;
            profile.CharacterData.PmcData.TarCoinBalance =
                2 * Armory.Weapons.Where(k => Armory.Active(k, 0)).Sum(k => k.Price);
            var s2TestGun = new Armory.Kit("test", "gun", "mag", 2, 0, 100, false, 201, 2);
            var secondSeason = new State { SeasonIndex = 1 };
            secondSeason.Roll(0);
            if (
                ArmoryMail.CanBuy(kitState, s2TestGun, 0, 0, 0)
                || !ArmoryMail.CanBuy(secondSeason, s2TestGun, 1, 0, 0)
                || !Armory.Active(s2TestGun, 4)
            )
                throw new Exception("weapon debut season");
            foreach (var kit in Armory.Weapons.Where(k => Armory.Active(k, 0)))
            {
                int money = wallet.GetBalance(id);
                var seasonMag = new MongoId(kit.Mag);
                var fitted = templatesKit[seasonMag];
                templatesKit.Remove(seasonMag);
                if (
                    !BuyWeapon(kit.Sku, weaponRev).Contains("error")
                    || wallet.GetBalance(id) != money
                    || messages != oldMessages + weaponRev
                )
                    throw new Exception("incomplete season preset charged");
                templatesKit[seasonMag] = fitted;
                if (!ArmoryMail.CanBuy(secondSeason, kit, 1, 0, 0))
                    throw new Exception("S1 gun missing in S2");
                var responseGun = BuyWeapon(kit.Sku, weaponRev++);
                if (
                    responseGun.Contains("error")
                    || !BuyWeapon(kit.Sku, weaponRev).Contains("error")
                    || messages != oldMessages + weaponRev
                    || wallet.GetBalance(id) != money - kit.Price
                    || rootTpl != kit.Gun
                    || sent20.Length != kit.Parts
                    || sent20.Count(x => x == kit.Mag) != 1
                    || JsonDocument
                        .Parse(responseGun)
                        .RootElement.GetProperty("seasonWeapons")
                        .GetProperty(kit.Preset)
                        .GetInt32() != kit.Price
                    || !Armory.Active(kit, 4)
                    || Armory.PreviewKit(
                        Armory.WeaponPreview + 2 * Array.IndexOf(Armory.Weapons, kit)
                    ) != kit
                )
                    throw new Exception(
                        "season weapon "
                            + kit.Sku
                            + " "
                            + responseGun.Substring(0, Math.Min(130, responseGun.Length))
                    );
            }
            var afterKit = JsonSerializer.Deserialize<State>(
                profile.ExtensionData["echoSeason01"].ToString()
            );
            afterKit.Roll(7);
            foreach (var gun in Armory.Weapons.Where(k => Armory.Active(k, 0)))
            {
                if (
                    !ArmoryMail.CanBuy(afterKit, gun, 0, 1, 7)
                    || ArmoryMail.CanBuy(afterKit, gun, 0, 0, 7)
                )
                    throw new Exception("weekly reset of season weapon");
                afterKit.Receipts.Add(gun.Ticket(0, 1));
                if (ArmoryMail.CanBuy(afterKit, gun, 0, 1, 7))
                    throw new Exception("second weekly purchase");
            }
            if (
                !ArmoryMail.CanBuy(afterKit, 0, 0, 1, 7)
                || !ArmoryMail.CanBuy(afterKit, 1, 0, 1, 7)
                || !ArmoryMail.CanBuy(afterKit, 2, 0, 1, 7)
                || ArmoryMail.CanBuy(afterKit, 2, 0, 0, 7)
                || ArmoryMail.CanBuy(afterKit, 2, 1, 1, 7)
                || ArmoryMail.CanBuy(afterKit, 3, 0, 1, 7)
            )
                throw new Exception("armory limits");
            afterKit.Xp = 29000;
            if (ArmoryMail.CanBuy(afterKit, 0, 0, 1, 7) || ArmoryMail.CanBuy(afterKit, 1, 0, 1, 7))
                throw new Exception("level gate");
            var clockField = AccessTools.Field(typeof(Engine), "epoch");
            var originalEpoch = (DateTime)clockField.GetValue(null);
            try
            {
                clockField.SetValue(null, DateTime.UtcNow.AddHours(8).Date.AddDays(-7));
                var weeklyRev = weaponRev;
                profile.CharacterData.PmcData.TarCoinBalance = 3000;
                for (int k = 0; k < Armory.Kits.Length; k++)
                {
                    var arena = Armory.Kits[k];
                    int beforeWeek = wallet.GetBalance(id);
                    string WeekTwoKit() =>
                        storeKit
                            .Handle(
                                id,
                                new()
                                {
                                    Action = "armory",
                                    Choice = k,
                                    Revision = weeklyRev,
                                    Level = 0,
                                    Track = 1,
                                }
                            )
                            .GetAwaiter()
                            .GetResult();
                    if (!BuyKit(k, weeklyRev).Contains("error") || WeekTwoKit().Contains("error"))
                        throw new Exception("week two kit " + k);
                    weeklyRev++;
                    if (
                        !WeekTwoKit().Contains("error")
                        || wallet.GetBalance(id) != beforeWeek - arena.Price
                        || messages != oldMessages + weeklyRev
                        || rootTpl != arena.Gun
                        || sent20.Count(x => x == arena.Mag) != 3
                    )
                        throw new Exception("weekly kit limit " + k);
                }
                foreach (var gun in Armory.Weapons.Where(k => Armory.Active(k, 0)))
                {
                    int beforeWeek = wallet.GetBalance(id);
                    if (
                        !BuyWeapon(gun.Sku, weeklyRev).Contains("error")
                        || BuyWeapon(gun.Sku, weeklyRev++, week: 1).Contains("error")
                        || !BuyWeapon(gun.Sku, weeklyRev, week: 1).Contains("error")
                        || wallet.GetBalance(id) != beforeWeek - gun.Price
                        || messages != oldMessages + weeklyRev
                        || rootTpl != gun.Gun
                    )
                        throw new Exception("week two redemption " + gun.Sku);
                }
            }
            finally
            {
                clockField.SetValue(null, originalEpoch);
            }
            foreach (var item in itemDoc.RootElement.EnumerateObject())
                templatesKit[new MongoId(item.Name)] =
                    Empty<SPTarkov.Server.Core.Models.Eft.Common.Tables.TemplateItem>();
            var catalog = new BazaarCatalog(_ => true);
            foreach (var good in catalog.Goods.Values)
            {
                var rawItem = itemDoc.RootElement.GetProperty(good.Tpl);
                templatesKit[new MongoId(good.Tpl)] =
                    parserKit.Deserialize<SPTarkov.Server.Core.Models.Eft.Common.Tables.TemplateItem>(
                        rawItem.GetRawText()
                    );
                var props = rawItem.GetProperty("_props");
                if (
                    string.IsNullOrWhiteSpace(
                        props.GetProperty("Prefab").GetProperty("path").GetString()
                    )
                    || good.Tpl == "5943d9c186f7745a13413ac9"
                    || good.En.Contains("Shrapnel", StringComparison.OrdinalIgnoreCase)
                    || good.Tc <= 0
                    || good.Qty < 1
                    || good.Qty > props.GetProperty("StackMaxSize").GetInt32()
                )
                    throw new Exception("market quantity " + good.Tpl);
                if (good.Preset == "")
                    continue;
                var preset = parserKit.Deserialize<SPTarkov.Server.Core.Models.Spt.Tables.Preset>(
                    kitDoc
                        .RootElement.GetProperty("ItemPresets")
                        .GetProperty(good.Preset)
                        .GetRawText()
                );
                allKit[preset.Id] = preset;
            }
            AccessTools.Field(typeof(Engine), "market").SetValue(storeKit, null);
            var player = new State { Peak = 6, Xp = 100000 };
            player.Roll((int)AccessTools.Property(typeof(Engine), "Day").GetValue(null));
            profile.ExtensionData["echoSeason01"] = JsonSerializer.SerializeToElement(player);
            profile.CharacterData.PmcData.TarCoinBalance = 1000;
            string Order(int sku, int roll, int revision) =>
                storeKit
                    .Handle(
                        id,
                        new()
                        {
                            Action = "bazaar",
                            Track = earlyDay(),
                            Level = roll,
                            Choice = sku,
                            Revision = revision,
                        }
                    )
                    .GetAwaiter()
                    .GetResult();
            var stockSnapshot = JsonSerializer.Deserialize<JsonElement>(Order(-2, 0, 0));
            if (stockSnapshot.TryGetProperty("error", out var failureMarket))
                throw new Exception(failureMarket.ToString());
            var activeStock = (BazaarCatalog)
                AccessTools.Field(typeof(Engine), "market").GetValue(storeKit);
            if (
                activeStock.Goods.Count == 0
                || activeStock.Goods.Values.Any(g =>
                    templatesKit[new MongoId(g.Tpl)].Properties.CanSellOnRagfair != true
                )
            )
                throw new Exception("Non-flea stock without a Fence listing");
            if (!Order(0, 1, 1).Contains("error"))
                throw new Exception("Unknown market order");
            var shelf = stockSnapshot.GetProperty("shelf");
            var ammoSku = shelf[3].GetInt32();
            var ammoGood = catalog.Goods[ammoSku];
            int balanceBefore = wallet.GetBalance(id);
            if (
                ammoGood.Group != 1
                || catalog.Goods[shelf[6].GetInt32()].Group != 1
                || balanceBefore != 1000
                || shelf.GetArrayLength() != 18
            )
                throw new Exception("market preference");
            kitMailFailure = true;
            try
            {
                if (!Order(ammoSku, 1, 1).Contains("refunded") || wallet.GetBalance(id) != 1000)
                    throw new Exception("market refund");
            }
            finally
            {
                kitMailFailure = false;
            }
            var purchased = JsonSerializer.Deserialize<JsonElement>(Order(ammoSku, 1, 1));
            if (
                purchased.GetProperty("shelf").GetRawText() != shelf.GetRawText()
                || wallet.GetBalance(id) != 1000 - shelf[5].GetInt32()
                || rootTpl != ammoGood.Tpl
                || stack != ammoGood.Qty
                || !Order(ammoSku, 1, 2).Contains("error")
                || !Order(-3, 0, 2).Contains("error")
                || !Order(-6, 1, 2).Contains("error")
            )
                throw new Exception("market delivery or stale order");
            var next = JsonSerializer
                .Deserialize<JsonElement>(Order(-3, 1, 2))
                .GetProperty("shelf");
            if (
                wallet.GetBalance(id) != 995 - shelf[5].GetInt32()
                || catalog.Goods[next[3].GetInt32()].Group != 2
            )
                throw new Exception("market paid refresh");
            Console.WriteLine("Bazaar: real templates, group, mail, refund, stock and cost passed");
            profile.CharacterData.PmcData.TarCoinBalance = kitOldBalance;
            messages = oldMessages;
            Console.WriteLine(
                "Armory: arena + "
                    + (weaponRev - 3)
                    + " season weapons, presets, mail, balances, missing parts, duplicate, level and rollover passed"
            );
        }

        var state = new State { Xp = 22000 };
        state.Roll(0);
        state.Specialization = 3;
        profile.ExtensionData["echoSeason01"] = JsonSerializer.SerializeToElement(state);
        var roleOnly = JsonSerializer.Deserialize<JsonElement>(
            Call(new() { Action = "raidLoadout" })
        );
        if (
            roleOnly.GetProperty("s").GetProperty("Specialization").GetInt32() != 3
            || roleOnly.TryGetProperty("kind", out _)
        )
            throw new Exception("independent PMC loadout");
        state.Specialization = 0;
        profile.ExtensionData["echoSeason01"] = JsonSerializer.SerializeToElement(state);
        if (
            !Call(
                    new()
                    {
                        Action = "claim",
                        Level = 2,
                        Track = 1,
                    }
                )
                .Contains("error")
        )
            throw new Exception("elite lock");
        if (
            !Call(new() { Action = "buy", Choice = 23 }).Contains("error")
            || messages != 0
            || wallet.GetBalance(id) != 700
        )
            throw new Exception("doc lock");
        Call(new() { Action = "elite" });
        if (wallet.GetBalance(id) != 200)
            throw new Exception("payment");
        Call(
            new()
            {
                Action = "claim",
                Level = 2,
                Track = 1,
                Revision = 1,
            }
        );
        Call(
            new()
            {
                Action = "claim",
                Level = 2,
                Track = 1,
                Revision = 2,
            }
        );
        if (messages != 1)
            throw new Exception("back claim");
        Call(
            new()
            {
                Action = "buy",
                Choice = 2,
                Revision = 2,
            }
        );
        Call(
            new()
            {
                Action = "buy",
                Choice = 2,
                Revision = 3,
            }
        );
        if (wallet.GetBalance(id) != 170 || messages != 2)
            throw new Exception("limit");
        Call(
            new()
            {
                Action = "perks",
                Picks = [1, 4],
                Revision = 3,
            }
        );
        if (profile.CharacterData.PmcData.SeasonalPerks?.Count != 2)
            throw new Exception("perks");
        var rules = (PerkRules)AccessTools.Field(typeof(Engine), "rules").GetValue(engine);
        var snapshot = profile.ExtensionData["echoSeason01"];
        rules.Season = 2;
        {
            var peer314 = new MongoId();
            var other314 = new SptProfile
            {
                CharacterData = new() { PmcData = new() { Info = new() { Nickname = "B" } } },
                ExtensionData = new(),
            };
            profiles[peer314] = other314;
            loaded.SetValue(null, engine);
            var money314 = new MongoId("5449016a4bdc2d6f028b456f");
            var merch314 = new MongoId("54cb57776803fa99248b456e");
            var source314 = new SPTarkov.Server.Core.Models.Eft.Common.Tables.TraderAssort
            {
                BarterScheme = new()
                {
                    [money314] =
                    [
                        [new() { Template = money314, Count = 100 }],
                    ],
                },
            };
            double? Quote314(MongoId actor)
            {
                object[] args = [actor, merch314, source314];
                AccessTools.Method(typeof(Engine), "QuoteTrader").Invoke(null, args);
                return ((SPTarkov.Server.Core.Models.Eft.Common.Tables.TraderAssort)args[2])
                    .BarterScheme[money314][0][0]
                    .Count;
            }
            try
            {
                profile.ExtensionData["echoSeason01"] = JsonSerializer.SerializeToElement(
                    new State { PerkMode = 2, Perks = [14] }
                );
                other314.ExtensionData["echoSeason01"] = JsonSerializer.SerializeToElement(
                    new State { PerkMode = 2, Perks = [23] }
                );
                if (Quote314(id) != 150 || Quote314(peer314) != 95 || Quote314(id) != 150)
                    throw new Exception("player price isolation");
                profile.ExtensionData["echoSeason01"] = JsonSerializer.SerializeToElement(
                    new State { PerkMode = 2 }
                );
                if (Quote314(id) != 100 || Quote314(peer314) != 95)
                    throw new Exception("price restore");
                Console.WriteLine("Two PMC price hook and removal passed");
            }
            finally
            {
                profile.ExtensionData["echoSeason01"] = snapshot;
                loaded.SetValue(null, original);
                profiles.TryRemove(peer314, out _);
            }
        }
        var view = JsonSerializer.Deserialize<JsonElement>(Call(new() { Action = "view" }));
        {
            int size = view.GetProperty("prices").GetArrayLength();
            string valid = view.GetRawText();
            MenuSync.Parse(valid, size);
            MenuSync.Parse(JsonSerializer.Serialize(valid), size);
            var badId = new MongoId();
            var badProfile = new SptProfile
            {
                CharacterData = new() { PmcData = new() { Info = new() { Nickname = "broken" } } },
                ExtensionData = new(),
            };
            profiles[badId] = badProfile;
            try
            {
                foreach (
                    string broken in new[]
                    {
                        "null",
                        "42",
                        "{\"Raids\":null}",
                        "{\"BoostedActivity\":[]}",
                    }
                )
                {
                    badProfile.ExtensionData["echoSeason01"] =
                        JsonSerializer.Deserialize<JsonElement>(broken);
                    MenuSync.Parse(Call(new() { Action = "view" }), size).GetProperty("s");
                    string before = profile.ExtensionData["echoSeason01"].ToString();
                    var money = wallet.GetBalance(id);
                    int sent = messages;
                    MenuSync.Parse(Call(new() { Action = "snapshot" }), size).GetProperty("s");
                    if (
                        before != profile.ExtensionData["echoSeason01"].ToString()
                        || money != wallet.GetBalance(id)
                        || sent != messages
                    )
                        throw new Exception("snapshot mutated state");
                }
                var savedProfile = profile.ExtensionData["echoSeason01"];
                try
                {
                    profile.ExtensionData["echoSeason01"] = JsonSerializer.Deserialize<JsonElement>(
                        "{\"Raids\":null}"
                    );
                    var rejected = JsonSerializer.Deserialize<JsonElement>(
                        Call(new() { Action = "view" })
                    );
                    if (
                        !rejected.TryGetProperty("error", out _)
                        || profile.ExtensionData["echoSeason01"].ToString() != "{\"Raids\":null}"
                    )
                        throw new Exception("corrupt profile overwritten");
                }
                finally
                {
                    profile.ExtensionData["echoSeason01"] = savedProfile;
                }
            }
            finally
            {
                profiles.TryRemove(badId, out _);
            }
            var actions = new System.Collections.Generic.List<string>();
            System.Threading.Tasks.Task<string> Retry(string name)
            {
                actions.Add(name);
                return System.Threading.Tasks.Task.FromResult(
                    actions.Count == 1 ? ""
                    : actions.Count == 2 ? "{"
                    : valid
                );
            }
            MenuSync.Fetch("view", Retry, size, 0).GetAwaiter().GetResult().GetProperty("s");
            if (string.Join(",", actions) != "view,snapshot,snapshot")
                throw new Exception("retry mode");
            foreach (string op in new[] { "claim", "buy", "loadout", "elite", "view" })
            {
                actions.Clear();
                try
                {
                    MenuSync
                        .Fetch(
                            op,
                            a =>
                            {
                                actions.Add(a);
                                return new System.Threading.Tasks.TaskCompletionSource<string>().Task;
                            },
                            size,
                            0,
                            1
                        )
                        .GetAwaiter()
                        .GetResult();
                    throw new Exception("timeout missing");
                }
                catch (TimeoutException) { }
                if (actions.Count != (op == "view" ? 3 : 1))
                    throw new Exception("replayed operation");
            }
            actions.Clear();
            var denial = MenuSync
                .Fetch(
                    "view",
                    a =>
                    {
                        actions.Add(a);
                        return System.Threading.Tasks.Task.FromResult("{\"error\":\"denied\"}");
                    },
                    size,
                    0
                )
                .GetAwaiter()
                .GetResult();
            if (actions.Count != 1 || denial.GetProperty("error").GetString() != "denied")
                throw new Exception("server error retried");
            try
            {
                MenuSync.Parse(valid, size + 1);
                throw new Exception("protocol");
            }
            catch (MenuSync.Fault e) when (e.Step == "protocol") { }
            Console.WriteLine(
                "Menu sync: damaged peers, read-only snapshot, transient retries, timeout, no write replay passed"
            );
        }
        if (
            view.GetProperty("modifiers").GetArrayLength() != 57
            || profile.CharacterData.PmcData.SeasonalPerks.Count != 0
        )
            throw new Exception("S2 migration");
        System.IO.File.WriteAllText(
            "artifacts/sample13.json",
            view.GetProperty("modifiers").GetRawText()
        );
        if (
            !Call(
                    new()
                    {
                        Action = "perks",
                        Picks = [43],
                        Revision = 5,
                    }
                )
                .Contains("error")
        )
            throw new Exception("disabled");
        profile.CharacterData.PmcData.Skills = new()
        {
            Common =
            [
                new() { Id = SPTarkov.Server.Core.Models.Enums.SkillTypes.Crafting, Progress = 55 },
            ],
        };
        Call(
            new()
            {
                Action = "perks",
                Picks = [35, 36],
                Revision = 5,
            }
        );
        if (profile.CharacterData.PmcData.Skills.Common.Single().Progress != 4000)
            throw new Exception("S2 crafting preset");
        if (profile.CharacterData.PmcData.SeasonalPerks.Single().ToString() != S2.Id(36))
            throw new Exception("S2 selection");
        var list314 = profile.CharacterData.PmcData.SeasonalPerks;
        var foreign314 = new MongoId();
        list314.Clear();
        list314.Add(foreign314);
        list314.Add(new MongoId(S2.Id(5)));
        Call(new() { Action = "view" });
        list314.Add(new MongoId(S2.Id(36)));
        Call(new() { Action = "view" });
        if (
            list314.Count != 2
            || !list314.Contains(foreign314)
            || !list314.Contains(new MongoId(S2.Id(36)))
        )
            throw new Exception("native perk reconciliation");
        list314.Remove(foreign314);
        Console.WriteLine("Missing, duplicate, stale and unrelated perk IDs passed");
        rules.Season = 1;
        Call(new() { Action = "view" });
        if (profile.CharacterData.PmcData.Skills.Common.Single().Progress != 55)
            throw new Exception("S1 crafting restore");
        if (profile.CharacterData.PmcData.SeasonalPerks.Count != 2)
            throw new Exception("S1 restoration");
        profile.ExtensionData["echoSeason01"] = snapshot;
        Console.WriteLine("S2 API switch, disabled pick, skill preset and S1 restore passed");
        profile.CharacterData.PmcData.TarCoinBalance = 5000;
        int[] qty = [50, 100, 100, 50, 100, 100, 100, 100, 1, 1, 1, 1, 1, 1];
        int[] packs = [1, 5, 5, 1, 5, 10, 5, 1, 1, 1, 1, 1, 1, 1];
        int[] cost = [17, 42, 75, 17, 34, 84, 50, 33, 65, 120, 100, 85, 120, 150];
        for (int j = 0; j < 14; j++)
        {
            int before = wallet.GetBalance(id),
                sku = j < 8 ? j + 6 : j + 8;
            Call(
                new()
                {
                    Action = "buy",
                    Choice = sku,
                    Revision = 4 + j,
                }
            );
            Call(
                new()
                {
                    Action = "buy",
                    Choice = sku,
                    Revision = (j < 8 ? 4 : 5) + j,
                }
            );
            if (
                wallet.GetBalance(id) != before - cost[j]
                || messages != 3 + j
                || stack != qty[j]
                || boxes != packs[j]
            )
                throw new Exception("sku " + j);
        }
        foreach (int t in new[] { 14, 15 })
            if (
                !Call(
                        new()
                        {
                            Action = "buy",
                            Choice = t,
                            Revision = 18,
                        }
                    )
                    .Contains("error")
            )
                throw new Exception("TT");
        state = JsonSerializer.Deserialize<State>(profile.ExtensionData["echoSeason01"].ToString());
        state.Xp = 100000;
        state.Receipts.Add("b99-3");
        profile.ExtensionData["echoSeason01"] = JsonSerializer.SerializeToElement(state);
        if (
            !Call(
                    new()
                    {
                        Action = "buy",
                        Choice = 3,
                        Revision = 18,
                    }
                )
                .Contains("error")
        )
            throw new Exception("season quota");
        for (int i = 0; i < 10; i++)
        {
            int level = (i / 2 + 1) * 20;
            Call(
                new()
                {
                    Action = "claim",
                    Level = level,
                    Track = i % 2,
                    Choice = 0,
                    Revision = 18 + i,
                }
            );
            if (
                boxes != (i == 7 || i == 9 ? 2 : 1)
                || stack != 1
                || rootTpl != (i % 2 == 0 ? "665732f4464c4b4ba4670fa9" : "66582972ac60f009f270d2aa")
            )
                throw new Exception("milestone " + i);
        }
        state = new State { Xp = 100000, Elite = true };
        state.Roll(0);
        profile.ExtensionData["echoSeason01"] = JsonSerializer.SerializeToElement(state);
        int rev = 0;
        for (int t = 0; t <= 1; t++)
        {
            int initial = wallet.GetBalance(id);
            for (int l = 1; l <= 100; l++)
            {
                int m = messages;
                string result = Call(
                    new()
                    {
                        Action = "claim",
                        Level = l,
                        Track = t,
                        Choice = 1,
                        Revision = rev++,
                    }
                );
                if (
                    result.Contains("error")
                    || messages != m + (t == 1 && l % 20 != 0 && (l % 5 == 1 || l % 5 == 0) ? 0 : 1)
                )
                    throw new Exception("route " + l + " " + t + " " + result.Substring(0, 80));
                if (
                    t == 0
                    && l % 5 == 4
                    && (
                        boxes != 1
                        || stack != 1
                        || !rootTpl.StartsWith(
                            "6a60"
                                + "d390 d397 d3b4 d3bb d3cf d407 d410 d42c d56d d575 d57b d584 d5b6 d5c5 d5d7 d5df d713 d729 d751 d769".Split(
                                    ' '
                                )[l / 5]
                        )
                    )
                )
                    throw new Exception("Twitch " + l);
                if (
                    l % 20 == 0
                    && (
                        boxes != (t == 1 && l >= 80 ? 2 : 1)
                        || t == 1
                            && l >= 80
                            && sent20.Last() != (l == 80 ? Market.Black80 : Market.Black100)
                        || stack != 1
                        || rootTpl != "64897ffc3656831810043165"
                    )
                )
                    throw new Exception("sealed crate " + l);
                if (
                    !Call(
                            new()
                            {
                                Action = "claim",
                                Level = l,
                                Track = t,
                                Choice = 2,
                                Revision = rev,
                            }
                        )
                        .Contains("error")
                )
                    throw new Exception("duplicate");
            }
            if (wallet.GetBalance(id) - initial != 555 * (1 + t))
                throw new Exception("TC budget");
        }
        string[] docs =
        [
            "6a31807f17005505b70d5827",
            "6a317b9692cfdcddcb02a58e",
            "6a3181f178450ec91c0ea1aa",
            "6a31824878450ec91c0ea1ae",
            "6a31828557705071410ca00e",
            "6a3182b72fd891345e047eef",
            "6a3182dc6cd8de21cf0a3a7d",
            "6a31830dde69ceafd805afa0",
        ];
        for (int j = 0; j < 8; j++)
        {
            int old = wallet.GetBalance(id),
                m = messages;
            Call(
                new()
                {
                    Action = "buy",
                    Choice = 23 + j,
                    Revision = rev++,
                }
            );
            Call(
                new()
                {
                    Action = "buy",
                    Choice = 23 + j,
                    Revision = rev,
                }
            );
            if (
                rootTpl != docs[j]
                || stack != 5
                || boxes != 1
                || messages != m + 1
                || wallet.GetBalance(id) != old - 10
            )
                throw new Exception("docs " + j);
        }
        int startBalance = wallet.GetBalance(id);
        int[] grants = [30, 50, 80, 120, 200, 200];
        for (int r = 1; r <= 6; r++)
        {
            var ranked = new State { Rp = 500 * r - 1, Peak = r - 1 };
            profile.ExtensionData["echoSeason01"] = JsonSerializer.SerializeToElement(ranked);
            var raid = new Raid("rank" + r, 1000, 1, 0, "SURVIVED", "bigmap");
            for (int repeat = 0; repeat < 2; repeat++)
                engine.Handle(id, new(), raid).GetAwaiter().GetResult();
            startBalance +=
                grants[r - 1]
                + 3
                + (Economy.Maps(earlyDay()).FirstOrDefault(z => z.Id == "bigmap")?.Pay ?? 0);
            if (wallet.GetBalance(id) != startBalance)
                throw new Exception("promotion " + r);
        }
        var table = Empty<SPTarkov.Server.Core.Models.Spt.Tables.TemplateTable>();
        table
            .GetType()
            .GetProperty("Quests")
            .SetValue(
                table,
                new System.Collections.Generic.Dictionary<
                    MongoId,
                    SPTarkov.Server.Core.Models.Eft.Common.Tables.Quest
                >()
            );
        var loc = new SPTarkov.Server.Core.Models.Spt.Tables.LocaleTable
        {
            Global = new(),
            Menu = new(),
            Languages = new(),
        };
        foreach (var lang in new[] { "en", "ch", "ru", "fr" })
            loc.Global.Add(lang, new(() => new(), true));
        foreach (var lang in new[] { "ch", "en", "ru", "fr" })
        {
            loc.Global[lang]
                .AddTransformer(d =>
                {
                    d[Season.Ids[25] + " name"] = lang switch
                    {
                        "ch" => "天才",
                        "ru" => "Вундеркинд",
                        "fr" => "Prodige",
                        _ => "Prodigy",
                    };
                    return d;
                });
        }
        Chain.InstallSkillLabels(loc);
        var parser = new SPTarkov.Server.Core.Utils.JsonUtil([
            new SPTarkov.Server.Core.Utils.Json.SptJsonConverterRegistrator(),
        ]);
        if (Chain.Install(table, loc, parser) != 20 || Chain.Install(table, loc, parser) != 0)
            throw new Exception("quest injection");
        foreach (var key in new[] { "XpUpMultiplier", "XpDownMultiplier", "LevelCap" })
        {
            string path = "Perks/SkillTooltip/" + key + "{0}{1}";
            if (loc.Global["fr"].Value.ContainsKey(path))
                throw new Exception("unrelated locale");
            foreach (var lang in new[] { "ch", "en", "ru" })
            {
                string value = key == "LevelCap" ? "30" : "30%";
                string formatted = string.Format(loc.Global[lang].Value[path], "• A\n• B", value);
                if (!formatted.EndsWith(value + "\n• A\n• B"))
                    throw new Exception("skill tooltip format");
            }
        }
        foreach (var lang in new[] { "ch", "en", "ru", "fr" })
        {
            var d = loc.Global[lang].Value;
            for (int i = 0; i < S2.Cost.Length; i++)
            {
                var clone = S2.Id(i);
                if (clone == null)
                    continue;
                if (
                    string.IsNullOrWhiteSpace(d[clone + " Name"])
                    || d[clone + " Name"] != d[clone + " name"]
                )
                    throw new Exception("missing perk name " + i);
            }
            string display = d["7ec402000000000000000025 Name"];
            if (
                display != d[Season.Ids[25] + " name"]
                || d[S2.Id(38) + " Name"] == d[S2.Id(21) + " Name"]
            )
                throw new Exception("perk name alias " + lang);
            if (
                lang == "ch"
                && string.Format(
                    d["Perks/SkillTooltip/XpUpMultiplier{0}{1}"],
                    "• " + display + "\n• " + d[S2.Id(36) + " Name"],
                    "30%"
                ) != "技能升级速度加快 30%\n• 天才\n• 快速制作"
            )
                throw new Exception("combined tooltip");
        }
        Console.WriteLine("Skill tooltip cloned names and multiline layout passed");
        string prev = null;
        foreach (var pair in table.Quests)
        {
            var quest = JsonDocument.Parse(parser.Serialize(pair.Value)).RootElement;
            var c = quest.GetProperty("conditions");
            var start = c.GetProperty("AvailableForStart");
            var objective = c.GetProperty("AvailableForFinish")[0];
            if (
                prev == null
                    ? start.GetArrayLength() != 0
                    : start[0].GetProperty("target").ToString() != prev
            )
                throw new Exception("quest order");
            if (
                objective.GetProperty("counter").GetProperty("conditions").GetArrayLength() < 1
                || objective.GetProperty("value").GetDouble() < 1
            )
                throw new Exception("quest counter");
            foreach (string lang in new[] { "en", "ch" })
                if (!loc.Global[lang].Value.ContainsKey(objective.GetProperty("id").ToString()))
                    throw new Exception("locale");
            prev = pair.Key.ToString();
        }
        Console.WriteLine("Roundtrip: quest order, counters and both locales passed");
        Console.WriteLine("20 native quests and collision protection passed");
        int curr = 1;
        for (int j = 0; j < 7; j++)
        {
            int m = messages;
            Call(
                new()
                {
                    Action = "rank",
                    Choice = j,
                    Revision = curr++,
                }
            );
            Call(
                new()
                {
                    Action = "rank",
                    Choice = j,
                    Revision = curr,
                }
            );
            if (
                m + 1 != messages
                || boxes != Season.Gifts[j].Length
                || rootTpl != Season.Gifts[j][0]
            )
                throw new Exception("rank gift " + j);
        }
        if (profile.CustomisationUnlocks?.Count != 5)
            throw new Exception("cosmetic unlock");
        int beforeMail = messages;
        profile.CustomisationUnlocks.Clear();
        Call(new() { Action = "view" });
        Call(new() { Action = "view" });
        if (
            profile.CustomisationUnlocks.Select(x => x.Id).Distinct().Count() != 5
            || messages != beforeMail
        )
            throw new Exception("cosmetic repair");
        var check = JsonSerializer.Deserialize<State>(
            profile.ExtensionData["echoSeason01"].ToString()
        );
        check.PendingReport = "fresh";
        profile.ExtensionData["echoSeason01"] = JsonSerializer.SerializeToElement(check);
        foreach (string ticket in new[] { "stale", "fresh" })
        {
            Call(new() { Action = "reportSeen", Room = ticket });
            if (
                JsonSerializer
                    .Deserialize<State>(profile.ExtensionData["echoSeason01"].ToString())
                    .PendingReport != (ticket == "fresh" ? "" : "fresh")
            )
                throw new Exception("report ack");
        }
        var testPmc = new SPTarkov.Server.Core.Models.Eft.Common.PmcData
        {
            Info = new() { Level = 29 },
            Quests =
            [
                new()
                {
                    StartTime = 0,
                    StatusTimers = new(),
                    QId = new MongoId("6a4f82e11b7350af050b2e1c"),
                    Status = SPTarkov.Server.Core.Models.Enums.QuestStatusEnum.Success,
                },
            ],
        };
        if (Engine.Earned(testPmc).Any())
            throw new Exception("level");
        testPmc.Info.Level = 30;
        if (Engine.Earned(testPmc).Single() != "6a4e010dd8e65128452573bb")
            throw new Exception("offer gate");
        var activeSeason =
            parser.DeserializeFromFile<SPTarkov.Server.Core.Models.Eft.Seasons.SeasonActiveResponse>(
                System.Environment.GetEnvironmentVariable("ROT_RUNTIME")
                    + @"/SPT_Data/database/season/active.json"
            );
        var rows = activeSeason.Season.SeasonalRewards;
        if (
            rows.Count != 5
            || rows.Sum(x => x.Rewards.Single().Items.Count) != 17
            || rows.Any(x =>
                !x
                    .Rewards.Single()
                    .Items.Any(i => i.Id.ToString() == x.Rewards.Single().Target.ToString())
            )
        )
            throw new Exception("KORD offer roots");
        h.Patch(
            AccessTools.Method(
                typeof(SPTarkov.Server.Core.Helpers.Traders.BattlePassAssortHelper),
                "AppendClaimedOffers"
            ),
            postfix: new HarmonyMethod(typeof(Engine), "Offers")
        );
        Console.WriteLine("5 KORD offer trees and Harmony patch passed");
        Console.WriteLine("cosmetic backfill + report ack + offer level gate passed");
        state = new State { Xp = 30000, Perks = [13, 0, 1, 20, 24] };
        state.Roll(0);
        profile.ExtensionData["echoSeason01"] = JsonSerializer.SerializeToElement(state);
        if (!Call(new() { Action = "rank", Choice = 0 }).Contains("error"))
            throw new Exception("rank gate");
        for (int j = 0; j < 2; j++)
        {
            int idx = j == 0 ? 20 : 24,
                m = messages;
            Call(
                new()
                {
                    Action = "stipend",
                    Choice = idx,
                    Revision = j,
                }
            );
            Call(
                new()
                {
                    Action = "stipend",
                    Choice = idx,
                    Revision = j + 1,
                }
            );
            if (
                m + 1 != messages
                || stack != (j == 0 ? 150000 : 1)
                || j == 1 && rootTpl != "5c093ca986f7740a1867ab12"
            )
                throw new Exception("perk mail");
        }
        if (
            Season.Ids.Distinct().Count() != 34
            || Season.Costs.Length != 34
            || Season.Zh.Length != 34
            || Season.En.Length != 34
            || !State.Valid([13, 0, 1, 20, 24])
        )
            throw new Exception("perks metadata");
        foreach (var idx in Enumerable.Range(0, 34))
        foreach (var j in Season.Exclusions[idx])
            if (!Season.Conflict(idx, j) || State.Valid([idx, j]))
                throw new Exception("perk conflict");
        Console.WriteLine("34 perks, exclusions and both perk mails passed");
        Console.WriteLine("7 physical rank claims and dedup passed");
        Console.WriteLine("All six promotions: wallet and duplicate settlement passed");
        Console.WriteLine("8 official documents, level gate, wallet and weekly quota passed");
        Console.WriteLine(
            "200 claims, duplicate rejection, 20 Twitch and ten sealed crates and TC balances passed"
        );
        Console.WriteLine("Season quota and ten milestones passed");
        state = new State { Xp = 20000, Elite = true };
        state.Roll(0);
        profile.ExtensionData["echoSeason01"] = JsonSerializer.SerializeToElement(state);
        rev = 0;
        for (int t = 0; t < 2; t++)
        {
            Call(
                new()
                {
                    Action = "claim",
                    Level = 20,
                    Track = t,
                    Choice = 2,
                    Revision = rev++,
                }
            );
            if (
                boxes != 1
                || stack != 1
                || rootTpl != (t == 0 ? "66573310a1657263d816a139" : "665829a6efd94e2d665b14a8")
            )
                throw new Exception("valuables");
        }
        profile.CharacterData.PmcData.TarCoinBalance = 5000;
        foreach (int sku in Market.Pages.SelectMany(x => x))
        {
            int before = wallet.GetBalance(id),
                m = messages;
            var pack = Market.Get(sku);
            for (int n = 0; n < 2; n++)
            {
                var buy = new Input
                {
                    Action = "buy",
                    Choice = sku,
                    Revision = rev++,
                };
                Call(buy);
                if (
                    !Call(buy).Contains("error")
                    || boxes != pack.Count
                    || stack != pack.Count * pack.Size
                    || messages != m + n + 1
                    || wallet.GetBalance(id) != before - pack.Price * (n + 1)
                )
                    throw new Exception("reorder " + sku);
            }
        }
        profile.CharacterData.PmcData.TarCoinBalance = 2000;
        for (int j = 132; j < 140; j++)
        {
            int before = wallet.GetBalance(id),
                m = messages;
            Call(
                new()
                {
                    Action = "buy",
                    Choice = j,
                    Revision = rev++,
                }
            );
            if (
                before - wallet.GetBalance(id) != Market.PartPrice[j - 132]
                || messages != m + 1
                || stack != 1
                || boxes != 1
                || rootTpl
                    != "6984b690b457c5047e0c01fa 698dac21772d6f3dc00e4284 6985eb089edef67ade080b72 698b3592e700c6d632003753 68a5ac69b55a6b93c20a2bc7 68a5ab09c44fa287ba0a97b5 6985bed26be2752c150e6898 6985bebd812f88c79b0eed3b".Split(
                        ' '
                    )[j - 132]
                || !Call(
                        new()
                        {
                            Action = "buy",
                            Choice = j,
                            Revision = rev,
                        }
                    )
                    .Contains("error")
            )
                throw new Exception("part " + j);
        }
        if (
            !Call(
                    new()
                    {
                        Action = "buy",
                        Choice = 55,
                        Revision = rev,
                    }
                )
                .Contains("error")
        )
            throw new Exception("not sold");
        Console.WriteLine("Ref parts, quotas, template IDs and hidden SKUs passed");
        profile.CharacterData.PmcData.TarCoinBalance = 0;
        int last = messages;
        if (
            !Call(
                    new()
                    {
                        Action = "buy",
                        Choice = 31,
                        Revision = rev,
                    }
                )
                .Contains("error")
            || last != messages
        )
            throw new Exception("insufficient balance");
        Console.WriteLine(
            "24 ammo packs: repeat purchases, stale request rejection and low balance passed"
        );
        Console.WriteLine("14 SKUs and TT retirement passed");
        rules.Season = 2;
        profile.CharacterData.PmcData.TarCoinBalance = 1000;
        var fid = new MongoId("579dc571d53a0658a154fbec");
        var fence = new SPTarkov.Server.Core.Models.Eft.Common.Tables.TraderInfo
        {
            Standing = 3.625,
        };
        profile.CharacterData.PmcData.TradersInfo = new() { [fid] = fence };
        var fresh = new State { PerkMode = 2 };
        fresh.Roll(0);
        profile.ExtensionData["echoSeason01"] = JsonSerializer.SerializeToElement(fresh);
        profile.CharacterData.PmcData.SeasonalPerks.Clear();
        void Pick(params int[] picks)
        {
            var saved = JsonSerializer.Deserialize<State>(
                profile.ExtensionData["echoSeason01"].ToString()
            );
            var r = Call(
                new()
                {
                    Action = "perks",
                    Revision = saved.Revision,
                    Picks = picks,
                }
            );
            if (r.Contains("error"))
                throw new Exception(r);
        }
        Pick(39, 40, 42, 44, 45, 47, 52);
        if (fence.Standing != -7)
            throw new Exception("Fence not set");
        fence.Standing = -6.8;
        Call(new() { Action = "view" });
        Call(new() { Action = "view" });
        if (fence.Standing != -7)
            throw new Exception("Fence refresh");
        Pick(42, 45);
        Pick(45);
        if (fence.Standing != 3.625)
            throw new Exception("Fence not restored");
        fence.Standing = -1.25;
        Pick(42);
        rules.Season = 1;
        Call(new() { Action = "view" });
        if (fence.Standing != -1.25)
            throw new Exception("Fence switch");
        rules.Season = 2;
        Call(new() { Action = "view" });
        if (fence.Standing != -7)
            throw new Exception("Fence reselect");
        Pick();
        if (fence.Standing != -1.25)
            throw new Exception("Fence repeated switch");
        Console.WriteLine(
            "Seven picks and Fence snapshot, reload, cancellation and S1/S2 switch passed"
        );
        var peer = new MongoId();
        profiles[peer] = new SptProfile
        {
            CharacterData = new()
            {
                PmcData = new()
                {
                    Info = new() { Nickname = "B" },
                    TarCoinBalance = 0,
                },
            },
        };
        var roomFile = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(),
            Guid.NewGuid() + ".json"
        );
        var cooperation = new RaidEvents(
            new EventOdds { DoubleXpPercent = 0, InfectionPercent = 100 },
            new SPTarkov.Server.Core.Utils.JsonUtil([
                new SPTarkov.Server.Core.Utils.Json.SptJsonConverterRegistrator(),
            ]).DeserializeFromFile<SPTarkov.Server.Core.Models.Spt.Config.SeasonalEventConfig>(
                System.Environment.GetEnvironmentVariable("ROT_RUNTIME")
                    + @"/SPT_Data/configs/seasonalevents.json"
            ),
            roomFile
        );
        AccessTools.Field(typeof(Engine), "rolls").SetValue(engine, cooperation);
        var testMap = new SPTarkov.Server.Core.Utils.JsonUtil([
            new SPTarkov.Server.Core.Utils.Json.SptJsonConverterRegistrator(),
        ]).DeserializeFromFile<SPTarkov.Server.Core.Models.Eft.Common.LocationBase>(
            System.Environment.GetEnvironmentVariable("ROT_RUNTIME")
                + @"/SPT_Data/database/locations/bigmap/base.json"
        );
        var factoryMap = new SPTarkov.Server.Core.Utils.JsonUtil([
            new SPTarkov.Server.Core.Utils.Json.SptJsonConverterRegistrator(),
        ]).DeserializeFromFile<SPTarkov.Server.Core.Models.Eft.Common.LocationBase>(
            System.Environment.GetEnvironmentVariable("ROT_RUNTIME")
                + @"/SPT_Data/database/locations/factory_event/base.json"
        );
        foreach (var who in new[] { id, peer })
        {
            profiles[who].ExtensionData["echoSeason01"] = JsonSerializer.SerializeToElement(
                new State { PerkMode = 2 }
            );
            cooperation.Sync(who.ToString(), id.ToString(), "ABCDEF", true);
            cooperation.Start(
                who.ToString(),
                who.ToString(),
                new() { Location = "bigmap", PlayerSide = "Pmc" },
                new() { LocationLoot = testMap, ServerId = "raid" + who },
                true
            );
            cooperation.Sync(who.ToString(), id.ToString(), "ABCDEF", false);
        }
        void End(MongoId who, string outcome, int infected) =>
            engine
                .Handle(
                    who,
                    new(),
                    new Raid("raid" + who, 500, 0, 0, outcome, "bigmap", 1, infected)
                )
                .GetAwaiter()
                .GetResult();
        var oldBalance = wallet.GetBalance(id);
        End(id, "SURVIVED", 12);
        int firstSalary =
            3 + (Economy.Maps(earlyDay()).FirstOrDefault(z => z.Id == "bigmap")?.Pay ?? 0);
        int earlyDay() =>
            JsonSerializer.Deserialize<State>(profile.ExtensionData["echoSeason01"].ToString()).Day;
        if (wallet.GetBalance(id) != oldBalance + firstSalary)
            throw new Exception("early exit overpaid");
        var waiting = JsonSerializer.Deserialize<State>(
            profiles[id].ExtensionData["echoSeason01"].ToString()
        );
        if (
            waiting.Report.Progress != 12
            || waiting.Report.Target != 30
            || waiting.Report.TeamStatus != 1
        )
            throw new Exception("early report pending");
        var restored = new RaidEvents(new EventOdds(), null, roomFile);
        if (
            restored.Token(id.ToString()) == ""
            || restored.Token(peer.ToString()) != cooperation.Token(id.ToString())
        )
            throw new Exception("restart tokens");
        AccessTools.Field(typeof(Engine), "rolls").SetValue(engine, restored);
        Console.WriteLine("Restart snapshot restored");
        End(peer, "KILLED", 18);
        End(peer, "KILLED", 18);
        End(id, "SURVIVED", 12);
        if (wallet.GetBalance(id) != oldBalance + firstSalary + 30 || wallet.GetBalance(peer) != 15)
            throw new Exception("shared infection");
        var early = JsonSerializer.Deserialize<State>(
            profiles[id].ExtensionData["echoSeason01"].ToString()
        );
        if (
            early.Report.Progress != 30
            || early.Report.TeamStatus != 2
            || early.Report.EventCoins != 30
            || early.Report.Assist != 3
        )
            throw new Exception("early report");
        if (early.Zombies != 12 || early.Missions != 1)
            throw new Exception("mission credit");
        var combined = JsonSerializer
            .Deserialize<JsonElement>(Call(new() { Action = "view" }))
            .GetProperty("campaign")
            .GetProperty("total");
        if (combined[3].GetInt32() != 30 || combined[4].GetInt32() != 2)
            throw new Exception("campaign totals");
        if (
            !Call(
                    new()
                    {
                        Action = "chapter",
                        Choice = 0,
                        Revision = early.Revision,
                    }
                )
                .Contains("error")
        )
            throw new Exception("locked claim");
        early.Scavs = 500;
        profile.ExtensionData["echoSeason01"] = JsonSerializer.SerializeToElement(early);
        int walletBefore = (int)wallet.GetBalance(id);
        Call(
            new()
            {
                Action = "chapter",
                Choice = 0,
                Revision = early.Revision,
            }
        );
        Call(
            new()
            {
                Action = "chapter",
                Choice = 0,
                Revision = early.Revision + 1,
            }
        );
        if (wallet.GetBalance(id) != walletBefore + 20)
            throw new Exception("chapter duplicate");
        var equipped = JsonSerializer.Deserialize<JsonElement>(
            Call(
                new()
                {
                    Action = "title",
                    Choice = 0,
                    Revision = early.Revision + 1,
                }
            )
        );
        if (
            equipped.GetProperty("s").GetProperty("Title").GetInt32() != 0
            || !Call(
                    new()
                    {
                        Action = "title",
                        Choice = 3,
                        Revision = early.Revision + 2,
                    }
                )
                .Contains("error")
        )
            throw new Exception("titles");
        Console.WriteLine("Campaign totals, receipt, title gates passed");
        var p19 = profile.CharacterData.PmcData;
        {
            var saved23 = profile.ExtensionData["echoSeason01"];
            var money23 = p19.TarCoinBalance;
            var legacy = JsonSerializer.Deserialize<State>(saved23.ToString());
            legacy.Scavs = 1100;
            legacy.Wins = 330;
            legacy.Boss = 66;
            legacy.Zombies = 1100;
            legacy.Missions = 440;
            profile.ExtensionData["echoSeason01"] = JsonSerializer.SerializeToElement(legacy);
            int rev23 = legacy.Revision;
            JsonElement Run23(string action, int choice, int level, bool allowed)
            {
                int before = wallet.GetBalance(id),
                    m = messages;
                string raw = Call(
                    new()
                    {
                        Action = action,
                        Choice = choice,
                        Level = level,
                        Revision = rev23,
                    }
                );
                if (
                    raw.Contains("error") == allowed
                    || !allowed && (before != wallet.GetBalance(id) || m != messages)
                )
                    throw new Exception(
                        $"cycle order {action} {choice} {level}: "
                            + raw.Substring(0, Math.Min(100, raw.Length))
                    );
                if (allowed && action != "view")
                    rev23++;
                return JsonSerializer.Deserialize<JsonElement>(raw);
            }
            if (
                Run23("view", 0, 0, true)
                    .GetProperty("campaign")
                    .GetProperty("completed")
                    .GetInt32() != 2
            )
                throw new Exception("carryover");
            Run23("chapter", 0, 1, false);
            Run23("chapter", 4, 3, false);
            Run23("chapter", 5, -1, false);
            int bal = wallet.GetBalance(id);
            Run23("chapter", 4, 2, true);
            Run23("chapter", 4, 1, true);
            if (wallet.GetBalance(id) != bal + 210)
                throw new Exception("backpay");
            Run23("chapter", 5, 1, true);
            if (rootTpl != Market.TemplateFor(Market.Boxes[3]) || boxes != 1)
                throw new Exception("crate");
            profile.ExtensionData["echoSeason01"] = JsonSerializer.SerializeToElement(
                JsonSerializer.Deserialize<State>(profile.ExtensionData["echoSeason01"].ToString())
            );
            Run23("chapter", 5, 1, false);
            Run23("chapter", 4, 1, false);
            Run23("title", 8, 0, true);
            Run23("title", 9, 0, false);
            Run23("storage", 162, 0, false);
            legacy = JsonSerializer.Deserialize<State>(
                profile.ExtensionData["echoSeason01"].ToString()
            );
            legacy.Xp = 100000;
            legacy.Scavs = 3300;
            legacy.Wins = 990;
            legacy.Boss = 198;
            legacy.Zombies = 3300;
            legacy.Missions = 1320;
            profile.ExtensionData["echoSeason01"] = JsonSerializer.SerializeToElement(legacy);
            if (
                Run23("view", 0, 0, true)
                    .GetProperty("campaign")
                    .GetProperty("completed")
                    .GetInt32() != 5
            )
                throw new Exception("round five");
            bal = wallet.GetBalance(id);
            Run23("chapter", 2, 3, true);
            Run23("chapter", 2, 4, true);
            Run23("chapter", 4, 5, true);
            if (wallet.GetBalance(id) != bal + 248)
                throw new Exception("multipliers");
            for (int k = 2; k <= 5; k++)
                Run23("chapter", 5, k, true);
            Run23("title", 10, 0, true);
            p19.TarCoinBalance = 2000;
            for (int k = 162; k <= 167; k++)
            {
                bal = wallet.GetBalance(id);
                Run23("storage", k, 0, true);
                if (
                    rootTpl != Market.TemplateFor(k)
                    || boxes != 1
                    || wallet.GetBalance(id) != bal - Market.StorageCost[k - 162]
                )
                    throw new Exception("storage shipment " + k);
                Run23("storage", k, 0, false);
            }
            Run23("storage", 168, 0, false);
            profile.ExtensionData["echoSeason01"] = saved23;
            p19.TarCoinBalance = money23;
            Console.WriteLine(
                "Cycle 1-5: legacy receipts, carryover, backpay, crate, title, reload, 6 storage items passed"
            );
        }
        {
            var season37 = new State();
            for (int season = 0; season < 4; season++)
            {
                int id37 = season == 0 ? 10 : 26 + season;
                if (season37.CanWearLegend(id37))
                    throw new Exception("early legend");
                for (int n = 1; n <= 5; n++)
                    season37.Receipts.Add("cycle-crate-" + n);
                if (!season37.CanWearLegend(id37))
                    throw new Exception("missing legend");
                season37.Title = id37;
                season37 = JsonSerializer.Deserialize<State>(
                    JsonSerializer.Serialize(season37.Advance(season + 1, []))
                );
                if (
                    !season37.CanWearLegend(id37)
                    || season37.Title != id37
                    || season37.CampaignCrates != 0
                )
                    throw new Exception("legend rollover");
            }
            var summer = new State { SeasonIndex = 1 };
            for (int n = 1; n <= 5; n++)
                summer.Receipts.Add("cycle-crate-" + n);
            if (
                summer.CanWearLegend(10)
                || summer.Advance(2, []).CanWearLegend(10)
                || season37.Legends != 15
            )
                throw new Exception("legend isolation");
            Console.WriteLine("Season title carryover, isolation and year rollover passed");
        }
        var st19 = new State { Wins = 1, PerkMode = rules.Season };
        st19.Roll(earlyDay());
        var stash19 = new MongoId();
        p19.Inventory = new() { Stash = stash19, Items = [] };
        int idx19 = Economy.Orders(st19.Week).First(n => Economy.Supplies[n].Need > 1);
        var order19 = Economy.Supplies[idx19];
        void Add19(bool fir, string parent) =>
            p19.Inventory.Items.Add(
                new()
                {
                    Id = new MongoId(),
                    ParentId = parent,
                    SlotId = "hideout",
                    Template = new MongoId(order19.Id),
                    Upd = new() { SpawnedInSession = fir },
                }
            );
        Add19(false, stash19.ToString());
        Add19(true, new MongoId().ToString());
        for (int z = 0; z < order19.Need; z++)
            Add19(true, stash19.ToString());
        profile.ExtensionData["echoSeason01"] = JsonSerializer.SerializeToElement(st19);
        {
            var bag = new MongoId();
            var box = new MongoId();
            var worn = new MongoId();
            var nested = new SPTarkov.Server.Core.Models.Eft.Common.PmcData
            {
                Inventory = new() { Stash = stash19, Items = [] },
            };
            var list = nested.Inventory.Items;
            list.Add(
                new()
                {
                    Id = bag,
                    ParentId = stash19.ToString(),
                    SlotId = "hideout",
                }
            );
            list.Add(
                new()
                {
                    Id = box,
                    ParentId = bag.ToString(),
                    SlotId = "main",
                }
            );
            list.Add(
                new()
                {
                    Id = worn,
                    ParentId = new MongoId().ToString(),
                    SlotId = "Backpack",
                }
            );
            SPTarkov.Server.Core.Models.Eft.Common.Tables.Item Sample36(
                MongoId parent,
                string slot,
                int units = 1
            ) =>
                new()
                {
                    Id = new MongoId(),
                    ParentId = parent.ToString(),
                    SlotId = slot,
                    Template = new MongoId(order19.Id),
                    Upd = new() { SpawnedInSession = true, StackObjectsCount = units },
                };
            var stack = Sample36(box, "9", 3);
            var outer = Sample36(stash19, "hideout");
            list.AddRange([stack, outer, Sample36(worn, "main"), Sample36(stash19, "other")]);
            var blocked36 = Sample36(box, "main");
            list.Add(blocked36);
            list.Add(new() { Id = new MongoId(), ParentId = blocked36.Id.ToString() });
            var state36 = new State();
            state36.Roll(earlyDay());
            int Stock36() =>
                JsonSerializer
                    .SerializeToElement(Economy.View(state36, nested))
                    .GetProperty("orders")
                    .EnumerateArray()
                    .Single(x => x.GetProperty("i").GetInt32() == idx19)
                    .GetProperty("stock")
                    .GetInt32();
            if (
                Stock36() != 4
                || !Economy.Deliver(state36, nested, idx19, state36.Week, 2, out _)
                || list.Contains(outer)
                || stack.Upd.StackObjectsCount != 2
                || Stock36() != 2
            )
                throw new Exception("nested stash and stack");
            list.Remove(stack);
            if (Stock36() != 0 || Economy.Deliver(state36, nested, idx19, state36.Week, 1, out _))
                throw new Exception("equipped or stale stock");
            Console.WriteLine(
                "Nested stash, loose first, split stack and equipped exclusion passed"
            );
        }
        int initial19 = wallet.GetBalance(id);
        string Submit19(int quantity, int revision) =>
            Call(
                new()
                {
                    Action = "deliver",
                    Choice = idx19,
                    Level = quantity,
                    Track = st19.Week,
                    Revision = revision,
                }
            );
        if (
            Submit19(1, 0).Contains("error")
            || wallet.GetBalance(id) != initial19
            || !Submit19(1, 0).Contains("error")
        )
            throw new Exception("partial/stale");
        if (
            Submit19(order19.Need - 1, 1).Contains("error")
            || wallet.GetBalance(id) != initial19 + order19.Pay
            || p19.Inventory.Items.Count != 2
            || !Submit19(1, 2).Contains("error")
        )
            throw new Exception("turn in");
        Call(
            new()
            {
                Action = "medal",
                Choice = 0,
                Revision = 2,
            }
        );
        if (
            wallet.GetBalance(id) != initial19 + order19.Pay + 5
            || !Call(
                    new()
                    {
                        Action = "medal",
                        Choice = 0,
                        Revision = 3,
                    }
                )
                .Contains("error")
            || !Call(
                    new()
                    {
                        Action = "medal",
                        Choice = 1,
                        Revision = 3,
                    }
                )
                .Contains("error")
        )
            throw new Exception("medals");
        var pay31 = new State();
        var comeback31 = new SquadResult("pay", 1, 0, "SURVIVED", 5, 0, 0, 1200, false, 0, 100)
        {
            PayDay = 2,
            PmcKills = 5,
            Comeback = true,
        };
        if (
            Economy.Salary(pay31, comeback31, [comeback31], false) != 8
            || Economy.Salary(pay31, comeback31, [comeback31], false) != 0
        )
            throw new Exception("return wage");
        var unlucky31 = comeback31 with { BadLuck = true, Wage = 0 };
        if (
            Economy.Salary(pay31, unlucky31, [unlucky31], false) != 3
            || Economy.Salary(pay31, unlucky31, [unlucky31], false) != 0
        )
            throw new Exception("unlucky wage");
        var a19 = new SquadResult("x", 2, 0, "SURVIVED", 0, 0, 0, 1200, false, 0, 100)
        {
            PayDay = 2,
            Rate = 50,
        };
        var b19 = a19 with { PmcKills = 6, ScavKills = 15, Boss = 2 };
        if (
            Economy.Salary(st19, a19, [a19], false) != 7
            || Economy.Salary(st19, a19, [a19, b19], true) != 15
            || Economy.Salary(st19, a19, [a19, b19], true) != 0
        )
            throw new Exception("team salary");
        st19.Wages[2] = 49;
        if (Economy.Salary(st19, b19, [a19, b19], true) != 1 || st19.Wages[2] != 50)
            throw new Exception("daily cap");
        var dead19 = b19 with { Outcome = "KILLED", PayDay = 3, Wage = 0 };
        if (
            Economy.Salary(st19, dead19, [dead19], false) != 10
            || Economy.Salary(st19, dead19 with { Outcome = "RUNNER", Wage = 0 }, [dead19], false)
                != 0
        )
            throw new Exception("death");
        var zone19 = Economy.Maps(st19.Day)[0];
        var win19 = new Raid("w", 0, 0, 0, "SURVIVED", zone19.Id);
        if (Economy.Bounty(st19, win19) != zone19.Pay || Economy.Bounty(st19, win19) != 0)
            throw new Exception("daily map");
        st19.Delivered[idx19] = 1;
        st19.Roll(st19.Day + 7);
        if (Economy.Reserved(st19) > 0 || Economy.Orders(st19.Week).Distinct().Count() != 6)
            throw new Exception("weekly rollover");
        var cap19 = new State();
        cap19.Roll(0);
        int paid19 = 0;
        for (int week19 = 0; week19 < 9; week19++)
        {
            cap19.Roll(week19 * 7);
            paid19 = 0;
            foreach (var orderId in Economy.Orders(week19))
            {
                var spec = Economy.Supplies[orderId];
                for (int k19 = 0; k19 < spec.Need; k19++)
                    p19.Inventory.Items.Add(
                        new()
                        {
                            Id = new MongoId(),
                            ParentId = stash19.ToString(),
                            SlotId = "hideout",
                            Template = new MongoId(spec.Id),
                            Upd = new() { SpawnedInSession = true },
                        }
                    );
                if (Economy.Deliver(cap19, p19, orderId, week19 - 1, 1, out _))
                    throw new Exception("stale week");
                int oldCount = p19.Inventory.Items.Count;
                bool allowed = Economy.Deliver(
                    cap19,
                    p19,
                    orderId,
                    week19,
                    spec.Need,
                    out int payout19
                );
                if (
                    allowed != (paid19 + spec.Pay <= 100)
                    || !allowed && p19.Inventory.Items.Count != oldCount
                )
                    throw new Exception("weekly budget");
                paid19 += payout19;
            }
            if (paid19 > 100 || Economy.Reserved(cap19) != paid19)
                throw new Exception("weekly payout");
        }
        Console.WriteLine(
            "Economy 019: stash, medals, team delta, risk, cap, death, daily map, weekly reset passed"
        );

        {
            var live33 = new State { PerkMode = rules.Season, Xp = 350000 };
            live33.Roll(earlyDay());
            profile.ExtensionData["echoSeason01"] = JsonSerializer.SerializeToElement(live33);
            p19.TarCoinBalance = 0;
            int mail33 = messages;
            var snap33 = JsonSerializer
                .Deserialize<JsonElement>(
                    Call(
                        new()
                        {
                            Action = "loadout",
                            Choice = 4,
                            Picks = [0],
                        }
                    )
                )
                .GetProperty("s");
            if (
                snap33.GetProperty("Loadouts")[4][0].GetInt32() != 0
                || snap33.GetProperty("Risk").GetInt32() != 0
                || snap33.GetProperty("Perks").GetArrayLength() != 0
                || wallet.GetBalance(id) != 0
            )
                throw new Exception("draft leak");
            var claim33 = new Input
            {
                Action = "summit",
                Level = 5,
                Revision = 1,
            };
            if (
                Call(claim33).Contains("error")
                || wallet.GetBalance(id) != 25
                || messages != mail33 + 1
            )
                throw new Exception("summit wallet");
            if (!Call(claim33).Contains("error"))
                throw new Exception("stale summit");
            claim33.Revision = 2;
            if (
                !Call(claim33).Contains("error")
                || wallet.GetBalance(id) != 25
                || messages != mail33 + 1
            )
                throw new Exception("summit replay");
            if (
                Call(
                        new()
                        {
                            Action = "title",
                            Choice = 20,
                            Revision = 2,
                        }
                    )
                    .Contains("error")
            )
                throw new Exception("summit title");
            Console.WriteLine("Summit mail, wallet, replay, title and draft isolation passed");
            var state29 = new State
            {
                PerkMode = rules.Season,
                Rp = 13000,
                Peak = 6,
                Xp = 100000,
            };
            int today29 = earlyDay();
            state29.Roll(today29);
            profile.ExtensionData["echoSeason01"] = JsonSerializer.SerializeToElement(state29);
            p19.TarCoinBalance = 0;
            int before29 = messages;
            var list29 = JsonSerializer
                .Deserialize<JsonElement>(Call(new() { Action = "view" }))
                .GetProperty("bazaar");
            var buy29 = new Input
            {
                Action = "bazaar",
                Track = today29,
                Level = 0,
                Choice = list29[0].GetInt32(),
                Revision = 0,
            };
            if (!Call(buy29).Contains("error") || messages != before29)
                throw new Exception("market insufficient");
            p19.TarCoinBalance = 500;
            int left29 = 500 - list29[2].GetInt32();
            if (
                Call(buy29).Contains("\"error\"")
                || wallet.GetBalance(id) != left29
                || messages != before29 + 1
            )
                throw new Exception("market delivery");
            buy29.Revision = 1;
            if (
                !Call(buy29).Contains("error")
                || messages != before29 + 1
                || wallet.GetBalance(id) != left29
            )
                throw new Exception("market duplicate");
            var gift29 = new Input
            {
                Action = "honor",
                Choice = 1,
                Revision = 1,
            };
            if (
                Call(gift29).Contains("\"error\"")
                || wallet.GetBalance(id) != left29 + 100
                || messages != before29 + 2
            )
                throw new Exception("honor mail");
            gift29.Revision = 2;
            if (
                !Call(gift29).Contains("error")
                || messages != before29 + 2
                || wallet.GetBalance(id) != left29 + 100
            )
                throw new Exception("honor duplicate");
            if (
                !Call(
                        new()
                        {
                            Action = "title",
                            Choice = 19,
                            Revision = 2,
                        }
                    )
                    .Contains("error")
                || Call(
                        new()
                        {
                            Action = "title",
                            Choice = 18,
                            Revision = 2,
                        }
                    )
                    .Contains("\"error\"")
            )
                throw new Exception("honor title");
            Console.WriteLine("Market and honor wallet, mail, duplicates and titles passed");
        }
        foreach (bool upgraded in new[] { false, true })
        {
            var pass25 = new State
            {
                Xp = 100000,
                Elite = upgraded,
                PerkMode = rules.Season,
            };
            pass25.Roll(earlyDay());
            pass25.Receipts.Add("c0-1");
            profile.ExtensionData["echoSeason01"] = JsonSerializer.SerializeToElement(pass25);
            p19.TarCoinBalance = 0;
            int mail25 = messages,
                credit25 = 0,
                items25 = 0;
            var result25 = JsonSerializer.Deserialize<JsonElement>(
                Call(new() { Action = "claimAll", Revision = 0 })
            );
            var stored25 = JsonSerializer.Deserialize<State>(
                profile.ExtensionData["echoSeason01"].ToString()
            );
            for (int track = 0; track < 2; track++)
            for (int lv = 1; lv <= 100; lv++)
            {
                bool expected = (track == 0 || upgraded) && lv % 20 != 0;
                if (stored25.Receipts.Contains($"c{track}-{lv}") != expected)
                    throw new Exception("pass receipt " + lv);
                if (!expected || track == 0 && lv == 1)
                    continue;
                var gift25 = result25.GetProperty("rewards")[(lv - 1) * 2 + track];
                credit25 += gift25.GetProperty("TC").GetInt32();
                var raw25 = AccessTools
                    .Method(typeof(Engine).Assembly.GetType("Echo.Route"), "At")
                    .Invoke(null, new object[] { lv, track });
                int id25 = (int)AccessTools.Property(raw25.GetType(), "Id").GetValue(raw25);
                if (id25 != 22)
                    items25 +=
                        id25 == 0
                            ? 1
                            : (int)AccessTools.Property(raw25.GetType(), "Count").GetValue(raw25);
            }
            if (
                messages - mail25 != (items25 + 15) / 16
                || wallet.GetBalance(id) != credit25
                || stored25.Revision != 1
            )
                throw new Exception("bulk rewards");
            int sent25 = messages;
            foreach (int rev25 in new[] { 0, 1 })
                if (
                    !Call(new() { Action = "claimAll", Revision = rev25 }).Contains("error")
                    || messages != sent25
                    || wallet.GetBalance(id) != credit25
                )
                    throw new Exception("bulk duplicate");
            if (
                Call(
                        new()
                        {
                            Action = "claim",
                            Level = 80,
                            Track = upgraded ? 1 : 0,
                            Choice = 1,
                            Revision = 1,
                        }
                    )
                    .Contains("error")
            )
                throw new Exception("manual choice");
        }
        Console.WriteLine(
            "Bulk pass: level 100, both tiers, partial, duplicate, TC, mail and choice passed"
        );
        var s20 = new State { PerkMode = rules.Season };
        s20.Roll(earlyDay());
        profile.ExtensionData["echoSeason01"] = JsonSerializer.SerializeToElement(s20);
        p19.TarCoinBalance = 3000;
        int revision20 = 0;
        void Purchase20(int sku, bool special, bool valid, int week)
        {
            int bal = wallet.GetBalance(id),
                m = messages;
            string reply = Call(
                new()
                {
                    Action = special ? "special" : "medical",
                    Choice = sku,
                    Track = week,
                    Revision = revision20,
                }
            );
            if (!valid)
            {
                if (!reply.Contains("error") || messages != m || wallet.GetBalance(id) != bal)
                    throw new Exception("invalid order " + sku);
                return;
            }
            var answer = JsonSerializer.Deserialize<JsonElement>(reply);
            int fee =
                sku < 140 ? answer.GetProperty("prices")[sku].GetInt32() : Market.Fees[sku - 140];
            if (special)
                fee = (int)Math.Round(fee * .75, MidpointRounding.AwayFromZero);
            if (
                bal - wallet.GetBalance(id) != fee
                || m + 1 != messages
                || stack != 1
                || !sent20.SequenceEqual(Market.Shipment(sku).Select(Market.TemplateFor))
            )
                throw new Exception("incorrect shipment " + sku);
            revision20++;
        }
        int w20 = s20.Week;
        for (int k = 140; k <= 155; k++)
            Purchase20(k, false, true, w20);
        for (int k = 0; k < 5; k++)
            Purchase20(150, false, k < 4, w20);
        Purchase20(156, false, false, w20);
        Purchase20(140, false, false, w20 - 1);
        Purchase20(22, true, false, w20);
        foreach (var k in Market.Deals(w20))
        {
            Purchase20(k, true, true, w20);
            Purchase20(k, true, false, w20);
        }
        for (int k = 0; k < 9; k++)
            if (
                Market.Deals(k).Distinct().Count() != 6
                || Market.Deals(k).SequenceEqual(Market.Deals(k + 1))
            )
                throw new Exception("rotation");
        if (
            !Call(
                    new()
                    {
                        Action = "gear",
                        Choice = 161,
                        Track = w20,
                        Revision = revision20,
                    }
                )
                .Contains("error")
        )
            throw new Exception("LV 60 gate");
        var veteran = new State
        {
            Xp = 100000,
            Elite = true,
            PerkMode = rules.Season,
        };
        veteran.Roll(earlyDay());
        veteran.Receipts.Add("c1-80");
        veteran.Receipts.Add("c1-100");
        profile.ExtensionData["echoSeason01"] = JsonSerializer.SerializeToElement(veteran);
        p19.TarCoinBalance = 3000;
        int before21 = messages;
        Call(new());
        Call(new());
        if (
            messages != before21 + 1
            || !sent20.SequenceEqual(new[] { Market.Black80, Market.Black100 })
            || wallet.GetBalance(id) != 3000
        )
            throw new Exception("retroactive crate mail");
        revision20 = 1;
        for (int k = 156; k <= 161; k++)
        {
            int bal = wallet.GetBalance(id);
            if (
                Call(
                        new()
                        {
                            Action = "gear",
                            Choice = k,
                            Track = w20,
                            Revision = revision20++,
                        }
                    )
                    .Contains("error")
                || boxes != 1
                || rootTpl != Market.TemplateFor(k)
                || bal - wallet.GetBalance(id) != Market.GearPrices[k - 156]
            )
                throw new Exception("gear " + k);
            if (
                !Call(
                        new()
                        {
                            Action = "gear",
                            Choice = k,
                            Track = w20,
                            Revision = revision20,
                        }
                    )
                    .Contains("error")
            )
                throw new Exception("duplicate gear");
        }
        int bal21 = wallet.GetBalance(id);
        if (
            Call(
                    new()
                    {
                        Action = "medical",
                        Level = 5,
                        Choice = 140,
                        Track = w20,
                        Revision = revision20++,
                    }
                )
                .Contains("error")
            || boxes != 15
            || bal21 - wallet.GetBalance(id) != 25
        )
            throw new Exception("bulk stims");
        if (
            Call(
                    new()
                    {
                        Action = "buy",
                        Level = 3,
                        Choice = 6,
                        Revision = revision20++,
                    }
                )
                .Contains("error")
            || boxes != 3 * Market.Get(6).Count
            || bal21 - wallet.GetBalance(id) != 25 + 3 * Market.Get(6).Price
        )
            throw new Exception("bulk ammo");
        if (
            !Call(
                    new()
                    {
                        Action = "buy",
                        Level = 6,
                        Choice = 6,
                        Revision = revision20,
                    }
                )
                .Contains("error")
        )
            throw new Exception("bulk cap");
        Console.WriteLine("021 migration, gear, level gate, duplicate, bulk ammo and stims passed");
        p19.TarCoinBalance = 0;
        Purchase20(141, false, false, w20);
        void Supply32(int code, int week, bool valid)
        {
            var order = new Input
            {
                Action = "supply32",
                Level = 1,
                Track = week,
                Choice = code,
                Revision = revision20,
            };
            int prior = wallet.GetBalance(id),
                m = messages;
            var reply = Call(order);
            if (!valid)
            {
                if (!reply.Contains("error") || messages != m || prior != wallet.GetBalance(id))
                    throw new Exception("invalid supply " + code);
                return;
            }
            if (
                reply.Contains("error")
                || messages != m + 1
                || prior - wallet.GetBalance(id) != Market.SupplyPrices[code - 168]
            )
                throw new Exception(
                    "supply price " + code + " " + reply.Substring(0, Math.Min(100, reply.Length))
                );
            if (Market.Twitch(code))
            {
                if (
                    boxes != 1
                    || !Enumerable
                        .Range(112 + (code - 187) * 8, code == 189 ? 4 : 8)
                        .Select(Market.TemplateFor)
                        .Contains(rootTpl)
                )
                    throw new Exception("crate tier");
            }
            else if (!sent20.SequenceEqual(Market.Shipment(code).Select(Market.TemplateFor)))
                throw new Exception("pack contents " + code);
            if (!Call(order).Contains("error") || messages != m + 1)
                throw new Exception("replay");
            revision20++;
        }
        Supply32(189, w20, false);
        p19.TarCoinBalance = 3000;
        Supply32(167, w20, false);
        Supply32(190, w20, false);
        Supply32(188, w20 - 1, false);
        if (
            !Market
                .Shipment(186)
                .Select(Market.TemplateFor)
                .SequenceEqual(
                    new[] { 171, 144, 142, 143, 176 }
                        .Select(Market.TemplateFor)
                        .Append("5fca138c2a7b221b2852a5c6")
                )
        )
            throw new Exception("infection kit");
        for (int sku = 168; sku <= 186; sku++)
            Supply32(sku, w20, true);
        for (int sku = 187; sku <= 189; sku++)
        {
            for (int n = 0; n < Market.Limit(sku); n++)
                Supply32(sku, w20, true);
            Supply32(sku, w20, false);
        }
        Console.WriteLine("0.32 medical packs, kits, Twitch tiers, caps, funds and replay passed");
        Console.WriteLine(
            "13 stims, 3 kits, 6 specials: mail, prices, caps, insufficient balance and rollover passed"
        );

        Console.WriteLine(
            "Early survivor +30, dead +15, shared infection and duplicate submissions passed"
        );
        {
            var old26 = new SptProfile
            {
                ProfileInfo = new() { ProfileId = id },
                CharacterData = new() { PmcData = new() { Info = new() { Nickname = "Old" } } },
                SptData = new() { PendingPrestige = new() { PrestigeLevel = 5 } },
            };
            var st26 = new State
            {
                Xp = 100000,
                Elite = true,
                Rebirth = 4,
                PerkMode = rules.Season,
                Title = 11,
                Scavs = 44,
            };
            st26.Roll(earlyDay());
            st26.Receipts.Add("c1-80");
            st26.Receipts.Add("bd-80");
            st26.Receipts.Add("chapter-0");
            st26.Receipts.Add("storage-162");
            old26.ExtensionData["echoSeason01"] = JsonSerializer.SerializeToElement(st26);
            var fresh26 = new SptProfile
            {
                ProfileInfo = new() { ProfileId = peer },
                CharacterData = new()
                {
                    PmcData = new()
                    {
                        Info = new() { Nickname = "Fresh" },
                        TarCoinBalance = 789,
                    },
                },
            };
            Engine.Inherit(old26, fresh26, old26.SptData.PendingPrestige);
            if (fresh26.ExtensionData.ContainsKey("echoSeason01"))
                throw new Exception("cross account");
            fresh26.ProfileInfo.ProfileId = id;
            Engine.Inherit(old26, fresh26, new PendingPrestige { PrestigeLevel = 5 });
            if (fresh26.ExtensionData.ContainsKey("echoSeason01"))
                throw new Exception("forced prestige");
            Engine.Inherit(old26, fresh26, old26.SptData.PendingPrestige);
            Engine.Inherit(old26, fresh26, old26.SptData.PendingPrestige);
            profiles[id] = fresh26;
            int m26 = messages;
            var res26 = Call(new());
            Call(new());
            var kept = JsonSerializer.Deserialize<State>(
                fresh26.ExtensionData["echoSeason01"].ToString()
            );
            if (
                messages != m26 + 1
                || boxes != 3
                || !kept.Elite
                || kept.Rebirth != 5
                || kept.WageCap != 75
                || kept.Scavs != 44
                || !kept.Receipts.IsSupersetOf(st26.Receipts)
                || !kept.Receipts.Contains("prestige-5")
                || wallet.GetBalance(id) != 789
            )
                throw new Exception(
                    "prestige migrate " + res26.Substring(0, Math.Min(100, res26.Length))
                );
            fresh26.ExtensionData["echoSeason01"] = JsonSerializer.SerializeToElement(kept);
            Call(new());
            if (messages != m26 + 1)
                throw new Exception("duplicate after reload");
            kept.Apply(new Raid("boost26", 10000, 0, 0, "SURVIVED", "bigmap"));
            if (kept.Report.Bonus != 150 || kept.Honors[13] != 5)
                throw new Exception("prestige XP");
            foreach (
                var pair26 in new[]
                {
                    (1, 2),
                    (19, 2),
                    (20, 1),
                    (40, 2),
                    (60, 1),
                    (80, 2),
                    (100, 3),
                }
            )
                if (Engine.RebirthPack(pair26.Item1).Count != pair26.Item2)
                    throw new Exception("tier");
            kept.Wages[0] = 50;
            var wage26 = new SquadResult("wage26", 1, 0, "SURVIVED", 0, 0, 0, 300, false, 0, 0)
            {
                PayDay = 0,
            };
            if (Economy.Salary(kept, wage26, [wage26], true) != 3)
                throw new Exception("prestige wage");
            int perk26 = Array.FindIndex(State.Cost, c => c < 0 && c >= -5);
            if (perk26 < 0 || State.Valid([perk26]) || !State.Valid([perk26], kept.Boost))
                throw new Exception("prestige perk");
            profiles[id] = profile;
            Console.WriteLine(
                "Prestige inheritance, account isolation, duplicate, reload, XP and packs passed"
            );
        }
        {
            var room27 = roomFile + ".heavy.json";
            var heavy27 = new RaidEvents(
                new EventOdds
                {
                    DoubleXpPercent = 0,
                    InfectionPercent = 0,
                    CoopPercent = 0,
                    RandomHeavy = true,
                    HeavyInfectionPercent = 100,
                },
                new SPTarkov.Server.Core.Utils.JsonUtil([
                    new SPTarkov.Server.Core.Utils.Json.SptJsonConverterRegistrator(),
                ]).DeserializeFromFile<SPTarkov.Server.Core.Models.Spt.Config.SeasonalEventConfig>(
                    System.Environment.GetEnvironmentVariable("ROT_RUNTIME")
                        + @"/SPT_Data/configs/seasonalevents.json"
                ),
                room27,
                factoryMap
            );
            AccessTools.Field(typeof(Engine), "rolls").SetValue(engine, heavy27);
            foreach (var who in new[] { id, peer })
            {
                profiles[who].ExtensionData["echoSeason01"] = JsonSerializer.SerializeToElement(
                    new State { PerkMode = 2 }
                );
                heavy27.Sync(who.ToString(), id.ToString(), "HVY027", true);
                heavy27.Start(
                    who.ToString(),
                    who.ToString(),
                    new() { Location = "bigmap", PlayerSide = "Pmc" },
                    new() { LocationLoot = testMap, ServerId = "h" + who },
                    true
                );
                heavy27.Sync(who.ToString(), id.ToString(), "HVY027", false);
            }
            void Finish27(MongoId who, string result, int n) =>
                engine
                    .Handle(who, new(), new Raid("h" + who, 500, 0, 0, result, "bigmap", 10, n))
                    .GetAwaiter()
                    .GetResult();
            State Read27(MongoId who) =>
                JsonSerializer.Deserialize<State>(
                    profiles[who].ExtensionData["echoSeason01"].ToString()
                );
            int m27 = messages;
            lootLetters = lootUnits = 0;
            Finish27(id, "SURVIVED", 10);
            if (Read27(id).Report.EventCoins != 35 || messages != m27)
                throw new Exception("early heavy");
            AccessTools
                .Field(typeof(Engine), "rolls")
                .SetValue(engine, new RaidEvents(new EventOdds(), null, room27));
            Finish27(peer, "KILLED", 50);
            Finish27(peer, "KILLED", 50);
            Finish27(id, "SURVIVED", 10);
            int giftsA = Read27(id).Report.Loot.Sum(),
                giftsB = Read27(peer).Report.Loot.Sum();
            if (
                giftsB < 3
                || giftsB > 15
                || lootLetters != (giftsA > 0 ? 2 : 1)
                || lootUnits != giftsA + giftsB
            )
                throw new Exception("duplicate or missing infected loot");
            if (
                messages != m27 + 2
                || !sent20.SequenceEqual(
                    new[] { "6a60d3901687b74e1603f327", "6a60d56d6ec8a1bbf50ffff1" }
                )
                || Read27(id).Report.EventCoins != 135
                || Read27(peer).Report.EventCoins != 60
                || Read27(id).Report.TeamXp != 1500
                || Read27(peer).HeavyClears != 0
                || Read27(id).HeavyClears != 1
            )
                throw new Exception(
                    "heavy restart mail " + (messages - m27) + " " + Read27(id).Report.EventCoins
                );
            Console.WriteLine(
                "Heavy Fika room restart, both crates, death, late payout and duplicates passed"
            );
        }
        {
            var cfg28 = new SPTarkov.Server.Core.Utils.JsonUtil([
                new SPTarkov.Server.Core.Utils.Json.SptJsonConverterRegistrator(),
            ]).DeserializeFromFile<SPTarkov.Server.Core.Models.Spt.Config.SeasonalEventConfig>(
                System.Environment.GetEnvironmentVariable("ROT_RUNTIME")
                    + @"/SPT_Data/configs/seasonalevents.json"
            );
            var odds28 = new EventOdds
            {
                DoubleXpPercent = 0,
                InfectionPercent = 0,
                CoopPercent = 0,
                HeavyInfectionPercent = 0,
            };
            var op28 = new RaidEvents(odds28, cfg28, factory: factoryMap);
            AccessTools.Field(typeof(Engine), "rolls").SetValue(engine, op28);
            foreach (var who in new[] { id, peer })
            {
                profiles[who].ExtensionData["echoSeason01"] = JsonSerializer.SerializeToElement(
                    new State { PerkMode = 2 }
                );
                profiles[who].CharacterData.PmcData.TarCoinBalance = 100;
            }
            State Read28(MongoId who) =>
                JsonSerializer.Deserialize<State>(
                    profiles[who].ExtensionData["echoSeason01"].ToString()
                );
            bool Order28(MongoId who, int price, int room = 0, int on = 1) =>
                !engine
                    .Handle(
                        who,
                        new()
                        {
                            Action = "operation",
                            Level = price,
                            Choice = on,
                            Track = room,
                            Revision = Read28(who).Revision,
                        }
                    )
                    .GetAwaiter()
                    .GetResult()
                    .Contains("\"error\"");
            int Run28(MongoId who, string raid, string map = "bigmap", string side = "Pmc")
            {
                var response = new SPTarkov.Server.Core.Models.Eft.Match.StartLocalRaidResponseData
                {
                    ServerId = raid,
                    LocationLoot = testMap,
                };
                engine
                    .StartOperation(who, new() { Location = map, PlayerSide = side }, response)
                    .GetAwaiter()
                    .GetResult();
                int kind = op28.Lookup(who.ToString(), raid);
                if (
                    kind == 10
                    && (
                        response.LocationLoot.NewSpawn
                        || response.LocationLoot.OfflineNewSpawn
                        || response.LocationLoot.Waves.Count != 0
                        || response.LocationLoot.BossLocationSpawn.Any(b =>
                            !b.BossName.StartsWith("infected")
                        )
                    )
                )
                    throw new Exception("normal waves in operation");
                return kind;
            }
            foreach (var who in new[] { id, peer })
                profiles[who].CharacterData.PmcData.Id = who;
            var offers34 = Read28(id).Offer(id.ToString());
            var choose34 = new Input
            {
                Action = "card",
                Choice = offers34[1],
                Track = 1,
                Revision = Read28(id).Revision,
            };
            if (engine.Handle(id, choose34).GetAwaiter().GetResult().Contains("error"))
                throw new Exception("card draft");
            Run28(id, "skip34", "bigmap", "Savage");
            Run28(id, "tutorial34", "sandbox_start");
            if (Read28(id).NextCard != offers34[1] || Read28(peer).NextCard != 0)
                throw new Exception("scav or peer card");
            Run28(id, "live34");
            Run28(id, "live34");
            if (
                Read28(id).NextCard != 0
                || Read28(id).ActiveCard != offers34[1]
                || Read28(peer).ActiveCard != 0
            )
                throw new Exception("active card");
            Run28(id, "replacement34");
            if (Read28(id).ActiveCard != 0)
                throw new Exception("aborted card carried over");
            Console.WriteLine(
                "fox34 start, Scav, tutorial, cancellation and Fika isolation passed"
            );
            void RefreshLobby28(bool? required)
            {
                var reply = engine
                    .Handle(id, new() { Action = "view", LobbyRequired = required })
                    .GetAwaiter()
                    .GetResult();
                if (reply.Contains("\"error\""))
                    throw new Exception("lobby view " + reply);
            }
            if (!Order28(id, 0, 1))
                throw new Exception("legacy Fika reservation");
            RefreshLobby28(null);
            if (!Read28(id).OpRoom)
                throw new Exception("legacy client changed lobby");
            RefreshLobby28(false);
            if (
                Read28(id).OpRoom
                || Read28(id).OpDay < 0
                || Read28(id).OpFreeDay >= 0
                || wallet.GetBalance(id) != 100
            )
                throw new Exception("solo conversion");
            RefreshLobby28(true);
            if (!Read28(id).OpRoom || Run28(id, "waiting-fika") != 0 || Read28(id).OpDay < 0)
                throw new Exception("unsynced Fika must wait");
            RefreshLobby28(false);
            if (
                Run28(id, "local-sandbox", "sandbox") != 10
                || Run28(id, "local-sandbox", "sandbox") != 10
                || Read28(id).OpDay >= 0
                || wallet.GetBalance(id) != 100
            )
                throw new Exception("solo fallback duplicate or cost");
            Console.WriteLine(
                "Solo SPT: inactive Fika and pending queue migration, active unsynced hold and duplicate passed"
            );
            profiles[id].ExtensionData["echoSeason01"] = JsonSerializer.SerializeToElement(
                new State { PerkMode = 2 }
            );
            if (!Order28(id, 0) || !Order28(id, 0, 0, 0) || Run28(id, "cancel") != 0)
                throw new Exception("cancel op");
            if (
                !Order28(id, 0)
                || Run28(id, "lab", "laboratory") != 0
                || Run28(id, "fac", "factory4_day") != 0
                || Run28(id, "scav", "bigmap", "Savage") != 0
                || Run28(id, "free") != 10
                || wallet.GetBalance(id) != 100
                || Run28(id, "random") != 0
            )
                throw new Exception("free op");
            if (
                Order28(id, 0)
                || !Order28(id, 15, 1)
                || !Order28(peer, 0, 1)
                || Run28(id, "unsynced") != 0
                || wallet.GetBalance(id) != 100
            )
                throw new Exception("op quote");
            foreach (var who in new[] { id, peer })
                op28.Sync(who.ToString(), id.ToString(), "OP0028", true);
            Run28(peer, "guest");
            if (
                Run28(id, "host") != 10
                || op28.Lookup(peer.ToString(), "guest") != 10
                || Run28(id, "host") != 10
                || wallet.GetBalance(id) != 85
                || wallet.GetBalance(peer) != 100
                || Read28(peer).OpDay < 0
            )
                throw new Exception("op room");
            if (!Order28(id, 15))
                throw new Exception("paid");
            profiles[id].CharacterData.PmcData.TarCoinBalance = 10;
            if (Run28(id, "poor") != 0 || Read28(id).OpDay < 0 || wallet.GetBalance(id) != 10)
                throw new Exception("underfunded");
            odds28.AllowHeavySelection = false;
            if (Order28(id, 15) || Run28(peer, "off") != 0)
                throw new Exception("disabled");
            odds28.AllowHeavySelection = true;
            var yesterday28 = Read28(id);
            yesterday28.OpDay--;
            yesterday28.OpFreeDay--;
            profiles[id].ExtensionData["echoSeason01"] = JsonSerializer.SerializeToElement(
                yesterday28
            );
            if (Run28(id, "expired") != 0 || !Order28(id, 0, 1))
                throw new Exception("daily reset");
            op28.Sync(id.ToString(), id.ToString(), "OP2828", true);
            op28.Sync(peer.ToString(), id.ToString(), "OP2828", true);
            int hostDay = Run28(id, "newday"),
                otherDay = Run28(peer, "follower");
            if (
                hostDay != 10
                || otherDay != 10
                || wallet.GetBalance(id) != 10
                || Read28(peer).OpDay < 0
            )
                throw new Exception(
                    $"host-first daily reset {hostDay} {otherDay} {wallet.GetBalance(id)} {Read28(peer).OpDay}"
                );
            bool Queue36(MongoId who, int choice = 1) =>
                !engine
                    .Handle(
                        who,
                        new()
                        {
                            Action = "uav",
                            Level = 5,
                            Choice = choice,
                            Revision = Read28(who).Revision,
                        }
                    )
                    .GetAwaiter()
                    .GetResult()
                    .Contains("\"error\"");
            bool Sync36(MongoId who, string code) =>
                JsonSerializer
                    .Deserialize<JsonElement>(
                        engine
                            .Handle(
                                who,
                                new()
                                {
                                    Action = "event",
                                    SupportV1 = true,
                                    Host = id.ToString(),
                                    Room = code,
                                }
                            )
                            .GetAwaiter()
                            .GetResult()
                    )
                    .GetProperty("uav")
                    .GetBoolean();
            if (
                !Queue36(id)
                || !Queue36(id, 0)
                || Read28(id).UavQueued
                || wallet.GetBalance(id) != 10
            )
                throw new Exception("UAV cancellation");
            if (
                !Queue36(id)
                || !Sync36(id, "OP2828")
                || !Sync36(id, "OP2828")
                || Sync36(peer, "OP2828")
                || wallet.GetBalance(id) != 5
                || wallet.GetBalance(peer) != 100
            )
                throw new Exception("UAV personal charge");
            void Finish36(string raidId) =>
                engine
                    .Handle(id, new(), new Raid(raidId, 500, 3, 0, "SURVIVED", "bigmap"))
                    .GetAwaiter()
                    .GetResult();
            if (
                op28.PmcMap(id.ToString(), "newday") != "bigmap"
                || op28.PmcMap(peer.ToString(), "newday") != null
                || op28.PmcMap(id.ToString(), "woods.pmc.123") != "woods"
                || op28.PmcMap(id.ToString(), "woods.scav.123") != null
                || op28.PmcMap(id.ToString(), "sandbox_start.pmc.123") != null
            )
                throw new Exception("raid map resolution");
            Finish36("newday");
            Finish36("newday");
            Finish36("stale-ticket");
            if (Read28(id).Raids.Count != 2 || Read28(id).Kills != 6)
                throw new Exception("stale ticket");
            var oldGroup36 = op28.Token(id.ToString());
            op28.Sync(id.ToString(), id.ToString(), "OP2828", true);
            Run28(id, "reused-room");
            if (op28.Token(id.ToString()) == oldGroup36)
                throw new Exception("room not rotated");
            Finish36("reused-room");
            Finish36("reused-room");
            if (Read28(id).Raids.Count != 3 || Read28(id).Kills != 9)
                throw new Exception("reused room");
            if (
                !Queue36(id)
                || Run28(id, "normal36") != 0
                || Sync36(id, "")
                || !Read28(id).UavQueued
            )
                throw new Exception("normal reservation");
            profiles[id].CharacterData.PmcData.TarCoinBalance = 3;
            odds28.InfectionPercent = 100;
            if (
                Run28(id, "broke36") != 1
                || Sync36(id, "")
                || Read28(id).UavQueued
                || wallet.GetBalance(id) != 3
            )
                throw new Exception("UAV insufficient funds");
            var incomplete36 = Read28(id);
            incomplete36.Perks = [30];
            var savedSkills = profiles[id].CharacterData.PmcData.Skills;
            profiles[id].CharacterData.PmcData.Skills = null;
            profiles[id].ExtensionData["echoSeason01"] = JsonSerializer.SerializeToElement(
                incomplete36
            );
            Finish36("missing-skills");
            if (
                Read28(id).Raids.Count != 4
                || Read28(id).Kills != 12
                || !JsonSerializer
                    .Deserialize<JsonElement>(Call(new() { Action = "view" }))
                    .TryGetProperty("economy", out _)
            )
                throw new Exception("incomplete skill data");
            Console.WriteLine("Incomplete skill data, settlement and inventory view passed");
            Console.WriteLine(
                "Stale ticket, room reuse, replay, individual UAV and insufficient TC passed"
            );
            Console.WriteLine("Daily reset, expired queue, host-first and guest queue preserved");
            profiles[id].CharacterData.PmcData.Skills = savedSkills;
            var parserFox = new SPTarkov.Server.Core.Utils.JsonUtil([
                new SPTarkov.Server.Core.Utils.Json.SptJsonConverterRegistrator(),
            ]);
            SPTarkov.Server.Core.Models.Eft.Common.LocationBase Lab(string map) =>
                parserFox.DeserializeFromFile<SPTarkov.Server.Core.Models.Eft.Common.LocationBase>(
                    System.Environment.GetEnvironmentVariable("ROT_RUNTIME")
                        + "/SPT_Data/database/locations/"
                        + map
                        + "/base.json"
                );
            var lab = Lab("laboratory");
            odds28.InfectionPercent = 0;
            op28 = new RaidEvents(
                odds28,
                cfg28,
                factory: factoryMap,
                laboratoryDark: Lab("laboratory_dark")
            );
            AccessTools.Field(typeof(Engine), "rolls").SetValue(engine, op28);
            profiles[id].ExtensionData["echoSeason01"] = JsonSerializer.SerializeToElement(
                new State { PerkMode = rules.Season }
            );
            profiles[id].CharacterData.PmcData.TarCoinBalance = 100;
            bool SetFoxScan(int on) =>
                !engine
                    .Handle(
                        id,
                        new()
                        {
                            Action = "foxUav",
                            Choice = on,
                            Level = 10,
                            Revision = Read28(id).Revision,
                        }
                    )
                    .GetAwaiter()
                    .GetResult()
                    .Contains("\"error\"");
            bool FoxSync() =>
                JsonSerializer
                    .Deserialize<JsonElement>(
                        engine
                            .Handle(
                                id,
                                new()
                                {
                                    Action = "event",
                                    FoxSupport = true,
                                    SupportV1 = true,
                                    Host = id.ToString(),
                                    Room = "",
                                }
                            )
                            .GetAwaiter()
                            .GetResult()
                    )
                    .GetProperty("uav")
                    .GetBoolean();
            void StartLab(string raid)
            {
                var res = new SPTarkov.Server.Core.Models.Eft.Match.StartLocalRaidResponseData
                {
                    ServerId = raid,
                    LocationLoot = lab,
                };
                engine
                    .StartOperation(id, new() { Location = "laboratory", PlayerSide = "Pmc" }, res)
                    .GetAwaiter()
                    .GetResult();
                if (
                    op28.Lookup(id.ToString(), raid) != 12
                    || res.LocationLoot.BossLocationSpawn.Count(b => BlackFox.IsLeader(b.BossName))
                        != 1
                )
                    throw new Exception("Booked lab wave");
            }
            if (!Order28(id, 0, 0, 2))
                throw new Exception(
                    "book Fox " + op28.AllowFoxSelection + " " + Read28(id).Revision
                );
            if (Order28(id, 0))
                throw new Exception("conflicting booking");
            if (!Order28(id, 0, 0, 0) || !Order28(id, 0, 0, 2))
                throw new Exception("cancel Fox");
            if (!Queue36(id))
                throw new Exception("infection support");
            if (!SetFoxScan(1) || !SetFoxScan(0) || !SetFoxScan(1))
                throw new Exception("enhanced support");
            Run28(id, "not-lab");
            if (Read28(id).OpDay < 0 || !Read28(id).FoxUavQueued || wallet.GetBalance(id) != 100)
                throw new Exception("wrong map consumed Fox reservation");
            StartLab("fox1");
            StartLab("fox1");
            if (
                Read28(id).OpDay >= 0
                || Read28(id).OpFreeDay < 0
                || Sync36(id, "")
                || !FoxSync()
                || !FoxSync()
                || !Read28(id).UavQueued
                || Read28(id).FoxUavQueued
                || wallet.GetBalance(id) != 90
            )
                throw new Exception("Fox scan charged incorrectly");
            if (!Order28(id, 15, 0, 2) || !SetFoxScan(1))
                throw new Exception("second hunt");
            profiles[id].CharacterData.PmcData.TarCoinBalance = 20;
            StartLab("fox2");
            if (FoxSync() || Read28(id).FoxUavQueued || wallet.GetBalance(id) != 5)
                throw new Exception("Fox fallback");
            Console.WriteLine(
                "Black Fox reservations, separate paid scans, repeat sync and low balance passed"
            );
            Console.WriteLine(
                "Operations: cancel, free, unsupported, Scav, quote, guest-first, duplicate, insufficient TC and disabled passed"
            );
        }
        Console.WriteLine("In-memory wallet, retroactive claims, limits and perks passed");
    }
}
