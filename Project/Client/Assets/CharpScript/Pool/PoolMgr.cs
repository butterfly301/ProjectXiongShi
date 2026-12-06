using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public class PoolMgr : BaseInstance<PoolMgr>
{
    private readonly Dictionary<string, Pool> _pools = new();
    private readonly Dictionary<string, Task<Pool>> _pendingPools = new();
    private bool _clearing;

    public GameObject Get(string keyName, Transform parent = null)
    {
        return GetPool(keyName).Get(parent);
    }

    internal GameObject RentInactive(string keyName, Transform parent) => GetPool(keyName).Get(parent, activate: false);

    public GameObject Prewarm(string keyName, int count)
    {
        if(count < 0) throw new ArgumentOutOfRangeException(nameof(count));
        var pool = GetPool(keyName);
        pool.Prewarm(count);
        return pool.Template;
    }

    /// <summary>异步加载模板，并按帧分批实例化；同一资源的并发预热共享一次加载。</summary>
    public async Task<GameObject> PrewarmAsync(string keyName, int count, int instancesPerFrame = 2)
    {
        if(count < 0) throw new ArgumentOutOfRangeException(nameof(count));
        if(instancesPerFrame < 1) throw new ArgumentOutOfRangeException(nameof(instancesPerFrame));

        var pool = await GetPoolAsync(keyName);
        await pool.PrewarmAsync(count, instancesPerFrame);
        return pool.Template;
    }

    /// <summary>只取已预热的空闲实例，不加载资源、不创建或扩容。</summary>
    public bool TryGet(string keyName, out GameObject instance, Transform parent = null)
    {
        instance = null;
        if(_clearing || !_pools.TryGetValue(keyName, out var pool)) return false;
        return pool.TryGet(out instance, parent);
    }

    public bool TryGetCounts(string keyName, out int active, out int idle)
    {
        active = 0; idle = 0;
        if(!_pools.TryGetValue(keyName, out var pool)) return false;
        active = pool.ActiveCount; idle = pool.IdleCount;
        return true;
    }

    public void Return(string keyName, GameObject instance)
    {
        _pools[keyName].Return(instance.GetComponent<IPool>());
    }

    internal void ReturnIfRented(string keyName, IPool item)
    {
        if(_pools.TryGetValue(keyName, out var pool)) pool.ReturnIfRented(item);
    }

    public void Return(GameObject instance)
    {
        if(instance == null) throw new ArgumentNullException(nameof(instance));
        var item = instance.GetComponent<IPool>();
        foreach(var pool in _pools.Values)
        {
            if(!pool.OwnsActive(item)) continue;
            pool.Return(item);
            return;
        }
        throw new ArgumentException("对象不是当前已借出的池实例。", nameof(instance));
    }

    private Pool GetPool(string keyName)
    {
        if (_clearing) throw new InvalidOperationException("对象池管理器正在清理。");
        if (_pools.TryGetValue(keyName, out var pool)) return pool;
        if (_pendingPools.ContainsKey(keyName)) throw new InvalidOperationException("对象池正在异步创建，请等待预热完成后再同步取用。");

        pool = new Pool(keyName);
        _pools.Add(keyName, pool);
        return pool;
    }

    private async Task<Pool> GetPoolAsync(string keyName)
    {
        if(_clearing) throw new InvalidOperationException("对象池管理器正在清理。");
        if(_pools.TryGetValue(keyName, out var pool)) return pool;
        if(_pendingPools.TryGetValue(keyName, out var pending))
        {
            pool = await pending;
            if(_clearing) throw new InvalidOperationException("对象池管理器正在清理。");
            return pool;
        }

        var creation = Pool.CreateAsync(keyName);
        _pendingPools.Add(keyName, creation);
        try
        {
            pool = await creation;
            if(_clearing)
            {
                await pool.DestroyAsync();
                throw new InvalidOperationException("对象池管理器正在清理。");
            }

            _pools.Add(keyName, pool);
            return pool;
        }
        finally
        {
            _pendingPools.Remove(keyName);
        }
    }

    public Task RemovePoolAsync(string keyName)
    {
        if (_clearing) throw new InvalidOperationException("对象池管理器正在清理。");

        return RemovePoolCoreAsync(_pools[keyName]);
    }

    private async Task RemovePoolCoreAsync(Pool pool)
    {
        try
        {
            await pool.DestroyAsync();
        }
        finally
        {
            if (pool.IsCleared && _pools.TryGetValue(pool.Key, out var current) && ReferenceEquals(current, pool))
                _pools.Remove(pool.Key);
        }
    }

    public async Task ClearAsync()
    {
        if (_clearing) throw new InvalidOperationException("对象池管理器正在清理。");

        _clearing = true;
        try
        {
            var errors = new List<Exception>();
            foreach(var pending in new List<Task<Pool>>(_pendingPools.Values))
            {
                try { await pending; }
                catch(Exception error) { errors.Add(error); }
            }

            var pools = new List<Pool>(_pools.Values);
            foreach (var pool in pools)
            {
                try
                {
                    await RemovePoolCoreAsync(pool);
                }
                catch (Exception error)
                {
                    errors.Add(error);
                }
            }

            if (errors.Count > 0) throw new AggregateException(errors);
        }
        finally
        {
            _clearing = false;
        }
    }

    public override void Destroy()
    {
        if (_pools.Count != 0 || _pendingPools.Count != 0) throw new InvalidOperationException("销毁管理器前须先等待 ClearAsync 完成。");

        base.Destroy();
    }
}
