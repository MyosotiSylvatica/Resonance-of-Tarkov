// Resonance of Tarkov | Original author: Echo
// Copyright (c) 2026 Echo
// SPDX-License-Identifier: MIT
// https://github.com/MyosotiSylvatica/Resonance-of-Tarkov
using System;
using EFT.InputSystem;
using EFT.UI;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Echo;

internal static class ModalInput
{
    sealed class MenuCommandHook : ModulePatch
    {
        protected override System.Reflection.MethodBase GetTargetMethod() =>
            AccessTools.DeclaredMethod(typeof(MenuScreen), "TranslateCommand");

        [PatchPrefix]
        private static bool Prefix(ECommand __0, ref InputNode.ETranslateResult __result)
        {
            try
            {
                return Filter(__0, ref __result);
            }
            catch (System.Exception ex)
            {
                HookErrors.Report(nameof(MenuCommandHook), ex);
                return true;
            }
        }
    }

    static EventSystem suspended;
    static GameObject selected;
    static int releaseFrame = -1;
    static bool active;
    public static bool EscapeRequested;
    public static bool Blocked => active || releaseFrame >= 0;

    public static void Install()
    {
        new MenuCommandHook().Enable();
    }

    // Suppress native commands only while the modal owns input.
    static bool Filter(ECommand __0, ref InputNode.ETranslateResult __result)
    {
        if (!Blocked)
            return true;
        if (active && __0 == ECommand.Escape)
            EscapeRequested = true;
        __result = InputNode.ETranslateResult.BlockAll;
        return false;
    }

    public static void Enter()
    {
        active = true;
        releaseFrame = -1;
        EscapeRequested = false;
        Pause();
    }

    static void Pause()
    {
        if (suspended)
            return;
        var current = EventSystem.current;
        if (!current || !current.isActiveAndEnabled)
            return;
        selected = current.currentSelectedGameObject;
        suspended = current;
        current.enabled = false;
    }

    public static void Exit()
    {
        active = false;
        EscapeRequested = false;
        releaseFrame = Time.frameCount + 2;
    }

    public static void Tick()
    {
        if (active)
        {
            Pause();
            return;
        }
        if (releaseFrame < 0 || Time.frameCount < releaseFrame)
            return;
        if (
            Input.GetMouseButton(0)
            || Input.GetMouseButton(1)
            || Input.GetMouseButton(2)
            || Input.GetKey(KeyCode.Escape)
        )
            return;
        Restore();
    }

    public static void Restore(bool restoreFocus = true)
    {
        active = false;
        EscapeRequested = false;
        releaseFrame = -1;
        var previous = suspended;
        var focus = selected;
        suspended = null;
        selected = null;
        if (!previous)
            return;
        previous.enabled = true;
        if (restoreFocus && focus && focus.activeInHierarchy && EventSystem.current == previous)
            previous.SetSelectedGameObject(focus);
    }
}

internal static class SoundFx
{
    static GUISounds sounds;
    static float retry,
        hoverTime;
    static int last = -1,
        seen = -1;
    static readonly AudioClip[] paper = new AudioClip[3];
    static bool paperFailed;

    public static void Paper(int kind)
    {
        if (paperFailed)
            return;
        try
        {
            if (!sounds)
                sounds = UnityEngine.Object.FindObjectOfType<GUISounds>();
            if (!sounds)
                return;
            var source = sounds.GetComponent<AudioSource>();
            if (!source || !source.isActiveAndEnabled)
                return;
            if (!paper[kind])
            {
                const int rate = 24000;
                int ticks = kind == 0 ? 14 : 1,
                    len = kind == 0 ? 1500
                    : kind == 1 ? 4400
                    : 2300;
                float[] data = new float[(ticks - 1) * 1272 + len];
                var rng = new System.Random(351 + kind);
                for (int n = 0; n < ticks; n++)
                {
                    double low = 0,
                        prev = 0,
                        gain = .32 + .18 * rng.NextDouble();
                    for (int j = 0; j < len; j++)
                    {
                        double u = (double)j / len,
                            t = (double)j / rate;
                        low += .42 * (rng.NextDouble() - .5 - low);
                        prev += .16 * (low - prev);
                        double env =
                            Math.Sin(Math.PI * Math.Pow(u, kind == 1 ? .95 : .55)) * (1 - u);
                        data[n * 1272 + j] += (float)(
                            gain
                            * ((low - prev) * env + .16 * Math.Sin(1450 * t) * Math.Exp(-170 * t))
                        );
                    }
                }
                var clip = AudioClip.Create("Resonance paper " + kind, data.Length, 1, rate, false);
                if (
                    !clip.SetData(
                        (Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<float>)data,
                        0
                    )
                )
                {
                    UnityEngine.Object.Destroy(clip);
                    paperFailed = true;
                    return;
                }
                paper[kind] = clip;
            }
            source.PlayOneShot(paper[kind], .65f);
        }
        catch
        {
            paperFailed = true;
        }
    }

    static AudioClip links;

    public static void Curse()
    {
        try
        {
            if (!sounds)
                sounds = UnityEngine.Object.FindObjectOfType<GUISounds>();
            if (!sounds)
                return;
            if (!links)
            {
                // Short overlapping metal impacts, generated once for the reveal.
                const int rate = 24000;
                var samples = new float[14000];
                var random = new System.Random(35);
                foreach (int start in new[] { 0, 790, 1650, 1920, 2980, 4840, 7180 })
                {
                    double f = 780 + random.Next(870);
                    for (int j = 0; j < 6200; j++)
                    {
                        double t = j / (double)rate;
                        samples[start + j] += (float)(
                            (
                                .14 * Math.Sin(6.283 * t * f)
                                + .09 * Math.Sin(14.81 * t * f)
                                + .05 * Math.Sin(22.37 * t * f)
                            ) * Math.Exp(-24 * t)
                            + .32 * (random.NextDouble() - .5) * Math.Exp(-190 * t)
                        );
                    }
                }
                links = AudioClip.Create("Echo chain snap", samples.Length, 1, rate, false);
                if (
                    !links.SetData(
                        (Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<float>)samples,
                        0
                    )
                )
                {
                    UnityEngine.Object.Destroy(links);
                    links = null;
                    throw new InvalidOperationException();
                }
            }
            var source = sounds.GetComponent<AudioSource>();
            if (source && source.isActiveAndEnabled)
                source.PlayOneShot(links, .48f);
            else
                Play(EUISoundType.SeasonBPRankButtonClick);
        }
        catch
        {
            Play(EUISoundType.SeasonBPRankButtonClick);
        }
    }

    public static void Play(EUISoundType sound)
    {
        try
        {
            if (!sounds)
            {
                if (Time.unscaledTime < retry)
                    return;
                retry = Time.unscaledTime + 3;
                sounds = UnityEngine.Object.FindObjectOfType<GUISounds>();
            }
            if (sounds)
                sounds.PlayUISound(sound);
        }
        catch (Exception e)
        {
            sounds = null;
            retry = Time.unscaledTime + 15;
            Console.WriteLine("[Echo UI] " + e.Message);
        }
    }

    public static bool Click(int x, int y, int w, int h, bool hit)
    {
        if (Event.current.type == EventType.Repaint && UI.Hover(x, y, w, h))
        {
            int key = x * 1024 + y;
            if (last != key && Time.unscaledTime >= hoverTime)
            {
                Play(
                    w == 588 ? EUISoundType.SeasonWidgetButtonHover
                    : h == 64 ? EUISoundType.SeasonModifierHover
                    : EUISoundType.ButtonOver
                );
                hoverTime = Time.unscaledTime + .11f;
            }
            seen = key;
        }
        if (hit)
            Play(
                w == 518 ? EUISoundType.SeasonWidgetButtonClick
                : x == 1294 ? EUISoundType.MenuEscape
                : h == 86 || h == 116 ? EUISoundType.SeasonSmallRewardChooseButtonClick
                : y == 680 ? EUISoundType.SeasonPageTurnButtonClick
                : h == 78 ? EUISoundType.MenuCheckBox
                : h == 54 && x == 526 ? EUISoundType.SeasonBPRankButtonClick
                : EUISoundType.ButtonClick
            );
        return hit;
    }

    public static void EndFrame()
    {
        if (Event.current.type != EventType.Repaint)
            return;
        last = seen;
        seen = -1;
    }

    public static void Response(string action, bool success)
    {
        if (action == "view")
            return;
        Play(
            !success ? EUISoundType.ErrorMessage
            : action == "claim" ? EUISoundType.BattlePassRewardReceived
            : action == "perks" ? EUISoundType.SeasonModificatorOnButtonClick
            : EUISoundType.TradeOperationComplete
        );
    }
}
