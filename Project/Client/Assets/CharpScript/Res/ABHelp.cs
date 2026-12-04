using System.Collections.Generic;
using UnityEngine;

public class ABHelp : MonoBehaviour
{
    private Dictionary<string, object> _keys;

    public void Init()
    {
        _keys = new Dictionary<string, object>();
    }

    public void Attach(string key, object data)
    {
        if(!_keys.TryAdd(key, data))
        {
            Debug.LogError("重复加载资源");
        }
    }

    public void Remove(string key)
    {
        if(_keys.ContainsKey(key))
        {
            ResMgr.Instance.Release(key);
            _keys.Remove(key);
        }
    }

    void OnDestroy()
    {
        foreach(var pair in _keys.Keys)
        {
            ResMgr.Instance.Release(pair);
        }

        _keys.Clear();
    }
}