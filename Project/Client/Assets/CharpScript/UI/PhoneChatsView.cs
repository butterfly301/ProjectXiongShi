using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class PhoneChatsView : PhonePageView
{
    [Serializable]
    public sealed class GroupBinding
    {
        public string Id;
        public Button Open;
    }

    [Serializable]
    public sealed class ConversationBinding
    {
        public string Id;
        public Button Open;
        public TMP_Text Preview;
        public TMP_Text Time;
    }

    [SerializeField] private TMP_Text _orderSummary;
    [SerializeField] private GroupBinding[] _groups;
    [SerializeField] private ConversationBinding[] _conversations;
    [SerializeField] private ScrollRect _scroll;

    private string[] _initialPreview;
    private string[] _initialTime;

    protected override void OnBind()
    {
        foreach(GroupBinding group in _groups)
        {
            string id = group.Id;
            group.Open.onClick.AddListener(() => Panel.ShowPage(id));
        }
        foreach(ConversationBinding conversation in _conversations)
        {
            string id = conversation.Id;
            conversation.Open.onClick.AddListener(() => Panel.ShowPage(id));
        }
        _initialPreview = _conversations.Select(conversation => conversation.Preview.text).ToArray();
        _initialTime = _conversations.Select(conversation => conversation.Time.text).ToArray();
    }

    public override void Refresh()
    {
        int fresh = Preview.Orders.Count(order => order.status == "new");
        int queued = Preview.Orders.Count(order => order.status == "queued");
        _orderSummary.text = fresh + " 条待接委托 · " + queued + " 部手机待取";
        for(int i = 0; i < _conversations.Length; i++)
        {
            bool sent = Preview.TryGetMessage(_conversations[i].Id, out string text);
            _conversations[i].Preview.text = sent ? text : _initialPreview[i];
            _conversations[i].Time.text = sent ? "刚刚" : _initialTime[i];
        }
    }

    public override void ResetScroll()
    {
        _scroll.verticalNormalizedPosition = 1f;
    }
}
