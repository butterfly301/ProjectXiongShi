using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class PhoneSummaryView : PhonePageView
{
    [Serializable]
    public sealed class SummaryAvatar
    {
        public string Id;
        public Sprite Sprite;
    }

    [SerializeField] private PhonePreviewOrderRow _template;
    [SerializeField] private GameObject[] _staticRows;
    [SerializeField] private RectTransform _queued;
    [SerializeField] private RectTransform _carrying;
    [SerializeField] private RectTransform _done;
    [SerializeField] private GameObject _queuedEmpty;
    [SerializeField] private GameObject _carryingEmpty;
    [SerializeField] private GameObject _doneEmpty;
    [SerializeField] private TMP_Text[] _filterLabels;
    [SerializeField] private Toggle[] _filters;
    [SerializeField] private SummaryAvatar[] _avatars;
    [SerializeField] private Button _findOrders;
    [SerializeField] private ScrollRect _scroll;

    private readonly Dictionary<string, PhonePreviewOrderRow> _rows = new Dictionary<string, PhonePreviewOrderRow>();

    protected override void OnBind()
    {
        _template.gameObject.SetActive(false);
        _findOrders.onClick.AddListener(() => Panel.ShowPage("orders"));
        foreach(GameObject row in _staticRows) row.SetActive(false);
        foreach(PhoneDemoOrder order in Preview.Orders) _rows.Add(order.id, CreateRow(order.id));
    }

    public override void Refresh()
    {
        PhoneDemoOrder[] queued = Preview.Orders.Where(order => order.status == "queued").OrderBy(order => order.queue).ToArray();
        PhoneDemoOrder[] carrying = Preview.Orders.Where(order => order.status == "carrying").ToArray();
        PhoneDemoOrder[] done = Preview.Orders.Where(order => order.status == "done").ToArray();
        foreach(PhoneDemoOrder order in Preview.Orders)
        {
            PhonePreviewOrderRow row = _rows[order.id];
            RectTransform parent = order.status == "carrying" ? _carrying : order.status == "done" ? _done : _queued;
            row.transform.SetParent(parent, false);
            string status = order.status == "queued" ? "待取第 " + (Array.IndexOf(queued, order) + 1) + " 位" : order.status == "carrying" ? "携带中" : "已完成";
            row.SetOrder(order.name, status, "¥" + PhonePreview.Money((decimal)order.rate), order.note, _avatars.Single(avatar => avatar.Id == order.person).Sprite);
            row.gameObject.SetActive(order.status != "new");
        }
        ApplyOrder(queued);
        ApplyOrder(carrying);
        ApplyOrder(done);
        _queuedEmpty.SetActive(queued.Length == 0);
        _carryingEmpty.SetActive(carrying.Length == 0);
        _doneEmpty.SetActive(done.Length == 0);
        string[] labels = { "待取 " + queued.Length, "携带中 " + carrying.Length, "已完成 " + done.Length };
        for(int i = 0; i < _filterLabels.Length; i++) _filterLabels[i].text = labels[i / 2];
    }

    public override void ResetDemo()
    {
        foreach(PhonePreviewOrderRow row in _rows.Values)
        {
            row.gameObject.SetActive(false);
            Destroy(row.gameObject);
        }
        _rows.Clear();
        foreach(PhoneDemoOrder order in Preview.Orders) _rows.Add(order.id, CreateRow(order.id));
        for(int i = 0; i < _filters.Length; i++)
        {
            bool selected = i == 0;
            _filters[i].SetIsOnWithoutNotify(selected);
            _filters[i].onValueChanged.Invoke(selected);
        }
    }

    public override void ResetScroll()
    {
        _scroll.verticalNormalizedPosition = 1f;
    }

    private PhonePreviewOrderRow CreateRow(string id)
    {
        PhonePreviewOrderRow row = Instantiate(_template, _queued);
        row.gameObject.name = "PreviewOrder_" + id;
        return row;
    }

    private void ApplyOrder(PhoneDemoOrder[] orders)
    {
        for(int i = 0; i < orders.Length; i++) _rows[orders[i].id].transform.SetSiblingIndex(i);
    }
}
