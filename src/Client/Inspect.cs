// Resonance of Tarkov | Original author: Echo
// Copyright (c) 2026 Echo
// SPDX-License-Identifier: MIT
// https://github.com/MyosotiSylvatica/Resonance-of-Tarkov
using System;
using System.Collections.Generic;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using EFT.UI.DragAndDrop;
using EFT.UI.WeaponModding;
using UnityEngine;

namespace Echo;

static class Inspect
{
    static readonly Dictionary<int, Item> items = new();
    static readonly Dictionary<int, ItemIcon> icons = new();
    static readonly HashSet<int> missing = new();
    static WeaponPreviewPool pool;
    static WeaponPreview model;
    static RenderTexture target,
        previous;
    static int selected = -1;
    static float retry;
    static bool dragging;

    // Economy.Supplies order on 0.29.0
    static readonly string[] supplies =
    [
        "57347c5b245977448d35f6e1",
        "5c06779c86f77426e00dd782",
        "573477e124597737dd42e191",
        "5d0375ff86f774186372f685",
        "57347ca924597744596b4e71",
        "5c0530ee86f774697952d952",
        "5d40407c86f774318526545a",
        "5d03794386f77420415576f5",
    ];

    static readonly Dictionary<int, (string tpl, bool preset)> stock = new();

    public static void Stock(int sku, string tpl, bool preset)
    {
        stock[sku] = (tpl, preset);
    }

    public static void ClearStock()
    {
        foreach (var sku in stock.Keys)
        {
            items.Remove(sku);
            icons.Remove(sku);
            missing.Remove(sku);
            if (selected == sku)
                Close();
        }
        stock.Clear();
    }

    static Item Get(int i)
    {
        if (items.TryGetValue(i, out var item))
            return item;
        var factory = Singleton<ItemFactory>.Instance;
        if (factory == null)
            return null;
        if (stock.TryGetValue(i, out var good))
        {
            var part = good.preset ? factory.GetPresetItem(good.tpl) : null;
            return items[i] =
                part != null && part.StringTemplateId == good.tpl
                    ? part
                    : factory.CreateItem(MongoID.Generate().ToString(), good.tpl, null);
        }
        if (i >= Armory.Preview)
        {
            var kit = Armory.PreviewKit(i);
            if ((i - Armory.Preview) % 2 != 0)
                return items[i] = factory.CreateItem(MongoID.Generate().ToString(), kit.Mag, null);
            var gun = factory.GetPresetItem(kit.Gun);
            if (gun == null || gun.StringTemplateId != kit.Gun)
                return null;
            return items[i] = gun;
        }
        return items[i] = factory.CreateItem(
            MongoID.Generate().ToString(),
            i >= 20000 ? supplies[i - 20000]
                : i >= 10000 ? Info21.Loot[i - 10000][0]
                : Market.TemplateFor(i),
            null
        );
    }

    static void Warn(Exception e) => Console.WriteLine("[Echo preview] " + e.Message);

    public static void Close()
    {
        dragging = false;
        selected = -1;
        retry = 0;
        try
        {
            if (model)
            {
                var cam = model._weaponPreviewCamera;
                if (cam && cam.targetTexture == target)
                    cam.targetTexture = previous;
                model.Hide();
                if (pool)
                    pool.ReturnToPool(model);
            }
        }
        catch (Exception e)
        {
            Warn(e);
        }
        model = null;
        if (target)
        {
            target.Release();
            UnityEngine.Object.Destroy(target);
        }
        target = null;
        previous = null;
    }

    public static void Clear()
    {
        Close();
        items.Clear();
        icons.Clear();
        missing.Clear();
    }

    public static void Icon(int id, int fallback, int x, int y, int w, int h)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        if (id >= 0 && !missing.Contains(id))
        {
            try
            {
                if (!icons.TryGetValue(id, out var icon))
                {
                    var item = Get(id);
                    if (item != null)
                        icons[id] = icon = ItemViewFactory.LoadItemIcon(item);
                }
                var sprite = icon?.Sprite;
                if (sprite && sprite.texture)
                {
                    var tex = sprite.texture;
                    var rect = sprite.textureRect;
                    if (rect.width > 0 && rect.height > 0)
                    {
                        float scale = Math.Min(w / rect.width, h / rect.height);
                        float sw = rect.width * scale,
                            sh = rect.height * scale;
                        GUI.DrawTextureWithTexCoords(
                            new Rect(x + (w - sw) / 2, y + (h - sh) / 2, sw, sh),
                            tex,
                            new Rect(
                                rect.x / tex.width,
                                rect.y / tex.height,
                                rect.width / tex.width,
                                rect.height / tex.height
                            )
                        );
                        return;
                    }
                }
            }
            catch (Exception e)
            {
                missing.Add(id);
                Warn(e);
            }
        }
        string tag =
            stock.ContainsKey(id) ? "TC"
            : id >= Armory.Preview ? ((id - Armory.Preview) % 2 == 0 ? "KIT" : "MAG")
            : id >= 20000 ? "FIR"
            : id == 22 ? "TC"
            : id == 0 ? "RUB"
            : id >= 23 && id <= 30 ? "DOC"
            : fallback switch
            {
                1 => "MED",
                4 => "CASE",
                9 or 10 or 11 => "AMMO",
                _ => CycleUI.Code,
            };
        int mid = y + h / 2;
        UI.Fill(x + w / 4, mid - h / 4, w / 2, 1, 0x659084);
        UI.Fill(x + w / 4, mid + h / 4, w / 2, 1, 0x659084);
        UI.Label(x, y, w, h, tag, h > 100 ? 42 : 12, 0xb1cfc6, 1);
    }

    public static void Hero(
        int id,
        int fallback,
        bool market = false,
        bool pass = false,
        bool arsenal = false
    )
    {
        bool kit = arsenal || id >= Armory.Preview && !stock.ContainsKey(id);
        void Still() =>
            Icon(
                id,
                fallback,
                kit ? 477
                    : pass ? 1023
                    : market ? 635
                    : 504,
                kit ? 328
                    : pass ? 197
                    : market ? 312
                    : 244,
                kit ? 512
                    : pass ? 252
                    : market ? 376
                    : 432,
                kit ? 252
                    : pass ? 180
                    : market ? 270
                    : 336
            );
        if (selected != id)
        {
            Close();
            selected = id;
            retry = Time.unscaledTime + .14f;
        }
        if (id < 0)
        {
            Still();
            return;
        }
        var ev = Event.current;
        var area =
            kit ? new Rect(470, 310, 526, 288)
            : pass ? new Rect(1016, 193, 266, 190)
            : market ? new Rect(630, 312, 386, 276)
            : new Rect(474, 232, 492, 352);
        try
        {
            if (ev.type == EventType.Repaint && !model && Time.unscaledTime >= retry)
            {
                retry = Time.unscaledTime + 2;
                if (!pool && EFT.UI.ItemUiContext.Instance)
                    pool = EFT.UI.ItemUiContext.Instance.WeaponPreviewPool;
                if (!pool)
                    pool = UnityEngine.Object.FindObjectOfType<WeaponPreviewPool>();
                if (pool && Get(id) != null)
                {
                    model = pool.GetWeaponPreview();
                    if (model)
                    {
                        model.SetupItemPreview(Get(id), null, null, null, true, null, false);
                        retry = Time.unscaledTime + 10;
                    }
                }
            }
            var camera = model ? model._weaponPreviewCamera : null;
            if (camera && ev.type == EventType.Repaint)
            {
                if (!target)
                {
                    previous = camera.targetTexture;
                    target = kit
                        ? new RenderTexture(1052, 576, 24)
                        : new RenderTexture(984, 704, 24);
                    target.Create();
                }
                camera.targetTexture = target;
            }
            if (model && camera && target && model._originalObject)
            {
                if (ev.type == EventType.Repaint)
                    GUI.DrawTexture(area, target, ScaleMode.ScaleToFit, true);
                if (
                    ev.type == EventType.MouseDown
                    && area.Contains(ev.mousePosition)
                    && ev.button == 0
                )
                {
                    dragging = true;
                    ev.Use();
                }
                if (ev.type == EventType.MouseUp)
                    dragging = false;
                if (dragging && ev.type == EventType.MouseDrag)
                {
                    model.Rotate(-ev.delta.x * .65f, ev.delta.y * .55f, -75, 75);
                    ev.Use();
                }
                if (
                    ev.type == EventType.ScrollWheel
                    && (!pass || ev.shift)
                    && area.Contains(ev.mousePosition)
                )
                {
                    model.Zoom(-Math.Sign(ev.delta.y) * .1f);
                    ev.Use();
                }
                if (!pass)
                    UI.Label(
                        kit ? 483
                            : market ? 620
                            : 470,
                        kit ? 598
                            : market ? 664
                            : 633,
                        market ? 406 : 500,
                        25,
                        "按住左键旋转    /    滚轮缩放",
                        13,
                        0x97bdb6,
                        1
                    );
                return;
            }
        }
        catch (Exception e)
        {
            Warn(e);
            Close();
            selected = id;
            retry = float.PositiveInfinity;
        }
        Still();
    }
}
