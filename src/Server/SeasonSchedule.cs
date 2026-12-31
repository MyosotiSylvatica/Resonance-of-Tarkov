// Resonance of Tarkov | Original author: Echo
// Copyright (c) 2026 Echo
// SPDX-License-Identifier: MIT
// https://github.com/MyosotiSylvatica/Resonance-of-Tarkov
using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Echo;

// StartDay is measured from start.txt. Global events keep using their original clock.
public sealed record SeasonSchedule(
    int StartDay = 0,
    int Index = 0,
    int Duration = 60,
    bool Rotate = true
)
{
    public int Limit => Rotate ? Duration : int.MaxValue;

    public (int Index, int Day) Resolve(int elapsed)
    {
        int days = elapsed - StartDay;
        int cycles = days > 0 ? days / Limit : 0;
        return (checked(Index + cycles), days - cycles * Limit);
    }

    public sealed record Settings
    {
        public int StartingSeason { get; init; } = 1;
        public int SeasonDurationDays { get; init; } = 60;
        public bool AutoRotation { get; init; } = true;
        public int SwitchToSeason { get; init; }
        public SeasonSchedule Anchor { get; init; }
    }

    static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        IgnoreReadOnlyProperties = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    public static SeasonSchedule Load(string directory, int elapsed, bool existingServer)
    {
        var file = Path.Combine(directory, "season-settings.json");
        var config = File.Exists(file)
            ? JsonSerializer.Deserialize<Settings>(File.ReadAllText(file), Options)
            : new Settings();
        if (
            config == null
            || config.StartingSeason is < 1 or > 4
            || config.SwitchToSeason is < 0 or > 4
            || config.SeasonDurationDays is < 1 or > 365
            || config.Anchor is { Duration: < 1 or > 365 } or { Index: < 0 } or { StartDay: < 0 }
        )
            throw new InvalidDataException(
                "Invalid season-settings.json. Seasons 1-4, switch 0-4, duration 1-365 days."
            );

        var old =
            config.Anchor
            ?? (
                existingServer
                    ? new SeasonSchedule()
                    : new SeasonSchedule(
                        0,
                        config.StartingSeason - 1,
                        config.SeasonDurationDays,
                        config.AutoRotation
                    )
            );
        var (index, day) = old.Resolve(elapsed);
        var next = old;
        int target = config.SwitchToSeason;
        if (target != 0 && target != index % 4 + 1)
        {
            if (day < 0)
                throw new InvalidDataException(
                    "Cannot switch before the current season starts. Check start.txt and server date."
                );
            // Advance to the requested theme without reusing an earlier season ID.
            int distance = (target - 1 - index % 4 + 4) % 4;
            next = new SeasonSchedule(
                elapsed,
                checked(index + distance),
                config.SeasonDurationDays,
                config.AutoRotation
            );
        }
        else if (old.Duration != config.SeasonDurationDays || old.Rotate != config.AutoRotation)
        {
            if (config.AutoRotation && day >= config.SeasonDurationDays)
                throw new InvalidDataException(
                    "Season already exceeds the requested duration. Choose a longer duration or switch to a different season."
                );
            next = new SeasonSchedule(
                elapsed - day,
                index,
                config.SeasonDurationDays,
                config.AutoRotation
            );
        }
        if (next != old)
            Backup(
                directory,
                config with
                {
                    Anchor = old,
                    SwitchToSeason = 0,
                    SeasonDurationDays = old.Duration,
                    AutoRotation = old.Rotate,
                }
            );
        if (config.Anchor != next || target != 0)
        {
            // Commit the new anchor and clear the one-shot request in the same rename.
            var temp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
            File.WriteAllText(
                temp,
                JsonSerializer.Serialize(config with { Anchor = next, SwitchToSeason = 0 }, Options)
            );
            File.Move(temp, file, true);
        }
        return next;
    }

    static void Backup(string directory, Settings previous)
    {
        var user = Directory.GetParent(directory)?.Parent;
        var profiles = Path.Combine(user.FullName, "profiles");
        if (!Directory.Exists(profiles))
            throw new DirectoryNotFoundException(
                "Season change cancelled. Cannot back up " + profiles
            );
        var dest = Path.Combine(
            directory,
            "season-backups",
            DateTime.UtcNow.ToString(
                "yyyyMMdd-HHmmss",
                System.Globalization.CultureInfo.InvariantCulture
            )
                + "-"
                + Guid.NewGuid().ToString("N")
        );
        Directory.CreateDirectory(Path.Combine(dest, "profiles"));
        Directory.CreateDirectory(Path.Combine(dest, "mod"));
        foreach (var file in Directory.EnumerateFiles(profiles, "*.json"))
            File.Copy(file, Path.Combine(dest, "profiles", Path.GetFileName(file)));
        foreach (var file in Directory.EnumerateFiles(directory))
        {
            var name = Path.GetFileName(file);
            if (
                name == "start.txt"
                || (
                    name.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
                    && !name.Equals("season-settings.json", StringComparison.OrdinalIgnoreCase)
                )
            )
                File.Copy(file, Path.Combine(dest, "mod", name));
        }
        File.WriteAllText(
            Path.Combine(dest, "mod", "season-settings.json"),
            JsonSerializer.Serialize(previous, Options)
        );
        Console.WriteLine("[Echo] Season backup: " + dest);
    }
}
