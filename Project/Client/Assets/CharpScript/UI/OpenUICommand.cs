using QFramework;
using UnityEngine;

public sealed class OpenUICommand : AbstractCommand<GameObject>
{
    private readonly GameObject _panel;
    private readonly string _assetKey;

    public OpenUICommand(GameObject panel)
    {
        if(panel == null) throw new System.ArgumentNullException(nameof(panel));
        _panel = panel;
    }

    public OpenUICommand(string assetKey) => _assetKey = assetKey ?? throw new System.ArgumentNullException(nameof(assetKey));

    protected override GameObject OnExecute()
    {
        if(_assetKey != null) return UIMgr.Instance.Open(_assetKey);

        if(_panel == null) throw new System.InvalidOperationException("界面对象已销毁。");
        UIMgr.GetForScene(_panel.scene).Open(_panel);
        return _panel;
    }
}
