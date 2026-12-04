using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BaseInstance<T> where T : class, new()
{
    private static T _instance;
    private static readonly object Lock = new object();

    public static T Instance
    {
        get
        {
            if(_instance != null)
                return _instance;

            lock(Lock)
            {
                if(_instance == null)
                {
                    _instance = new T();
                    (_instance as BaseInstance<T>)?.Init();
                }
            }

            return _instance;
        }
    }

    protected virtual void Init()
    {
    }

    public void CallInRoot()
    {
    }

    public virtual void Destroy()
    {
        lock(Lock)
        {
            _instance = null;
        }
    }
}
