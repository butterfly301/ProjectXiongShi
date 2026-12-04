using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class PhoneHomeView : PhonePageView
{
    [SerializeField] private TMP_Text _distance;
    [SerializeField] private TMP_Text _runLabel;
    [SerializeField] private Button _startRun;

    protected override void OnBind()
    {
        _startRun.onClick.AddListener(Preview.StartRun);
    }

    public override void Refresh()
    {
        _distance.text = Preview.TotalDistance;
        _runLabel.text = Preview.Running ? "继续跑步" : "开始跑步";
    }
}
