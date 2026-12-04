using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
public class AddressablesInfo
{
    public uint count;
    public AsyncOperationHandle handle;

    public AddressablesInfo(AsyncOperationHandle handle)
    {
        this.handle = handle;
        count = 1;
    }
}

public class ResMgr : BaseInstance<ResMgr>
{
    private readonly Dictionary<string, AddressablesInfo> resDic = new();
    private readonly Dictionary<string, AddressablesInfo> _pendingLoads = new();

    public async Task<GameObject> LoadPrefabAsync(string keyName)
    {
        GameObject obj = (GameObject)await LoadAssetTaskAsync(keyName);
        GameObject prefab = GameObject.Instantiate(obj);

        if (prefab != null)
        {
            if (prefab.GetComponent<ABHelp>() == null)
            {
                prefab.AddComponent<ABHelp>();
            }

            ABHelp help = prefab.GetComponent<ABHelp>();
            help.Init();
            help.Attach(keyName, prefab);
        }

        return prefab;
    }

    public GameObject LoadPrefabSync(string keyName)
    {
        return LoadPrefabSync(keyName, null);
    }

    public GameObject LoadPrefabSync(string keyName, Transform parent)
    {
        object asset = LoadAssetSynchronously(keyName);
        GameObject prefab;
        try
        {
            prefab = GameObject.Instantiate((GameObject)asset, parent, false);
        }
        catch
        {
            Release(keyName);
            throw;
        }

        if (prefab != null)
        {
            if (prefab.GetComponent<ABHelp>() == null)
            {
                prefab.AddComponent<ABHelp>();
            }

            ABHelp help = prefab.GetComponent<ABHelp>();
            help.Init();
            help.Attach(keyName, prefab);
        }

        return prefab;
    }

    public async Task<object> LoadAssetOnwer(string keyName, GameObject owner)
    {
        object obj = await LoadAssetTaskAsync(keyName);
        return AttachOwner(keyName, owner, obj);
    }

    public object LoadAssetOnwerSync(string keyName, GameObject owner)
    {
        object obj = LoadAssetSynchronously(keyName);
        return AttachOwner(keyName, owner, obj);
    }

    public async Task<ABLease> LoadAssetLease(string keyName, ABLease lease = null)
    {
        object obj = await LoadAssetTaskAsync(keyName);
        return AttachLease(keyName, obj, lease);
    }

    public ABLease LoadAssetLeaseSync(string keyName, ABLease lease = null)
    {
        object obj = LoadAssetSynchronously(keyName);
        return AttachLease(keyName, obj, lease);
    }

    private object AttachOwner(string keyName, GameObject owner, object asset)
    {
        if (owner == null)
        {
            Release(keyName);
            throw new OperationCanceledException("owner 已销毁。");
        }

        try
        {
            ABHelp help = owner.GetComponent<ABHelp>();
            if (help == null)
            {
                help = owner.AddComponent<ABHelp>();
                help.Init();
            }

            help.Remove(keyName);
            help.Attach(keyName, asset);
        }
        catch
        {
            Release(keyName);
            throw;
        }

        return asset;
    }

    private ABLease AttachLease(string keyName, object asset, ABLease lease)
    {
        if (lease == null)
        {
            lease = new ABLease();
        }

        try
        {
            lease.Attach(keyName, asset);
        }
        catch
        {
            Release(keyName);
            throw;
        }

        return lease;
    }

    public void Release(string keyName)
    {
        if (resDic.ContainsKey(keyName))
        {
            resDic[keyName].count -= 1;
            if (resDic[keyName].count == 0)
            {
                var handle = resDic[keyName].handle;
                Addressables.Release(handle);
                resDic.Remove(keyName);
                Debug.Log(keyName + " released");
            }
        }
    }

    #region Synchronous Loading Method

    public object LoadAssetSynchronously(string keyName)
    {
        if (resDic.TryGetValue(keyName, out var info))
        {
            info.count++;
            return info.handle.WaitForCompletion();
        }

        var handle = Addressables.LoadAssetAsync<object>(keyName);
        var result = handle.WaitForCompletion();
        CacheLoaded(keyName, handle);
        return result;
    }

    /// <summary>
    ///     Load an Addressables asset synchronously. This will block the caller until completion.
    /// </summary>
    public T LoadAssetSynchronously<T>(string name) where T : class
    {
        var keyName = name + "_" + typeof(T).Name;

        if (resDic.ContainsKey(keyName))
        {
            resDic[keyName].count++;
            return resDic[keyName].handle.Convert<T>().Result;
        }

        var handle = Addressables.LoadAssetAsync<T>(name);
        var result = handle.WaitForCompletion(); // This blocks until the load finishes.
        CacheLoaded(keyName, handle);
        return result;
    }

    #endregion

    #region New Task-based (async/await) Methods

    public async Task<object> LoadAssetTaskAsync(string keyName)
    {
        if (resDic.ContainsKey(keyName))
        {
            resDic[keyName].count++;
            var handle = resDic[keyName].handle;
            return await handle.Task;
        }

        var newHandle = Addressables.LoadAssetAsync<object>(keyName);
        var result = await newHandle.Task;
        CacheLoaded(keyName, newHandle);
        return result;
    }

    public async Task<T> LoadAssetTaskAsync<T>(string name) where T : class
    {
        var keyName = name + "_" + typeof(T).Name;

        if (resDic.ContainsKey(keyName))
        {
            resDic[keyName].count++;
            var handle = resDic[keyName].handle.Convert<T>();
            return await handle.Task;
        }

        var newHandle = Addressables.LoadAssetAsync<T>(name);
        var result = await newHandle.Task;
        CacheLoaded(keyName, newHandle);
        return result;
    }

    public async Task<IList<T>> LoadAssetsByLabelTaskAsync<T>(string label) where T : class
    {
        var keyName = "label_" + label + "_" + typeof(T).Name;

        if (resDic.ContainsKey(keyName))
        {
            resDic[keyName].count++;
            var handle = resDic[keyName].handle.Convert<IList<T>>();
            return await handle.Task;
        }

        var newHandle = Addressables.LoadAssetsAsync<T>(label, null);
        var result = await newHandle.Task;
        CacheLoaded(keyName, newHandle);
        return result;
    }

    #endregion

    #region Existing Callback-based Methods

    /// <summary>
    /// 成功句柄由 ResMgr 管理，失败句柄在同批回调全部通知后释放。
    /// </summary>
    public void LoadAssetAsync<T>(string name, Action<AsyncOperationHandle<T>> callBack)
    {
        var keyName = name + "_" + typeof(T).Name;
        AsyncOperationHandle<T> handle;

        if (resDic.ContainsKey(keyName))
        {
            handle = resDic[keyName].handle.Convert<T>();
            resDic[keyName].count += 1;

            if (handle.IsDone)
                callBack(handle);
            else
                handle.Completed += obj =>
                {
                    if (obj.Status == AsyncOperationStatus.Succeeded)
                        callBack(obj);
                };
            return;
        }

        if (_pendingLoads.TryGetValue(keyName, out var pending))
        {
            pending.count++;
            handle = pending.handle.Convert<T>();
            handle.Completed += _ => NotifyCallback(pending, pending.handle.Convert<T>(), callBack);
            return;
        }

        handle = Addressables.LoadAssetAsync<T>(name);
        var info = new AddressablesInfo(handle);
        _pendingLoads.Add(keyName, info);
        handle.Completed += obj =>
        {
            _pendingLoads.Remove(keyName);
            if (obj.Status == AsyncOperationStatus.Succeeded)
            {
                info.handle = CacheLoaded(keyName, obj, info.count);
                NotifyCallback(info, info.handle.Convert<T>(), callBack);
            }
            else
            {
                NotifyCallback(info, obj, callBack);
            }
        };
    }

    private AsyncOperationHandle CacheLoaded(string keyName, AsyncOperationHandle handle, uint count = 1)
    {
        if (handle.Status != AsyncOperationStatus.Succeeded)
        {
            var error = handle.OperationException;
            Addressables.Release(handle);
            throw error;
        }

        if (resDic.TryGetValue(keyName, out var info))
        {
            info.count += count;
            Addressables.Release(handle);
            return info.handle;
        }

        resDic.Add(keyName, new AddressablesInfo(handle) { count = count });
        return handle;
    }

    private static void NotifyCallback<T>(AddressablesInfo info, AsyncOperationHandle<T> handle, Action<AsyncOperationHandle<T>> callBack)
    {
        if (handle.Status == AsyncOperationStatus.Succeeded)
        {
            callBack(handle);
            return;
        }

        try
        {
            callBack(handle);
        }
        finally
        {
            info.count--;
            if (info.count == 0) Addressables.Release(info.handle);
        }
    }

    public void Release<T>(string name)
    {
        var keyName = name + "_" + typeof(T).Name;
        if (resDic.ContainsKey(keyName))
        {
            resDic[keyName].count -= 1;
            if (resDic[keyName].count == 0)
            {
                var handle = resDic[keyName].handle;
                Addressables.Release(handle);
                resDic.Remove(keyName);
                Debug.Log(keyName + " released");
            }
        }
    }

    public void Clear()
    {
        foreach (var item in resDic.Values) Addressables.Release(item.handle);
        resDic.Clear();
        AssetBundle.UnloadAllAssetBundles(true);
        Resources.UnloadUnusedAssets();
        GC.Collect();
        Debug.Log("ResMgr cleared all cached resources");
    }

    #endregion
}
