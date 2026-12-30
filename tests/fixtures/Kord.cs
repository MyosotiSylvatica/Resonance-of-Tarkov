using System;
using System.Collections.Generic;

public class KordTest
{
    enum EQuestStatus
    {
        AvailableForFinish,
        Success,
    }

    class TemplateData
    {
        public string Id;
        public string SeasonId = "69e232a764dfe95549003f0f";
        public int[] Rewards = new int[1];
    }

    class Reward
    {
        public TemplateData Template = new TemplateData();
        public EQuestStatus QuestStatus;
        public int changes;

        public void SetStatus(EQuestStatus value, bool notify, bool server)
        {
            if (!notify || !server)
                throw new Exception();
            changes++;
            QuestStatus = value;
        }
    }

    class Claims
    {
        public HashSet<string> seen = new HashSet<string>();

        public bool IsClaimed(string season, string id) => seen.Contains(season + id);

        public void AddReward(string season, string id)
        {
            if (!seen.Add(season + id))
                throw new Exception("Duplicate");
        }
    }

    class SeasonalRewardBook
    {
        public string ProfileId = "me";
        public int Pointer => 1;
        public Claims _claims = new Claims();
        public Dictionary<string, Reward> rows = new Dictionary<string, Reward>();

        public Reward GetConditional(string id) => rows.TryGetValue(id, out var row) ? row : null;
    }

    static class Debug
    {
        public static void Log(string s) { }

        public static void LogWarning(string s) => throw new Exception(s);
    }

    // INSERT_PRODUCTION_METHODS
    public static void Run()
    {
        // Add-Type can reuse this fixture across consecutive builds in one shell.
        unlocked.Clear();
        confirmedPmc = null;
        var b = new SeasonalRewardBook();
        BookLoaded(b);
        const string a = "6a4dfeed8f8e957fd91ed127",
            other = "6a4dff7d183eda81ef8525a2";
        foreach (var id in new[] { a, other, "unrelated" })
        {
            var row = new Reward();
            row.Template.Id = id;
            b.rows[id] = row;
        }
        unlocked.Add(a);
        unlocked.Add("unrelated");
        confirmedPmc = "else";
        SyncOffers();
        if (b._claims.seen.Count != 0)
            throw new Exception("wrong PMC");
        confirmedPmc = "me";
        SyncOffers();
        SyncOffers();
        if (
            !recount
            || reconcile
            || b._claims.seen.Count != 1
            || b.rows[a].changes != 1
            || b.rows[other].changes != 0
            || b.rows["unrelated"].changes != 0
        )
            throw new Exception("wrong flags");
        unlocked.Add(other);
        b.rows[other].Template.SeasonId = "other";
        SyncOffers();
        if (b._claims.seen.Count != 1)
            throw new Exception("wrong season");
        BookClosed(b);
        if (book != null)
            throw new Exception("disposed");
    }
}
