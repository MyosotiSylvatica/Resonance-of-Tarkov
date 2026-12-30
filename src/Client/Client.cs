// Resonance of Tarkov | Original author: Echo
// Copyright (c) 2026 Echo
// SPDX-License-Identifier: MIT
// https://github.com/MyosotiSylvatica/Resonance-of-Tarkov
using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using SPTushonka.Common.Http;

[assembly: System.Reflection.AssemblyCopyright("Copyright (c) 2026 Echo")]
[assembly: System.Reflection.AssemblyVersion("1.1.1.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.1.1.0")]

namespace Echo;

[BepInPlugin("sptecho.seasons", "Resonance of Tarkov", "1.1.1")]
public sealed class Client : BasePlugin
{
    [DllImport("user32.dll")]
    static extern short GetAsyncKeyState(int key);

    [DllImport("user32.dll")]
    static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);

    readonly string token = Guid.NewGuid().ToString("N");
    readonly HttpListener server = new();
    string origin;

    public override void Load()
    {
        if (Environment.CommandLine.Contains("-batchmode", StringComparison.OrdinalIgnoreCase))
            return;
        InfectedDecisionTrace.Install(this);
        PassSample.Enabled = Config.Bind(
            "Diagnostics",
            "Pass CPU samples",
            false,
            "Log CPU time and managed allocations every 300 calls per stage / 每阶段每 300 次记录耗时与托管分配"
        );
        RaidPerks.Diagnostics = Config.Bind(
            "Diagnostics",
            "Specialization diagnostics",
            false,
            "Log local PMC perk samples / 记录本地 PMC 职业效果采样"
        );
        Pulse.flip = Config.Bind(
            "Interface",
            "Flip UAV vertically",
            false,
            "Flip only the UAV mask vertically / 仅上下翻转 UAV 轮廓"
        );
        Banner.Standalone = Config.Bind(
            "Interface",
            "Standalone Battle Pass tile",
            false,
            "Show Resonance in its original menu position, separate from KORD Breach. Use this if UI Cleanup moves KORD to the taskbar. / 恢复旧版独立入口，不跟随原版通行证移动。关闭后恢复双横幅切换。"
        );
        var english = Config.Bind("Interface", "English", false, "Use English instead of Chinese");
        var russian = Config.Bind(
            "Interface",
            "Russian",
            false,
            "Русский язык / Overrides English"
        );
        Language.Russian = russian.Value;
        Language.English = english.Value || russian.Value;
        Language.Persist = (en, ru) =>
        {
            english.Value = en;
            russian.Value = ru;
        };
        var dataDir = Path.Combine(BepInEx.Paths.GameRootPath, "SPT_Runtime", "SPT_Data");
        Task.Run(() => PerkBook.Load(dataDir));
        Task.Run(Keys);
        try
        {
            RigPlugin.Install(this);
        }
        catch (Exception e)
        {
            Log.LogWarning(e);
        }
        NativeRank.Install(message => Log.LogWarning(message));
        RaidPerks.Install(message => Log.LogWarning(message));
        try
        {
            ModalInput.Install();
        }
        catch (Exception ex)
        {
            Log.LogWarning(ex);
        }
        try
        {
            AddComponent<SeasonMenu>();
        }
        catch (Exception ex)
        {
            Log.LogError(ex);
        }
    }

    async Task Keys()
    {
        bool held = false;
        while (true)
        {
            await Task.Delay(100);
            bool down = GetAsyncKeyState(0x11) < 0 && GetAsyncKeyState(0x75) < 0;
            GetWindowThreadProcessId(GetForegroundWindow(), out var pid);
            if (down && !held && pid == Environment.ProcessId)
            {
                try
                {
                    if (!server.IsListening)
                    {
                        var probe = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
                        probe.Start();
                        origin = "http://127.0.0.1:" + ((IPEndPoint)probe.LocalEndpoint).Port;
                        probe.Stop();
                        server.Prefixes.Clear();
                        server.Prefixes.Add(origin + "/");
                        server.Start();
                        _ = Serve();
                    }
                    Process.Start(
                        new ProcessStartInfo(
                            origin
                                + (
                                    Language.Russian ? "/ru#"
                                    : Language.English ? "/en#"
                                    : "/#"
                                )
                                + token
                        )
                        {
                            UseShellExecute = true,
                        }
                    );
                }
                catch (Exception ex)
                {
                    Log.LogError(ex.Message);
                }
            }
            held = down;
        }
    }

    async Task Serve()
    {
        while (server.IsListening)
        {
            var ctx = await server.GetContextAsync();
            var r = ctx.Request;
            var res = ctx.Response;
            try
            {
                res.Headers["Cache-Control"] = "no-store";
                res.Headers["X-Frame-Options"] = "DENY";
                if (r.Url.GetLeftPart(UriPartial.Authority) != origin)
                {
                    res.StatusCode = 403;
                    continue;
                }
                byte[] bytes;
                if (r.RawUrl == "/resonance.png" && r.HttpMethod == "GET")
                {
                    res.ContentType = "image/png";
                    using var sprite = typeof(Client).Assembly.GetManifestResourceStream(
                        "echo57.png"
                    );
                    res.ContentLength64 = sprite.Length;
                    await sprite.CopyToAsync(res.OutputStream);
                    continue;
                }
                else if (
                    (r.RawUrl == "/ru" || r.RawUrl == "/" || r.RawUrl == "/en")
                    && r.HttpMethod == "GET"
                )
                {
                    res.ContentType = "text/html; charset=utf-8";
                    bytes = File.ReadAllBytes(
                        Path.Combine(
                            Path.GetDirectoryName(typeof(Client).Assembly.Location),
                            r.RawUrl == "/ru" ? "Pass.ru.html"
                                : r.RawUrl == "/en" ? "Pass.en.html"
                                : "Pass.html"
                        )
                    );
                }
                else if (
                    (r.RawUrl == "/perks/ru" || r.RawUrl == "/perks" || r.RawUrl == "/perks/en")
                    && r.HttpMethod == "POST"
                    && r.Headers["Origin"] == origin
                    && r.Headers["X-Echo"] == token
                )
                {
                    res.ContentType = "application/json; charset=utf-8";
                    bytes = Encoding.UTF8.GetBytes(
                        PerkBook.Web(r.RawUrl == "/perks/en", r.RawUrl == "/perks/ru")
                    );
                }
                else if (
                    r.RawUrl == "/api"
                    && r.HttpMethod == "POST"
                    && r.Headers["Origin"] == origin
                    && r.Headers["X-Echo"] == token
                    && r.ContentLength64 is > 0 and < 4096
                )
                {
                    using var reader = new StreamReader(r.InputStream);
                    var payload = await reader.ReadToEndAsync();
                    var result = await RequestHandler.PostJsonAsync("/echo/v17/pass", payload);
                    res.ContentType = "application/json";
                    RaidPerks.Web(result);
                    bytes = Encoding.UTF8.GetBytes(result);
                }
                else
                {
                    res.StatusCode = 403;
                    continue;
                }
                res.ContentLength64 = bytes.Length;
                await res.OutputStream.WriteAsync(bytes);
            }
            catch (Exception ex)
            {
                Log.LogError(ex.Message);
                try
                {
                    res.StatusCode = 502;
                }
                catch { }
            }
            finally
            {
                res.Close();
            }
        }
    }
}
