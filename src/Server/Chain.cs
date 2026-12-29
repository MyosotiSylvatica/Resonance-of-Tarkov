// Resonance of Tarkov | Original author: Echo
// Copyright (c) 2026 Echo
// SPDX-License-Identifier: MIT
// https://github.com/MyosotiSylvatica/Resonance-of-Tarkov
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Utils;

namespace Echo;

public static class Chain
{
    // Fallback for missing locale entries, indexed by Season.Ids.
    static readonly string[] EnglishNames =
        "Hemophilia|Osteoporosis|Polydipsia|Chronic Fatigue Syndrome|Thrombophilia|Sturdy Bones|Hypodipsia|Polyphagia|Sprinter|Well That Hurt!|Exhaustion|Marathon Runner|Youth|Incompetent|Personality Vacuum|Dr. Jekyll|Allergic|No Flea Market|Bushborne|Juice Time|Street Tax|The Tarkov Shooter|Diet|Third Leg|Kappa Protocol|Prodigy|Lucky|Unlucky|Safecracker|Sailor's Nostalgia|Hercules|Average|Underdog|Broken Secure Container".Split(
            '|'
        );

    // EFT supplies a multiline bullet list in {0} and an already formatted value in {1}.
    public static void InstallSkillLabels(LocaleTable locales)
    {
        foreach (var pair in locales.Global)
        {
            int lang = pair.Key switch
            {
                "ch" => 0,
                "en" => 1,
                "ru" => 2,
                _ => -1,
            };

            pair.Value.AddTransformer(dict =>
            {
                if (dict == null)
                    return dict;
                // SPT stores original names under " name". The skill UI also requests " Name".
                for (int i = 0; i < S2.Cost.Length; i++)
                {
                    string id = S2.Id(i);
                    if (id == null)
                        continue;
                    string name;
                    if (i < Season.Ids.Length)
                    {
                        string source = Season.Ids[i];
                        if (
                            !dict.TryGetValue(source + " name", out name)
                            || string.IsNullOrWhiteSpace(name)
                        )
                            dict.TryGetValue(source + " Name", out name);
                        if (string.IsNullOrWhiteSpace(name))
                            name = EnglishNames[i];
                    }
                    else
                    {
                        name =
                            lang == 2
                                ? i switch
                                {
                                    36 => "Быстрый крафт",
                                    37 => "Клептоман",
                                    38 => "Устранение задержек",
                                    _ => null,
                                }
                                : null;
                        name ??= (lang == 0 ? S2.Zh : S2.En)[i].Split('·')[0];
                    }
                    dict[id + " name"] = dict[id + " Name"] = name;
                }
                if (lang < 0)
                    return dict;
                void Label(string key, string zh, string en, string ru)
                {
                    dict["Perks/SkillTooltip/" + key + "{0}{1}"] =
                        (
                            lang == 0 ? zh
                            : lang == 1 ? en
                            : ru
                        ) + "\n{0}";
                }
                Label(
                    "XpUpMultiplier",
                    "技能升级速度加快 {1}",
                    "Skill leveling speed increased by {1}",
                    "Скорость прокачки выше на {1}"
                );
                Label(
                    "XpDownMultiplier",
                    "技能升级速度减慢 {1}",
                    "Skill leveling speed reduced by {1}",
                    "Скорость прокачки ниже на {1}"
                );
                Label(
                    "LevelCap",
                    "技能等级上限：{1}",
                    "Skill level cap: {1}",
                    "Максимальный уровень навыка: {1}"
                );
                return dict;
            });
        }
    }

    static string Read(string file)
    {
        using var s = typeof(Chain).Assembly.GetManifestResourceStream(file);
        using var r = new StreamReader(s);
        return r.ReadToEnd();
    }

    public static readonly HashSet<string> Ids = System
        .Text.Json.JsonSerializer.Deserialize<Dictionary<string, System.Text.Json.JsonElement>>(
            Read("Chain.json")
        )
        .Keys.ToHashSet();

    public static int Install(TemplateTable templates, LocaleTable locales, JsonUtil json)
    {
        var batch = json.Deserialize<Dictionary<MongoId, Quest>>(Read("Chain.json"));
        if (batch.Count != 20)
            throw new InvalidDataException("Incomplete campaign");
        if (batch.Keys.Any(templates.Quests.ContainsKey))
            return 0;
        var texts = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string[]>>(
            Read("ChainLabels.json")
        );
        foreach (var pair in locales.Global)
        {
            int i =
                pair.Key == "ch" ? 0
                : pair.Key == "ru" ? 2
                : 1;
            pair.Value.AddTransformer(dict =>
            {
                if (dict == null)
                    return dict;
                foreach (var line in texts)
                    dict[line.Key] = line.Value[i];
                return dict;
            });
        }
        foreach (var q in batch)
            templates.Quests.Add(q.Key, q.Value);
        return batch.Count;
    }
}
