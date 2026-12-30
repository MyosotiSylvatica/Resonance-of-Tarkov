// Resonance of Tarkov | Original author: Echo
// Copyright (c) 2026 Echo
// SPDX-License-Identifier: MIT
// https://github.com/MyosotiSylvatica/Resonance-of-Tarkov
using System;
using System.Collections.Generic;
using Comfort.Common;
using EFT;
using EFT.Communications;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo;

internal sealed class Pulse
{
    internal static BepInEx.Configuration.ConfigEntry<bool> flip;

    sealed class Part
    {
        public Renderer renderer;
        public int count;
    }

    readonly List<Part> active = new();

    sealed class Target
    {
        public Player player;
        public int headFrame = -1;
        public Vector3 headOffset;
        public int color;
        public List<Part> parts = new();
    }

    readonly List<Target> targets = new();
    readonly List<Target> missingMeshes = new();
    Material edge,
        center;
    RenderTexture mask;
    CommandBuffer cmd;
    float started,
        ready;
    int frame;
    bool visible,
        personal,
        logged;
    Camera.CameraCallback renderScan;
    int sourceCamera;
    Rect output;
    static readonly Pulse reconScan = new() { personal = true };
    static readonly Pulse infectionScan = new();
    internal static bool Visible => reconScan.visible || infectionScan.visible;

    static List<Player> Enemies(GameWorld world, Player me, string mode)
    {
        var observed = EventHud.ObservedBots();
        var list = world.AllAlivePlayersList;
        var enemies = new List<Player>();
        int recovered = 0,
            extra = 0;
        void Consider(Player p, bool remote)
        {
            if (!Alive(p) || p == me || p.IsYourPlayer)
                return;
            bool native = p.IsAI;
            if (!ScanPolicy.Hostile(native, remote, me.GroupId, p.GroupId))
                return;
            if (!native)
                recovered++;
            enemies.Add(p);
        }
        int count = observed?.Count ?? -1;
        for (int i = 0; i < list.Count; i++)
        {
            var p = list[i];
            if (p)
                Consider(p, observed?.Remove(p.Pointer) == true);
        }
        if (observed != null)
        {
            int before = enemies.Count;
            foreach (var p in observed.Values)
                Consider(p, true);
            extra = enemies.Count - before;
        }
        Debug.Log(
            $"[Resonance] UAV {mode} world={list.Count} observedAI={count} recovered={recovered} extra={extra} enemies={enemies.Count}"
        );
        return enemies;
    }

    float duration = 2.5f;

    static void Tell(string zh, string en) =>
        NotificationManager.DisplayMessageNotification(
            Language.Russian
                    ? en.Replace(
                            "Recon · Scanning 50 m every 60 seconds",
                            "Разведчик · 50 м каждые 60 с"
                        )
                        .Replace("UAV online · Scanning ", "БПЛА · ")
                        .Replace(" m every 30 seconds", " м каждые 30 с")
                        .Replace("Recon · ", "Разведчик · ")
                        .Replace(" AI targets within 50 m", " целей ИИ в радиусе 50 м")
                        .Replace("UAV scan · ", "БПЛА · ")
                        .Replace(" infected within ", " заражённых в радиусе ")
                        .Replace("UAV scan unavailable", "БПЛА недоступен")
                : Language.English ? en
                : zh,
            ENotificationDurationType.Default,
            ENotificationIconType.Note
        );

    static Camera WorldCamera()
    {
        var manager = EFT.CameraControl.CameraManager.Instance;
        var camera = manager?.Camera;
        return camera && camera.isActiveAndEnabled ? camera : Camera.main;
    }

    static Rect OutputRect(Camera cam, int width, int height)
    {
        var v = cam.rect;
        var main = EFT.CameraControl.CameraManager.Instance?.Camera;
        bool gameplay =
            main && main.Pointer == cam.Pointer
            || (!main || !main.isActiveAndEnabled) && cam.name == "FPS Camera RS";
        var r = ScanViewport.Output(v.x, v.y, v.width, v.height, width, height, gameplay);
        return new Rect(r.x, r.y, r.width, r.height);
    }

    void Stop()
    {
        visible = false;
        frame = -1;
        if (renderScan != null)
        {
            Camera.onPostRender -= renderScan;
            renderScan = null;
        }
        targets.Clear();
        active.Clear();
        missingMeshes.Clear();
        if (cmd != null)
        {
            cmd.Release();
            cmd = null;
        }
        if (mask)
        {
            mask.Release();
            UnityEngine.Object.Destroy(mask);
            mask = null;
        }
        if (edge)
            UnityEngine.Object.Destroy(edge);
        if (center)
            UnityEngine.Object.Destroy(center);
        edge = center = null;
    }

    internal static void Reset()
    {
        reconScan.ready = infectionScan.ready = 0;
        foxReady = foxUntil = 0;
        foxTargets.Clear();
        reconScan.Stop();
        infectionScan.Stop();
    }

    static Material Ink(Shader s, Color color)
    {
        var m = new Material(s);
        m.SetInt("_SrcBlend", (int)BlendMode.One);
        m.SetInt("_DstBlend", 0);
        m.SetInt("_Cull", 0);
        m.SetInt("_ZWrite", 0);
        m.SetInt("_ZTest", (int)CompareFunction.Always);
        m.SetColor("_Color", color);
        return m;
    }

    static bool Alive(Player p) =>
        p && p.gameObject.activeInHierarchy && p.HealthController?.IsAlive == true;

    internal static void Tick(float now, bool infection)
    {
        reconScan.Advance(now, RaidPerks.Recon);
        infectionScan.Advance(now, infection);
    }

    void Advance(float now, bool enabled)
    {
        try
        {
            if (!enabled)
            {
                if (visible)
                    Stop();
                ready = 0;
                return;
            }
            if (!visible && now < ready)
                return;
            var world = Singleton<GameWorld>.Instance;
            var me = world ? world.MainPlayer : null;
            if (!Alive(me))
            {
                if (visible)
                    Stop();
                return;
            }
            if (visible)
            {
                if (now - started >= duration)
                    Stop();
                return;
            }
            bool first = ready == 0;

            int radius =
                personal ? 50
                : RaidPerks.Recon ? 125
                : 100;
            duration = radius == 125 ? 3.5f : 2.5f;
            ready = now + (personal ? 60 : 30);
            if (first)
            {
                Debug.Log(
                    $"[Resonance] UAV armed personal={personal} radius={radius} next={ready:0.0}"
                );
                if (personal)
                    Tell(
                        "侦查手 · 每 60 秒感知 50 米内敌情",
                        "Recon · Scanning 50 m every 60 seconds"
                    );
                else
                    Tell(
                        $"UAV 已上线 · 每 30 秒扫描 {radius} 米",
                        $"UAV online · Scanning {radius} m every 30 seconds"
                    );
                return;
            }
            foreach (var p in Enemies(world, me, personal ? "recon" : "infection"))
            {
                if (
                    !ScanPolicy.InRange(
                        personal,
                        RaidPerks.Recon,
                        (p.Position - me.Position).sqrMagnitude,
                        personal ? null : p.Profile?.Info?.Settings?.Role.ToString()
                    )
                )
                    continue;
                var t = new Target { player = p };
                // Cache all LODs, including ones disabled at scan time.
                foreach (var mesh in p.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (!mesh || !mesh.sharedMesh)
                        continue;
                    t.parts.Add(new Part { renderer = mesh, count = mesh.sharedMesh.subMeshCount });
                }
                foreach (var item in p.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (!item)
                        continue;
                    var filter = item.GetComponent<MeshFilter>();
                    if (!filter || !filter.sharedMesh)
                        continue;
                    string label = (item.name + " " + filter.sharedMesh.name).ToLowerInvariant();
                    if (
                        label.Contains("head")
                        || label.Contains("body")
                        || label.Contains("zombie")
                        || label.Contains("infected")
                        || label.Contains("boots")
                        || label.Contains("glove")
                    )
                        t.parts.Add(
                            new Part { renderer = item, count = filter.sharedMesh.subMeshCount }
                        );
                }
                targets.Add(t);
            }
            int n = targets.Count;
            Debug.Log(
                $"[Resonance] UAV personal={personal} radius={radius} targets={n} next={ready:0.0}"
            );
            if (RaidPerks.Recon)
                RaidPerks.Sample(512, "scan radius -> targets", radius, n);
            if (n > 0)
            {
                var shader = Shader.Find("Hidden/Internal-Colored");
                if (!shader || !shader.isSupported || !WorldCamera())
                    throw new InvalidOperationException("camera or color shader unavailable");
                edge = Ink(shader, Color.white);
                center = Ink(shader, Color.clear);
                cmd = new CommandBuffer();
                mask = new RenderTexture(
                    Math.Max(1, Screen.width),
                    Math.Max(1, Screen.height),
                    0,
                    RenderTextureFormat.ARGB32
                );
                mask.filterMode = FilterMode.Point;
                if (!mask.Create())
                    throw new InvalidOperationException("mask allocation");
                started = now;
                logged = false;
                visible = true;
                frame = -1;
                renderScan = (Action<Camera>)Capture;
                Camera.onPostRender += renderScan;
            }
            if (personal)
                Tell($"侦查手 · 50 米内发现 {n} 个 AI 目标", $"Recon · {n} AI targets within 50 m");
            else
                Tell(
                    $"UAV 扫描 · {radius} 米内发现 {n} 名感染者",
                    $"UAV scan · {n} infected within {radius} m"
                );
        }
        catch (Exception e)
        {
            Fail(e);
        }
    }

    void Fail(Exception e)
    {
        Stop();
        Debug.LogWarning("[Resonance] UAV " + e.Message);
        try
        {
            Tell("UAV 扫描不可用", "UAV scan unavailable");
        }
        catch { }
    }

    // Build the mask while the world camera still owns this frame's pose and projection.
    void Capture(Camera cam)
    {
        try
        {
            if (!visible || !cam || cam != WorldCamera() || Time.unscaledTime - started >= duration)
                return;
            frame = -1;
            if (
                Singleton<GameWorld>.Instance?.MainPlayer?.ProceduralWeaponAnimation?.IsAiming
                == true
            )
                return;
            using var sample = PassSample.Scan.Start();
            int maskWidth = mask.width,
                maskHeight = mask.height;
            if (maskWidth != Screen.width || maskHeight != Screen.height)
            {
                Stop();
                return;
            }
            var rect = OutputRect(cam, Screen.width, Screen.height);
            if (rect.width <= 0 || rect.height <= 0)
                return;
            if (!logged)
            {
                logged = true;
                Debug.Log(
                    $"[Resonance] UAV camera={cam.name} screen={Screen.width}x{Screen.height} rendered={cam.pixelWidth}x{cam.pixelHeight} viewport={cam.rect} mask={mask.width}x{mask.height} output={rect.x},{rect.y},{rect.width},{rect.height} fov={cam.fieldOfView}"
                );
            }
            float age = Time.unscaledTime - started;
            if (age >= duration)
                return;
            {
                frame = -1;
                cmd.Clear();
                cmd.SetRenderTarget(new RenderTargetIdentifier(mask));
                cmd.ClearRenderTarget(false, true, Color.clear);
                // Supply camera-space projection once. The command buffer handles the render target.
                cmd.SetViewport(new Rect(0, 0, mask.width, mask.height));
                var proj = cam.projectionMatrix;
                var view = cam.worldToCameraMatrix;
                for (int i = targets.Count - 1; i >= 0; i--)
                    if (!Alive(targets[i].player))
                        targets.RemoveAt(i);
                active.Clear();
                missingMeshes.Clear();
                foreach (var target in targets)
                {
                    int start = active.Count;
                    bool seen = false;
                    foreach (var part in target.parts)
                    {
                        var renderer = part.renderer;
                        if (
                            !renderer
                            || !renderer.enabled
                            || !renderer.gameObject.activeInHierarchy
                            || renderer.forceRenderingOff
                        )
                            continue;
                        bool drawn = renderer.isVisible;
                        if (drawn && !seen)
                        {
                            active.RemoveRange(start, active.Count - start);
                            seen = true;
                        }
                        if (seen && !drawn)
                            continue;
                        active.Add(part);
                    }
                    if (active.Count == start)
                        missingMeshes.Add(target);
                }
                if (active.Count == 0)
                    return;
                // Eight neighbouring pixels form the outside edge. Clear the shared interior last.
                float step = maskHeight >= 1800 ? 4f : 2f;
                for (int pass = 0; pass < 9; pass++)
                {
                    var shift = Matrix4x4.identity;
                    int cell =
                        pass == 8 ? 4
                        : pass < 4 ? pass
                        : pass + 1;
                    shift.m03 = (cell % 3 - 1) * step / maskWidth;
                    shift.m13 = (cell / 3 - 1) * step / maskHeight;
                    cmd.SetViewProjectionMatrices(view, shift * proj);
                    foreach (var part in active)
                        for (int sub = 0; sub < part.count; sub++)
                            cmd.DrawRenderer(part.renderer, pass == 8 ? center : edge, sub, 0);
                }
                Graphics.ExecuteCommandBuffer(cmd);
                output = rect;
                sourceCamera = cam.GetInstanceID();
                frame = Time.frameCount;
            }
        }
        catch (Exception e)
        {
            Fail(e);
        }
    }

    static bool badgeWarning;
    static int lensFrame = -1;
    static IntPtr lensId,
        opticId;
    static float lensX,
        lensY,
        lensRadius,
        lastFov;
    static Texture2D badgeMask;

    static Texture2D BadgeMask()
    {
        if (badgeMask)
            return badgeMask;
        var pixels = new Color[64 * 32];
        for (int y = 0; y < 32; y++)
        for (int x = 0; x < 64; x++)
            if (Math.Abs(x - 31.5f) <= y + .5f)
                pixels[y * 64 + x] = Color.white;
        badgeMask = new Texture2D(64, 32, TextureFormat.RGBA32, true)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Trilinear,
        };
        badgeMask.SetPixels(pixels);
        badgeMask.Apply(true, true);
        return badgeMask;
    }

    static readonly List<Target> foxTargets = new();
    static float foxReady,
        foxUntil;

    // Independent of the Recon perk and the infected UAV. Snapshot only living squad members.
    internal static void TrackBlackFox(float now, bool paid)
    {
        var timing = ScanPolicy.FoxTiming(paid, RaidPerks.Recon);
        if (foxReady == 0)
        {
            foxReady = now + timing.Interval;
            return;
        }
        if (now >= foxUntil && foxTargets.Count != 0)
            foxTargets.Clear();
        if (now < foxReady)
            return;
        var world = Singleton<GameWorld>.Instance;
        if (!world || !Alive(world.MainPlayer))
            return;
        foxReady = now + timing.Interval;
        foxUntil = now + timing.Duration;
        foreach (var p in Enemies(world, world.MainPlayer, "fox"))
        {
            if (ScanPolicy.Fox(p.Profile?.Info?.Settings?.Role.ToString()))
                foxTargets.Add(new Target { player = p });
        }
    }

    static void StabilizeLens(IntPtr lens, Camera optic, ref float cx, ref float cy, ref float r)
    { // Share a single lens sample across simultaneous UAV layers.
        int tick = Time.frameCount;
        float fov = optic.fieldOfView;
        bool same = lensId == lens && opticId == optic.Pointer;
        if (!same || lensFrame != tick)
        {
            float dx = cx - lensX,
                dy = cy - lensY;
            bool stable =
                same
                && lensFrame == tick - 1
                && Math.Abs(fov - lastFov) < .25f
                && Math.Abs(r - lensRadius) < .06f * r
                && dx * dx + dy * dy <= 144;
            float blend = stable ? 1 - Mathf.Exp(-32 * Time.unscaledDeltaTime) : 1;
            lensX = Mathf.Lerp(lensX, cx, blend);
            lensY = Mathf.Lerp(lensY, cy, blend);
            lensRadius = Mathf.Lerp(lensRadius, r, blend);
            lensFrame = tick;
            lastFov = fov;
            lensId = lens;
            opticId = optic.Pointer;
        }
        cx = lensX;
        cy = lensY;
        r = lensRadius;
    }

    static void ScanBadges(Camera cam, Player me, Color tint, List<Target> subjects)
    {
        var saved = GUI.color;
        var matrix = GUI.matrix;
        try
        {
            float scale = Math.Max(.8f, Screen.height / 810f);
            GUI.matrix = Matrix4x4.TRS(
                Vector3.zero,
                Quaternion.identity,
                new Vector3(scale, scale, 1)
            );
            float width = Screen.width / scale,
                height = Screen.height / scale;
            Camera optic = null;
            float cx = 0,
                cy = 0,
                r = 0;
            bool aiming = me.ProceduralWeaponAnimation?.IsAiming == true;
            var scope = aiming ? me.ProceduralWeaponAnimation?.CurrentScope : null;
            if (scope?.IsOptic == true || scope?.UsesOpticCamera == true)
            {
                var manager = EFT.CameraControl.CameraManager.Instance?.OpticCameraManager;
                if (manager == null)
                    return;
                optic = manager.Camera;
                var lens = manager.CurrentOpticSight?.LensRenderer;
                if (
                    !optic
                    || optic.Pointer == cam.Pointer
                    || !lens
                    || !lens.gameObject.activeInHierarchy
                )
                    return;
                // Estimate the projected lens radius from its three local half axes.
                var bounds = lens.localBounds;
                var tr = lens.transform;
                Vector3 center = tr.TransformPoint(bounds.center);
                var v = cam.WorldToViewportPoint(center);
                if (v.z <= 0)
                    return;
                cx = v.x * width;
                cy = (1 - v.y) * height;
                var ext = bounds.extents;
                for (int i = 0; i < 3; i++)
                {
                    var axis =
                        i == 0 ? Vector3.right * ext.x
                        : i == 1 ? Vector3.up * ext.y
                        : Vector3.forward * ext.z;
                    var end = cam.WorldToViewportPoint(tr.TransformPoint(bounds.center + axis));
                    if (end.z <= 0)
                        return;
                    var dx = (end.x - v.x) * width;
                    var dy = (end.y - v.y) * height;
                    r = Math.Max(r, Mathf.Sqrt(dx * dx + dy * dy));
                }
                if (!(r > 18 && r < height * .8f))
                    return;
                StabilizeLens(lens.Pointer, optic, ref cx, ref cy, ref r);
            }
            foreach (var target in subjects)
            {
                var p = target.player;
                if (!Alive(p))
                    continue;
                var head = p.PlayerBones?.Head;
                if (head == null && aiming)
                    continue;
                var pos = head == null ? p.Position + Vector3.up * 1.7f : head.position;
                if (aiming)
                {
                    var root = p.Position;
                    var offset = pos - root;
                    float delta = (offset - target.headOffset).sqrMagnitude;
                    float rate = 8 + 42 * Mathf.Clamp01((delta - .0025f) / .02f);
                    float blend =
                        target.headFrame == Time.frameCount - 1 && delta < .09f
                            ? 1 - Mathf.Exp(-rate * Time.unscaledDeltaTime)
                            : 1;
                    target.headOffset = Vector3.Lerp(target.headOffset, offset, blend);
                    target.headFrame = Time.frameCount;
                    pos = root + target.headOffset;
                }
                float x = 0,
                    y = 0,
                    alpha = 0;
                if (optic)
                {
                    var point = optic.WorldToViewportPoint(pos);
                    alpha = ScanViewport.Marker(
                        point.x,
                        point.y,
                        point.z,
                        width,
                        height,
                        cx,
                        cy,
                        r,
                        true,
                        out x,
                        out y
                    );
                }
                if (alpha <= 0)
                {
                    var point = cam.WorldToViewportPoint(pos);
                    alpha = ScanViewport.Marker(
                        point.x,
                        point.y,
                        point.z,
                        width,
                        height,
                        cx,
                        cy,
                        r,
                        false,
                        out x,
                        out y
                    );
                }
                if (!(alpha > 0))
                    continue;
                if (target.color == 0)
                    target.color = ScanPolicy.BadgeColor(
                        p.Profile?.Info?.Settings?.Role.ToString()
                    );
                int rgb = target.color;
                alpha *= tint.a;
                GUI.color = new Color(.01f, .04f, .06f, .9f * alpha);
                var mask = BadgeMask();
                GUI.DrawTexture(new Rect(x - 8, y - 9, 16, 9), mask);
                GUI.color = new Color(
                    (rgb >> 16) / 255f,
                    ((rgb >> 8) & 255) / 255f,
                    (rgb & 255) / 255f,
                    alpha
                );
                GUI.DrawTexture(new Rect(x - 5, y - 8, 10, 6), mask);
            }
        }
        catch (Exception e)
        {
            if (!badgeWarning)
                Debug.LogWarning("[Resonance] UAV ADS badge " + e.Message);
            badgeWarning = true;
        }
        finally
        {
            GUI.color = saved;
            GUI.matrix = matrix;
        }
    }

    internal static void Draw()
    {
        infectionScan.Render();
        reconScan.Render();
    }

    void Render()
    {
        bool fox = personal && foxTargets.Count > 0 && Time.unscaledTime < foxUntil;
        if ((!visible && !fox) || Event.current.type != EventType.Repaint)
            return;
        var tint = GUI.color;
        int depth = GUI.depth;
        var matrix = GUI.matrix;
        try
        {
            var cam = WorldCamera();
            var me = Singleton<GameWorld>.Instance?.MainPlayer;
            if (!cam || !Alive(me))
                return;
            if (fox)
            {
                GUI.depth = -850;
                ScanBadges(
                    cam,
                    me,
                    new Color(1f, .65f, .18f, Mathf.Clamp01((foxUntil - Time.unscaledTime) * 3)),
                    foxTargets
                );
                if (!visible)
                    return;
            }
            var rect = output;
            float age = Time.unscaledTime - started;
            if (age >= duration)
                return;
            GUI.matrix = Matrix4x4.identity;
            GUI.depth = -850;
            GUI.color = personal
                ? new Color(.3f, 1f, .87f, Mathf.Clamp01((duration - age) * 2))
                : new Color(1f, .46f, .13f, Mathf.Clamp01((duration - age) * 2));

            if (me.ProceduralWeaponAnimation?.IsAiming == true)
            {
                ScanBadges(cam, me, GUI.color, targets);
                return;
            }
            if (
                frame != Time.frameCount
                || cam.GetInstanceID() != sourceCamera
                || !mask
                || mask.width != Screen.width
                || mask.height != Screen.height
            )
            {
                ScanBadges(cam, me, GUI.color, targets);
                return;
            }
            GUI.DrawTextureWithTexCoords(
                rect,
                mask,
                flip?.Value == true ? new Rect(0, 1, 1, -1) : new Rect(0, 0, 1, 1)
            );
            // A disabled LOD must not silently drop a detected target.
            if (missingMeshes.Count > 0)
                ScanBadges(cam, me, GUI.color, missingMeshes);
        }
        catch (Exception e)
        {
            Fail(e);
        }
        finally
        {
            GUI.matrix = matrix;
            GUI.color = tint;
            GUI.depth = depth;
        }
    }
}
