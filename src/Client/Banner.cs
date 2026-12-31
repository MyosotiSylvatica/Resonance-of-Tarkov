// Resonance of Tarkov | Original author: Echo
// Copyright (c) 2026 Echo
// SPDX-License-Identifier: MIT
// https://github.com/MyosotiSylvatica/Resonance-of-Tarkov
using System;
using System.Text.Json;
using EFT.UI;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Label = TMPro.TextMeshProUGUI;
using Object = UnityEngine.Object;

namespace Echo;

static class SeasonClock
{
    public static int Limit(JsonElement root) =>
        root.ValueKind == JsonValueKind.Object && root.TryGetProperty("seasonLimit", out var limit)
            ? limit.GetInt32()
            : 60;

    public static bool Active(JsonElement root, int day) =>
        day >= 0 && (Limit(root) == 0 || day < Limit(root));
}

static class Banner
{
    internal static BepInEx.Configuration.ConfigEntry<bool> Standalone;
    static SeasonWidget native;
    static CanvasGroup mask;
    static bool hidden,
        blocks,
        interact,
        original,
        open,
        failed;
    static float alpha,
        nextUpdate;
    static bool mounted;
    static RectTransform holder,
        card,
        anchor,
        leftArrow,
        rightArrow;
    static RawImage art,
        badge,
        line;
    static UnityEngine.UI.Button passButton;
    static RectTransform hint;
    static RawImage rail,
        head,
        above,
        below;
    static Label prompt;
    static float entered;
    static bool hovering,
        settled;
    static int phase;
    static TextMeshProUGUI counter,
        time;
    static Label rank,
        unit,
        status;
    static TMP_FontAsset font;
    internal static Font TimerTypeface => font ? font.sourceFontFile : null;
    static (int, int, int, int, int, int, bool, bool, bool) last;
    static bool ready;

    static string L(string zh, string en, string ru) =>
        Language.Russian ? ru
        : Language.English ? en
        : zh;

    static RectTransform Node(Transform parent, string name, float x, float y, float w, float h)
    {
        var obj = new GameObject(
            name,
            new Il2CppReferenceArray<Il2CppSystem.Type>(new[] { Il2CppType.Of<RectTransform>() })
        );
        var rt = obj.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = new Vector2(x + w / 2, -y - h / 2);
        return rt;
    }

    static RawImage Image(RectTransform rt, Color color)
    {
        var image = rt.gameObject.AddComponent<RawImage>();
        image.raycastTarget = false;
        image.color = color;
        return image;
    }

    static Label Caption(RectTransform rt, int size, bool left = false)
    {
        var label = rt.gameObject.AddComponent<Label>();
        label.raycastTarget = false;
        label.font = font;
        label.fontSize = size;
        label.alignment = left ? TextAlignmentOptions.Left : TextAlignmentOptions.Center;
        label.enableWordWrapping = false;
        label.enableAutoSizing = true;
        label.fontSizeMin = 12;
        label.fontSizeMax = size;
        label.color = size == 17 ? new Color(.7f, .72f, .71f) : new Color(.9f, .9f, .87f);
        return label;
    }

    static TextMeshProUGUI Number(string name, int x, int y, int w, int size)
    {
        var t = Node(card, name, x, y, w, 36).gameObject.AddComponent<TextMeshProUGUI>();
        t.raycastTarget = false;
        t.font = font;
        t.fontSize = size;
        t.fontStyle = FontStyles.Bold;
        t.alignment = TextAlignmentOptions.Center;
        t.enableWordWrapping = false;
        t.color = new Color(.88f, .89f, .86f);
        return t;
    }

    static UnityEngine.UI.Button Click(RawImage img, Action action)
    {
        img.raycastTarget = true;
        var button = img.gameObject.AddComponent<UnityEngine.UI.Button>();
        button.targetGraphic = img;
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f);
        colors.colorMultiplier = 1;
        button.colors = colors;
        button.onClick.AddListener(
            (UnityEngine.Events.UnityAction)
                (Action)(
                    () =>
                    {
                        SoundFx.Play(EUISoundType.SeasonWidgetButtonClick);
                        action();
                    }
                )
        );
        return button;
    }

    static void BuildHint()
    {
        hint = Node(card, "Hover", 0, 0, 920, 149);
        hint.gameObject.SetActive(false);
        rail = Image(Node(hint, "Rail", 6, 168, 698, 1), Color.white);
        rail.rectTransform.pivot = new Vector2(0, .5f);
        rail.rectTransform.anchoredPosition = new Vector2(6, -168.5f);
        head = Image(Node(hint, "Cursor", 6, 166, 5, 5), Color.white);
        prompt = Caption(Node(hint, "Action", 714, 154, 198, 29), 18);
        prompt.alignment = TextAlignmentOptions.Right;
        above = Image(Node(hint, "SignalA", 137, 68, 310, 4), Color.white);
        below = Image(Node(hint, "SignalB", 137, 96, 310, 6), Color.white);
        hovering = settled = false;
    }

    static void StopHint()
    {
        if (!hovering)
            return;
        hovering = false;
        if (hint)
            hint.gameObject.SetActive(false);
    }

    static void AnimateHint()
    {
        if (original || open || !passButton || !passButton.isPointerInside)
        {
            StopHint();
            return;
        }
        if (settled && hovering)
            return;
        float now = Time.unscaledTime;
        if (!hovering)
        {
            hovering = true;
            settled = false;
            entered = now;
            phase = -1;
            hint.gameObject.SetActive(true);
            SoundFx.Play(EUISoundType.SeasonWidgetButtonHover);
        }
        float elapsed = now - entered;
        float t = Mathf.Clamp01(elapsed / .42f);
        float length = (Language.English ? 756 : 770) * (1 - (1 - t) * (1 - t) * (1 - t));
        rail.rectTransform.sizeDelta = new Vector2(length, 1.5f);
        head.rectTransform.anchoredPosition = new Vector2(6 + length, -168.5f);
        // Only two thin samples of the wordmark move. No change to the click area or stats.
        int frame =
            elapsed < .055f ? 0
            : elapsed < .12f ? 1
            : elapsed < .175f ? 2
            : 3;
        if (phase != frame)
        {
            phase = frame;
            bool pulse = frame == 0 || frame == 2;
            above.enabled = below.enabled = pulse;
            if (pulse)
            {
                float offset = frame == 0 ? 4 : -2;
                above.uvRect = new Rect((137 + offset) / 920, 77 / 149f, 310 / 920f, 4 / 149f);
                below.uvRect = new Rect((137 - offset) / 920, 47 / 149f, 310 / 920f, 6 / 149f);
            }
            var color = head.color;
            color.a = frame == 1 ? .52f : 1;
            prompt.color = color;
        }
        if (t >= 1)
            settled = true;
    }

    // Shared button artwork. Keeping the chevron out of the font avoids CJK side bearings.
    static void Arrow(int x)
    {
        var rect = Node(holder, "Switch", x, 0, 58, 149);
        if (x == 0)
            leftArrow = rect;
        else
            rightArrow = rect;
        var image = Image(rect, Color.white);
        image.texture = UI.Texture(128);
        if (x != 0)
            image.uvRect = new Rect(1, 0, -1, 1);
        Click(
            image,
            () =>
            {
                original = !original;
                nextUpdate = 0;
            }
        );
    }

    static float HalfSpan(RectTransform rt)
    {
        if (!rt || !rt.gameObject.activeInHierarchy)
            return 0;
        var r = rt.rect;
        float a = holder.InverseTransformPoint(rt.TransformPoint(new Vector3(r.xMin, 0, 0))).x;
        float b = holder.InverseTransformPoint(rt.TransformPoint(new Vector3(r.xMax, 0, 0))).x;
        return Math.Max(Math.Abs(a), Math.Abs(b));
    }

    // High Table mounts its two buttons directly under SeasonWidget. Its logo can
    // be hidden while both buttons are active. Resolve by name on the throttled
    // menu tick so a late bind or widget rebuild needs no plugin load ordering.
    static float PassSwitchSpan(string name)
    {
        var button = anchor.Find(name);
        return button ? HalfSpan(button.GetComponent<RectTransform>()) : 0;
    }

    static void PositionArrows()
    {
        // Measure in holder coordinates so canvas scaling and localized reward widths cancel out.
        float half = 460;
        if (original)
        {
            half = Math.Max(half, HalfSpan(anchor));
            if (native._backgroundImage)
                half = Math.Max(half, HalfSpan(native._backgroundImage.rectTransform));
            var rewards = native._availableRewardsBlock;
            if (rewards && rewards.activeInHierarchy)
            {
                // LayoutGroup can still be at its previous width during the first frame.
                half = Math.Max(
                    half,
                    Math.Max(524, HalfSpan(rewards.GetComponent<RectTransform>()))
                );
            }
            // Keep the existing 6 unit gap outside the entire inner pair, hitboxes included.
            half = Math.Max(
                half,
                Math.Max(PassSwitchSpan("PassSwitch0"), PassSwitchSpan("PassSwitch1"))
            );
        }
        float extra = Mathf.Ceil(half - 460);
        if (leftArrow.anchoredPosition.x != 29 - extra)
            leftArrow.anchoredPosition = new Vector2(29 - extra, -74.5f);
        if (rightArrow.anchoredPosition.x != 1019 + extra)
            rightArrow.anchoredPosition = new Vector2(1019 + extra, -74.5f);
    }

    static void Create(MenuScreen menu)
    {
        native = menu._seasonWidget;
        anchor = native.GetComponent<RectTransform>();
        font = native._timerLabel.font;
        holder = Node(anchor.parent, "ResonanceSwitch", 0, 0, 1048, 149);
        holder.gameObject.SetActive(false);
        holder.anchorMin = holder.anchorMax = new Vector2(.5f, .5f);
        holder.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        Arrow(0);
        Arrow(990);
        card = Node(holder, "Resonance", 64, 0, 920, 149);
        art = Image(card, Color.white);
        passButton = Click(art, () => open = true);
        badge = Image(Node(card, "Badge", 0, 5, 133, 133), Color.white);
        rank = Caption(Node(card, "RankName", 502, 67, 124, 34), 22);
        counter = Number("Progress", 629, 66, 150, 26);
        counter.characterSpacing = -2;
        time = Number("Days", 790, 66, 54, 26);
        unit = Caption(Node(card, "Unit", 844, 67, 64, 34), 21, true);
        status = Caption(Node(card, "Status", 782, 67, 126, 34), 18);
        line = Image(Node(card, "ProgressLine", 15, 141, 890, 2), Color.white);
        line.rectTransform.pivot = new Vector2(0, .5f);
        line.rectTransform.anchoredPosition = new Vector2(15, -142);
        BuildHint();
        ready = false;
        Debug.Log("[Resonance] banner bound to SeasonWidget, font=" + font.name);
    }

    static void Paint(JsonElement root, bool loading)
    {
        int rp = -1,
            level = -1,
            day = -1;
        if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("s", out var state))
        {
            rp = Math.Clamp(state.GetProperty("Rp").GetInt32() / 500, 0, 6);
            level = Math.Clamp(state.GetProperty("Level").GetInt32(), 0, 100);
            day = root.GetProperty("day").GetInt32();
        }
        int slot = UI.SeasonSlot;
        var key = (
            slot,
            rp,
            level,
            day,
            SeasonClock.Limit(root),
            CycleUI.Index,
            Language.English,
            Language.Russian,
            loading
        );
        if (ready && last == key)
            return;
        Color tone = slot switch
        {
            1 => new Color32(255, 171, 117, 255),
            2 => new Color32(206, 175, 255, 255),
            3 => new Color32(147, 221, 255, 255),
            _ => new Color32(189, 233, 151, 255),
        };
        // The approved preview supplies all fixed artwork including localized headings.
        art.texture = UI.Texture(
            116
                + slot
                + (
                    Language.Russian ? 8
                    : Language.English ? 4
                    : 0
                )
        );
        above.texture = below.texture = art.texture;
        head.color = prompt.color = tone;
        rail.color = new Color(tone.r, tone.g, tone.b, .78f);
        prompt.text = L("〉〉前往通行证", "»  OPEN PASS", "»  К ПРОПУСКУ");
        badge.texture = rp < 0 ? null : UI.RankTexture(rp);
        badge.enabled = badge.texture != null;
        rank.text = rp < 0 ? "—" : Dashboard.ranks[rp].Split(' ')[0];
        counter.text = level < 0 ? "-- / 100" : level + " / 100";
        int left = SeasonClock.Limit(root) - day;
        bool active = SeasonClock.Active(root, day);
        bool fixedSeason = SeasonClock.Limit(root) == 0;
        time.text = active && !fixedSeason ? left.ToString() : "";
        unit.text =
            active && !fixedSeason
                ? L(
                    "天",
                    left == 1 ? "day" : "days",
                    left % 10 == 1 && left % 100 != 11 ? "день"
                        : left % 10 is 2 or 3 or 4 && left / 10 % 10 != 1 ? "дня"
                        : "дней"
                )
                : "";
        time.rectTransform.anchoredPosition = new Vector2(Language.English ? 817 : 831, -84);
        unit.rectTransform.anchoredPosition = new Vector2(
            Language.English ? 871
                : left < 10 ? 881
                : 888,
            -84
        );
        status.text =
            level < 0
                ? (
                    loading
                        ? L("同步中", "Syncing", "Загрузка")
                        : L("点击刷新", "Refresh", "Обновить")
                )
            : active && fixedSeason ? L("固定", "Fixed", "Без срока")
            : active ? ""
            : day < 0 ? L("未开始", "Upcoming", "Скоро")
            : L("已结束", "Ended", "Завершён");
        float width = 8.9f * Math.Max(level, 0);
        tone.a = .72f;
        line.color = tone;
        line.rectTransform.sizeDelta = new Vector2(width, 2);
        ready = true;
        last = key;
    }

    static void Cover(bool hide)
    {
        if (hide && !hidden)
        {
            mask =
                native.GetComponent<CanvasGroup>() ?? native.gameObject.AddComponent<CanvasGroup>();
            alpha = mask.alpha;
            blocks = mask.blocksRaycasts;
            interact = mask.interactable;
            hidden = true;
        }
        if (!hidden)
            return;
        if (mask)
        {
            mask.alpha = hide ? 0 : alpha;
            mask.blocksRaycasts = !hide && blocks;
            mask.interactable = !hide && interact;
        }
        hidden = hide;
    }

    internal static void Suspend()
    {
        if (!mounted && !hidden && !open)
            return;
        StopHint();
        mounted = open = false;
        nextUpdate = 0;
        Cover(false);
        if (holder && holder.gameObject.activeSelf)
            holder.gameObject.SetActive(false);
    }

    internal static void Release()
    {
        Suspend();
        if (holder)
            Object.Destroy(holder.gameObject);
        holder = null;
        native = null;
        ready = false;
    }

    internal static bool Tick(MenuScreen menu, JsonElement root, bool loading)
    {
        try
        {
            // Check before throttling or accessing SeasonWidget. Release restores KORD's
            // CanvasGroup and disables our click targets before the classic tile draws.
            if (Standalone?.Value == true)
            {
                if (holder || native || hidden)
                    Release();
                original = false;
                return false;
            }
            if (failed)
                return false;
            if (mounted && holder && native)
                AnimateHint();
            if (mounted && !open && holder && native && Time.unscaledTime < nextUpdate)
                return false;
            nextUpdate = Time.unscaledTime + .12f;
            var widget = menu._seasonWidget;
            if (!widget || !widget._timerLabel || !widget._timerLabel.font)
            {
                if (holder)
                    Release();
                return false;
            }
            if (!holder || widget != native)
            {
                Release();
                Create(menu);
            }
            bool available = widget.gameObject.activeInHierarchy;
            if (!available)
                original = false;
            if (leftArrow.gameObject.activeSelf != available)
                leftArrow.gameObject.SetActive(available);
            if (rightArrow.gameObject.activeSelf != available)
                rightArrow.gameObject.SetActive(available);
            float height = anchor.rect.height;
            float scale = available && height > 60 && height < 230 ? height / 149f : .75f;
            if (holder.localScale.x != scale)
                holder.localScale = new Vector3(scale, scale, 1);
            holder.localPosition = available ? anchor.localPosition : new Vector3(0, 50, 0);
            PositionArrows();
            if (!original)
                Paint(root, loading);
            Cover(!original && available);
            if (card.gameObject.activeSelf == original)
                card.gameObject.SetActive(!original);
            if (!holder.gameObject.activeSelf)
                holder.gameObject.SetActive(true);
            mounted = true;
            if (open && !original)
            {
                Suspend();
                return true;
            }
            open = false;
        }
        catch (Exception ex)
        {
            failed = true;
            Release();
            HookErrors.Report("native banner", ex);
        }
        return false;
    }

    internal static bool ShowClassicTile => failed || !holder || !native;
}

static class ClassicBanner
{
    const int X = 426,
        Y = 244,
        W = 588,
        H = 77;

    static void Box(int x, int y, int w, int h, int color, float opacity = 1)
    {
        if (w > 0 && h > 0)
            UI.Fill(X + x, Y + y, w, h, color, opacity);
    }

    static void Text(int x, int y, int w, int h, string text, int size, int color, int align = 0) =>
        UI.Label(X + x, Y + y, w, h, text, size, color, align, true, native: true);

    static string Local(string zh, string en, string ru) =>
        Language.Russian ? ru
        : Language.English ? en
        : zh;

    public static bool Draw(JsonElement root, bool loading)
    {
        bool hover = UI.Hover(X, Y, W, H);
        int accent = UI.Accent,
            white = 0xf5f6ef,
            dim = 0xc2cbcd;
        UI.Image(110 + UI.SeasonSlot, X, Y, W, H);
        Box(0, 0, W, H, 0x080e12, hover ? .56f : .72f);
        Box(0, 0, 3, H, accent);
        Box(76, 9, 1, 54, 0xf2f4ed, .24f);
        Box(342, 0, 246, H, 0x0a1014, .84f);
        Box(462, 10, 1, 50, 0xffffff, .19f);
        Box(89, 10, 37, 19, accent);
        Text(89, 10, 37, 19, CycleUI.Code, 12, 0x0a100b, 1);
        Text(135, 8, 194, 23, "RESONANCE    /    " + Local("通行证", "PASS", "ПРОПУСК"), 12, white);
        Text(89, 29, 244, 37, CycleUI.Title, 20, white);
        Text(344, 6, 116, 24, Local("等级进度", "Level", "Уровень"), 13, dim, 1);
        Text(465, 6, 119, 24, Local("赛季剩余", "Time left", "Осталось"), 13, dim, 1);
        int level = 0;
        if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("s", out var state))
        {
            int rank = Math.Clamp(state.GetProperty("Rp").GetInt32() / 500, 0, 6);
            UI.RankIcon(rank, X + 18, Y + 1, 43);
            Text(6, 41, 67, 23, Dashboard.ranks[rank].Split(' ')[0], 12, white, 1);
            level = Math.Clamp(state.GetProperty("Level").GetInt32(), 0, 100);
            int span = level.ToString().Length * 18;
            int start = 402 - (span + 42) / 2;
            Text(start, 29, span, 34, level.ToString(), 24, accent, 1);
            Text(start + span, 29, 44, 34, "/ 100", 15, dim, 1);
            int day = root.GetProperty("day").GetInt32(),
                left = SeasonClock.Limit(root) - day;
            string unit = Local(
                "天",
                left == 1 ? "day" : "days",
                left % 10 == 1 && left % 100 != 11 ? "день"
                    : left % 10 is 2 or 3 or 4 && left / 10 % 10 != 1 ? "дня"
                    : "дней"
            );
            if (day >= 0 && SeasonClock.Limit(root) == 0)
                Text(464, 26, 121, 39, Local("固定", "Fixed", "Без срока"), 17, white, 1);
            else if (!SeasonClock.Active(root, day))
                Text(464, 26, 121, 39, day < 0 ? "未开始" : "已结束", 17, white, 1);
            else
            {
                int digits = left < 10 ? 18
                    : left < 100 ? 36
                    : 54,
                    unitWidth = Language.English ? 47 : 22;
                int x = 525 - (digits + unitWidth) / 2;
                Text(x, 29, digits, 34, left.ToString(), 24, accent, 1);
                Text(x + digits, 29, unitWidth, 34, unit, 15, dim, 1);
            }
        }
        else
            Text(344, 27, 240, 36, loading ? "同步中" : "点击刷新", 15, accent, 1);
        Box(12, 68, W - 24, 3, 0xffffff, .18f);
        Box(12, 68, (W - 24) * level / 100, 3, accent);
        Box(W - 16, 0, 16, 2, accent);
        Box(W - 2, 0, 2, 14, accent);
        return UI.Hit(X, Y, W, H);
    }
}
