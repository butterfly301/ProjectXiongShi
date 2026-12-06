using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityObject = UnityEngine.Object;

/// <summary>
/// 单个预制体的对象池。模板根节点须有实现 IPool 的组件。
/// 所有操作在 Unity 主线程执行，生命周期回调不能递归操作同一个池。
/// 实例由对象池统一销毁，业务通过 Return 归还。
/// </summary>
internal sealed class Pool
{
    private readonly Stack<IPool> _idle = new();
    private readonly HashSet<IPool> _active = new();
    private readonly TaskCompletionSource<bool> _destroyCompletion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Transform _root;
    private Component _template;
    private bool _operating;
    private bool _destroying;

    public string Key { get; }
    public int IdleCount => _idle.Count;
    public int ActiveCount => _active.Count;
    internal GameObject Template => _template.gameObject;
    internal bool OwnsActive(IPool item) => _active.Contains(item);
    internal bool IsCleared { get; private set; }

    internal Pool(string keyName) : this(keyName, ResMgr.Instance.LoadAssetSynchronously(keyName)) { }

    private Pool(string keyName, object asset)
    {
        Key = keyName;
        try
        {
            var prefab = (GameObject)asset;
            _template = (Component)prefab.GetComponent<IPool>();
            if (_template == null) throw new InvalidOperationException("对象池模板根节点必须有实现 IPool 的组件。");

            var root = new GameObject(keyName + " Pool");
            root.SetActive(false);
            UnityObject.DontDestroyOnLoad(root);
            _root = root.transform;
        }
        catch
        {
            ResMgr.Instance.Release(keyName);
            throw;
        }
    }

    internal static async Task<Pool> CreateAsync(string keyName)
    {
        object asset = await ResMgr.Instance.LoadAssetTaskAsync(keyName);
        return new Pool(keyName, asset);
    }

    internal void Prewarm(int count)
    {
        if(count < 0) throw new ArgumentOutOfRangeException(nameof(count));
        Enter();
        try
        {
            while(_idle.Count + _active.Count < count) _idle.Push(CreateInstance());
        }
        finally { _operating = false; }
    }

    internal async Task PrewarmAsync(int count, int instancesPerFrame)
    {
        if(count < 0) throw new ArgumentOutOfRangeException(nameof(count));
        if(instancesPerFrame < 1) throw new ArgumentOutOfRangeException(nameof(instancesPerFrame));

        while(_idle.Count + _active.Count < count)
        {
            Enter();
            try
            {
                for(int i = 0; i < instancesPerFrame && _idle.Count + _active.Count < count; i++)
                    _idle.Push(CreateInstance());
            }
            finally { _operating = false; }

            if(_idle.Count + _active.Count < count) await Task.Yield();
        }
    }

    internal GameObject Get(Transform parent = null, bool activate = true) => GetCore(parent, true, activate);

    internal bool TryGet(out GameObject instance, Transform parent = null)
    {
        instance = GetCore(parent, false, true);
        return instance != null;
    }

    private IPool CreateInstance()
    {
        Component instance = UnityObject.Instantiate(_template, _root);
        instance.gameObject.SetActive(false);
        var item = (IPool)instance;
        try { item.OnPoolInit(); return item; }
        catch(Exception error)
        {
            try { DestroyInstance(item); }
            catch(Exception destroyError) { throw new AggregateException(error, destroyError); }
            throw;
        }
    }

    private GameObject GetCore(Transform parent, bool allowCreate, bool activate)
    {
        Enter();
        IPool item = null;
        try
        {
            if(_idle.Count == 0 && !allowCreate) return null;
            item = _idle.Count == 0 ? CreateInstance() : _idle.Pop();

            _active.Add(item);

            var component = (Component)item;
            component.transform.SetParent(parent, false);
            item.OnPoolGet();
            if(activate) component.gameObject.SetActive(true);
            return component.gameObject;
        }
        catch (Exception error)
        {
            if (item == null) throw;

            _active.Remove(item);
            ((Component)item).transform.SetParent(_root, false);
            try
            {
                DestroyInstance(item);
            }
            catch (Exception destroyError)
            {
                throw new AggregateException(error, destroyError);
            }

            throw;
        }
        finally
        {
            _operating = false;
        }
    }

    internal void Return(IPool item)
    {
        Enter();
        try
        {
            if (!_active.Contains(item)) throw new ArgumentException("对象不属于此池或已经归还。", nameof(item));

            item.OnPoolReturn();
            var component = (Component)item;
            component.gameObject.SetActive(false);
            component.transform.SetParent(_root, false);
            _active.Remove(item);
            _idle.Push(item);
        }
        finally
        {
            _operating = false;
        }
    }

    internal void ReturnIfRented(IPool item)
    {
        if(_destroying || !_active.Contains(item)) return;

        var component = (Component)item;
        // 卸载场景可能先销毁仍在场景层级中的条目。
        if(component == null)
        {
            _active.Remove(item);
            return;
        }

        try { Return(item); }
        catch(Exception returnError)
        {
            // 调用方已释放租约，回收失败的实例不能继续留在活动集合中。
            _active.Remove(item);
            try { DestroyInstance(item); }
            catch(Exception destroyError) { throw new AggregateException(returnError, destroyError); }
            throw;
        }
    }

    internal Task DestroyAsync()
    {
        if (_destroying) return _destroyCompletion.Task;

        Enter();
        _destroying = true;
        _ = DestroyCoreAsync();
        return _destroyCompletion.Task;
    }

    private async Task DestroyCoreAsync()
    {
        try
        {
            var instances = new List<IPool>(_active);
            foreach (var item in _idle)
            {
                instances.Add(item);
            }

            var errors = new List<Exception>();
            foreach (var item in instances)
            {
                try
                {
                    DestroyInstance(item);
                }
                catch (Exception error)
                {
                    errors.Add(error);
                }
            }

            _active.Clear();
            _idle.Clear();
            UnityObject.Destroy(_root.gameObject);

            while (_root != null || HasLiveInstances(instances))
            {
                await Task.Yield();
            }

            ResMgr.Instance.Release(Key);
            _template = null;
            IsCleared = true;
            if (errors.Count > 0) throw new AggregateException(errors);

            _destroyCompletion.SetResult(true);
        }
        catch (Exception error)
        {
            _destroyCompletion.SetException(error);
        }
        finally
        {
            _operating = false;
        }
    }

    private static void DestroyInstance(IPool item)
    {
        GameObject instance = ((Component)item).gameObject;
        try
        {
            item.OnPoolDestroy();
        }
        finally
        {
            instance.SetActive(false);
            UnityObject.Destroy(instance);
        }
    }

    private void Enter()
    {
        if (_destroying) throw new ObjectDisposedException(nameof(Pool));
        if (_operating) throw new InvalidOperationException("生命周期回调不能递归操作同一个对象池。");

        _operating = true;
    }

    private static bool HasLiveInstances(List<IPool> instances)
    {
        foreach (var item in instances)
        {
            if ((Component)item != null) return true;
        }

        return false;
    }
}
