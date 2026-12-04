using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class PhonePreview : MonoBehaviour
{
    [Serializable]
    private sealed class Data
    {
        public PhoneDemoOrder[] orders;
    }

    [SerializeField] private PhonePanel _panel;
    [SerializeField] private TextAsset _data;
    [SerializeField] private TMP_Text _landingStatus;
    [SerializeField] private GameObject _chatUnread;
    [SerializeField] private float _baseDistance = 46.82f;
    [SerializeField] private float _lapDistance = 0.4f;
    [SerializeField] private int _capacity = 4;

    private readonly List<PhonePageView> _views = new List<PhonePageView>();
    private readonly List<string> _messages = new List<string>();
    private readonly Dictionary<string, string> _sent = new Dictionary<string, string>();
    private Data _state;
    private decimal _cash;
    private float _distance;
    private bool _running;
    private int _nextQueue;

    public IReadOnlyList<PhoneDemoOrder> Orders => _state.orders;
    public IReadOnlyList<string> Messages => _messages;
    public int Capacity => _capacity;
    public bool Running => _running;
    public string TotalDistance => (_baseDistance + _distance).ToString("0.00", CultureInfo.InvariantCulture);

    private void Awake()
    {
        ResetState();
    }

    private void OnEnable()
    {
        _panel.PageLoaded += BindPage;
    }

    private void OnDisable()
    {
        _panel.PageLoaded -= BindPage;
    }

    public PhoneDemoOrder Order(string id)
    {
        return _state.orders.Single(order => order.id == id);
    }

    public bool TryGetMessage(string id, out string text)
    {
        return _sent.TryGetValue(id, out text);
    }

    public void StartRun()
    {
        _running = true;
        Refresh();
        _panel.Close();
    }

    public void ResetDemo()
    {
        ResetState();
        _panel.ResetNavigation();
        _panel.Open();
    }

    public void Accept(string id)
    {
        PhoneDemoOrder order = Order(id);
        if(order.status != "new") return;
        order.status = "queued";
        order.queue = ++_nextQueue;
        _messages.Add("我接下" + order.name + "的委托，按顺序领取手机。");
        Refresh();
    }

    public void PickupPhone()
    {
        if(_panel.gameObject.activeSelf || !_running) return;
        if(_state.orders.Count(order => order.status == "carrying") == _capacity) return;

        PhoneDemoOrder[] waiting = _state.orders.Where(order => order.status == "queued").OrderBy(order => order.queue).ToArray();
        if(waiting.Length == 0) return;

        waiting[0].status = "carrying";
        Refresh();
    }

    public void FinishLap()
    {
        if(_panel.gameObject.activeSelf || !_running) return;

        PhoneDemoOrder[] carried = _state.orders.Where(order => order.status == "carrying").ToArray();
        decimal amount = carried.Sum(order => (decimal)order.rate);
        foreach(PhoneDemoOrder order in carried) order.status = "done";
        _cash += amount;
        _distance += _lapDistance;
        if(carried.Length > 0)
            _messages.Add("本圈完成，" + carried.Length + " 部手机已交还，佣金 ¥" + Money(amount) + " 已到账。");
        Refresh();
    }

    public void SetConversationMessage(string id, string text)
    {
        _sent[id] = text;
        Refresh();
    }

    public static string Money(decimal value)
    {
        return value.ToString("0.00", CultureInfo.InvariantCulture);
    }

    private void BindPage(GameObject root)
    {
        PhonePageView view = root.GetComponent<PhonePageView>();
        view.Bind(_panel, this);
        _views.Add(view);
        Refresh();
    }

    private void ResetState()
    {
        _state = JsonUtility.FromJson<Data>(_data.text);
        _nextQueue = 0;
        foreach(PhoneDemoOrder order in _state.orders.Where(order => order.status == "queued")) order.queue = ++_nextQueue;
        _cash = 128.60m;
        _distance = 0f;
        _running = false;
        _messages.Clear();
        _sent.Clear();
        foreach(PhonePageView view in _views) view.ResetDemo();
        _chatUnread.SetActive(true);
        Refresh();
    }

    private void Refresh()
    {
        foreach(PhonePageView view in _views) view.Refresh();
        int carrying = _state.orders.Count(order => order.status == "carrying");
        int queued = _state.orders.Count(order => order.status == "queued");
        int fresh = _state.orders.Count(order => order.status == "new");
        _landingStatus.text = (_running ? "跑步中" : "尚未开始跑步") + " · 总里程 " + TotalDistance + " km\n携带 " + carrying + " / " + _capacity + " 部 · 待取 " + queued + " 部\n待接 " + fresh + " 单 · 可用佣金 ¥" + Money(_cash);
    }

    [Serializable]
    public sealed class OrderView
    {
        public string Id;
        public RectTransform Root;
        public bool Summary;
        public GameObject Hint;
        public Button Accept;
        public GameObject Status;
        public TMP_Text StatusText;
    }

    [Serializable]
    public sealed class ProductView
    {
        public string Id;
        public Button Buy;
        public TMP_Text Label;
    }

    [Serializable]
    public sealed class Conversation
    {
        public string Id;
        public ScrollRect Scroll;
        public TMP_Text Preview;
        public TMP_Text Time;
        public GameObject Badge;
        public TMP_Text Unread;
        public int InitialUnread;
        public string InitialPreview;
        public string InitialTime;
        public PhoneChatComposer Composer;

        public void MessageSent(string text)
        {
            Preview.text = text;
            Time.text = "刚刚";
        }
    }

    [Serializable]
    public sealed class EquipmentView
    {
        public TMP_Text Name;
        public TMP_Text Effect;
        public Image Artwork;
    }
}
