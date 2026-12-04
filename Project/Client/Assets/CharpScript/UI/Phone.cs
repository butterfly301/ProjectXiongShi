using TMPro;
using UnityEngine;

public class Phone : MonoBehaviour, IPool
{
    [SerializeField] private TMP_Text _txtDis;

    private int _displayedMeters = -1;
    private int _displayedTargetMeters;

    void IPool.OnPoolInit() { }
    void IPool.OnPoolGet() { }
    void IPool.OnPoolReturn() => _displayedMeters = -1;
    void IPool.OnPoolDestroy() { }

    public void SetProgress(int meters, int targetMeters)
    {
        if(meters == _displayedMeters && targetMeters == _displayedTargetMeters) return;

        _displayedMeters = meters;
        _displayedTargetMeters = targetMeters;
        _txtDis.SetText("{0:0.000} / {1:0.000} km", meters * 0.001f, targetMeters * 0.001f);
    }
}
