using UnityEngine;

public class MonoInstance<T> : MonoBehaviour where T : MonoBehaviour
{
    private static T _instance;
    private static readonly object Lock = new object();
    private static bool _applicationIsQuitting;

    public static T Instance
    {
        get
        {
            if(_applicationIsQuitting)
            {
                Debug.LogWarning($"Application is quitting, can not create {typeof(T).Name}.");
                return null;
            }

            lock(Lock)
            {
                if(_instance == null)
                {
                    _instance = FindFirstObjectByType<T>();

                    if(_instance == null)
                    {
                        GameObject singletonObject = new GameObject(typeof(T).Name);
                        _instance = singletonObject.AddComponent<T>();
                        DontDestroyOnLoad(singletonObject);
                    }
                }

                return _instance;
            }
        }
    }

    protected virtual void Awake()
    {
        if(_instance == null)
        {
            _instance = this as T;

            if(transform.parent == null)
                DontDestroyOnLoad(gameObject);
        }
        else if(_instance != this)
        {
            Debug.LogWarning($"{typeof(T).Name} already exists, destroy duplicate instance.");
            Destroy(gameObject);
        }
    }

    // 供启动流程显式触发单例初始化，和旧项目命名保持一致。
    public void CallInRoot()
    {
    }

    protected virtual void OnApplicationQuit()
    {
        _applicationIsQuitting = true;
    }
}
