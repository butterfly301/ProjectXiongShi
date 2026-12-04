using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Canvas))]
public sealed class UIMgr : MonoBehaviour
{
    public static UIMgr Instance => GetForScene(SceneManager.GetActiveScene());

    public Canvas Canvas => GetComponent<Canvas>();
    public Camera UICamera => Canvas.worldCamera;
    public CanvasScaler CanvasScaler => Canvas.GetComponent<CanvasScaler>();
    public GraphicRaycaster Raycaster => Canvas.GetComponent<GraphicRaycaster>();
    public EventSystem UIEventSystem => EventSystem.current;

    public void Open(GameObject panel)
    {
        if(panel == null) throw new ArgumentNullException(nameof(panel));

        Transform root = Canvas.transform;
        if(root == panel.transform || root.IsChildOf(panel.transform))
            throw new ArgumentException("界面对象不能包含根 Canvas。", nameof(panel));
        if(!panel.transform.IsChildOf(root)) panel.transform.SetParent(root, false);
        panel.SetActive(true);
    }

    public GameObject Open(string assetKey)
    {
        if(string.IsNullOrWhiteSpace(assetKey)) throw new ArgumentException("请提供界面资源键。", nameof(assetKey));

        GameObject panel = ResMgr.Instance.LoadPrefabSync(assetKey, Canvas.transform);
        panel.SetActive(true);
        return panel;
    }

    internal static UIMgr GetForScene(Scene scene)
    {
        if(GetCanvas(scene).TryGetComponent(out UIMgr manager)) return manager;

        throw new InvalidOperationException($"场景 {scene.name} 的根 Canvas 需要 UIMgr。");
    }

    internal static Canvas GetCanvas(Scene scene)
    {
        if(!scene.IsValid() || !scene.isLoaded) throw new ArgumentException("请传入已加载的场景。", nameof(scene));

        Canvas result = null;
        foreach(GameObject root in scene.GetRootGameObjects())
        {
            foreach(Canvas canvas in root.GetComponentsInChildren<Canvas>())
            {
                if(!canvas.isActiveAndEnabled || !canvas.isRootCanvas || canvas.renderMode == RenderMode.WorldSpace) continue;
                if(result != null) throw new InvalidOperationException($"场景 {scene.name} 有多个根 Canvas，无法确定界面父节点。");
                result = canvas;
            }
        }

        return result != null ? result : throw new InvalidOperationException($"场景 {scene.name} 需要一个启用的屏幕空间根 Canvas。");
    }
}
