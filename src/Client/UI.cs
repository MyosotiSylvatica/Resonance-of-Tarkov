// Resonance of Tarkov | Original author: Echo
// Copyright (c) 2026 Echo
// SPDX-License-Identifier: MIT
// https://github.com/MyosotiSylvatica/Resonance-of-Tarkov
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Echo;

internal static class UI
{
    const int CardFaceOffset = 134;
    static Texture2D[] art = new Texture2D[CardFaceOffset + 31];
    static readonly string[] RankFiles =
    [
        "6a9ea2bb05dd081b7c075474.png",
        "6a9ea2c174a7863a0a081fb2.png",
        "6a9ea2c738c444da160c0e07.png",
        "6a9ea2d496d27802c90d9354.png",
        "6a9ea2e6cdb700b4cb05a16c.png",
        "6a9ea2ef209c6302a605cbc8.png",
        "6a9ea2f6fed3028c7702cfc0.png",
    ];
    static readonly Texture2D[] Badges = new Texture2D[7];
    static readonly bool[] Tried = new bool[7];

    public static void RankIcon(int i, int x, int y, int size)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        if (RankTexture(i))
            GUI.DrawTexture(new Rect(x, y, size, size), Badges[i], ScaleMode.ScaleToFit, true);
        else
            Label(x, y, size, size, (i + 1).ToString("00"), 18, 0xf4bd63, 1);
    }

    internal static Texture2D RankTexture(int i)
    {
        if (!Tried[i])
        {
            Tried[i] = true;
            try
            {
                string path = Path.Combine(
                    BepInEx.Paths.GameRootPath,
                    "SPT_Runtime",
                    "SPT_Data",
                    "images",
                    "league",
                    "rank",
                    RankFiles[i]
                );
                if (File.Exists(path))
                {
                    var tex = new Texture2D(2, 2);
                    if (
                        ImageConversion.LoadImage(
                            tex,
                            (Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<byte>)
                                File.ReadAllBytes(path),
                            true
                        )
                    )
                    {
                        tex.hideFlags = HideFlags.HideAndDontSave;
                        Badges[i] = tex;
                    }
                    else
                        UnityEngine.Object.Destroy(tex);
                }
            }
            catch (Exception e)
            {
                Console.WriteLine("[Echo rank] " + e.Message);
            }
        }
        return Badges[i];
    }

    static readonly Texture2D[] icons = new Texture2D[Season.Ids.Length];
    static readonly bool[] triedIcon = new bool[Season.Ids.Length];

    public static void PerkIcon(int i, int x, int y, int size, int fallback = -1)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        var entry = PerkBook.Get(i, false);
        if (entry != null && !triedIcon[i])
        {
            triedIcon[i] = true;
            try
            {
                if (File.Exists(entry.PathName))
                {
                    var tex = new Texture2D(2, 2);
                    if (
                        ImageConversion.LoadImage(
                            tex,
                            (Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<byte>)
                                File.ReadAllBytes(entry.PathName),
                            true
                        )
                    )
                    {
                        tex.hideFlags = HideFlags.HideAndDontSave;
                        icons[i] = tex;
                    }
                    else
                        UnityEngine.Object.Destroy(tex);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("[RoT] perk icon " + ex.Message);
            }
        }
        if (icons[i])
            GUI.DrawTexture(new Rect(x, y, size, size), icons[i], ScaleMode.ScaleToFit, true);
        else
            Symbol(fallback < 0 ? i : fallback, x, y, size, 0xadbcbc);
    }

    static readonly Texture2D[] glyphs = new Texture2D[127];

    public static void Symbol(int id, int x, int y, int size, int color)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        if (!glyphs[id])
        {
            string paths = id switch
            {
                41 =>
                    "5,5 17,5 17,12 20,24 10,27 6,15 5,5|6,9 17,9|10,13 13,22|14,13 16,21|25,6 25,19|21,15 25,19 29,15",
                32 => "9,4 23,4 23,28 9,28 9,4|3,16 18,16 13,11|18,16 13,21|24,10 29,6|24,22 29,26",
                34 =>
                    "10,5 22,5 26,9 26,24 21,28 10,28 6,24 6,9 10,5|16,9 20,12 19,17 16,19 13,17 12,12 16,9|10,25 12,21 20,21 22,25",
                35 =>
                    "4,8 10,14 14,10 8,4 15,4 19,8 18,14 28,24 24,28 14,18 8,19 4,15 4,8|4,28 28,4",
                36 =>
                    "6,5 25,5 25,10 17,10 17,19 13,22 13,10 6,10 6,5|4,17 9,17|2,22 8,22|5,27 19,27 28,17 22,17 26,12",
                37 =>
                    "5,17 5,7 27,7 27,14|3,17 10,17 14,21 19,21 23,17 29,17 27,27 5,27 3,17|16,3 16,16 12,12|16,16 20,12",
                38 =>
                    "4,9 19,9 28,13 19,17 4,17 4,9|8,9 8,17|15,4 13,12 18,12 13,22|21,22 24,26 30,19",
                39 =>
                    "6,16 6,10 11,5 19,5 23,9 23,15 19,20 17,26 12,28 8,24|11,14 12,10 17,10 18,14 14,17 14,21|26,8 29,12 29,17 26,21",
                40 =>
                    "4,10 9,5 23,5 28,10 28,20 23,23 16,23 10,28 10,23 4,20 4,10|9,15 12,15 14,10 17,19 20,13 23,13",
                42 =>
                    "5,5 27,5 27,16 23,23 16,28 9,23 5,16 5,5|11,10 16,15 21,10|11,16 16,21 21,16",
                44 =>
                    "4,14 7,8 12,6|20,6 25,8 28,14|5,21 9,25 13,26|19,26 24,25 27,21|2,17 10,17 13,12 17,22 20,15 22,17 30,17|16,2 16,8|16,25 16,30",
                45 =>
                    "7,11 11,5 22,5 26,11 24,22 16,28 8,22 7,11|8,12 23,12|10,16 14,17|19,17 22,16|4,28 28,4",
                47 => "16,3 26,17 26,22 21,28 11,28 6,22 6,17 16,3|12,20 20,20|16,16 16,24",
                52 =>
                    "6,12 26,12 29,27 3,27 6,12|12,12 11,8 13,4 19,4 21,8 20,12|16,15 16,24|12,19 20,19",
                56 =>
                    "25,9 17,4 9,6 4,13 5,21 11,27 21,27 27,21|26,3 26,10 19,10|11,18 16,13 21,18|16,14 16,23",
                100 => "4,13 9,13 16,5 23,13 28,13|4,20 10,20 16,13 22,20 28,20|10,27 16,21 22,27",
                101 =>
                    "4,10 8,10 8,22 4,22 4,10|24,10 28,10 28,22 24,22 24,10|8,16 24,16|2,16 4,16|28,16 30,16|12,9 16,5 20,9",
                102 => "3,12 16,5 29,12 16,19 3,12|8,15 8,22 16,26 24,22 24,15|29,12 29,22",
                103 => "3,8 12,8 20,17 28,19 28,24 11,24 6,18 13,18|5,28 26,28|2,13 8,13",
                104 =>
                    "6,12 26,12 29,27 3,27 6,12|12,12 11,8 13,4 19,4 21,8 20,12|16,15 16,24|12,19 20,19",
                105 =>
                    "4,13 4,6 12,6|20,6 28,6 28,13|4,20 4,27 12,27|20,27 28,27 28,20|17,8 11,17 16,17 14,24 22,14 17,14 17,8",
                106 => "5,6 16,11 27,6|5,13 16,18 27,13|5,20 16,26 27,20",
                107 => "5,26 5,20|11,26 11,16|17,26 17,12|23,26 23,8|17,5 24,5 28,10",
                108 =>
                    "16,5 24,8 28,16 24,24 16,28 8,24 4,16 8,8 16,5|16,10 16,17 22,20|24,4 28,4 28,9",
                109 =>
                    "4,11 28,11 28,17 4,17 4,11|6,17 6,27 26,27 26,17|16,11 9,9 9,5 13,5 16,11 19,5 23,5 23,9 16,11 16,27",
                110 => "5,7 10,12 16,5 22,12 27,7 24,19 8,19 5,7|9,24 23,24|16,19 16,28",
                111 => "3,16 16,3 29,16 16,29 3,16|10,12 22,12|16,12 16,22",
                112 =>
                    "4,10 16,4 28,10 28,23 16,29 4,23 4,10 16,16 28,10|16,16 16,29|10,7 22,13 22,18",
                113 => "6,5 26,5 26,28 6,28 6,5|11,12 15,16 21,10|11,22 21,22",
                114 =>
                    "4,27 4,14 12,9 12,14 20,9 20,15 24,15 24,4 28,4 28,27 4,27|9,21 13,21|18,21 22,21",
                115 =>
                    "3,25 28,25 28,29 3,29 3,25|9,25 9,21 12,21 5,10 10,5 23,5 26,9 23,13 13,13 18,21 20,21 20,25|23,14 23,18 19,21|23,18 27,21|9,9 10,9",
                116 =>
                    "5,5 9,9 9,14 5,18|27,5 23,9 23,14 27,18|14,12 16,10 18,12 16,15 14,12|16,15 16,26|9,28 23,28",
                117 => "5,27 5,5 26,5 26,27 5,27|5,13 15,13 15,5|15,20 26,20|12,23 8,23",
                118 =>
                    "3,16 10,9 16,7 22,9 29,16 22,23 16,25 10,23 3,16|12,16 16,12 20,16 16,20 12,16",
                119 => "5,6 16,3 27,6 26,18 22,24 16,29 10,24 6,18 5,6|16,8 16,23|10,12 22,12",
                120 =>
                    "3,12 28,12 28,16 13,16 10,24 5,24 8,16 3,16 3,12|17,4 17,9|13,6 17,10 21,6|16,24 27,24",
                121 =>
                    "13,6 19,6 19,13 13,13 13,6|5,10 9,10 9,15 5,15 5,10|23,10 27,10 27,15 23,15 23,10|9,26 9,20 13,17 19,17 23,20 23,26|3,24 3,19 6,18|29,24 29,19 26,18",
                122 => "4,7 21,7 21,11|4,7 4,24 14,24|4,8 14,16 21,11|16,21 21,26 29,16",
                123 =>
                    "5,11 9,5 23,5 27,11 26,19 21,22 21,27 11,27 11,22 6,19 5,11|10,13 14,15|22,13 18,15|16,22 16,27|3,28 29,3",
                125 => "2,25 12,8 17,16 21,10 30,25 2,25|8,16 12,18 15,14|12,8 12,3 21,3 18,6 12,6",
                126 =>
                    "10,6 26,6 26,28 10,28 10,6|7,24 3,5 18,2 19,4|18,11 22,17 18,23 14,17 18,11",
                124 =>
                    "16,3 16,10|16,22 16,29|3,16 10,16|22,16 29,16|6,11 11,6|21,6 26,11|26,21 21,26|11,26 6,21|15,16 17,16",
                _ => "5,16 16,5 27,16 16,27 5,16|12,16 20,16|16,12 16,20",
            };
            var tex = new Texture2D(96, 96, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            var pixels = new float[96 * 96];
            foreach (var line in paths.Split('|'))
            {
                int ax = -1,
                    ay = 0;
                foreach (var point in line.Split(' '))
                {
                    var xy = point.Split(',');
                    int bx = int.Parse(xy[0]) * 3,
                        by = int.Parse(xy[1]) * 3;
                    if (ax >= 0)
                    {
                        int dx = bx - ax,
                            dy = by - ay;
                        for (
                            int v = Math.Max(0, Math.Min(ay, by) - 4);
                            v <= Math.Min(95, Math.Max(ay, by) + 4);
                            v++
                        )
                        for (
                            int u = Math.Max(0, Math.Min(ax, bx) - 4);
                            u <= Math.Min(95, Math.Max(ax, bx) + 4);
                            u++
                        )
                        {
                            float t = Mathf.Clamp01(
                                ((u - ax) * dx + (v - ay) * dy)
                                    / (float)Math.Max(1, dx * dx + dy * dy)
                            );
                            float a = u - ax - dx * t,
                                b = v - ay - dy * t;
                            int k = v * 96 + u;
                            pixels[k] = Math.Max(
                                pixels[k],
                                Mathf.Clamp01(3.15f - Mathf.Sqrt(a * a + b * b))
                            );
                        }
                    }
                    ax = bx;
                    ay = by;
                }
            }
            var rgba = new Color[96 * 96];
            for (int i = 0; i < pixels.Length; i++)
                rgba[(95 - i / 96) * 96 + i % 96] = new Color(1, 1, 1, pixels[i]);
            tex.SetPixels(rgba);
            tex.Apply(false, true);
            glyphs[id] = tex;
        }
        var saved = GUI.color;
        GUI.color = Tint(color);
        GUI.DrawTexture(new Rect(x, y, size, size), glyphs[id]);
        GUI.color = saved;
    }

    static readonly Texture2D[] bands = new Texture2D[27];

    public static void Band(int i, int x, int y, int w, int a, int b)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        if (!bands[i])
        {
            var t = new Texture2D(64, 2, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            t.hideFlags = HideFlags.HideAndDontSave;
            for (int n = 0; n < 64; n++)
            {
                var color = Color.Lerp(Tint(a, .34f), Tint(b, .09f), n / 63f);
                t.SetPixel(n, 0, color);
                t.SetPixel(n, 1, color);
            }
            t.Apply(false, true);
            bands[i] = t;
        }
        GUI.DrawTexture(new Rect(x, y, w, 30), bands[i]);
    }

    internal static int SeasonSlot => CycleUI.Index & 3;
    internal static int Accent =>
        SeasonSlot switch
        {
            1 => 0xff9661,
            2 => 0xc3a1ff,
            3 => 0x88dcff,
            _ => 0xb6f263,
        };

    internal static void Cut(int x, int y, int width, int height, int color)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        var saved = GUI.color;
        try
        {
            GUI.color = Tint(color);
            Image(114, x, y, width, height);
        }
        finally
        {
            GUI.color = saved;
        }
    }

    static readonly GUIStyle[] faces = new GUIStyle[4];
    internal static bool PassTypography;
    static GUIStyle passLatin,
        passChinese,
        passBold;
    static bool fontsChecked;

    static GUIStyle PassStyle(Font source)
    {
        var style = new GUIStyle(Face(1));
        style.font = source;
        style.fontStyle = FontStyle.Normal;
        return style;
    }

    static void LoadPassFonts()
    {
        if (fontsChecked)
            return;
        fontsChecked = true;
        try
        {
            // TMP atlases cannot be drawn by IMGUI. Use their source fonts when available.
            Font latin = Banner.TimerTypeface;
            if (!latin || !latin.dynamic || !latin.HasCharacter('A'))
                latin = null;
            Font chinese = null;
            foreach (var f in Resources.FindObjectsOfTypeAll<Font>())
            {
                if (!f || !f.dynamic)
                    continue;
                var name = f.name.ToLowerInvariant();
                if (name.Contains("bender") && !name.Contains("italic") && f.HasCharacter('8'))
                {
                    if (name.Contains("bold"))
                        passBold = PassStyle(f);
                    else if (!latin)
                        latin = f;
                }
                if (name == "simsun-chinese" && f.HasCharacter('战'))
                    chinese = f;
            }
            if (latin)
                passLatin = PassStyle(latin);
            if (!chinese)
                chinese = Font.CreateDynamicFontFromOSFont("SimSun", 18);
            if (chinese && chinese.HasCharacter('战'))
                passChinese = PassStyle(chinese);
            Debug.Log(
                "[Resonance] pass fonts: Latin="
                    + (latin ? latin.name : "fallback")
                    + ", Bold="
                    + (passBold != null ? passBold.font.name : "regular")
                    + ", Chinese="
                    + (passChinese != null ? chinese.name : "fallback")
            );
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[Resonance] pass font fallback: " + ex.Message);
        }
    }

    static readonly Dictionary<(char, bool), int> passGlyphSlots = new();

    static int PassGlyph(char c, bool bold)
    {
        if (passGlyphSlots.TryGetValue((c, bold), out int slot))
            return slot;
        bool Has(GUIStyle style) => style != null && style.font && style.font.HasCharacter(c);
        slot =
            c >= 0x3000 && Has(passChinese) ? 4
            : bold && Has(passBold) ? 6
            : Has(passLatin) ? 5
            : Has(passChinese) ? 4
            : c >= 0x3000 ? 0
            : 1;
        return passGlyphSlots[(c, bold)] = slot;
    }

    static GUIStyle Typeface(int slot) =>
        slot switch
        {
            4 => passChinese,
            5 => passLatin,
            6 => passBold,
            _ => Face(slot),
        };

    // Keep each line aligned as a unit, even when a number uses a different face.
    sealed class PassLine
    {
        internal float Width;
        internal readonly List<(int Slot, string Text, float Width)> Runs = new();
    }

    sealed class PassLayout
    {
        internal int Size,
            Height;
        internal readonly List<PassLine> Lines = new();
    }

    static readonly Dictionary<(string, int, int, int, bool), PassLayout> layouts = new();

    static PassLayout LayoutPass(string text, int w, int h, int size, bool single)
    {
        var key = (text, w, h, size, single);
        if (layouts.TryGetValue(key, out var layout))
            return layout;
        bool bold = size >= 20;
        var pieces = new List<(int Slot, string Text)>();
        for (int start = 0; start < text.Length; )
        {
            char c = text[start];
            int slot = c == '\n' ? -1 : PassGlyph(c, bold);
            int end = start + 1;
            while (
                end < text.Length
                && slot >= 0
                && text[end] != '\n'
                && PassGlyph(text[end], bold) == slot
            )
                end++;
            pieces.Add((slot, text.Substring(start, end - start)));
            start = end;
        }
        probe ??= new GUIContent();
        for (int pt = size; ; pt--)
        {
            layout = new PassLayout { Size = pt, Height = pt };
            var line = new PassLine();
            layout.Lines.Add(line);
            bool overflow = false;
            foreach (var (slot, run) in pieces)
            {
                if (slot < 0)
                {
                    layout.Lines.Add(line = new PassLine());
                    continue;
                }
                var style = Typeface(slot);
                style.fontSize = pt;
                style.wordWrap = false;
                string rest = run;
                while (rest.Length > 0)
                {
                    probe.text = rest;
                    var bounds = style.CalcSize(probe);
                    layout.Height = Math.Max(layout.Height, Mathf.CeilToInt(bounds.y));
                    int count = rest.Length;
                    if (line.Width + bounds.x > w - 3 && !single)
                    {
                        // Split at word boundaries for Latin text and between Chinese characters.
                        while (count > 0 && line.Width + bounds.x > w - 3)
                        {
                            count--;
                            if (slot != 4)
                                while (count > 0 && !char.IsWhiteSpace(rest[count - 1]))
                                    count--;
                            probe.text = rest.Substring(0, count);
                            bounds = style.CalcSize(probe);
                        }
                        if (count == 0 && line.Runs.Count == 0)
                        {
                            count = rest.Length;
                            probe.text = rest;
                            bounds = style.CalcSize(probe);
                        }
                    }
                    if (count > 0)
                    {
                        line.Runs.Add((slot, rest.Substring(0, count), bounds.x));
                        line.Width += bounds.x;
                        overflow |= line.Width > w - 3;
                    }
                    rest = rest.Substring(count).TrimStart();
                    if (rest.Length > 0)
                        layout.Lines.Add(line = new PassLine());
                }
            }
            if (pt <= 9 || (!overflow && layout.Height * layout.Lines.Count <= h))
                break;
        }
        probe.text = "";
        if (layouts.Count >= 2048)
            layouts.Clear();
        return layouts[key] = layout;
    }

    static void DrawPassLabel(
        int x,
        int y,
        int w,
        int h,
        string text,
        int size,
        int color,
        int align,
        bool single
    )
    {
        LoadPassFonts();
        var layout = LayoutPass(text, w, h, size, single);
        int top = y + Math.Max(0, (h - layout.Height * layout.Lines.Count) / 2);
        foreach (var line in layout.Lines)
        {
            if (top >= y + h)
                break;
            float left =
                x
                + Math.Max(0, w - line.Width)
                    * (
                        align == 1 ? .5f
                        : align == 2 ? 1f
                        : 0f
                    );
            foreach (var (slot, run, width) in line.Runs)
            {
                if (left >= x + w)
                    break;
                var style = Typeface(slot);
                style.fontSize = layout.Size;
                style.wordWrap = false;
                style.alignment = TextAnchor.MiddleLeft;
                style.normal.textColor = Tint(color);
                GUI.Label(
                    new Rect(
                        left,
                        top - 1,
                        Math.Min(width + 2, x + w - left),
                        Math.Min(layout.Height, y + h - top) + 2
                    ),
                    run,
                    style
                );
                left += width;
            }
            top += layout.Height;
        }
    }

    static bool IsMetric(string text)
    {
        bool digit = false;
        foreach (char c in text)
        {
            if (c >= '0' && c <= '9')
                digit = true;
            else if (" /.,%+-×:XPTCRLV".IndexOf(c) < 0)
                return false;
        }
        return digit;
    }

    static bool? dinInstalled;

    static bool HasDin()
    {
        if (dinInstalled.HasValue)
            return dinInstalled.Value;
        dinInstalled = false;
        try
        {
            foreach (var name in Font.GetOSInstalledFontNames())
                if (string.Equals(name, "DIN Next LT Pro", StringComparison.OrdinalIgnoreCase))
                {
                    dinInstalled = true;
                    break;
                }
        }
        catch (Exception)
        { /* Some IL2CPP builds omit font enumeration. */
        }
        return dinInstalled.Value;
    }

    static GUIStyle Face(int slot)
    {
        if (faces[slot] != null)
            return faces[slot];
        if (slot >= 2 && !HasDin())
            return faces[slot] = Face(1);
        var st = new GUIStyle(GUI.skin.label);
        st.padding = new RectOffset(0, 0, 0, 0);
        st.margin = new RectOffset(0, 0, 0, 0);
        st.fixedHeight = st.fixedWidth = 0;
        st.richText = false;
        st.clipping = TextClipping.Clip;
        st.contentOffset = Vector2.zero;
        try
        {
            var font = Font.CreateDynamicFontFromOSFont(
                slot >= 2 ? "DIN Next LT Pro"
                    : slot == 0 ? "Microsoft YaHei UI"
                    : "Segoe UI",
                18
            );
            if (
                font
                && font.HasCharacter(
                    slot >= 2 ? '8'
                    : slot == 0 ? '段'
                    : 'Ж'
                )
            )
            {
                font.hideFlags = HideFlags.HideAndDontSave;
                st.font = font;
                if (slot == 3)
                    st.fontStyle = FontStyle.Bold;
            }
            else if (slot >= 2)
                st = Face(1);
        }
        catch (Exception)
        {
            if (slot >= 2)
                st = Face(1); /* Unity's skin is the fallback on systems without these fonts. */
        }
        return faces[slot] = st;
    }

    // Match the active Unity font and padding. Reuse measurements across repaint events.
    static readonly System.Collections.Generic.Dictionary<
        (string, int, int, int, bool, int),
        int
    > fitted = new();
    static GUIContent probe;

    static int FitLabel(
        GUIStyle target,
        string text,
        int width,
        int height,
        int requested,
        bool single,
        int slot
    )
    {
        if (string.IsNullOrEmpty(text) || width <= 0 || height <= 0)
            return requested;
        var key = (text, width, height, requested, single, slot);
        if (fitted.TryGetValue(key, out var cached))
            return cached;
        probe ??= new GUIContent();
        probe.text = text;
        int size = requested;
        var wrap = target.wordWrap;
        try
        {
            for (; size > 9; size--)
            {
                target.fontSize = size;
                target.wordWrap = false;
                var plain = target.CalcSize(probe);
                if (plain.x <= width - 4 && plain.y <= height - 2)
                    break;
                if (single || height < 2 * size + 3)
                    continue;
                target.wordWrap = true;
                if (target.CalcHeight(probe, width - 4) <= height - 2)
                    break;
            }
        }
        finally
        {
            target.wordWrap = wrap;
            probe.text = "";
        }
        if (fitted.Count >= 2048)
            fitted.Clear();
        return fitted[key] = size;
    }

    public static void NavLabel(int x, string text, bool selected, bool hover)
    {
        Label(
            x,
            27,
            108,
            40,
            text,
            Language.English ? 17 : 19,
            selected ? Accent
                : hover ? 0xffffff
                : 0xc1c8c9,
            1,
            true
        );
    }

    static Color Tint(int c, float alpha = 1) =>
        new Color((c >> 16) / 255f, ((c >> 8) & 255) / 255f, (c & 255) / 255f, alpha);

    public static void Fill(int x, int y, int w, int h, int c, float a = 1)
    {
        if (Event.current.type != EventType.Repaint || w <= 0)
            return;
        var old = GUI.color;
        GUI.color = Tint(c, a);
        GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
        GUI.color = old;
    }

    static void Foil(
        float x,
        float y,
        float size,
        float angle,
        float flip,
        int cardId,
        int depth,
        float shine = 0
    )
    {
        var matrix = GUI.matrix;
        var tint = GUI.color;
        try
        {
            GUI.matrix =
                matrix
                * Matrix4x4.TRS(
                    new Vector3(x, y, 0),
                    Quaternion.Euler(0, 0, angle * 57.29578f),
                    Vector3.one
                );
            float side = Mathf.Cos(flip);
            int w = Math.Max(2, (int)(258 * size * Mathf.Abs(side))),
                h = (int)(387 * size),
                l = -w / 2,
                t = -h / 2;
            Fill(l + 5, t + depth + 8, w, h, 0x000000, .36f);
            if (depth > 0)
            {
                Fill(l + 1, t + depth, w, h, 0x30271f);
                Fill(l + 1, t + h + 1, w, 1, 0xa18456);
            }
            float lum = 1 - .4f * Mathf.Abs(Mathf.Sin(flip));
            GUI.color = new Color(lum, lum, lum, 1);
            // All unrevealed cards share a back. The front follows the card, not its position.
            Image(side < 0 && cardId is >= 1 and <= 30 ? CardFaceOffset + cardId : 47, l, t, w, h);
            if (shine > 0 && shine < 1)
            {
                int mid = (int)((w + 80) * shine) - 40;
                for (int k = -36; k <= 36; k += 4)
                {
                    int pos = mid + k;
                    if (pos >= 0 && pos + 4 <= w)
                        Fill(l + pos, t, 4, h, 0xffe1ad, .19f * (1 - Math.Abs(k) / 40f));
                }
            }
        }
        finally
        {
            GUI.matrix = matrix;
            GUI.color = tint;
        }
    }

    static float Ease(float v)
    {
        v = Mathf.Clamp01(v);
        return v * v * (3 - 2 * v);
    }

    public static void Shuffle(float time)
    {
        if (Event.current.type != EventType.Repaint || time >= 5.87f)
            return;
        float u = Ease(time / .56f),
            split = Ease((time - .59f) / .55f),
            close = Ease((time - 2.16f) / .43f);
        float shift = Ease((time - 2.71f) / .66f),
            leave = Ease((time - 5.27f) / .6f);
        float x = 640 - 463 * shift - 425 * leave,
            y = 397 + 520 * (1 - u) - 23 * shift + 100 * leave;
        for (int n = 0; n < 14; n++)
        {
            int side = n % 2 == 0 ? -1 : 1;
            float fly = Ease((time - 1.21f - .053f * n) / .34f),
                bow = Mathf.Sin(Mathf.PI * fly);
            float off = split * (187 + n / 2 * 4) - (119 + n / 2 * 4) * fly - 68 * close;
            float snap = Mathf.Sin(Mathf.PI * close) * Mathf.Sin(2 * Mathf.PI * close);
            float xx = x + side * (off + 9 * snap) + (13 - n) * .95f;
            float yy = y + (13 - n) * 3.2f + side * 10 * (split - fly) - bow * 19 + 8 * snap;
            float tilt =
                -.11f
                - .41f * (1 - u)
                - .4f * leave
                + side * (.19f * (split - fly) + .07f * bow + .025f * (fly - close));
            Foil(
                xx * 1.125f,
                yy * 1.125f,
                .96f - .23f * shift + .032f * bow,
                tilt,
                side * bow * .34f,
                0,
                4,
                n == 13 ? (time - 2.37f) / .77f : 0
            );
        }
    }

    public static void Deal(
        float time,
        int j,
        bool selected,
        float highlight,
        int quality,
        int cardId
    )
    {
        if (Event.current.type != EventType.Repaint)
            return;
        float start = 3.37f + .61f * (2 - j);
        if (time < start)
            return;
        float p = Ease((time - start) / .74f),
            q = Ease((time - 6.09f - .34f * j) / .67f),
            settle = Ease((time - 5.49f) / .62f);
        float arc = Mathf.Sin(Mathf.PI * p),
            turn = Mathf.Sin(Mathf.PI * q),
            lift = selected ? Ease(highlight / .32f) : 0;
        float x = 177 + (490 + 291 * j - 177) * p + settle * (-205 + 64 * j);
        float y = 374 - 27 * p - 56 * arc - 8 * turn - 9 * lift;
        if (quality == 4 && q > .5f)
        {
            float age = time - 6.425f - .34f * j;
            if (age < .25f)
                x += 3 * Mathf.Sin(age * 85) * (1 - 4 * age);
            if (q >= .99f)
            {
                float pulse = .45f + .18f * Mathf.Sin(time * 3);
                for (int d = 1; d <= 6; d++)
                {
                    int w = (int)(111 + 6 * lift) + d,
                        h = (int)(166 + 9 * lift) + d;
                    Fill(
                        (int)(x * 1.125f) - w,
                        (int)(y * 1.125f) - h,
                        w * 2,
                        h * 2,
                        0xbd2420,
                        pulse / d
                    );
                }
            }
        }
        Foil(
            x * 1.125f,
            y * 1.125f,
            .73f + .13f * settle + .11f * arc + .045f * lift,
            -.11f * (1 - p) + arc * (.24f + j * .12f) + turn * .04f,
            q * Mathf.PI,
            cardId,
            0,
            selected ? highlight / .74f : 0
        );
    }

    public static void Image(int i, int x, int y, int w, int h) => DrawArt(i, x, y, w, h, -1);

    internal enum OperationBadge
    {
        None,
        Radiation,
        Alert,
    }

    // Keep the mark separate from the 2x artwork so it stays sharp as it moves.
    internal static void OperationArt(
        int image,
        OperationBadge badge,
        int x,
        int y,
        int w,
        int h,
        bool card
    )
    {
        if (Event.current.type != EventType.Repaint)
            return;
        Image(image, x, y, w, h);
        int inset = card ? 21 : 31;
        int cx = x + w - inset,
            cy = y + inset;
        if (badge == OperationBadge.Radiation)
        {
            int radius = card ? 15 : 22;
            InfectionMark(cx - radius, cy - radius, radius * 2);
        }
        else if (badge == OperationBadge.Alert)
        {
            // Keep the warning readable even at the dimmest point of the pulse.
            int radius = card ? 14 : 20;
            int halo = card ? 20 : 28;
            Image(133, cx - radius, cy - radius, radius * 2, radius * 2);
            var tint = GUI.color;
            try
            {
                float wave = .5f - .5f * Mathf.Cos(Time.unscaledTime * Mathf.PI);
                GUI.color = new Color(1f, 1f, 1f, tint.a * (.12f + .83f * wave * wave));
                Image(134, cx - halo, cy - halo, halo * 2, halo * 2);
            }
            finally
            {
                GUI.color = tint;
            }
        }
    }

    public static void FoxPortrait(int role, int x, int y, int w, int h) =>
        DrawArt(46, x, y, w, h, role);

    public static void InfectionMark(int x, int y, int size)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        Image(87, x, y, size, size);
        var matrix = GUI.matrix;
        try
        {
            // Compose in panel coordinates, preserving the outer scale and letterbox offset.
            GUI.matrix =
                matrix
                * Matrix4x4.TRS(
                    new Vector3(x + size * .5f, y + size * .5f, 0),
                    Quaternion.Euler(0, 0, Time.unscaledTime * 30f % 120f),
                    Vector3.one
                );
            Image(88, -size / 2, -size / 2, size, size);
        }
        finally
        {
            GUI.matrix = matrix;
        }
    }

    internal static void PixelDigits(int x, int y, int number, int color)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        var old = GUI.color;
        try
        {
            GUI.color = Tint(color);
            var atlas = Texture(115);
            foreach (char c in number.ToString())
            {
                GUI.DrawTextureWithTexCoords(
                    new Rect(x, y, 15, 21),
                    atlas,
                    new Rect((c - '0') * .1f, 0, 30f / 360f, 1)
                );
                x += 18;
            }
        }
        finally
        {
            GUI.color = old;
        }
    }

    public static void Wordmark(int x, int y, int w, int h)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        int frame = (int)(Time.unscaledTime / .07f) % 48;
        var tex = Texture(57);
        float pad = .5f / tex.height;
        var saved = GUI.color;
        try
        {
            float left = w * 46f / 220,
                top = (47 - frame) / 48f + pad,
                high = 1f / 48 - 2 * pad;
            GUI.color = Tint(Accent);
            GUI.DrawTextureWithTexCoords(
                new Rect(x, y, left, h),
                tex,
                new Rect(0, top, 46f / 220, high)
            );
            GUI.color = saved;
            GUI.DrawTextureWithTexCoords(
                new Rect(x + left, y, w - left, h),
                tex,
                new Rect(46f / 220, top, 174f / 220, high)
            );
        }
        finally
        {
            GUI.color = saved;
        }
    }

    public static void Glow(int x, int y, int size, int color, float opacity)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        var old = GUI.color;
        try
        {
            GUI.color = Tint(color, opacity);
            Image(86, x - size / 2, y - size / 2, size, size);
        }
        finally
        {
            GUI.color = old;
        }
    }

    internal static Texture2D Texture(int i)
    {
        if (!art[i])
        {
            using var src = typeof(UI).Assembly.GetManifestResourceStream("echo" + i + ".png");
            using var bytes = new MemoryStream();
            src.CopyTo(bytes);
            var tex = new Texture2D(2, 2);
            ImageConversion.LoadImage(
                tex,
                (Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<byte>)bytes.ToArray(),
                true
            );
            if (i is 47 or 87 or 88 or >= 129)
            {
                tex.filterMode = FilterMode.Trilinear;
                tex.wrapMode = TextureWrapMode.Clamp;
            }
            else
                tex.filterMode = i >= 12 ? FilterMode.Bilinear : FilterMode.Point;
            tex.hideFlags = HideFlags.HideAndDontSave;
            art[i] = tex;
        }
        return art[i];
    }

    static void DrawArt(int i, int x, int y, int w, int h, int role)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        Texture(i);
        if (role < 0)
            GUI.DrawTexture(new Rect(x, y, w, h), art[i]);
        else
        {
            float inset = 3f / art[i].height;
            GUI.DrawTextureWithTexCoords(
                new Rect(x, y, w, h),
                art[i],
                new Rect(0, (2 - role) / 3f + inset, 1, 1f / 3f - 2 * inset)
            );
        }
    }

    public static void Label(
        int x,
        int y,
        int w,
        int h,
        string label,
        int size,
        int c,
        int align = 0,
        bool fitLine = false,
        bool fitBlock = false,
        bool native = false
    )
    {
        if (Event.current.type != EventType.Repaint)
            return;
        if (!(x == 725 || x == 869 || x == 671 || x == 535 || x == 65 && y == 207))
            label = Language.Text(label);
        if (w <= 0 || h <= 0 || string.IsNullOrEmpty(label))
            return;
        bool single = fitLine || (!fitBlock && h < size * 2 + 4 && !label.Contains('\n'));
        if (PassTypography || native)
        {
            DrawPassLabel(x, y, w, h, label, size, c, align, single);
            return;
        }
        int slot =
            IsMetric(label) ? (size >= 20 ? 3 : 2)
            : Language.English ? 1
            : 0;
        var style = Face(slot);
        style.wordWrap = !single;
        style.fontSize = FitLabel(style, label, w, h, size, single, slot);
        style.alignment =
            align == 0 ? TextAnchor.MiddleLeft
            : align == 1 ? TextAnchor.MiddleCenter
            : TextAnchor.MiddleRight;
        style.normal.textColor = Tint(c);
        // Give the ascenders and descenders room without changing the hit rectangle.
        int inset = slot is 0 or 4 ? Math.Max(1, style.fontSize / 16) : 0;
        GUI.Label(new Rect(x, y - inset - 2, w, h + 4), label, style);
    }

    public static bool Hover(int x, int y, int w, int h) =>
        new Rect(x, y, w, h).Contains(Event.current.mousePosition);

    public static bool Hit(int x, int y, int w, int h) =>
        SoundFx.Click(x, y, w, h, GUI.Button(new Rect(x, y, w, h), "", GUIStyle.none));

    public static bool Small(
        int x,
        int y,
        int w,
        string text,
        bool selected = false,
        int height = 36
    )
    {
        Fill(x, y, w, height, Hover(x, y, w, height) ? 0x303a3c : 0x20282c);
        if (selected)
        {
            Fill(x, y, w, height, Accent, .12f);
            Fill(x, y + height - 2, w, 2, Accent);
        }
        Label(x, y, w, height, text, 15, 0xe7eadc, 1);
        return Hit(x, y, w, height);
    }
}
