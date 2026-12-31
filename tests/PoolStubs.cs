using System;
using System.Threading.Tasks;
using Echo;
using EFT;
using EFT.AssetsManager;
using UnityEngine;

namespace UnityEngine
{
    public static class Time
    {
        public static float realtimeSinceStartup;
    }

    public static class Debug
    {
        public static void Log(string s) { }
    }
}

namespace Diz.Jobs
{
    public class YieldDelegate { }
}

namespace Il2CppSystem.Collections.Generic
{
    public interface ICollection<T> { }

    public class List<T> : ICollection<T>
    {
        public void Add(T t) { }

        public A Cast<A>() => (A)(object)this;
    }
}

namespace EFT
{
    public class ResourceKey
    {
        public string path = "zombie";
    }

    public static class InGameBundles
    {
        public static ResourceKey ZOMBIE_BUNDLE_NAME = new();
    }

    public static class EasyAssetsExtensions
    {
        public static bool loaded = true;

        public static bool IsAssetLoaded(object o, string p) => loaded;
    }

    public class ObjectsFactory
    {
        public enum PoolsCategory
        {
            Raid,
        }

        public enum AssemblyType
        {
            Default,
        }

        public class Pools
        {
            public bool UnloadableParent = true;
            public int Pointer = 1;
            public PlayerZombieAssetPool PlayerAssetPool = new(),
                PlayerZombieAssetPool;
            public int PlayersPoolSize = 2;
            public Pools Config => this;
        }

        public Pools p = new();
        public int CurrentRaidNum = 1;
        public object EasyAssets => this;
        public System.Threading.CancellationToken PoolsCancellationToken => default;

        public Pools GetPools(PoolsCategory c) => p;

        public Task LoadBundlesAndCreatePools(params object[] a)
        {
            EasyAssetsExtensions.loaded = true;
            return Task.CompletedTask;
        }
    }
}

namespace EFT.AssetsManager
{
    public class PlayerZombieAssetPool
    {
        public static TaskCompletionSource<PlayerZombieAssetPool> source;

        public static Task<PlayerZombieAssetPool> Create(params object[] a)
        {
            source = new();
            return source.Task;
        }

        public ResourceKey ResourceKey = new();
        public bool IsDisposed;

        public void Dispose() => IsDisposed = true;

        public PlayerZombieAssetPool Pointer => this;
    }
}

class Check
{
    static void Assert(bool ok)
    {
        if (!ok)
            throw new Exception("pool check failed");
    }

    static void Main()
    {
        for (int i = 0; i < 10; i++)
        {
            var f = new ObjectsFactory();
            if (i == 0)
                f.p.PlayerZombieAssetPool = new();
            EasyAssetsExtensions.loaded = i != 1;
            RaidZombiePool.Register(f, default, null, Task.CompletedTask);
            if (i == 2)
                f.CurrentRaidNum++;
            PlayerZombieAssetPool.source = null;
            RaidZombiePool.Start();
            if (i == 0 || i == 2)
            {
                Assert(PlayerZombieAssetPool.source == null);
                continue;
            }
            Task init = i == 9 ? Task.FromException(new Exception("original")) : Task.CompletedTask;
            RaidZombiePool.Join(ref init);
            Assert(!init.IsCompleted);
            var made = new PlayerZombieAssetPool();
            if (i == 3)
                Time.realtimeSinceStartup += 16;
            if (i == 4)
                RaidZombiePool.Stop();
            if (i == 5)
                f.p = new() { Pointer = 2 };
            if (i == 6)
                f.p.PlayerZombieAssetPool = new();
            if (i == 7)
                f.CurrentRaidNum++;
            RaidZombiePool.Tick();
            if (i == 8)
                PlayerZombieAssetPool.source.SetCanceled();
            else
                PlayerZombieAssetPool.source.SetResult(made);
            RaidZombiePool.Tick();
            RaidZombiePool.Tick();
            Assert(init.IsCompleted && init.IsFaulted == (i == 9));
            Assert((f.p.PlayerZombieAssetPool == made) == (i == 1 || i == 9));
            Assert(made.IsDisposed == (i >= 3 && i <= 7));
        }
        // Fika can return the infected map before raid registration completes.
        for (int i = 0; i < 4; i++)
        {
            RaidZombiePool.Forget();
            var factory = new ObjectsFactory();
            var registration = new TaskCompletionSource<bool>();
            PlayerZombieAssetPool.source = null;
            RaidZombiePool.Start();
            if (i == 1)
                RaidZombiePool.Stop();
            RaidZombiePool.Register(factory, default, null, registration.Task);
            Task profiles = Task.CompletedTask;
            RaidZombiePool.Join(ref profiles);
            Assert(profiles.IsCompleted == (i == 1));
            Assert(PlayerZombieAssetPool.source == null);
            if (i == 2)
                registration.SetCanceled();
            else if (i == 3)
                Time.realtimeSinceStartup += 16;
            else
                registration.SetResult(true);
            RaidZombiePool.Tick();
            if (i == 0)
            {
                Assert(!profiles.IsCompleted);
                var pool = new PlayerZombieAssetPool();
                PlayerZombieAssetPool.source.SetResult(pool);
                RaidZombiePool.Tick();
                Assert(factory.p.PlayerZombieAssetPool == pool);
            }
            else
                Assert(PlayerZombieAssetPool.source == null);
            Assert(profiles.IsCompletedSuccessfully);
        }
        Console.WriteLine("Zombie pool simulation passed: 14 cases");
    }
}
