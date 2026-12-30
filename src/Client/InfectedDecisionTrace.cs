// Resonance of Tarkov | Original author: Echo
// Copyright (c) 2026 Echo
// SPDX-License-Identifier: MIT
// https://github.com/MyosotiSylvatica/Resonance-of-Tarkov
using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using Comfort.Common;
using EFT;
using EFT.Ballistics;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace Echo;

// Observe the live AI on the host. Never call GetDecision() from a probe:
// evaluating the native attack layer can itself change the decision being studied.
internal static class InfectedDecisionTrace
{
    const string Prefix = "[InfectedAI]";
    const int MaxWindowsPerRaid = 20;
    const float WindowSeconds = 3f;
    const float CooldownSeconds = 6f;
    const float SampleInterval = 0.25f;

    static ConfigEntry<bool> enabled;
    static DamageHook hook;
    static int mainThread;
    static bool attempted;
    static int worldId;
    static BotOwner subject;
    static int window;
    static float hitTime;
    static float nextWindow;
    static float nextSample;
    static int additionalHits;
    static Vector3 lastPosition;
    static IntPtr previousTarget;
    static int targetSequence;
    static float nextBaseline;

    readonly record struct Baseline(
        float Time,
        Vector3 Position,
        BotLogicDecision? Decision,
        IntPtr Target
    );

    static readonly Dictionary<int, Baseline> prior = new();

    internal static void Install(Client plugin)
    {
        enabled = plugin.Config.Bind(
            "Diagnostics",
            "Infected decision trace",
            false,
            "Host only. Trace infected AI for 3 seconds after a projectile hit. "
                + "Up to 20 traces per raid. / 仅 AI 主机，记录感染者中弹后 3 秒的决策，每局最多 20 次。"
        );
    }

    sealed class DamageHook : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            typeof(BotOwner).GetMethod(
                nameof(BotOwner.OnApplyDamage),
                new[] { typeof(EBodyPart), typeof(float), typeof(DamageInfo) }
            ) ?? throw new MissingMethodException(nameof(BotOwner), nameof(BotOwner.OnApplyDamage));

        [PatchPrefix]
        static void BeforeDamage(BotOwner __instance, EBodyPart __0, float __1, DamageInfo __2)
        {
            // No writes to __instance or to any arguments. Unity reads are main-thread only.
            if (Environment.CurrentManagedThreadId != mainThread || enabled?.Value != true)
                return;
            try
            {
                if (
                    __1 <= 0
                    || __2 == null
                    || __2.DamageType is not (EDamageType.Bullet or EDamageType.Blunt)
                )
                    return;
                ObserveHit(__instance, __0, __1, __2.DamageType);
            }
            catch (Exception ex)
            {
                HookErrors.Report(nameof(InfectedDecisionTrace) + ".hit", ex);
            }
        }
    }

    static bool IsInfected(WildSpawnType role) =>
        role
            is WildSpawnType.infectedAssault
                or WildSpawnType.infectedScreamer
                or WildSpawnType.infectedCivil
                or WildSpawnType.infectedPmc
                or WildSpawnType.infectedLaborant;

    static BotLogicDecision? LastAction(StandartBotBrain brain)
    {
        var decision = brain?.LastDecision;
        return decision != null && decision.HasValue ? decision.Value : null;
    }

    // A damage callback can follow other hit processing. Keep one independent
    // pre-hit observation; never infer a prior decision from the callback alone.
    static void RememberBaseline(GameWorld world, float now)
    {
        nextBaseline = now + 0.5f;
        prior.Clear();
        var players = world.AllAlivePlayersList;
        if (players == null)
            return;
        int limit = Math.Min(players.Count, 64);
        for (int i = 0; i < limit; i++)
        {
            var player = players[i];
            if (!player || !player.IsAI)
                continue;
            var bot = player.AIData?.BotOwner;
            if (!bot || !IsInfected(bot.Role) || bot.IsDead)
                continue;
            prior[bot.GetInstanceID()] = new Baseline(
                now,
                bot.Position,
                LastAction(bot.Brain),
                bot.Memory?.GoalEnemy?.Pointer ?? IntPtr.Zero
            );
        }
    }

    static void ObserveHit(BotOwner bot, EBodyPart part, float damage, EDamageType kind)
    {
        var world = Singleton<GameWorld>.Instance;
        if (!world || !bot || world.GetInstanceID() != worldId)
            return;
        if (subject)
        {
            if (subject == bot)
                additionalHits++;
            return;
        }
        float now = Time.unscaledTime;
        if (window >= MaxWindowsPerRaid || now < nextWindow)
            return;
        var role = bot.Role;
        if (!IsInfected(role))
            return;

        window++;
        nextWindow = now + CooldownSeconds;
        hitTime = now;
        nextSample = now + SampleInterval;
        additionalHits = targetSequence = 0;
        previousTarget = IntPtr.Zero;
        lastPosition = bot.Position;
        subject = bot;
        Debug.Log(
            $"{Prefix} trace={window} bot={bot.GetInstanceID()} role={role} hit={kind} part={part} damage={damage:F1}"
        );
        if (
            prior.TryGetValue(bot.GetInstanceID(), out var baseline)
            && now - baseline.Time <= 0.75f
        )
        {
            previousTarget = baseline.Target;
            targetSequence = previousTarget == IntPtr.Zero ? 0 : 1;
            lastPosition = baseline.Position;
            Debug.Log(
                $"{Prefix} trace={window} t={baseline.Time - now:F2} before=true "
                    + $"decision={baseline.Decision?.ToString() ?? "unknown"} target={targetSequence}"
            );
        }
        prior.Clear();
        Sample(now);
    }

    static void Sample(float now)
    {
        var brain = subject.Brain;
        string action = LastAction(brain)?.ToString() ?? "unknown";
        var strategy = brain?.BaseBrain;
        string mode =
            strategy?.TryCast<InfectedLayersStrategy>()?.CurrentZombieMode.ToString()
            ?? strategy?.TryCast<InfectedScreamerLayersStrategy>()?.CurrentZombieMode.ToString()
            ?? "unknown";
        var enemy = subject.Memory?.GoalEnemy;
        var position = subject.Position;
        var step = position - lastPosition;
        string target = "none";
        if (enemy != null)
        {
            // Track changes without writing player names, profile IDs or world coordinates.
            if (previousTarget != enemy.Pointer)
                targetSequence++;
            var toward = enemy.EnemyLastPosition - lastPosition;
            string along =
                toward.sqrMagnitude > 0.001f
                    ? Vector3.Dot(step, toward.normalized).ToString("F2")
                    : "unknown";
            target = $"{targetSequence} visible={enemy.IsVisible} along={along}";
        }
        previousTarget = enemy?.Pointer ?? IntPtr.Zero;
        lastPosition = position;
        Debug.Log(
            $"{Prefix} trace={window} t={now - hitTime:F2} mode={mode} decision={action} "
                + $"target={target} step={step.magnitude:F2} extraHits={additionalHits}"
        );
    }

    internal static void Tick()
    {
        if (enabled?.Value != true && !attempted)
            return;
        try
        {
            if (enabled?.Value == true && !attempted)
            {
                attempted = true;
                mainThread = Environment.CurrentManagedThreadId;
                hook = new DamageHook();
                hook.Enable();
                Debug.Log($"{Prefix} enabled. Waiting for infected projectile hits on this host.");
            }
            if (enabled?.Value != true)
            {
                attempted = false;
                subject = null;
                prior.Clear();
                if (hook?.IsActive == true)
                    hook.Disable();
                hook = null;
                return;
            }
            if (hook?.IsActive != true)
                return;
            var current = Singleton<GameWorld>.Instance;
            int currentId = current ? current.GetInstanceID() : 0;
            if (worldId != currentId)
            {
                subject = null;
                worldId = currentId;
                prior.Clear();
                window = 0;
                nextWindow = nextBaseline = 0f;
            }
            if (!current)
                return;
            float now = Time.unscaledTime;
            if (!subject)
            {
                if (window < MaxWindowsPerRaid && now >= nextBaseline && now >= nextWindow - 0.5f)
                    RememberBaseline(current, now);
                return;
            }
            if (now < nextSample)
                return;
            if (subject.IsDead || now - hitTime > WindowSeconds)
            {
                Debug.Log($"{Prefix} trace={window} end={(subject.IsDead ? "dead" : "timeout")}");
                subject = null;
                return;
            }
            nextSample = now + SampleInterval;
            Sample(now);
        }
        catch (Exception ex)
        {
            subject = null;
            HookErrors.Report(nameof(InfectedDecisionTrace), ex);
        }
    }
}
