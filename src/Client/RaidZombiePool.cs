// Resonance of Tarkov | Original author: Echo
// Copyright (c) 2026 Echo
// SPDX-License-Identifier: MIT
// https://github.com/MyosotiSylvatica/Resonance-of-Tarkov
using System;
using System.Collections.Generic;
using EFT;
using EFT.AssetsManager;
using Il2CppSystem.Threading.Tasks;
using UnityEngine;
using BuildTask = Il2CppSystem.Threading.Tasks.Task<EFT.AssetsManager.PlayerZombieAssetPool>;

namespace Echo;

// GameWorld registers pools before LocalRaidStarted supplies the per-raid event.
// Never re-register the factory or mutate the global seasonal event.
internal sealed class RaidZombiePool
{
    static RaidZombiePool registered,
        active;
    static bool awaitingRegistration;
    static readonly List<BuildTask> abandoned = new();
    ObjectsFactory factory;
    ObjectsFactory.AssemblyType assembly;
    Diz.Jobs.YieldDelegate scheduler;
    Task registration;
    Task loading;
    ObjectsFactory.Pools pools;
    int raid;
    float deadline;
    BuildTask build;
    TaskCompletionSource<bool> gate;

    static void Log(string s) => Debug.Log("[ZombiePool] " + s);

    public static void Register(
        ObjectsFactory owner,
        ObjectsFactory.AssemblyType type,
        Diz.Jobs.YieldDelegate schedule,
        Task task
    )
    {
        bool requested = awaitingRegistration;
        Stop();
        registered = null;
        try
        {
            registered = new()
            {
                factory = owner,
                assembly = type,
                scheduler = schedule,
                registration = task,
                raid = owner.CurrentRaidNum,
            };
            if (requested)
                Start();
        }
        catch (Exception e)
        {
            Log("registration " + e.Message);
        }
    }

    public static void Forget()
    {
        registered = null;
        awaitingRegistration = false;
    }

    public static void Start()
    {
        if (active != null)
            return;
        var work = registered;
        registered = null;
        if (work == null)
        {
            awaitingRegistration = true;
            Log("waiting for raid registration");
            return;
        }
        try
        {
            work.deadline = Time.realtimeSinceStartup + 15f;
            work.gate = new TaskCompletionSource<bool>();
            active = work;
            Tick();
        }
        catch (Exception e)
        {
            Log("start " + e.Message);
            Stop();
        }
    }

    static bool Initialize(RaidZombiePool work)
    {
        if (
            work.registration == null
            || work.registration.IsFaulted
            || work.registration.IsCanceled
        )
        {
            Log("registration unavailable");
            return false;
        }
        var f = work.factory;
        var p = f.GetPools(ObjectsFactory.PoolsCategory.Raid);
        var key = InGameBundles.ZOMBIE_BUNDLE_NAME;
        if (
            p == null
            || !p.UnloadableParent
            || p.PlayerAssetPool == null
            || p.PlayerAssetPool.IsDisposed
            || f.PoolsCancellationToken.IsCancellationRequested
        )
        {
            Log("raid pools unavailable");
            return false;
        }
        var existing = p.PlayerZombieAssetPool;
        Log(
            $"raid={f.CurrentRaidNum} expected={key.path} existing={existing?.ResourceKey?.path} disposed={existing?.IsDisposed}"
        );
        if (existing != null && !existing.IsDisposed)
            return false;
        if (work.raid != f.CurrentRaidNum)
        {
            Log("registration expired");
            return false;
        }
        work.pools = p;

        if (!EasyAssetsExtensions.IsAssetLoaded(f.EasyAssets, key.path))
        {
            Log("requesting missing raid asset");
            var keys = new Il2CppSystem.Collections.Generic.List<ResourceKey>();
            keys.Add(key);
            work.loading = f.LoadBundlesAndCreatePools(
                ObjectsFactory.PoolsCategory.Raid,
                work.assembly,
                keys.Cast<Il2CppSystem.Collections.Generic.ICollection<ResourceKey>>(),
                work.scheduler,
                null,
                f.PoolsCancellationToken
            );
        }
        return true;
    }

    public static void Join(ref Task original)
    {
        Tick();
        if (active == null || original == null)
            return;
        try
        {
            original = Task.WhenAll(new Task[] { original, active.gate.Task });
            Log("waiting at bot profiles");
        }
        catch (Exception e)
        {
            Log("join " + e.Message);
            Stop();
        }
    }

    public static void Stop()
    {
        awaitingRegistration = false;
        var w = active;
        active = null;
        if (w == null)
            return;
        if (w.build != null)
            abandoned.Add(w.build);
        try
        {
            w.gate.TrySetResult(false);
        }
        catch (Exception e)
        {
            Log("release " + e.Message);
        }
    }

    static void Reap()
    {
        for (int i = abandoned.Count - 1; i >= 0; i--)
        {
            var t = abandoned[i];
            if (!t.IsCompleted)
                continue;
            abandoned.RemoveAt(i);
            if (t.IsFaulted)
            {
                Log("discard " + t.Exception?.Message);
                continue;
            }
            if (!t.IsCanceled && t.Result != null && !t.Result.IsDisposed)
                t.Result.Dispose();
        }
    }

    public static void Tick()
    {
        try
        {
            Reap();
        }
        catch (Exception e)
        {
            Log("cleanup " + e.Message);
        }
        var w = active;
        if (w == null)
            return;
        try
        {
            var f = w.factory;
            if (w.pools == null)
            {
                if (
                    Time.realtimeSinceStartup >= w.deadline
                    || f.PoolsCancellationToken.IsCancellationRequested
                )
                {
                    Log("registration expired or canceled");
                    Stop();
                    return;
                }
                if (w.registration != null && !w.registration.IsCompleted)
                    return;
                if (!Initialize(w))
                {
                    Stop();
                    return;
                }
            }
            var p = w.pools;
            if (
                Time.realtimeSinceStartup >= w.deadline
                || f.CurrentRaidNum != w.raid
                || !p.UnloadableParent
                || f.PoolsCancellationToken.IsCancellationRequested
                || f.GetPools(ObjectsFactory.PoolsCategory.Raid)?.Pointer != p.Pointer
                || p.PlayerAssetPool == null
                || p.PlayerAssetPool.IsDisposed
            )
            {
                Log("expired or raid changed");
                Stop();
                return;
            }
            if (w.build == null)
            {
                if (w.loading != null)
                {
                    if (!w.loading.IsCompleted)
                        return;
                    if (w.loading.IsFaulted || w.loading.IsCanceled)
                    {
                        Log("load failed " + w.loading.Exception?.Message);
                        Stop();
                        return;
                    }
                }
                var key = InGameBundles.ZOMBIE_BUNDLE_NAME;
                if (!EasyAssetsExtensions.IsAssetLoaded(f.EasyAssets, key.path))
                {
                    Log("asset unavailable");
                    Stop();
                    return;
                }
                if (p.PlayerZombieAssetPool != null && !p.PlayerZombieAssetPool.IsDisposed)
                {
                    Stop();
                    return;
                }
                w.build = PlayerZombieAssetPool.Create(
                    f.EasyAssets,
                    key,
                    p.Config.PlayersPoolSize,
                    p.UnloadableParent,
                    w.assembly,
                    w.scheduler,
                    f.PoolsCancellationToken
                );
            }
            if (!w.build.IsCompleted)
                return;
            if (w.build.IsCanceled || w.build.IsFaulted)
            {
                Log("creation failed");
                Stop();
                return;
            }
            var result = w.build.Result;
            if (
                result == null
                || result.IsDisposed
                || result.ResourceKey.path != InGameBundles.ZOMBIE_BUNDLE_NAME.path
            )
            {
                Log("unexpected result");
                Stop();
                return;
            }
            var other = p.PlayerZombieAssetPool;
            if (other == null || other.IsDisposed)
                p.PlayerZombieAssetPool = result;
            else if (other.Pointer != result.Pointer)
            {
                Log("native pool won");
                Stop();
                return;
            }
            w.build = null; // UnloadPools owns the published instance.
            Log("published " + result.ResourceKey.path);
            Stop();
        }
        catch (Exception e)
        {
            Log("tick " + e.Message);
            Stop();
        }
    }
}
