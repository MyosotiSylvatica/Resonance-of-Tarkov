// Resonance of Tarkov | Original author: Echo
// Copyright (c) 2026 Echo
// SPDX-License-Identifier: MIT
// https://github.com/MyosotiSylvatica/Resonance-of-Tarkov
using System;
using System.Text.Json;
using System.Threading.Tasks;

namespace Echo;

internal static class ScanPolicy
{
    public static int BadgeColor(string role)
    {
        if (string.IsNullOrEmpty(role))
            return 0xe1e6ef;
        if (
            role is "followerBigPipe" or "followerBirdEye" or "infectedTagilla"
            || role.StartsWith("boss", StringComparison.Ordinal)
        )
            return 0xff4857;
        if (Fox(role) || role == "pmcBotBlackDivSeason")
            return 0xff9136;
        if (Infected(role))
            return 0xb4f246;
        if (role.StartsWith("follower", StringComparison.Ordinal) || role == "tagillaHelperAgro")
            return 0xffd153;
        if (role.StartsWith("sect", StringComparison.Ordinal))
            return 0xda83ff;
        return role switch
        {
            "pmcBEAR" or "pmcUSEC" => 0x48e3ff,
            "pmcBot" or "exUsec" or "exUsecFree" or "arenaFighter" or "arenaFighterEvent" =>
                0x739aff,
            _ => 0xe1e6ef,
        };
    }

    public static bool Hostile(bool nativeAI, bool observedAI, string group, string other) =>
        (nativeAI || observedAI) && (string.IsNullOrEmpty(group) || group == "0" || group != other);

    public static (int Interval, int Duration) FoxTiming(bool paid, bool recon) =>
        !paid ? (30, 5)
        : recon ? (12, 8)
        : (15, 7);

    public static bool Fox(string role) =>
        role
            is "bossWedgeLab"
                or "followerWedgeLab"
                or "pmcBotBlackDiv"
                or "blackDivision"
                or "bossBullyBlackDiv"
                or "followerBullyBlackDiv"
                or "bossWedge";

    public static bool Infected(string role) =>
        role
            is "infectedAssault"
                or "infectedScreamer"
                or "infectedCivil"
                or "infectedPmc"
                or "infectedLaborant"
                or "infectedTagilla";

    public static bool InRange(bool recon, bool hasPerk, float squaredDistance, string role)
    {
        int radius =
            recon ? 50
            : hasPerk ? 125
            : 100;
        return squaredDistance <= radius * radius && (recon || Infected(role));
    }
}

internal static class ScanViewport
{
    // Project the head first. A world-space offset grows with magnification.
    public static float Marker(
        float u,
        float v,
        float z,
        float width,
        float height,
        float cx,
        float cy,
        float radius,
        bool inside,
        out float x,
        out float y
    )
    {
        if (!BadgePoint(u, v, z, width, height, cx, cy, inside ? radius : 0, out x, out y))
            return 0;
        y -= 11;
        if (y < 9)
            return 0;
        if (radius <= 0)
            return 1;
        float dx = x - cx,
            dy = y - cy;
        float distance = MathF.Sqrt(dx * dx + dy * dy);
        float margin = inside ? radius - distance - 12 : distance - radius - 15;
        float fade = Math.Clamp(margin / Math.Clamp(radius * .08f, 6f, 18f), 0f, 1f);
        return fade * fade * (3 - 2 * fade);
    }

    public static bool BadgePoint(
        float u,
        float v,
        float z,
        float w,
        float h,
        float cx,
        float cy,
        float radius,
        out float x,
        out float y
    )
    {
        x = u * w;
        y = (1 - v) * h;
        if (!(z > 0 && u >= 0 && u <= 1 && v >= 0 && v <= 1))
            return false;
        if (radius > 0)
        {
            float dx = (2 * u - 1) * radius,
                dy = (1 - 2 * v) * radius;
            if (radius <= 12 || dx * dx + dy * dy > (radius - 12) * (radius - 12))
                return false;
            x = cx + dx;
            y = cy + dy;
        }
        return x >= 8 && x <= w - 8 && y >= 9 && y <= h - 1;
    }

    // The gameplay camera may render into the lower-left part of a full-size
    // target before upscaling. The UAV mask already spans the whole projection.
    internal static (float x, float y, float width, float height) Output(
        float x,
        float y,
        float w,
        float h,
        int width,
        int height,
        bool gameplay
    )
    {
        if (width <= 0 || height <= 0 || !(w > 0 && h > 0))
            return default;
        float tolerance = 1.5f / System.Math.Min(width, height);
        if (
            gameplay
            && System.Math.Abs(x) * width < .5f
            && System.Math.Abs(y) * height < .5f
            && w < 1
            && h < 1
            && System.Math.Abs(w - h) <= tolerance
        )
            return (0, 0, width, height);
        return (x * width, (1f - (y + h)) * height, w * width, h * height);
    }
}

internal static class RoleEffects
{
    internal static float Movement(int role, bool sprint, bool runner, bool s2, bool heavy)
    {
        float bonus = sprint && runner ? (s2 ? 1.15f : 1.05f) : 1f;
        float factor =
            role == 1 ? .92f
            : role == 2 ? System.Math.Min(1.08f, 1.15f / bonus)
            : 1f;
        return factor * (sprint && heavy ? .95f : 1f);
    }

    internal static int WeightDelta(int role, bool heavy, bool upper) =>
        System.Math.Min(35, (role == 1 && upper ? 20 : 0) + (heavy ? (upper ? 30 : 5) : 0));

    internal static int CarryBonus(int role, bool heavy, bool logistics) =>
        WeightDelta(role, heavy, true) + (logistics ? 10 : 0);

    internal static float DisplayLimit(float raw, int bonus, float physical) =>
        raw <= 0 || bonus == 0 ? raw
        : physical > 0 ? physical
        : raw + bonus;

    internal static float Limit(float current, float previous, float delta) =>
        current <= 0 || current == previous ? current : current + delta;

    internal static float Drill(float original) => (1f + original) * 1.15f - 1f;
}

internal sealed class SyncWindow
{
    public int Sent { get; private set; }
    public bool Active { get; private set; }
    float deadline,
        retry;

    public void Begin(float now)
    {
        Sent = 0;
        Active = true;
        deadline = now + 25;
        retry = now + 1;
    }

    public void Stop() => Active = false;

    public bool Expired(float now) => Active && now >= deadline;

    public bool StartRequest(float now, bool pending)
    {
        if (!Active || pending || now < retry || Expired(now) || Sent >= 5)
            return false;
        Sent++;
        retry = now + (Sent < 3 ? 2 : 4);
        return true;
    }
}

internal static class HordePolicy
{
    public const int PatrolSlice = 3;
    public const float PatrolInterval = .09f;

    public static int RetryDelay(int failures) =>
        failures <= 1 ? 6
        : failures == 2 ? 12
        : 24;

    public static bool KeepRoute(bool stalled, float shiftSquared, float elapsed) =>
        !stalled && shiftSquared < 36f && elapsed < 10f;

    // Only extend successful routes while the bot is still making progress.
    public static bool ExtendRoute(
        bool stalled,
        float distance2,
        float shift2,
        float age,
        bool costly
    )
    {
        if (stalled || distance2 < 60 * 60 || shift2 >= 20 * 20)
            return false;
        bool far = distance2 >= 100 * 100;
        if (!far && !costly)
            return false;
        float cooldown = far ? (costly ? 6f : 4f) : 4f;
        float drift = far ? 12f : 8f;
        return age < cooldown || (shift2 < drift * drift && age < (far ? 16f : 12f));
    }

    public static bool InRing(float meters) => meters >= 45 && meters <= 150;

    public static bool Pursue(bool heavy, float squared) =>
        squared > 4 && (heavy || squared <= 160 * 160);

    // Count distant infected against the hard limit, but not the local encounter target.
    public static int NearbyDeficit(int humans, bool heavy, int near, int alive, int cap)
    {
        if (humans < 1)
            return 0;
        int target = heavy ? (humans > 1 ? 10 : 7) : (humans > 1 ? 7 : 4);
        return System.Math.Max(0, System.Math.Min(cap - alive, target - near));
    }

    public static int DefaultLimit(bool heavy, bool team) =>
        heavy ? (team ? 18 : 14) : (team ? 16 : 10);

    public static float ZoneScore(
        float minPlayer,
        float nearest,
        float mean,
        int nearby,
        bool repeated
    )
    {
        if (minPlayer < 45 || !InRing(nearest) || mean > 150)
            return float.MaxValue;
        return (nearest > 100 ? 300 : 0)
            + System.Math.Abs(nearest - 55)
            + System.Math.Max(0, mean - 65)
            + System.Math.Min(nearby, 6) * 5
            + (repeated ? 40 : 0);
    }

    public static int Slice(int budget, int alive, int humans, int cap = 0) =>
        humans <= 0
            ? 0
            : System.Math.Max(
                0,
                System.Math.Min(
                    System.Math.Min(3, budget),
                    (cap > 0 ? cap : DefaultLimit(true, humans > 1)) - alive
                )
            );

    public static int Delay(bool heavy, bool team, System.Random rng) =>
        heavy
            ? (team ? rng.Next(15, 26) : rng.Next(18, 30))
            : (team ? rng.Next(24, 41) : rng.Next(30, 51));

    public static int Amount(
        int humans,
        int alive,
        bool started,
        int random,
        bool heavy = false,
        int cap = 0
    )
    {
        if (humans < 1)
            return 0;
        bool team = humans > 1;
        int room = (cap > 0 ? cap : DefaultLimit(heavy, team)) - alive;
        int batch =
            !started ? (heavy ? (team ? 10 : 6) : (team ? 8 : 5)) - alive
            : team ? (heavy ? 6 : 5) + random % 4
            : (heavy ? 4 : 3) + random % 3;
        return System.Math.Max(0, System.Math.Min(room, batch));
    }
}

internal static class MenuSync
{
    internal sealed class Fault(string step, string detail) : Exception(detail)
    {
        internal readonly string Step = step;
    }

    internal static JsonElement Parse(string text, int priceCount)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new Fault("empty", "empty");
        var json = JsonSerializer.Deserialize<JsonElement>(text);
        if (json.ValueKind == JsonValueKind.String)
            json = JsonSerializer.Deserialize<JsonElement>(json.GetString() ?? "null");
        if (json.ValueKind != JsonValueKind.Object)
            throw new Fault("data", "root");
        if (json.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.String)
            return json;
        if (
            !json.TryGetProperty("version", out var protocol)
            || protocol.ValueKind != JsonValueKind.Number
            || !protocol.TryGetInt32(out var v)
            || v != 17
        )
            throw new Fault("protocol", "version");
        if (
            !json.TryGetProperty("prices", out var prices)
            || prices.ValueKind != JsonValueKind.Array
            || prices.GetArrayLength() != priceCount
        )
            throw new Fault("protocol", "prices");
        if (!json.TryGetProperty("s", out var state) || state.ValueKind != JsonValueKind.Object)
            throw new Fault("data", "s");
        static void Need(JsonElement parent, string name, JsonValueKind kind)
        {
            if (
                !parent.TryGetProperty(name, out var x)
                || x.ValueKind != kind
                || kind == JsonValueKind.Number && !x.TryGetInt32(out _)
            )
                throw new Fault("data", name);
        }
        Need(json, "balance", JsonValueKind.Number);
        Need(state, "Revision", JsonValueKind.Number);
        Need(state, "Level", JsonValueKind.Number);
        Need(state, "Xp", JsonValueKind.Number);
        Need(state, "Rp", JsonValueKind.Number);
        Need(state, "Raids", JsonValueKind.Array);
        Need(state, "Receipts", JsonValueKind.Array);
        if (
            !state.TryGetProperty("Elite", out var elite)
            || elite.ValueKind is not (JsonValueKind.True or JsonValueKind.False)
        )
            throw new Fault("data", "Elite");
        return json;
    }

    internal static async Task<JsonElement> Fetch(
        string action,
        Func<string, Task<string>> post,
        int priceCount,
        int delayMs = 1000,
        int timeoutMs = 15000
    )
    {
        for (int attempt = 0; ; attempt++)
        {
            try
            {
                var task = post(attempt == 0 ? action : "snapshot");
                if (
                    !task.IsCompleted
                    && await Task.WhenAny(task, Task.Delay(timeoutMs)).ConfigureAwait(false) != task
                )
                {
                    _ = task.ContinueWith(
                        t =>
                        {
                            _ = t.Exception;
                        },
                        TaskContinuationOptions.OnlyOnFaulted
                    );
                    throw new TimeoutException();
                }
                return Parse(await task.ConfigureAwait(false), priceCount);
            }
            catch (Exception e)
                when (action == "view"
                    && attempt < 2
                    && (
                        e
                        is TimeoutException
                            or OperationCanceledException
                            or System.IO.IOException
                            or System.Net.Http.HttpRequestException
                            or JsonException
                            or Fault { Step: "empty" }
                    )
                )
            {
                await Task.Delay(delayMs * (attempt + 1)).ConfigureAwait(false);
            }
        }
    }
}

internal static class NativeRaidPolicy
{
    public static bool Eligible(int kind, bool owner, string token, int intensity) =>
        kind is 1 or 10 && owner && !string.IsNullOrWhiteSpace(token) && intensity > 0;

    public static bool Request(bool done, bool entered, bool ordinary) =>
        !done && !entered && !ordinary;
}

internal sealed class CrowdClock
{
    float last = float.NaN,
        retry;
    int failures;

    public void Result(float next, float time)
    {
        if (next != last)
        {
            failures = 0;
            retry = 0;
            return;
        }
        failures = Math.Min(failures + 1, 5);
        retry = time + (1 << failures);
    }

    public bool registered,
        checkedOnce;
    public int kicks;

    public bool Due(float next, float time)
    {
        bool overdue =
            next == last && float.IsFinite(next) && next >= 0 && time > next + 1 && time >= retry;
        if (next != last)
        {
            failures = 0;
            retry = 0;
        }
        last = next;
        if (overdue)
            kicks++;
        return overdue;
    }
}
