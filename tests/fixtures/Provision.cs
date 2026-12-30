using System;

namespace EFT.InventoryLogic
{
    public class Item
    {
        public string Id = "a";
        public string StringTemplateId = "fish";
    }
}

namespace UnityEngine
{
    public class Debug
    {
        public static void Log(string s) { }

        public static void LogWarning(string s)
        {
            throw new Exception(s);
        }
    }
}

enum EPlayerSide
{
    PMC,
    Savage,
}

class ActiveHealthController
{
    public int Pointer = 1,
        fish,
        juice;
    public float water;
    public bool IsAlive = true;

    public class PerkHealthRegenerationEffect { }

    public void ChangeHydration(float value, object _)
    {
        water += value;
    }

    public bool ApplyPerkPainkiller(float seconds)
    {
        juice++;
        return true;
    }

    public bool ApplyPerkTimedRates<T>(float rate, float a, float b, float duration)
    {
        fish++;
        return true;
    }
}

class GameWorld
{
    public static implicit operator bool(GameWorld w) => w != null;

    public GameWorld MainPlayer => this;
    public bool IsYourPlayer = true;
    public GameWorld Profile => this;
    public EPlayerSide Side => EPlayerSide.PMC;
    public ActiveHealthController ActiveHealthController = new ActiveHealthController();
}

class Singleton<T>
    where T : new()
{
    public static T Instance = new T();
}

class Season
{
    public static int ProvisionPerk(string t) => t == "fish" ? 29 : 19;
}

class Time
{
    public static int frameCount = 1;
}

public class ProvisionRegression
{
    static bool initialized = true;

    static bool Has(int i) => true;

    static string lastProvision;
    static int lastFrame;
    static object fishView = new object();
    static IntPtr describedFish = new IntPtr(1);

    static void TraceRegen(ActiveHealthController hp) { }

    // INSERT_PRODUCTION_METHODS
    public static void Run()
    {
        Singleton<GameWorld>.Instance = new GameWorld();
        var hp = Singleton<GameWorld>.Instance.ActiveHealthController;
        var item = new EFT.InventoryLogic.Item();
        var original = fishView;
        Action<string> dispatch = source =>
        {
            if (source == "PROVISION_CALLBACK")
                Provision(hp, item);
        };
        dispatch("DoMedEffect");
        Time.frameCount += 199;
        dispatch("ApplyPerkItemUseEffects");
        dispatch("ApplyPerkItemUseEffects");
        if (hp.fish != 1 || hp.water != 15)
            throw new Exception("duplicate use");
        item.Id = "b";
        Time.frameCount += 300;
        dispatch("ApplyPerkItemUseEffects");
        Time.frameCount += 199;
        dispatch("DoMedEffect");
        if (hp.fish != 2 || hp.water != 30 || fishView != original || describedFish == IntPtr.Zero)
            throw new Exception("refresh");
        item.StringTemplateId = "juice";
        item.Id = "c";
        dispatch("DoMedEffect");
        Time.frameCount += 345;
        dispatch("ApplyPerkItemUseEffects");
        if (hp.juice != 1 || hp.fish != 2)
            throw new Exception("juice");
    }
}
