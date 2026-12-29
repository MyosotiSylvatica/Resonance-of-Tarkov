// Resonance of Tarkov | Original author: Echo
// Copyright (c) 2026 Echo
// SPDX-License-Identifier: MIT
// https://github.com/MyosotiSylvatica/Resonance-of-Tarkov
using System;
using System.Collections.Generic;
using System.Text.Json;
using EFT.Quests;
using EFT.SeasonalRewards;
using EFT.UI;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace Echo;

internal static class NativeRank
{
    sealed class BookLoadedHook : ModulePatch
    {
        protected override System.Reflection.MethodBase GetTargetMethod() =>
            AccessTools.DeclaredMethod(typeof(SeasonalRewardBook), "LoadAll");

        [PatchPostfix]
        private static void Postfix(SeasonalRewardBook __instance)
        {
            try
            {
                BookLoaded(__instance);
            }
            catch (System.Exception ex)
            {
                HookErrors.Report(nameof(BookLoadedHook), ex);
            }
        }
    }

    sealed class BookClosedHook : ModulePatch
    {
        protected override System.Reflection.MethodBase GetTargetMethod() =>
            AccessTools.DeclaredMethod(typeof(SeasonalRewardBook), "Dispose");

        [PatchPostfix]
        private static void Postfix(SeasonalRewardBook __instance)
        {
            try
            {
                BookClosed(__instance);
            }
            catch (System.Exception ex)
            {
                HookErrors.Report(nameof(BookClosedHook), ex);
            }
        }
    }

    sealed class SeasonOpenHook : ModulePatch
    {
        protected override System.Reflection.MethodBase GetTargetMethod() =>
            AccessTools.DeclaredMethod(typeof(SeasonsSeasonRewardsTab), "Show");

        [PatchPostfix]
        private static void Postfix(SeasonsSeasonRewardsTab __instance)
        {
            try
            {
                SeasonOpen(__instance);
            }
            catch (System.Exception ex)
            {
                HookErrors.Report(nameof(SeasonOpenHook), ex);
            }
        }
    }

    sealed class CaptionHook : ModulePatch
    {
        protected override System.Reflection.MethodBase GetTargetMethod() =>
            AccessTools.DeclaredMethod(typeof(SeasonsSeasonRewardsTab), "UpdateInfoCaption");

        [PatchPostfix]
        private static void Postfix(SeasonsSeasonRewardsTab __instance)
        {
            try
            {
                Caption(__instance);
            }
            catch (System.Exception ex)
            {
                HookErrors.Report(nameof(CaptionHook), ex);
            }
        }
    }

    sealed class DetailHook : ModulePatch
    {
        protected override System.Reflection.MethodBase GetTargetMethod() =>
            AccessTools.DeclaredMethod(typeof(SeasonalRewardDetailsView), "UpdateObtainButton");

        [PatchPostfix]
        private static void Postfix(SeasonalRewardDetailsView __instance)
        {
            try
            {
                Detail(__instance);
            }
            catch (System.Exception ex)
            {
                HookErrors.Report(nameof(DetailHook), ex);
            }
        }
    }

    sealed class TileHook : ModulePatch
    {
        protected override System.Reflection.MethodBase GetTargetMethod() =>
            AccessTools
                .GetDeclaredMethods(typeof(SeasonalRewardTileView))
                .Find(m =>
                    m.Name == "Show"
                    && m.GetParameters().Length == 2
                    && m.GetParameters()[0].ParameterType
                        == typeof(EFT.SeasonalRewards.SeasonalReward)
                );

        [PatchPostfix]
        private static void Postfix(
            SeasonalRewardTileView __instance,
            EFT.SeasonalRewards.SeasonalReward __0
        )
        {
            try
            {
                Tile(__instance, __0);
            }
            catch (System.Exception ex)
            {
                HookErrors.Report(nameof(TileHook), ex);
            }
        }
    }

    sealed class OpenedHook : ModulePatch
    {
        protected override System.Reflection.MethodBase GetTargetMethod() =>
            AccessTools.DeclaredMethod(typeof(SeasonsRanksTab), "Show");

        [PatchPostfix]
        private static void Postfix(SeasonsRanksTab __instance)
        {
            try
            {
                Opened(__instance);
            }
            catch (System.Exception ex)
            {
                HookErrors.Report(nameof(OpenedHook), ex);
            }
        }
    }

    sealed class CardHook : ModulePatch
    {
        protected override System.Reflection.MethodBase GetTargetMethod() =>
            AccessTools.DeclaredMethod(typeof(SeasonRankRewardView), "Show");

        [PatchPostfix]
        private static void Postfix(SeasonRankRewardView __instance, SeasonRankReward __0)
        {
            try
            {
                Card(__instance, __0);
            }
            catch (System.Exception ex)
            {
                HookErrors.Report(nameof(CardHook), ex);
            }
        }
    }

    static SeasonsRanksTab tab;
    static bool focus;
    static int points = -1,
        claims;
    public static bool Refresh;
    public static bool Visible =>
        tab
        && tab.isActiveAndEnabled
        && tab._selector
        && tab._selector.gameObject.activeInHierarchy;
    static readonly Dictionary<string, string> cosmetics = new()
    {
        { "6a86e6c3e2c06e0516999a2e", "6a3575e125f478c7a20f613d" },
        { "6a86e6fa3a56fd89ecb392aa", "6a3bb5add4f941ec040cc3d9" },
        { "6a86e7e3cb85635b4a798851", "6a354c14bc8aada00006655f" },
        { "6a86e8423252ca3886578b72", "6a3d258c49fe4bef39034610" },
        { "6a86e860045f00a41452bdca", "6a3d251ed055f047a20fff5f" },
    };
    static HashSet<string> owned = new();
    static readonly Dictionary<string, int> items = new()
    {
        { "6a8efdfc9f451bf884ef8c64", 0 },
        { "6a86e665de49c7f7dfbe3430", 1 },
        { "6a8efe375d4c7065fae4e1c8", 1 },
        { "6a8efe548008c8772a10ab9d", 2 },
        { "6a8efe8b5b2cbb848c78fd37", 3 },
        { "6a86e7c70b467e3f94e9bf2e", 4 },
        { "6a8efea015da1573dfe14ccd", 4 },
        { "6a8efebc334a77b10e48a2ee", 5 },
        { "6a8efece7ee39dd65086cc1e", 6 },
    };
    static SeasonsSeasonRewardsTab season;
    static SeasonalRewardDetailsView details;
    static readonly Dictionary<string, SeasonalRewardTileView> tiles = new();
    static readonly Dictionary<string, string> traders = new()
    {
        { "6a4dfeed8f8e957fd91ed127", "Peacekeeper I" },
        { "6a4dff7d183eda81ef8525a2", "Peacekeeper II" },
        { "6a4e00acbda8fdbd37db7877", "Peacekeeper III" },
        { "6a4dffde4df0ac625d7a3db1", "Ragman III" },
        { "6a4e010dd8e65128452573bb", "Peacekeeper III" },
    };
    static readonly HashSet<string> unlocked = new();
    static SeasonalRewardBook book;
    static string confirmedPmc;
    static bool reconcile;
    static bool recount;

    static void BookLoaded(SeasonalRewardBook __instance)
    {
        book = __instance;
        recount = false;
        reconcile = true;
    }

    static void BookClosed(SeasonalRewardBook __instance)
    {
        if (book?.Pointer == __instance.Pointer)
        {
            book = null;
            recount = false;
        }
    }

    // Mirror only confirmed KORD offers in the native session. Never request a second grant.
    static void SyncOffers()
    {
        reconcile = false;
        var current = book;
        if (current == null || string.IsNullOrEmpty(confirmedPmc) || unlocked.Count == 0)
            return;
        try
        {
            if (current.ProfileId != confirmedPmc || current._claims is not { } claims)
                return;
            foreach (string id in unlocked)
            {
                if (!traders.ContainsKey(id))
                    continue;
                var reward = current.GetConditional(id);
                var template = reward?.Template;
                if (
                    template == null
                    || template.Id.ToString() != id
                    || template.SeasonId.ToString() != "69e232a764dfe95549003f0f"
                    || template.Rewards?.Length != 1
                )
                    continue;
                if (!claims.IsClaimed(template.SeasonId, template.Id))
                {
                    claims.AddReward(template.SeasonId, template.Id);
                    recount = true;
                }
                if (
                    reward.QuestStatus == EQuestStatus.AvailableForFinish
                    && claims.IsClaimed(template.SeasonId, template.Id)
                )
                {
                    reward.SetStatus(EQuestStatus.Success, true, true);
                    recount = true;
                    Debug.Log("[Resonance] KORD synced " + traders[id] + " " + reward.QuestStatus);
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Resonance] KORD sync " + e.Message);
        }
    }

    public static bool SeasonVisible => season && season.isActiveAndEnabled;

    static void Caption(SeasonsSeasonRewardsTab __instance)
    {
        season = __instance;
        if (season._infoCaptionLabel)
        {
            season._infoCaptionLabel.text =
                Language.Russian ? "ЧВК PvE / Выполните условия для открытия предложений торговцев"
                : Language.English
                    ? "PvE PMC  /  Complete the listed requirements to unlock trader offers"
                : "普通 PMC  /  满足所列任务及等级条件后自动解锁商人交易";
            season._infoCaptionLabel.color = new Color(.54f, .85f, .75f);
        }
    }

    static void SeasonOpen(SeasonsSeasonRewardsTab __instance)
    {
        Caption(__instance);
        Refresh = true;
    }

    static void Detail(SeasonalRewardDetailsView __instance)
    {
        if (!__instance || __instance._reward?.Template == null || !__instance._obtainButton)
            return;
        var id = __instance._reward.Template.Id.ToString();
        if (!traders.TryGetValue(id, out var trader))
            return;
        details = __instance;
        var label = unlocked.Contains(id)
            ? (
                Language.Russian ? "Открыто / "
                : Language.English ? "Unlocked / "
                : "已解锁 / "
            ) + trader
            : (
                Language.Russian ? "Автоматически / "
                : Language.English ? "Auto unlock / "
                : "达标自动解锁 / "
            ) + trader;
        __instance._obtainButton.SetAvailability(false, label);
        __instance._obtainButton.SetLabel(label);
    }

    static void Mark(string id, SeasonalRewardTileView tile)
    {
        if (!tile)
            return;
        if (tile._lockIcon)
            tile._lockIcon.SetActive(!unlocked.Contains(id));
        if (tile._checkmarkIcon)
            tile._checkmarkIcon.SetActive(unlocked.Contains(id));
    }

    static void Tile(SeasonalRewardTileView __instance, EFT.SeasonalRewards.SeasonalReward __0)
    {
        if (__0?.Template == null)
            return;
        var id = __0.Template.Id.ToString();
        if (!traders.ContainsKey(id))
            return;
        foreach (var entry in tiles)
            if (entry.Value == __instance && entry.Key != id)
            {
                tiles.Remove(entry.Key);
                break;
            }
        tiles[id] = __instance;
        Mark(id, __instance);
    }

    public static void Install(Action<string> warn)
    {
        try
        {
            new BookLoadedHook().Enable();
        }
        catch (Exception ex)
        {
            warn("Rank BookLoaded: " + ex.Message);
        }
        try
        {
            new BookClosedHook().Enable();
        }
        catch (Exception ex)
        {
            warn("Rank BookClosed: " + ex.Message);
        }
        try
        {
            new SeasonOpenHook().Enable();
        }
        catch (Exception ex)
        {
            warn("Rank SeasonOpen: " + ex.Message);
        }
        try
        {
            new CaptionHook().Enable();
        }
        catch (Exception ex)
        {
            warn("Rank Caption: " + ex.Message);
        }
        try
        {
            new DetailHook().Enable();
        }
        catch (Exception ex)
        {
            warn("Rank Detail: " + ex.Message);
        }
        try
        {
            new TileHook().Enable();
        }
        catch (Exception ex)
        {
            warn("Rank Tile: " + ex.Message);
        }
        try
        {
            new OpenedHook().Enable();
        }
        catch (Exception ex)
        {
            warn("Rank Opened: " + ex.Message);
        }
        try
        {
            new CardHook().Enable();
        }
        catch (Exception ex)
        {
            warn("Rank Card: " + ex.Message);
        }
    }

    static void Opened(SeasonsRanksTab __instance)
    {
        tab = __instance;
        focus = Refresh = true;
    }

    static bool Got(int i) => (claims & (1 << i)) != 0;

    static void Card(SeasonRankRewardView __instance, SeasonRankReward __0)
    {
        try
        {
            if (!tab || !__instance.transform.IsChildOf(tab.transform))
                return;
            string id = __0.Id.ToString();
            if (cosmetics.TryGetValue(id, out var tpl))
            {
                if (!owned.Contains(tpl))
                    return;
            }
            else if (!items.TryGetValue(id, out int i) || !Got(i))
                return;
            if (__instance._checkmarkIcon)
                __instance._checkmarkIcon.SetActive(true);
            if (__instance._lockIcon)
                __instance._lockIcon.SetActive(false);
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[Resonance] rank card " + ex.Message);
        }
    }

    public static void Sync(JsonElement state, JsonElement data)
    {
        confirmedPmc = data.TryGetProperty("pmcId", out var pmc) ? pmc.GetString() : null;
        unlocked.Clear();
        if (data.TryGetProperty("kord", out var rows))
            foreach (var id in rows.EnumerateArray())
                unlocked.Add(id.GetString());
        reconcile = true;
        if (SeasonVisible)
            try
            {
                foreach (var pair in tiles)
                    Mark(pair.Key, pair.Value);
                Detail(details);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[Resonance] KORD " + ex.Message);
            }
        var next = new HashSet<string>();
        if (data.TryGetProperty("cosmetics", out var list))
            foreach (var item in list.EnumerateArray())
                next.Add(item.GetString());
        if (!owned.SetEquals(next))
            focus = true;
        owned = next;
        int value = state.GetProperty("Rp").GetInt32(),
            mask = 0;
        foreach (var row in state.GetProperty("Receipts").EnumerateArray())
        {
            string key = row.GetString();
            if (key?.Length == 6 && key.StartsWith("rank-") && key[5] >= '0' && key[5] <= '6')
                mask |= 1 << (key[5] - '0');
        }
        if (value != points || mask != claims)
            focus = true;
        points = value;
        claims = mask;
    }

    // An automatic unlock bypasses the normal claim event. Rebuild the menu's
    // snapshot from the live reward book once, without modifying any other claims.
    static void RefreshCounter(MenuScreen menu)
    {
        try
        {
            var controller = menu.ScreenController;
            var widget = menu._seasonWidget;
            if (controller == null || !widget || book == null)
                return;
            var profile = controller.Profile;
            var rewards = controller.SeasonalRewardController;
            if (
                profile == null
                || profile.Id != confirmedPmc
                || rewards?.SeasonalRewards?.Pointer != book.Pointer
            )
                return;
            int before = widget._data.AvailableSeasonalRewards;
            menu.RefreshSeasonWidget(profile, rewards);
            recount = false;
            Debug.Log(
                $"[Resonance] KORD menu rewards {before} -> {widget._data.AvailableSeasonalRewards}"
            );
        }
        catch (Exception ex)
        {
            recount = false;
            HookErrors.Report("KORD counter", ex);
        }
    }

    public static void Tick(MenuScreen menu)
    {
        if (reconcile)
            SyncOffers();
        if (recount && menu)
            RefreshCounter(menu);
        if (!focus || points < 0 || !Visible)
            return;
        focus = false;
        try
        {
            var selector = tab._selector;
            int start = selector.GetLoopedRank(0) == 0 ? 0 : 1;
            int rank = Report.Tier(points) + start;
            selector._playerRank = rank;
            selector.Select(rank);
            selector.Draw();
            tab.RankSelectedHandler(rank);
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[Resonance] rank selection " + ex.Message);
        }
    }

    public static void Draw()
    {
        if (points < 0 || Event.current.type != EventType.Repaint)
            return;
        int rank = Report.Tier(points);
        bool en = Language.English;
        UI.Fill(58, 535, 420, 183, 0x0a151b, .92f);
        UI.Fill(58, 535, 3, 183, 0x7ce1c0);
        UI.RankIcon(rank, 75, 547, 77);
        UI.Label(165, 544, 290, 30, "RESONANCE    /    " + CycleUI.Code, 14, 0x7ce1c0);
        UI.Label(
            165,
            572,
            288,
            44,
            Language.Local((en ? Market.English : Market.Titles)[rank]) + "    " + points + " RP",
            21,
            0xe6e6d9
        );
        UI.Label(
            77,
            629,
            118,
            36,
            Language.Russian ? "Отправлено"
                : en ? "Items sent"
                : "实物已发放",
            15,
            0xa1b3b6
        );
        UI.Label(
            77,
            666,
            375,
            34,
            (
                Language.Russian ? "Открыто обликов   "
                : en ? "Cosmetics unlocked   "
                : "已解锁外观   "
            )
                + owned.Count
                + " / 5",
            15,
            0x7ce1c0
        );
        string[] roman = { "I", "II", "III", "IV", "V", "VI", "VII" };
        for (int i = 0; i < 7; i++)
        {
            UI.Fill(193 + 38 * i, 630, 34, 34, Got(i) ? 0x296050 : 0x1a2a30);
            UI.Label(193 + 38 * i, 630, 34, 34, roman[i], 14, Got(i) ? 0xa6ffdf : 0x89999e, 1);
        }
    }
}
