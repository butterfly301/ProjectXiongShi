using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class PhoneOrdersView : PhonePageView
{
    [Serializable]
    public sealed class OrderBinding
    {
        public string Id;
        public Button Accept;
        public TMP_Text Status;
    }

    [SerializeField] private OrderBinding[] _orders;
    [SerializeField] private TMP_Text _capacity;
    [SerializeField] private Button _summaryLink;
    [SerializeField] private RectTransform _messages;
    [SerializeField] private ScrollRect _scroll;
    [SerializeField] private PhoneChatBubble _template;

    private readonly List<PhoneChatBubble> _bubbles = new List<PhoneChatBubble>();

    private static readonly Color Soft = new Color32(234, 244, 237, 255);
    private static readonly Color Deep = new Color32(16, 98, 58, 255);
    private static readonly Color DisabledPaper = new Color32(241, 243, 241, 255);
    private static readonly Color DisabledInk = new Color32(123, 137, 126, 255);

    protected override void OnBind()
    {
        _template.gameObject.SetActive(false);
        _summaryLink.onClick.AddListener(() => Panel.ShowPage("orders-summary"));
        foreach(OrderBinding binding in _orders)
        {
            string id = binding.Id;
            binding.Accept.onClick.AddListener(() => Preview.Accept(id));
        }
    }

    public override void Refresh()
    {
        int carrying = 0;
        int queued = 0;
        foreach(OrderBinding binding in _orders)
        {
            PhoneDemoOrder order = Preview.Order(binding.Id);
            bool available = order.status == "new";
            binding.Accept.interactable = available;
            binding.Accept.targetGraphic.color = available ? Soft : DisabledPaper;
            binding.Status.color = available ? Deep : DisabledInk;
            binding.Status.text = available ? "接单" : order.status == "queued" ? "已接单" : order.status == "carrying" ? "进行中" : "已完成";
            if(order.status == "carrying") carrying++;
            else if(order.status == "queued") queued++;
        }
        _capacity.text = "携带 " + carrying + " / " + Preview.Capacity + " 部 · 待取 " + queued + " 部";

        bool appended = false;
        while(_bubbles.Count < Preview.Messages.Count)
        {
            PhoneChatBubble bubble = Instantiate(_template, _messages);
            bubble.SetText(Preview.Messages[_bubbles.Count]);
            bubble.gameObject.SetActive(true);
            _bubbles.Add(bubble);
            appended = true;
        }
        if(!appended) return;

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(_messages);
        _scroll.verticalNormalizedPosition = 0f;
    }

    public override void ResetDemo()
    {
        foreach(PhoneChatBubble bubble in _bubbles)
        {
            bubble.gameObject.SetActive(false);
            Destroy(bubble.gameObject);
        }
        _bubbles.Clear();
    }

    public override void ResetScroll()
    {
        _scroll.verticalNormalizedPosition = 1f;
    }
}
