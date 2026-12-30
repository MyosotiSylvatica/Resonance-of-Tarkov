// Resonance of Tarkov | Original author: Echo
// Copyright (c) 2026 Echo
// SPDX-License-Identifier: MIT
// https://github.com/MyosotiSylvatica/Resonance-of-Tarkov
using System;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using EFT.UI;
using Il2CppInterop.Runtime.Attributes;
using SPTushonka.Common.Http;
using UnityEngine;

namespace Echo;

internal sealed class PassSample(string label)
{
    readonly string stage = label;
    internal static BepInEx.Configuration.ConfigEntry<bool> Enabled;
    internal static readonly PassSample Logic = new("Update"),
        Gui = new("OnGUI"),
        Scan = new("UAV capture");
    int calls;
    long ticks,
        peak,
        bytes;

    internal Sample Start() => Enabled?.Value == true ? new Sample(this) : default;

    internal readonly struct Sample : IDisposable
    {
        readonly PassSample owner;
        readonly long start,
            allocated;

        internal Sample(PassSample owner)
        {
            this.owner = owner;
            allocated = GC.GetAllocatedBytesForCurrentThread();
            start = System.Diagnostics.Stopwatch.GetTimestamp();
        }

        public void Dispose()
        {
            if (owner == null)
                return;
            try
            {
                long elapsed = System.Diagnostics.Stopwatch.GetTimestamp() - start;
                owner.bytes += GC.GetAllocatedBytesForCurrentThread() - allocated;
                owner.ticks += elapsed;
                owner.peak = Math.Max(owner.peak, elapsed);
                if (++owner.calls < 300)
                    return;
                double ms = 1000.0 / System.Diagnostics.Stopwatch.Frequency;
                string line =
                    $"[Resonance] {owner.stage} n={owner.calls} avg={owner.ticks * ms / owner.calls:F3}ms peak={owner.peak * ms:F3}ms managed={owner.bytes / owner.calls}B/call";
                owner.calls = 0;
                owner.bytes = owner.ticks = owner.peak = 0;
                Debug.Log(line);
            }
            catch (Exception ex)
            {
                HookErrors.Report("sample", ex);
            }
        }
    }
}

internal static class HookErrors
{
    static readonly System.Collections.Generic.HashSet<string> seen = new();

    internal static void Report(string name, Exception ex)
    {
        try
        {
            lock (seen)
            {
                if (!seen.Add(name))
                    return;
            }
            System.Console.WriteLine("[Resonance] " + name + " " + ex);
        }
        catch { }
    }
}

public sealed class SeasonMenu(IntPtr ptr) : MonoBehaviour(ptr)
{
    MenuScreen menu;
    float nextEndLookup,
        nextMenuLookup;

    [HideFromIl2Cpp]
    bool MenuActive() =>
        menu
        && menu.isActiveAndEnabled
        && menu._playButton
        && menu._playButton.gameObject.activeInHierarchy;

    [HideFromIl2Cpp]
    void ProbeScreens(float now)
    {
        if (MenuActive())
        {
            nextEndLookup = 0;
            return;
        }
        bool needMenu = !menu && now >= nextMenuLookup;
        bool needEnd = !end && now >= nextEndLookup;
        if (!needMenu && !needEnd)
            return;
        long start = System.Diagnostics.Stopwatch.GetTimestamp();
        if (needMenu)
        {
            menu = UnityEngine.Object.FindObjectOfType<MenuScreen>();
            nextMenuLookup = now + 2;
        }
        long mid = System.Diagnostics.Stopwatch.GetTimestamp();
        if (needEnd && !MenuActive())
        {
            end = UnityEngine.Object.FindObjectOfType<EFT.UI.SessionEnd.SessionEndUI>();
            nextEndLookup = now + 2;
        }
        long stop = System.Diagnostics.Stopwatch.GetTimestamp();
        double scale = 1000d / System.Diagnostics.Stopwatch.Frequency;
        if ((stop - start) * scale >= 5)
            UnityEngine.Debug.Log(
                $"[Resonance] screen lookup menuMs={(mid - start) * scale:F2} endMs={(stop - mid) * scale:F2}"
            );
    }

    float next,
        refreshAt;
    bool shown;
    bool shopWasOpen;

    [HideFromIl2Cpp]
    static bool ShopOpen()
    {
        var ui = ItemUiContext.Instance;
        if (!ui)
            return false;
        var window = ui.BrowserWindow;
        return window
            && window.isActiveAndEnabled
            && window.BrowserType == EFT.UI.Browser.EBrowserType.Shop;
    }

    EFT.UI.SessionEnd.SessionEndUI end;
    float pollUntil,
        nextPoll;
    bool onResults;
    bool reporting,
        queued,
        painted;
    string token = "",
        seen = "";
    int finished;
    float catchup,
        nextOpen;

    [HideFromIl2Cpp]
    void Acknowledge()
    {
        painted = true;
        queued = false;
        pollUntil = catchup = 0;
        if (token == "" || token == seen)
            return;
        seen = token;
        var payload = JsonSerializer.Serialize(new { Action = "reportSeen", Room = token });
        _ = Task.Run(async () =>
        {
            try
            {
                await RequestHandler.PostJsonAsync("/echo/v17/pass", payload);
            }
            catch (Exception ex)
            {
                Console.WriteLine("[Resonance] report ack " + ex.Message);
            }
        });
    }

    float reportStart;
    JsonElement report;

    [HideFromIl2Cpp]
    void CloseReport()
    {
        queued = reporting = false;
        ModalInput.Exit();
    }

    [HideFromIl2Cpp]
    void ShowReport()
    {
        if (shown || reporting || report.ValueKind != JsonValueKind.Object)
            return;
        reportStart = Time.unscaledTime;
        reporting = true;
        painted = false;
        ModalInput.Enter();
    }

    int previous = -1,
        teamVersion = -1;
    bool pendingTeam;
    string actionInFlight = "view";

    [HideFromIl2Cpp]
    void ClosePanel()
    {
        shown = false;
        ModalInput.Exit();
        Inspect.Clear();
    }

    readonly Dashboard panel = new();
    string status = "Resonance of Tarkov";
    Task<JsonElement> pending;
    bool requireRefresh;
    JsonElement root;

    public void LateUpdate()
    {
        try
        {
            RaidPerks.LateWeight();
        }
        catch (Exception ex)
        {
            HookErrors.Report("weight", ex);
        }
    }

    public void Update()
    {
        try
        {
            TickMenu();
        }
        catch (Exception ex)
        {
            HookErrors.Report("update", ex);
        }
    }

    [HideFromIl2Cpp]
    void TickMenu()
    {
        using var sample = PassSample.Logic.Start();
        EventHud.Tick();
        InfectedDecisionTrace.Tick();
        RaidPerks.Tick();
        if ((menu || shown || reporting || shopWasOpen || ModalInput.Blocked) && ShopOpen())
        {
            Banner.Suspend();
            shopWasOpen = true;
            if (shown)
                ClosePanel();
            if (reporting)
            {
                CloseReport();
                queued = !painted;
            }
            if (ModalInput.Blocked)
                ModalInput.Restore(false);
            return;
        }
        if (shopWasOpen)
        {
            if (Input.GetMouseButton(0) || Input.GetKey(KeyCode.Escape))
                return;
            shopWasOpen = false;
        }
        ModalInput.Tick();
        if (reporting && Input.GetKeyDown(KeyCode.Space))
            reportStart = Time.unscaledTime - 4;
        if (
            reporting
            && (
                ModalInput.EscapeRequested
                || Input.GetKeyDown(KeyCode.Escape)
                || Input.GetKeyDown(KeyCode.F7)
            )
        )
        {
            CloseReport();
            return;
        }
        if (shown && (ModalInput.EscapeRequested || Input.GetKeyDown(KeyCode.Escape)))
        {
            ClosePanel();
            SoundFx.Play(EUISoundType.MenuEscape);
            return;
        }
        if (finished != EventHud.Finished)
        {
            finished = EventHud.Finished;
            nextEndLookup = nextMenuLookup = 0;
            refreshAt = next = nextPoll = 0;
            pollUntil = catchup = Time.unscaledTime + 120;
        }
        if (Time.unscaledTime >= next)
        {
            next = Time.unscaledTime + 0.5f;
            try
            {
                var world = Comfort.Common.Singleton<EFT.GameWorld>.Instance;
                if (
                    world
                    && world.MainPlayer
                    && world.MainPlayer.HealthController?.IsAlive == true
                    && !shown
                    && Time.unscaledTime >= catchup
                )
                {
                    next = Time.unscaledTime + 2;
                    onResults = false;
                    refreshAt = 0;
                    return;
                }
            }
            catch (Exception)
            {
                next = Time.unscaledTime + 2;
                return;
            }
            if (!menu && !end)
                next = Time.unscaledTime + 2;
            ProbeScreens(Time.unscaledTime);
        }
        bool atMenu = MenuActive();
        NativeRank.Tick(atMenu ? menu : null);
        bool ranks = NativeRank.Visible || NativeRank.SeasonVisible;
        if (ranks && NativeRank.Refresh && pending == null)
        {
            NativeRank.Refresh = false;
            Send("view");
        }
        bool results = !atMenu && end && end.isActiveAndEnabled;
        if (!atMenu && !results && reporting)
        {
            CloseReport();
            queued = true;
        }
        if ((results || atMenu) && !shown && !reporting && Input.GetKeyDown(KeyCode.F7))
            ShowReport();
        if (results && !onResults)
        {
            pollUntil = Time.unscaledTime + 90;
            nextPoll = 0;
            nextOpen = Time.unscaledTime + .45f;
        }
        if (!results && onResults && pollUntil > 0)
            catchup = Time.unscaledTime + 45;
        if (queued && (results || atMenu) && !ranks && Time.unscaledTime >= nextOpen)
            ShowReport();
        onResults = results;
        if (!atMenu || shown || reporting || ranks)
            Banner.Suspend();
        else if (Banner.Tick(menu, root, pending != null))
        {
            panel.Reset();
            shown = true;
            ModalInput.Enter();
            Send("view");
        }
        if (!atMenu)
        {
            if (shown)
                ClosePanel();
            refreshAt = 0;
            if (!results && !ranks && pending?.IsCompleted != true)
                return;
            if (
                results
                && pending == null
                && Time.unscaledTime < pollUntil
                && Time.unscaledTime >= nextPoll
            )
            {
                nextPoll = Time.unscaledTime + 3;
                Send("view");
            }
        }
        if (
            results
            && pendingTeam
            && pending == null
            && Time.unscaledTime >= refreshAt
            && Time.unscaledTime >= nextPoll
        )
        {
            nextPoll = Time.unscaledTime + 15;
            Send("view");
        }
        if (atMenu && !shown && pending == null && Time.unscaledTime >= refreshAt)
        {
            refreshAt = Time.unscaledTime + (Time.unscaledTime < catchup ? 3 : 120);
            Send("view");
        }
        if (pending != null && pending.IsCompleted)
        {
            bool ok = false;
            try
            {
                var json = pending.GetAwaiter().GetResult();
                if (json.TryGetProperty("error", out var error))
                {
                    status = error.GetString();
                    Debug.LogWarning(
                        $"[Resonance] report sync action={actionInFlight} stage=server"
                    );
                }
                else
                {
                    var state = json.GetProperty("s");
                    root = json;
                    ok = true;
                    requireRefresh = false;
                    status =
                        json.TryGetProperty("msg", out var message)
                        && message.ValueKind == JsonValueKind.String
                            ? message.GetString()
                            : "";
                    if (
                        string.IsNullOrEmpty(status)
                        && state.TryGetProperty("Last", out var last)
                        && last.ValueKind == JsonValueKind.String
                    )
                        status = last.GetString();
                    try
                    {
                        int count = state.GetProperty("Raids").GetArrayLength();
                        state.TryGetProperty("Report", out report);
                        pendingTeam =
                            state.TryGetProperty("TeamLog", out var logs)
                            && logs.EnumerateArray()
                                .Any(x => !x.GetProperty("Closed").GetBoolean());
                        if (pendingTeam)
                            refreshAt = Math.Min(refreshAt, Time.unscaledTime + 15);
                        if (state.TryGetProperty("TeamVersion", out var tv))
                        {
                            int value = tv.GetInt32();
                            if (teamVersion >= 0 && value > teamVersion && previous == count)
                            {
                                try
                                {
                                    EFT.Communications.NotificationManager.DisplayMessageNotification(
                                        state.GetProperty("TeamNotice").GetString()
                                    );
                                }
                                catch (Exception) { }
                            }
                            teamVersion = value;
                        }
                        token = state.TryGetProperty("PendingReport", out var ticket)
                            ? ticket.GetString() ?? ""
                            : "";
                        if (
                            report.ValueKind == JsonValueKind.Object
                            && (token != "" ? token != seen : previous >= 0 && count > previous)
                        )
                        {
                            queued = true;
                            if (results || atMenu)
                                nextOpen = Math.Max(nextOpen, Time.unscaledTime + .1f);
                        }
                        previous = count;
                    }
                    catch (Exception e)
                    {
                        SyncWarning("report", e);
                    }
                    if (
                        state.TryGetProperty("SeasonIndex", out var season31)
                        && season31.ValueKind == JsonValueKind.Number
                        && season31.TryGetInt32(out var season)
                        && season >= 0
                    )
                        CycleUI.Index = season;
                    try
                    {
                        if (actionInFlight == "loadout")
                            panel.StoredDraft(state.GetProperty("Revision").GetInt32());
                    }
                    catch (Exception e)
                    {
                        SyncWarning("draft", e);
                    }
                    try
                    {
                        NativeRank.Sync(state, json);
                    }
                    catch (Exception e)
                    {
                        SyncWarning("rank", e);
                    }
                    try
                    {
                        RaidPerks.SyncMenu(json, state);
                    }
                    catch (Exception e)
                    {
                        SyncWarning("perks", e);
                    }
                }
            }
            catch (Exception ex)
            {
                string stage = ex switch
                {
                    MenuSync.Fault f => f.Step,
                    JsonException => "json",
                    TimeoutException or OperationCanceledException => "timeout",
                    System.Net.Http.HttpRequestException or System.IO.IOException => "network",
                    _ => "request",
                };
                SyncWarning(stage, ex);
                if (actionInFlight != "view")
                    requireRefresh = true;
                status =
                    "["
                    + stage
                    + "] "
                    + (
                        requireRefresh
                            ? (
                                Language.English ? "Unconfirmed. Refresh before retry"
                                : Language.Russian ? "Нет подтверждения. Обновите данные"
                                : "操作未确认，请刷新核对后再试"
                            )
                        : stage == "protocol"
                            ? (
                                Language.English ? "Check client/server versions"
                                : Language.Russian ? "Проверьте версии клиента и сервера"
                                : "请核对客户端和服务端版本"
                            )
                        : (
                            Language.English ? "Refresh failed. Retry in main menu"
                            : Language.Russian ? "Ошибка обновления. Повторите в меню"
                            : "刷新失败，请在主菜单重试"
                        )
                    );
            }
            finally
            {
                pending = null;
            }
            if (shown)
                SoundFx.Response(actionInFlight, ok);
        }
    }

    [HideFromIl2Cpp]
    void SyncWarning(string step, Exception e)
    {
        var detail =
            e is MenuSync.Fault ? e.Message
            : e is JsonException j ? j.Path
            : e.GetBaseException().GetType().Name;
        Debug.LogWarning(
            $"[Resonance] report sync action={actionInFlight} stage={step} type={e.GetType().Name} detail={detail}"
        );
    }

    [HideFromIl2Cpp]
    void Send(string action, int index = -1, int level = 0, int lane = 0)
    {
        if (pending != null || requireRefresh && action != "view")
            return;
        actionInFlight = action;
        int revision =
            root.ValueKind == JsonValueKind.Object
                ? root.GetProperty("s").GetProperty("Revision").GetInt32()
                : 0;
        string payload = JsonSerializer.Serialize(
            new
            {
                Action = action,
                Choice = index,
                Level = level,
                Track = lane,
                Revision = revision,
                Picks = panel.Picks,
                LobbyRequired = EventHud.LobbyRequired,
                AtMenu = MenuActive(),
            }
        );
        pending = Task.Run(() =>
            MenuSync.Fetch(
                action,
                a =>
                    RequestHandler.PostJsonAsync(
                        "/echo/v17/pass",
                        a == action ? payload : "{\"Action\":\"snapshot\"}"
                    ),
                Catalog.Names.Length
            )
        );
        status = "SYNC ...";
    }

    public void OnDisable()
    {
        Banner.Release();
        shopWasOpen = reporting = shown = false;
        try
        {
            ModalInput.Restore();
        }
        catch (Exception ex)
        {
            HookErrors.Report("restore", ex);
        }
        try
        {
            Inspect.Clear();
        }
        catch (Exception ex)
        {
            HookErrors.Report("inspect", ex);
        }
        try
        {
            Pulse.Reset();
        }
        catch (Exception ex)
        {
            HookErrors.Report("pulse", ex);
        }
    }

    public void OnGUI()
    {
        try
        {
            DrawMenu();
        }
        catch (Exception ex)
        {
            HookErrors.Report("gui", ex);
        }
    }

    [HideFromIl2Cpp]
    void DrawMenu()
    {
        using var sample = PassSample.Gui.Start();
        Pulse.Draw();
        EventHud.DrawObjective();

        if (
            !NativeRank.Visible
            && !reporting
            && !onResults
            && (
                !menu
                || !menu.isActiveAndEnabled
                || !menu._playButton
                || !menu._playButton.gameObject.activeInHierarchy
            )
        )
            return;
        if (shopWasOpen || ShopOpen())
            return;
        var matrix = GUI.matrix;
        int depth = GUI.depth;
        var tint = GUI.color;
        try
        {
            GUI.depth = -900;
            GUI.color = Color.white;
            float scale = Math.Min(Screen.width / 1440f, Screen.height / 810f);
            var origin = new Vector3(
                (Screen.width - 1440 * scale) / 2,
                (Screen.height - 810 * scale) / 2,
                0
            );
            GUI.matrix = Matrix4x4.TRS(origin, Quaternion.identity, new Vector3(scale, scale, 1));
            if (reporting)
            {
                bool done = Report.Draw(
                    report,
                    Time.unscaledTime - reportStart,
                    Dashboard.Honor(root.GetProperty("s"))
                );
                if (!painted && Event.current.type == EventType.Repaint)
                    Acknowledge();
                if (done)
                    CloseReport();
                return;
            }
            if (NativeRank.Visible)
            {
                NativeRank.Draw();
                return;
            }
            if (onResults)
                return;
            if (!shown)
            {
                if (
                    !NativeRank.SeasonVisible
                    && Banner.ShowClassicTile
                    && ClassicBanner.Draw(root, pending != null)
                )
                {
                    panel.Reset();
                    shown = true;
                    ModalInput.Enter();
                    Send("view");
                }
                return;
            }
            if (Event.current.type == EventType.Repaint)
            {
                GUI.color = Color.black;
                GUI.DrawTexture(new Rect(-3000, -2000, 7500, 5000), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
            panel.Paint(root, status, pending != null, Send, ClosePanel);
        }
        catch (Exception ex)
        {
            if (reporting)
            {
                queued = false;
                CloseReport();
            }
            if (shown)
            {
                shown = false;
                ModalInput.Restore();
                Inspect.Clear();
            }
            HookErrors.Report("menu", ex);
        }
        finally
        {
            SoundFx.EndFrame();
            GUI.color = tint;
            GUI.depth = depth;
            GUI.matrix = matrix;
        }
    }
}
