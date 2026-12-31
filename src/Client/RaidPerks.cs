// Resonance of Tarkov | Original author: Echo
// Copyright (c) 2026 Echo
// SPDX-License-Identifier: MIT
// https://github.com/MyosotiSylvatica/Resonance-of-Tarkov
using System;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using Comfort.Common;
using EFT;
using EFT.HealthSystem;
using EFT.UI;
using EFT.UI.Health;
using EFT.UI.Matchmaker;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace Echo;

internal static class RaidPerks
{
    sealed class ThreeHook(System.Reflection.MethodBase target) : ModulePatch
    {
        protected override System.Reflection.MethodBase GetTargetMethod() => target;

        [PatchPostfix]
        private static void Postfix(Player.FirearmController __instance, ref bool __result)
        {
            try
            {
                Three(__instance, ref __result);
            }
            catch (System.Exception ex)
            {
                HookErrors.Report(nameof(ThreeHook), ex);
            }
        }
    }

    sealed class KnownHook(System.Reflection.MethodBase target) : ModulePatch
    {
        protected override System.Reflection.MethodBase GetTargetMethod() => target;

        [PatchPostfix]
        private static void Postfix(
            EFT.InventoryLogic.Weapon.MalfunctionState __instance,
            int __0,
            ref bool __result
        )
        {
            try
            {
                Known(__instance, __0, ref __result);
            }
            catch (System.Exception ex)
            {
                HookErrors.Report(nameof(KnownHook), ex);
            }
        }
    }

    sealed class ScavHook(System.Reflection.MethodBase target) : ModulePatch
    {
        protected override System.Reflection.MethodBase GetTargetMethod() => target;

        [PatchPostfix]
        private static void Postfix(ref bool __result)
        {
            try
            {
                Scav(ref __result);
            }
            catch (System.Exception ex)
            {
                HookErrors.Report(nameof(ScavHook), ex);
            }
        }
    }

    sealed class SideHook(System.Reflection.MethodBase target) : ModulePatch
    {
        protected override System.Reflection.MethodBase GetTargetMethod() => target;

        [PatchPrefix]
        private static void Prefix(ref ESideType __0)
        {
            try
            {
                Side(ref __0);
            }
            catch (System.Exception ex)
            {
                HookErrors.Report(nameof(SideHook), ex);
            }
        }
    }

    sealed class ProvisionHook(System.Reflection.MethodBase target) : ModulePatch
    {
        protected override System.Reflection.MethodBase GetTargetMethod() => target;

        [PatchPostfix]
        private static void Postfix(ActiveHealthController __instance, EFT.InventoryLogic.Item __0)
        {
            try
            {
                Provision(__instance, __0);
            }
            catch (System.Exception ex)
            {
                HookErrors.Report(nameof(ProvisionHook), ex);
            }
        }
    }

    sealed class InjectorHook(System.Reflection.MethodBase target) : ModulePatch
    {
        protected override System.Reflection.MethodBase GetTargetMethod() => target;

        [PatchPostfix]
        private static void Postfix(
            ActiveHealthController __instance,
            EFT.InventoryLogic.Item __0,
            IHealthEffect __result
        )
        {
            try
            {
                Injector(__instance, __0, __result);
            }
            catch (System.Exception ex)
            {
                HookErrors.Report(nameof(InjectorHook), ex);
            }
        }
    }

    sealed class BleedHook(System.Reflection.MethodBase target) : ModulePatch
    {
        protected override System.Reflection.MethodBase GetTargetMethod() => target;

        [PatchPrefix]
        private static void Prefix(ActiveHealthController __instance, ref bool __0)
        {
            try
            {
                Bleed(__instance, ref __0);
            }
            catch (System.Exception ex)
            {
                HookErrors.Report(nameof(BleedHook), ex);
            }
        }
    }

    sealed class InventoryOpenedHook(System.Reflection.MethodBase target) : ModulePatch
    {
        protected override System.Reflection.MethodBase GetTargetMethod() => target;

        [PatchPrefix]
        private static void Prefix(InventoryScreen __instance)
        {
            try
            {
                InventoryOpened(__instance);
            }
            catch (System.Exception ex)
            {
                HookErrors.Report(nameof(InventoryOpenedHook), ex);
            }
        }
    }

    sealed class InventoryClosedHook(System.Reflection.MethodBase target) : ModulePatch
    {
        protected override System.Reflection.MethodBase GetTargetMethod() => target;

        [PatchPrefix]
        private static void Prefix(InventoryScreen __instance)
        {
            try
            {
                InventoryClosed(__instance);
            }
            catch (System.Exception ex)
            {
                HookErrors.Report(nameof(InventoryClosedHook), ex);
            }
        }
    }

    sealed class ShowStatsHook(System.Reflection.MethodBase target) : ModulePatch
    {
        protected override System.Reflection.MethodBase GetTargetMethod() => target;

        [PatchPrefix]
        private static void Prefix(HealthParametersPanel __instance)
        {
            try
            {
                ShowStats(__instance);
            }
            catch (System.Exception ex)
            {
                HookErrors.Report(nameof(ShowStatsHook), ex);
            }
        }
    }

    sealed class DisplayWeightHook(System.Reflection.MethodBase target) : ModulePatch
    {
        protected override System.Reflection.MethodBase GetTargetMethod() => target;

        [PatchPrefix]
        private static void Prefix(HealthParameterPanel __instance, ref ValueStruct __0)
        {
            try
            {
                DisplayWeight(__instance, ref __0);
            }
            catch (System.Exception ex)
            {
                HookErrors.Report(nameof(DisplayWeightHook), ex);
            }
        }
    }

    sealed class SpendHook(System.Reflection.MethodBase target) : ModulePatch
    {
        protected override System.Reflection.MethodBase GetTargetMethod() => target;

        [PatchPostfix]
        private static void Postfix(Physical __instance, ref float __result)
        {
            try
            {
                Spend(__instance, ref __result);
            }
            catch (System.Exception ex)
            {
                HookErrors.Report(nameof(SpendHook), ex);
            }
        }
    }

    sealed class RestoreRateHook(System.Reflection.MethodBase target) : ModulePatch
    {
        protected override System.Reflection.MethodBase GetTargetMethod() => target;

        [PatchPostfix]
        private static void Postfix(Physical __instance, ref float __result)
        {
            try
            {
                RestoreRate(__instance, ref __result);
            }
            catch (System.Exception ex)
            {
                HookErrors.Report(nameof(RestoreRateHook), ex);
            }
        }
    }

    sealed class WearHook(System.Reflection.MethodBase target) : ModulePatch
    {
        protected override System.Reflection.MethodBase GetTargetMethod() => target;

        [PatchPostfix]
        private static void Postfix(EFT.InventoryLogic.Weapon __instance, ref float __result)
        {
            try
            {
                Wear(__instance, ref __result);
            }
            catch (System.Exception ex)
            {
                HookErrors.Report(nameof(WearHook), ex);
            }
        }
    }

    sealed class WeightHook(System.Reflection.MethodBase target) : ModulePatch
    {
        protected override System.Reflection.MethodBase GetTargetMethod() => target;

        [PatchPostfix]
        private static void Postfix(PhysicalBase __instance)
        {
            try
            {
                Weight(__instance);
            }
            catch (System.Exception ex)
            {
                HookErrors.Report(nameof(WeightHook), ex);
            }
        }
    }

    sealed class WeightAfterUpdateHook(System.Reflection.MethodBase target) : ModulePatch
    {
        protected override System.Reflection.MethodBase GetTargetMethod() => target;

        [PatchPostfix]
        private static void Postfix(PhysicalBase __instance)
        {
            try
            {
                WeightAfterUpdate(__instance);
            }
            catch (System.Exception ex)
            {
                HookErrors.Report(nameof(WeightAfterUpdateHook), ex);
            }
        }
    }

    sealed class IncomingHook(System.Reflection.MethodBase target) : ModulePatch
    {
        protected override System.Reflection.MethodBase GetTargetMethod() => target;

        [PatchPrefix]
        private static void Prefix(
            ActiveHealthController __instance,
            ref float __1,
            EFT.Ballistics.DamageInfo __2
        )
        {
            try
            {
                Incoming(__instance, ref __1, __2);
            }
            catch (System.Exception ex)
            {
                HookErrors.Report(nameof(IncomingHook), ex);
            }
        }
    }

    sealed class MotionHook(System.Reflection.MethodBase target) : ModulePatch
    {
        protected override System.Reflection.MethodBase GetTargetMethod() => target;

        [PatchPrefix]
        private static void Prefix(MovementContext __instance, ref Vector3 __0)
        {
            try
            {
                Motion(__instance, ref __0);
            }
            catch (System.Exception ex)
            {
                HookErrors.Report(nameof(MotionHook), ex);
            }
        }
    }

    sealed class FireHook(System.Reflection.MethodBase target) : ModulePatch
    {
        protected override System.Reflection.MethodBase GetTargetMethod() => target;

        [PatchPrefix]
        private static void Prefix(
            EFT.Animations.ProceduralWeaponAnimation __instance,
            ref float __0
        )
        {
            try
            {
                Fire(__instance, ref __0);
            }
            catch (System.Exception ex)
            {
                HookErrors.Report(nameof(FireHook), ex);
            }
        }
    }

    sealed class HandleHook(System.Reflection.MethodBase target) : ModulePatch
    {
        protected override System.Reflection.MethodBase GetTargetMethod() => target;

        [PatchPostfix]
        private static void Postfix(EFT.InventoryLogic.Weapon __instance, ref float __result)
        {
            try
            {
                Handle(__instance, ref __result);
            }
            catch (System.Exception ex)
            {
                HookErrors.Report(nameof(HandleHook), ex);
            }
        }
    }

    static volatile int[] selected = Array.Empty<int>();
    static Player local;
    static int role,
        capacity,
        ergo,
        card;

    static int MaxBonus() =>
        Math.Min(
            40,
            RoleEffects.CarryBonus(role, Has(52), capacity > 0)
                + (
                    card == 15 ? 15
                    : card == 30 ? -15
                    : 0
                )
        );

    static void Spend(Physical __instance, ref float __result)
    {
        if (
            initialized
            && local
            && local.IsYourPlayer
            && local.Physical?.Pointer == __instance.Pointer
        )
            __result *=
                card == 17 ? 1.2f
                : card == 12 ? .75f
                : 1f;
    }

    static void RestoreRate(Physical __instance, ref float __result)
    {
        if (
            initialized
            && local
            && local.IsYourPlayer
            && local.Physical?.Pointer == __instance.Pointer
        )
            __result *=
                card == 15 ? 1.25f
                : card == 12 ? 1.2f
                : 1f;
    }

    static void Wear(EFT.InventoryLogic.Weapon __instance, ref float __result)
    {
        if (card == 14 && heldWeapon != IntPtr.Zero && __instance.Pointer == heldWeapon)
            __result *= .7f;
    }

    static bool iron,
        steady;
    static IntPtr heldWeapon;
    static bool initialized;
    static float sprintFactor = 1f,
        walkFactor = 1f;
    internal static bool Ready => initialized;
    internal static BepInEx.Configuration.ConfigEntry<bool> Diagnostics;
    static int traced;
    static readonly string[] observations = new string[11];
    static string observedProfile;

    internal static string Observation(string profile, int index) =>
        !string.IsNullOrEmpty(profile) && observedProfile == profile ? observations[index] : null;

    internal static void Sample(int bit, string label, float before, float after)
    {
        if (initialized && bit > 1 && bit <= 1024)
        {
            int index = System.Numerics.BitOperations.TrailingZeroCount((uint)bit);
            if (observations[index] == null)
                observations[index] = $"{before:0.###} → {after:0.###}";
        }
        if (Diagnostics?.Value != true)
        {
            traced = 0;
            return;
        }
        if ((traced & bit) != 0)
            return;
        traced |= bit;
        UnityEngine.Debug.Log(
            $"[Resonance] PMC role={role} {label} {before:0.####} -> {after:0.####}"
        );
    }

    internal static bool Recon =>
        role == 3 && local && local.IsYourPlayer && local.HealthController?.IsAlive == true;

    internal static void EndRaid()
    {
        ClearFishView();
        lastFrame = -1;
        paused = null;
        usedDoses.Clear();
        lastProvision = null;
        initialized = false;
        iron = steady = false;
        card = role = capacity = ergo = 0;
        sprintFactor = walkFactor = 1f;
        traced = 0;
        Clear();
    }

    internal static void BeginRaid(JsonElement state)
    {
        if (initialized)
            return;
        Sync(state);
        if (!state.TryGetProperty("Specialization", out var raw))
            return;
        var chosen = raw.GetInt32();
        if (chosen is < 0 or > 3)
            return;
        bool sprint = state.GetProperty("Perks").EnumerateArray().Any(v => v.GetInt32() == 8);
        bool second = state.GetProperty("PerkMode").GetInt32() == 2;
        Clear();
        role = chosen;
        Array.Clear(observations, 0, observations.Length);
        observedProfile = null;
        sprintFactor = RoleEffects.Movement(role, true, sprint, second, Has(52));
        walkFactor = RoleEffects.Movement(role, false, sprint, second, false);
        if (state.TryGetProperty("Global", out var globals))
        {
            foreach (var item in globals.EnumerateArray())
            {
                switch (item.GetInt32())
                {
                    case 3:
                        walkFactor *= 1.05f;
                        sprintFactor = System.Math.Min(
                            sprintFactor * 1.05f,
                            1.15f / (sprint ? (second ? 1.15f : 1.05f) : 1f)
                        );
                        break;
                    case 4:
                        capacity = 10;
                        break;
                    case 5:
                        ergo = 15;
                        break;
                    case 19:
                        iron = true;
                        break;
                    case 20:
                        steady = true;
                        break;
                }
            }
        }
        card = state.TryGetProperty("Card", out var current) ? current.GetInt32() : 0;
        if (card is 16 or 17)
        {
            float speed = card == 16 ? 1.08f : 1.10f;
            walkFactor = Math.Min(1.2f, walkFactor * speed);
            sprintFactor = Math.Min(
                sprintFactor * speed,
                1.2f / (sprint ? (second ? 1.15f : 1.05f) : 1f)
            );
            ergo += card == 16 ? 20 : 25;
        }
        initialized = true;
        next = 0;
        UnityEngine.Debug.Log(
            $"[Resonance] Loadout ready role={role}, capacity={capacity}, ergo={ergo}, iron={iron}, steady={steady}"
        );
        Sample(1, "loadout", 0, role);
    }

    static void Incoming(
        ActiveHealthController __instance,
        ref float __1,
        EFT.Ballistics.DamageInfo __2
    )
    {
        if (
            role != 1 && !iron && card is not (15 or 16 or 17 or 30)
            || !local
            || __instance.Player != local
            || __1 <= 0
            || __2 == null
        )
            return;
        if (
            __2.DamageType
            is EDamageType.Bullet
                or EDamageType.Blunt
                or EDamageType.Melee
                or EDamageType.Explosion
                or EDamageType.GrenadeFragment
                or EDamageType.Landmine
                or EDamageType.Sniper
                or EDamageType.Impact
                or EDamageType.Btr
                or EDamageType.Artillery
                or EDamageType.ThermobaricExplosion
                or EDamageType.MachineGunner
                or EDamageType.SniperBlackDivision
        )
        {
            float scale = Math.Max(
                .65f,
                1f
                    - (role == 1 ? .15f : 0)
                    - (iron ? .10f : 0)
                    + (
                        card switch
                        {
                            15 => -.10f,
                            16 => -.15f,
                            17 => .20f,
                            30 => .15f,
                            _ => 0f,
                        }
                    )
            );
            Sample(2, "direct damage", __1, __1 * scale);
            __1 *= scale;
        }
    }

    static void Motion(MovementContext __instance, ref Vector3 __0)
    {
        if (
            !initialized
            || (walkFactor == 1f && sprintFactor == 1f)
            || !local
            || local.MovementContext?.Pointer != __instance.Pointer
        )
            return;
        var state = local.CurrentStateName;
        if (
            state is not (EPlayerState.Run or EPlayerState.Sprint or EPlayerState.ProneMove)
            || !__instance.IsGrounded
            || __instance.MovementDirection.sqrMagnitude < .0001f
        )
            return;
        bool sprint = state == EPlayerState.Sprint;
        float factor = sprint ? sprintFactor : walkFactor;
        float d = __0.x * __0.x + __0.z * __0.z;
        if (d <= 0)
            return;
        if (observations[sprint ? 2 : 3] == null || Diagnostics?.Value == true)
            Sample(
                sprint ? 4 : 8,
                sprint ? "sprint XZ" : "walk XZ",
                MathF.Sqrt(d),
                MathF.Sqrt(d) * factor
            );
        __0.x *= factor;
        __0.z *= factor;
    }

    static void Fire(EFT.Animations.ProceduralWeaponAnimation __instance, ref float __0)
    {
        if (
            role != 2 && !steady && card is not (16 or 17)
            || !local
            || local.ProceduralWeaponAnimation?.Pointer != __instance.Pointer
        )
            return;
        float scale = Math.Max(
            .65f,
            1f
                - (role == 2 ? .15f : 0)
                - (steady ? .10f : 0)
                - (
                    card == 16 ? .15f
                    : card == 17 ? .25f
                    : 0
                )
        );
        Sample(16, "shot strength", __0, __0 * scale);
        __0 *= scale;
    }

    static void Handle(EFT.InventoryLogic.Weapon __instance, ref float __result)
    {
        if (heldWeapon != IntPtr.Zero && __instance.Pointer == heldWeapon)
        {
            int gain = Math.Min(40, ergo + (role == 3 ? 20 : 0));
            Sample(32, "ergonomics", __result, __result + gain);
            __result += gain;
        }
    }

    // Modify only the local PMC's two magazine skill multipliers; never edit global configuration.
    sealed class Drill
    {
        SkillManager.FloatBuff target;
        float original,
            adjusted;

        public void Release()
        {
            var old = target;
            target = null;
            if (old == null)
                return;
            try
            {
                if (old.Value == adjusted)
                    old.Value = original;
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogWarning("[Resonance] Mag drill cleanup: " + e.Message);
            }
        }

        public void Apply(SkillManager.FloatBuff next)
        {
            if (next == null)
                return;
            if (target?.Pointer != next.Pointer)
            {
                Release();
                target = next;
            }
            else if (next.Value == adjusted)
                return;
            original = next.Value;
            adjusted =
                card == 14
                    ? (1 + original) * (role == 2 ? 1.50f : 1.35f) - 1
                    : RoleEffects.Drill(original);
            next.Value = adjusted;
            Sample(
                this == load ? 64 : 128,
                this == load ? "pack buff" : "unpack buff",
                original,
                next.Value
            );
        }
    }

    static readonly Drill load = new(),
        unload = new();
    static PhysicalBase body;
    static float aim = -1,
        nextShake,
        noise,
        voice,
        next;
    static readonly System.Random rng = new();

    static bool Has(int i) => Array.IndexOf(selected, i) >= 0;

    public static void Sync(JsonElement state)
    {
        if (initialized)
            return;
        if (state.TryGetProperty("PerkMode", out var mode))
            selected =
                mode.GetInt32() == 2
                    ? state
                        .GetProperty("Perks")
                        .EnumerateArray()
                        .Select(p => p.GetInt32())
                        .ToArray()
                    : Array.Empty<int>();
    }

    sealed record MenuLoadout(string Profile, int Bonus);

    static volatile MenuLoadout stash;
    static MenuLoadout lastPlan;
    static HealthParametersPanel statsPanel;
    static InventoryScreen inventoryScreen;
    static IntPtr shownWeight;
    static float lastDisplay;
    static bool uiWarning;

    internal static void SyncMenu(JsonElement root, JsonElement state)
    {
        if (initialized)
            return;
        Sync(state);
        if (!root.TryGetProperty("pmcId", out var id) || !root.TryGetProperty("day", out var day))
        {
            stash = null;
            return;
        }
        bool live = SeasonClock.Active(root, day.GetInt32());
        int choice =
            live && state.GetProperty("Level").GetInt32() >= 5
                ? state.GetProperty("Specialization").GetInt32()
                : 0;
        bool logistics =
            live
            && state.TryGetProperty("Global", out var events)
            && events.EnumerateArray().Any(e => e.GetInt32() == 4);
        stash = new MenuLoadout(
            id.GetString(),
            RoleEffects.CarryBonus(choice, live && Has(52), logistics)
        );
    }

    static void InventoryOpened(InventoryScreen __instance)
    {
        inventoryScreen = __instance;
    }

    static void InventoryClosed(InventoryScreen __instance)
    {
        if (inventoryScreen == __instance)
        {
            inventoryScreen = null;
            statsPanel = null;
            shownWeight = IntPtr.Zero;
        }
    }

    static void ShowStats(HealthParametersPanel __instance)
    {
        statsPanel = __instance;
        shownWeight = __instance._weight?.Pointer ?? IntPtr.Zero;
        lastDisplay = 0;
    }

    static void DisplayWeight(HealthParameterPanel __instance, ref ValueStruct __0)
    {
        if (shownWeight == IntPtr.Zero || __instance.Pointer != shownWeight || !statsPanel)
            return;
        try
        {
            var profile = inventoryScreen ? inventoryScreen._profile : null;
            if (
                profile == null
                || profile.Side == EPlayerSide.Savage
                || profile.Inventory == null
                || profile.Inventory.Pointer != statsPanel._inventory?.Pointer
            )
                return;
            int bonus;
            float physical = 0;
            if (initialized)
            {
                if (
                    !local
                    || !local.IsYourPlayer
                    || local.ProfileId != profile.Id
                    || local.HealthController?.IsAlive != true
                )
                    return;
                bonus = MaxBonus();
                // Never display a hypothetical raid bonus before the physics write has succeeded.
                if (body == null || applied == null || body.Pointer != local.Physical?.Pointer)
                    return;
                // Inventory can refresh between the native reset and the physics postfix.
                // Reconcile the actual limits before reading them, without firing another dirty event.
                if (!writing && !Matches(body))
                    Weight(body);
                physical = body.BaseOverweightLimits.y;
                if (physical <= 0 || physical != applied[0].y)
                    return;
            }
            else
            {
                var plan = stash;
                var world = Singleton<GameWorld>.Instance;
                if (
                    plan == null
                    || string.IsNullOrEmpty(plan.Profile)
                    || plan.Profile != profile.Id
                    || world && world.MainPlayer
                )
                    return;
                bonus = plan.Bonus;
            }
            float raw = __0.Maximum;
            __0.Maximum = RoleEffects.DisplayLimit(raw, bonus, physical);
            if (bonus > 0 && lastDisplay != __0.Maximum)
            {
                lastDisplay = __0.Maximum;
                UnityEngine.Debug.Log(
                    $"[Resonance] {(initialized ? "Raid" : "Stash")} weight UI raw={raw} bonus={bonus} max={lastDisplay}"
                );
            }
        }
        catch (Exception e)
        {
            if (!uiWarning)
                UnityEngine.Debug.LogWarning("[Resonance] weight UI: " + e.Message);
            uiWarning = true;
        }
    }

    public static void Web(string text)
    {
        try
        {
            var root = JsonSerializer.Deserialize<JsonElement>(text);
            if (root.ValueKind == JsonValueKind.String)
                root = JsonSerializer.Deserialize<JsonElement>(root.GetString());
            if (root.TryGetProperty("s", out var s))
                SyncMenu(root, s);
        }
        catch (Exception) { }
    }

    static int reloadFrame = -1;
    static bool dropMag;

    static void Three(Player.FirearmController __instance, ref bool __result)
    {
        if (
            __result
            || !initialized
            || !local
            || !Has(41)
            || !local.IsYourPlayer
            || local.HandsController?.Pointer != __instance.Pointer
        )
            return;
        if (reloadFrame != Time.frameCount)
        {
            reloadFrame = Time.frameCount;
            dropMag = rng.Next(100) < 15;
        }
        __result = dropMag;
    }

    static void Known(
        EFT.InventoryLogic.Weapon.MalfunctionState __instance,
        int __0,
        ref bool __result
    )
    {
        if (
            __result
            || !initialized
            || !local
            || !Has(38)
            || !local.IsYourPlayer
            || local.RaidId != __0
        )
            return;
        if (
            __instance == null
            || __instance.State == EFT.InventoryLogic.Weapon.EMalfunctionState.None
        )
            return;
        if (
            local.HandsController?.Item?.TryCast<EFT.InventoryLogic.Weapon>()?.MalfState?.Pointer
            == __instance.Pointer
        )
            __result = true;
    }

    // Both callbacks can run for one use. Only the consuming PMC owns this effect.
    static readonly System.Collections.Generic.HashSet<string> usedDoses = new();
    static ActiveHealthController.ZombieInfection paused;
    static float resumeAt;

    static bool OwnController(ActiveHealthController hp)
    {
        var world = Singleton<GameWorld>.Instance;
        var p = world ? world.MainPlayer : null;
        return p
            && p.IsYourPlayer
            && p.Profile != null
            && p.Profile.Side != EPlayerSide.Savage
            && p.ActiveHealthController?.Pointer == hp.Pointer
            && hp.IsAlive;
    }

    static void Injector(
        ActiveHealthController __instance,
        EFT.InventoryLogic.Item __0,
        IHealthEffect __result
    )
    {
        if (!initialized || __0 == null || __result == null)
            return;
        try
        {
            var tpl = __0.StringTemplateId;
            if (
                tpl != Market.Antidote && tpl != Market.BlueBlood
                || !OwnController(__instance)
                || !usedDoses.Add(__0.Id.ToString())
            )
                return;
            var list = __instance._effects;
            if (paused != null)
            {
                bool present = false;
                for (int k = 0; k < list.Count; k++)
                    if (list[k].Pointer == paused.Pointer && !paused.Residual)
                    {
                        present = true;
                        break;
                    }
                if (!present)
                    paused = null;
            }
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var z = list[i].TryCast<ActiveHealthController.ZombieInfection>();
                if (z == null || z.Residual)
                    continue;
                bool ours = paused?.Pointer == z.Pointer;
                if (tpl == Market.Antidote)
                {
                    if (ours)
                    {
                        z.UnPauseEffect();
                        paused = null;
                    }
                    z.ForceResidue();
                }
                else if (ours || paused == null && z.Active && !z.WasPaused)
                {
                    if (!ours)
                    {
                        z.PauseEffect();
                        paused = z;
                    }
                    resumeAt = Time.time + 120f;
                }
            }
        }
        catch (Exception ex)
        {
            UnityEngine.Debug.LogWarning("[Resonance] injector: " + ex.Message);
        }
    }

    static void ResumeInfection()
    {
        var target = paused;
        paused = null;
        try
        {
            var world = Singleton<GameWorld>.Instance;
            var hp = world ? world.MainPlayer?.ActiveHealthController : null;
            if (hp == null || !OwnController(hp))
                return;
            var list = hp._effects;
            for (int i = 0; i < list.Count; i++)
                if (list[i].Pointer == target.Pointer && !target.Residual)
                {
                    target.UnPauseEffect();
                    break;
                }
        }
        catch (Exception ex)
        {
            UnityEngine.Debug.LogWarning("[Resonance] resume infection: " + ex.Message);
        }
    }

    static string lastProvision;

    static int lastFrame;

    // Present only the local fish perk as a native HealthRate buff. No stim is applied.
    static IntPtr describedFish;
    static int fishId;
    static float nextFishCheck;
    static bool traceFish;

    static void ClearFishView()
    {
        fishView = null;
        describedFish = IntPtr.Zero;
        fishId = 0;
        nextFishCheck = 0;
        traceFish = false;
    }

    static void CheckFishView()
    {
        if (fishView == null || Time.unscaledTime < nextFishCheck)
            return;
        nextFishCheck = Time.unscaledTime + 1f;
        try
        {
            var world = Singleton<GameWorld>.Instance;
            var hp = world ? world.MainPlayer?.ActiveHealthController : null;
            if (hp == null)
                return;
            var list = hp._effects;
            for (int i = 0; i < list.Count; i++)
            {
                var e = list[i];
                if (e == null || e.Pointer != describedFish || e.Id != fishId)
                    continue;
                if (e.Residual)
                    break;
                if (traceFish)
                {
                    traceFish = false;
                    UnityEngine.Debug.Log(
                        $"[Resonance] fish followup id={fishId} active={e.Active} remaining={e.CurStateTimeLeft} descriptor={fishView[0].TimeLeft}"
                    );
                }
                return;
            }
            ClearFishView();
        }
        catch (Exception ex)
        {
            HookErrors.Report("fish lifetime", ex);
        }
    }

    static Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<EffectDescription> fishView;

    sealed class FishViewHook : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.DeclaredMethod(
                typeof(ActiveHealthController.Effect),
                "get_DisplayableVariations"
            );

        [PatchPostfix]
        static void Postfix(
            ActiveHealthController.Effect __instance,
            ref Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<EffectDescription> __result
        )
        {
            try
            {
                if (!initialized || !Has(29) || __instance == null)
                    return;
                var fish =
                    __instance.TryCast<ActiveHealthController.PerkHealthRegenerationEffect>();
                if (fish == null || fish.Residual || !OwnController(fish.HealthController))
                    return;
                if (fishView != null && describedFish == fish.Pointer && fish.Id == fishId)
                {
                    __result = fishView;
                    return;
                }
                if (fish._healthPerSecond != 2f || Math.Abs(fish.WorkStateTime - 600f) > 0.1f)
                    return;
                var settings = new EffectsSettings.StimulatorSettings.StimulatorBuffSettings
                {
                    BuffType = EStimulatorBuffType.HealthRate,
                    Chance = 1f,
                    Delay = 0f,
                    Duration = fish.WorkStateTime,
                    Value = fish._healthPerSecond,
                    AbsoluteValue = true,
                    SkillName = "",
                };
                var type = StimulatorHelper.BuffType(settings);
                var name = StimulatorHelper.BuffName(settings);
                if (type == null || string.IsNullOrEmpty(name))
                    return;
                var buffs = new Il2CppSystem.Collections.Generic.List<SimpleBuffDescription>();
                var view = new EffectDescription(fish.Cast<IHealthEffect>(), true, buffs);
                if (view.WholeTime == null)
                    return;
                buffs.Add(new BuffDescription(name, view.WholeTime, settings.Duration));
                view.Type = type;
                view.Buffs = buffs;
                view.BuffType = EffectDescription.EBuffType.Stimulant;
                fishView =
                    new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<EffectDescription>(
                        new[] { view }
                    );
                describedFish = fish.Pointer;
                fishId = fish.Id;
                traceFish = true;
                nextFishCheck = Time.unscaledTime + 5f;
                __result = fishView;
                UnityEngine.Debug.Log(
                    $"[Resonance] fish native HealthRate view={type.Name} remaining={view.TimeLeft}"
                );
            }
            catch (Exception ex)
            {
                HookErrors.Report("fish HealthRate display", ex);
            }
        }
    }

    static void TraceRegen(ActiveHealthController hp)
    {
        try
        {
            var list = hp._effects;
            int count = 0;
            for (int i = 0; i < list.Count; i++)
            {
                var e = list[i]?.TryCast<ActiveHealthController.PerkHealthRegenerationEffect>();
                if (e == null || e.Residual)
                    continue;
                count++;
                UnityEngine.Debug.Log(
                    $"[Resonance] fish regen id={e.Id} rate={e._healthPerSecond} remaining={e.CurStateTimeLeft} active={e.Active} body={e.BodyPart} type={e.Type?.Name}"
                );
            }
            if (count != 1)
                UnityEngine.Debug.LogWarning($"[Resonance] fish regen effect count={count}");
        }
        catch (Exception ex)
        {
            HookErrors.Report("native regen check", ex);
        }
    }

    static void Provision(ActiveHealthController __instance, EFT.InventoryLogic.Item __0)
    {
        if (!initialized || __0 == null || (!Has(19) && !Has(29)))
            return;
        try
        {
            var perk = Season.ProvisionPerk(__0.StringTemplateId);
            if (perk < 0 || !Has(perk))
                return;
            var world = Singleton<GameWorld>.Instance;
            var p = world ? world.MainPlayer : null;
            if (
                !p
                || !p.IsYourPlayer
                || p.Profile == null
                || p.Profile.Side == EPlayerSide.Savage
                || p.ActiveHealthController?.Pointer != __instance.Pointer
                || !__instance.IsAlive
            )
                return;
            var id = __0.Id;
            if (lastProvision == id && lastFrame == Time.frameCount)
                return;
            lastFrame = Time.frameCount;
            lastProvision = id;
            bool ok;
            if (perk == 19)
                ok = __instance.ApplyPerkPainkiller(240f);
            else
            {
                // A refresh may keep the same native effect. Preserve its live description.
                ok =
                    __instance.ApplyPerkTimedRates<ActiveHealthController.PerkHealthRegenerationEffect>(
                        2f,
                        0f,
                        0f,
                        600f
                    );
                __instance.ChangeHydration(15f, null);
                TraceRegen(__instance);
            }
            UnityEngine.Debug.Log(
                $"[Resonance] provision source=ApplyPerkItemUseEffects perk={perk} tpl={__0.StringTemplateId} timedEffect={ok}"
            );
        }
        catch (Exception ex)
        {
            UnityEngine.Debug.LogWarning("[Resonance] provision: " + ex.Message);
        }
    }

    public static void Install(Action<string> log)
    {
        try
        {
            new FishViewHook().Enable();
        }
        catch (Exception ex)
        {
            log("fish HealthRate display unavailable: " + ex.Message);
        }
        void Patch(Type t, string name, string handler, bool after = false, Type[] args = null)
        {
            try
            {
                var method =
                    AccessTools.DeclaredMethod(t, name, args)
                    ?? throw new MissingMethodException(name);
                switch (handler)
                {
                    case nameof(Three):
                        new ThreeHook(method).Enable();
                        break;
                    case nameof(Known):
                        new KnownHook(method).Enable();
                        break;
                    case nameof(Scav):
                        new ScavHook(method).Enable();
                        break;
                    case nameof(Side):
                        new SideHook(method).Enable();
                        break;
                    case nameof(Provision):
                        new ProvisionHook(method).Enable();
                        break;
                    case nameof(Injector):
                        new InjectorHook(method).Enable();
                        break;
                    case nameof(Bleed):
                        new BleedHook(method).Enable();
                        break;
                    case nameof(InventoryOpened):
                        new InventoryOpenedHook(method).Enable();
                        break;
                    case nameof(InventoryClosed):
                        new InventoryClosedHook(method).Enable();
                        break;
                    case nameof(ShowStats):
                        new ShowStatsHook(method).Enable();
                        break;
                    case nameof(DisplayWeight):
                        new DisplayWeightHook(method).Enable();
                        break;
                    case nameof(Spend):
                        new SpendHook(method).Enable();
                        break;
                    case nameof(RestoreRate):
                        new RestoreRateHook(method).Enable();
                        break;
                    case nameof(Wear):
                        new WearHook(method).Enable();
                        break;
                    case nameof(Weight):
                        new WeightHook(method).Enable();
                        break;
                    case nameof(WeightAfterUpdate):
                        new WeightAfterUpdateHook(method).Enable();
                        break;
                    case nameof(Incoming):
                        new IncomingHook(method).Enable();
                        break;
                    case nameof(Motion):
                        new MotionHook(method).Enable();
                        break;
                    case nameof(Fire):
                        new FireHook(method).Enable();
                        break;
                    case nameof(Handle):
                        new HandleHook(method).Enable();
                        break;
                    default:
                        throw new MissingMethodException(handler);
                }
            }
            catch (Exception e)
            {
                log(handler + " unavailable: " + e.Message);
            }
        }
        Patch(typeof(Player.FirearmController), "ShouldForceQuickReload", nameof(Three), true);
        foreach (var methodName in new[] { "IsKnownMalfunction", "IsKnownMalfType" })
            Patch(
                typeof(EFT.InventoryLogic.Weapon.MalfunctionState),
                methodName,
                nameof(Known),
                true,
                new[] { typeof(int) }
            );
        Patch(typeof(MatchMakerSideSelectionScreen), "get_ScavAvailable", nameof(Scav), true);
        Patch(typeof(MatchMakerSideSelectionScreen), "SetSelectedSide", nameof(Side));
        Patch(typeof(ActiveHealthController), "ApplyPerkItemUseEffects", nameof(Provision), true);
        // Food perks settle only through ApplyPerkItemUseEffects. DoMedEffect is for injectors.
        Patch(typeof(ActiveHealthController), "DoMedEffect", nameof(Injector), true);
        Patch(
            typeof(ActiveHealthController),
            "DoBleed",
            nameof(Bleed),
            false,
            new[] { typeof(bool), typeof(EBodyPart) }
        );
        foreach (
            var show in typeof(InventoryScreen)
                .GetMethods(
                    BindingFlags.Instance
                        | BindingFlags.Public
                        | BindingFlags.NonPublic
                        | BindingFlags.DeclaredOnly
                )
                .Where(m => m.Name == "Show")
        )
            Patch(
                typeof(InventoryScreen),
                "Show",
                nameof(InventoryOpened),
                false,
                show.GetParameters().Select(p => p.ParameterType).ToArray()
            );
        Patch(typeof(InventoryScreen), "Close", nameof(InventoryClosed));
        Patch(typeof(HealthParametersPanel), "Show", nameof(ShowStats));
        Patch(typeof(HealthParameterPanel), "SetParameterValue", nameof(DisplayWeight));
        Patch(typeof(Physical), "get_PerkStaminaConsumptionMultiplier", nameof(Spend), true);
        Patch(typeof(Physical), "get_PerkStaminaRestorationMultiplier", nameof(RestoreRate), true);
        Patch(typeof(EFT.InventoryLogic.Weapon), "GetDurabilityLossOnShot", nameof(Wear), true);
        Patch(typeof(PhysicalBase), "UpdateWeightLimits", nameof(Weight), true);
        Patch(typeof(PhysicalBase), "OnWeightUpdated", nameof(Weight));
        // Keep the prefix for native calculations and restore limits reset during the update.
        Patch(typeof(PhysicalBase), "OnWeightUpdated", nameof(WeightAfterUpdate), true);
        Patch(
            typeof(ActiveHealthController),
            "ApplyDamage",
            nameof(Incoming),
            false,
            new[] { typeof(EBodyPart), typeof(float), typeof(EFT.Ballistics.DamageInfo) }
        );
        Patch(
            typeof(MovementContext),
            "ApplyMotion",
            nameof(Motion),
            false,
            new[] { typeof(Vector3), typeof(float) }
        );
        Patch(
            typeof(EFT.Animations.ProceduralWeaponAnimation),
            "Shoot",
            nameof(Fire),
            false,
            new[] { typeof(float) }
        );
        Patch(typeof(EFT.InventoryLogic.Weapon), "get_ErgonomicsTotal", nameof(Handle), true);
    }

    static void Scav(ref bool __result)
    {
        if (Has(45))
            __result = false;
    }

    static void Side(ref ESideType __0)
    {
        if (Has(45) && __0 != ESideType.Pmc)
            __0 = ESideType.Pmc;
    }

    static void Bleed(ActiveHealthController __instance, ref bool __0)
    {
        if (!__0 && Has(47) && local && __instance.Player == local)
            __0 = true;
    }

    static bool Mine(PhysicalBase p) => local && body != null && p.Pointer == body.Pointer;

    static Vector2[] applied,
        baseline;
    static bool writing;
    static float nextLimits;

    static bool Same(Vector2 a, Vector2 b) => a.x == b.x && a.y == b.y;

    static bool Matches(PhysicalBase p) =>
        applied != null
        && Same(p.BaseOverweightLimits, applied[0])
        && Same(p.WalkOverweightLimits, applied[1])
        && Same(p.SprintOverweightLimits, applied[2])
        && Same(p.WalkSpeedOverweightLimits, applied[3]);

    static Vector2[] ReadLimits(PhysicalBase p) =>
        new[]
        {
            p.BaseOverweightLimits,
            p.WalkOverweightLimits,
            p.SprintOverweightLimits,
            p.WalkSpeedOverweightLimits,
        };

    static void WriteLimits(PhysicalBase p, Vector2[] values)
    {
        p.BaseOverweightLimits = values[0];
        p.WalkOverweightLimits = values[1];
        p.SprintOverweightLimits = values[2];
        p.WalkSpeedOverweightLimits = values[3];
    }

    public static void LateWeight()
    {
        if (!initialized || writing || body == null || applied == null || !local)
            return;
        try
        {
            if (
                local.Physical?.Pointer == body.Pointer
                && !Same(body.BaseOverweightLimits, applied[0])
                && local.HealthController?.IsAlive == true
            )
                Weight(body);
        }
        catch (Exception ex)
        {
            if (!uiWarning)
                UnityEngine.Debug.LogWarning("[Resonance] late weight: " + ex.Message);
            uiWarning = true;
        }
    }

    static void WeightAfterUpdate(PhysicalBase __instance) => Weight(__instance);

    static void Weight(PhysicalBase __instance)
    {
        if (
            writing
            || !Mine(__instance)
            || role != 1 && capacity == 0 && !Has(52) && card is not (15 or 30)
            || Matches(__instance)
        )
            return;
        int start = RoleEffects.WeightDelta(role, Has(52), false),
            max = MaxBonus();
        var p = __instance;
        var values = ReadLimits(p);
        baseline ??= new Vector2[4];
        for (int i = 0; i < 4; i++)
        {
            var prior = applied == null ? new Vector2(float.NaN, float.NaN) : applied[i];
            var v = values[i];
            if (v.x != prior.x)
                baseline[i].x = v.x;
            if (v.y != prior.y)
                baseline[i].y = v.y;
            if (baseline[i].y <= 0)
                continue;
            float low = RoleEffects.Limit(v.x, prior.x, start);
            float high = RoleEffects.Limit(v.y, prior.y, max);
            values[i] = new Vector2(low, max < 0 ? Math.Max(low + .1f, high) : high);
        }
        writing = true;
        try
        {
            bool changed = applied == null || !Same(applied[0], values[0]);
            WriteLimits(p, values);
            applied = values;
            Sample(1024, "weight threshold", baseline[0].x, p.BaseOverweightLimits.x);
            Sample(256, "weight limit", baseline[0].y, p.BaseOverweightLimits.y);
            if (changed)
                UnityEngine.Debug.Log(
                    $"[Resonance] Local PMC weight base={baseline[0].y} bonus={max} max={p.BaseOverweightLimits.y}"
                );
        }
        finally
        {
            writing = false;
        }
    }

    static void Clear()
    {
        heldWeapon = IntPtr.Zero;
        load.Release();
        unload.Release();
        var old = body;
        body = null;
        try
        {
            if (old != null && local && applied != null && baseline != null)
            {
                var values = ReadLimits(old);
                for (int i = 0; i < values.Length; i++)
                {
                    if (values[i].x == applied[i].x)
                        values[i].x = baseline[i].x;
                    if (values[i].y == applied[i].y)
                        values[i].y = baseline[i].y;
                }
                WriteLimits(old, values);
                old.MarkWeightAsDirty();
            }
        }
        catch (Exception e)
        {
            UnityEngine.Debug.LogWarning("[Resonance] limits cleanup: " + e.Message);
        }
        local = null;
        baseline = applied = null;
        aim = -1;
    }

    public static void Tick()
    {
        if (initialized && fishView != null)
            CheckFishView();
        if (paused != null && Time.time >= resumeAt)
            ResumeInfection();
        var plan = stash;
        if (!initialized && plan != lastPlan)
        {
            lastPlan = plan;
            try
            {
                if (
                    statsPanel
                    && statsPanel.isActiveAndEnabled
                    && inventoryScreen
                    && inventoryScreen.isActiveAndEnabled
                )
                    statsPanel.UpdateMainHealthAndStats();
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogWarning("[Resonance] weight refresh: " + ex.Message);
            }
        }
        if (!initialized)
            return;
        if (
            card is not (12 or 14 or 15 or 16 or 17 or 30)
            && role == 0
            && !iron
            && !steady
            && capacity == 0
            && ergo == 0
            && walkFactor == 1f
            && !Has(38)
            && !Has(41)
            && !Has(39)
            && !Has(40)
            && !Has(44)
            && !Has(47)
            && !Has(52)
        )
        {
            if (body != null || local)
                Clear();
            return;
        }
        float now = Time.unscaledTime;
        if (now < next)
            return;
        next = now + .15f;
        try
        {
            var world = Singleton<GameWorld>.Instance;
            var p = world ? world.MainPlayer : null;
            if (
                !p
                || !p.gameObject.activeInHierarchy
                || !p.IsYourPlayer
                || p.Profile == null
                || p.Profile.Side == EPlayerSide.Savage
                || p.HealthController == null
                || !p.HealthController.IsAlive
            )
            {
                if (body != null || local)
                    Clear();
                return;
            }
            if (p != local || body != null && body.Pointer != p.Physical?.Pointer)
            {
                Clear();
                local = p;
                observedProfile = p.Profile.Id;
                noise = now + rng.Next(45, 101);
                voice = now + rng.Next(60, 121);
                nextShake = 0;
            }
            if (
                (Has(52) || role == 1 || capacity > 0 || card is 15 or 30)
                && p.Physical != null
                && (
                    body == null
                    || now >= nextLimits
                    || applied != null && !Same(body.BaseOverweightLimits, applied[0])
                )
            )
            {
                body = p.Physical;
                nextLimits = now + .5f;
                if (!Matches(body))
                {
                    Weight(body);
                    if (applied != null && Matches(body))
                    {
                        body.MarkWeightAsDirty();
                        if (
                            statsPanel
                            && statsPanel.isActiveAndEnabled
                            && inventoryScreen
                            && inventoryScreen.isActiveAndEnabled
                        )
                            statsPanel.UpdateMainHealthAndStats();
                    }
                }
            }
            if (role == 3 || ergo > 0 || card == 14)
                heldWeapon = p.HandsController?.Item?.Pointer ?? IntPtr.Zero;
            if ((role == 2 || card == 14) && p.Skills != null)
            {
                load.Apply(p.Skills.MagDrillsLoadSpeed);
                unload.Apply(p.Skills.MagDrillsUnloadSpeed);
            }
            if (Has(44) && p.ProceduralWeaponAnimation?.IsAiming == true)
            {
                if (aim < 0)
                    aim = now;
                if (now - aim >= 3 && now >= nextShake && p.ActiveHealthController != null)
                {
                    nextShake = now + 2;
                    var hp = p.ActiveHealthController;
                    hp.ApplyPerkTremor(2.1f);
                    hp.ApplyPerkTunnelVision(2.1f);
                    hp.ApplyPerkPain(2.1f);
                }
            }
            else
                aim = -1;
            if (Has(39) && now >= noise)
            {
                noise = now + rng.Next(45, 101);
                var s = UnityEngine.Object.FindObjectOfType<GUISounds>();
                if (s)
                    s.PlayUISound(
                        new[]
                        {
                            EUISoundType.BackpackOpen,
                            EUISoundType.MenuInstallMag,
                            EUISoundType.MenuOpenContainer,
                        }[rng.Next(3)]
                    );
            }
            if (Has(40) && now >= voice)
            {
                voice = now + rng.Next(60, 121);
                p.Say(
                    new[]
                    {
                        EPhraseTrigger.OnMutter,
                        EPhraseTrigger.OnFirstContact,
                        EPhraseTrigger.OnFight,
                    }[rng.Next(3)],
                    true,
                    0,
                    default,
                    100,
                    false,
                    default
                );
            }
        }
        catch (Exception e)
        {
            next = now + 5;
            UnityEngine.Debug.LogWarning("[Resonance] " + e.Message);
        }
    }
}
