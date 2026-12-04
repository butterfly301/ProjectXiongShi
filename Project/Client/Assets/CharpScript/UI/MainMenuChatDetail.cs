using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class MainMenuChatDetail : MonoBehaviour
{
    [SerializeField] private TMP_Text _title;
    [SerializeField] private Button _back;
    [SerializeField] private VirtualList _messages;
    [SerializeField] private TMP_InputField _input;
    [SerializeField] private Button _send;
    [SerializeField] private RectTransform _composer;
    [SerializeField] private RectTransform _orderToolbar;
    [SerializeField] private TMP_Text _orderCounts;
    [SerializeField] private Button _allOrders;
    [SerializeField] private MainMenuOrderSummary _orderSummary;

    private readonly List<RunOrderChatLine> _filteredOrders = new List<RunOrderChatLine>();
    private IReadOnlyList<ChatLine> _history;
    private IReadOnlyDictionary<string, Sprite> _sprites;
    private Action<string> _submit;
    private bool _showSender;
    private OrderBook _orders;
    private Action<string> _acceptOrder;
    private Func<string, bool> _purchase;
    private Action<string> _purchaseProduct;
    private bool _showingOrders;
    private OrderStatus? _orderFilter;
    private string _chatTitle;
    private int _chatAnchor;
    private float _chatAnchorOffset;
    private float _composerHeight;

    public event Action BackRequested;

    private void Awake()
    {
        _back.onClick.AddListener(RequestBack);
        _send.onClick.AddListener(Send);
        _input.onValueChanged.AddListener(UpdateSendButton);
        _allOrders.onClick.AddListener(ShowOrders);
        _orderSummary.FilterChanged += FilterOrders;
        _orderSummary.ReturnToChatRequested += RequestBack;
        _acceptOrder = AcceptOrder;
        _purchaseProduct = PurchaseProduct;
        _composerHeight = ((RectTransform)_messages.transform).offsetMin.y;
    }

    public void Close()
    {
        if(!gameObject.activeSelf) return;

        _messages.ClearBinding();
        _filteredOrders.Clear();
        _history = null;
        _sprites = null;
        _submit = null;
        _purchase = null;
        if(_orders != null) _orders.Changed -= RefreshOrders;
        _orders = null;
        _input.DeactivateInputField();
        gameObject.SetActive(false);
    }

    public void Show(string title, IReadOnlyList<ChatLine> messages, IReadOnlyDictionary<string, Sprite> sprites, Action<string> submit, bool showSender, OrderBook orders = null, Func<string, bool> purchase = null)
    {
        Close();
        _chatTitle = title;
        _history = messages;
        _sprites = sprites;
        _submit = submit;
        _purchase = purchase;
        _showSender = showSender;
        _orders = orders;
        if(_orders != null) _orders.Changed += RefreshOrders;
        gameObject.SetActive(true);
        SetOrderMode(false);
        _input.SetTextWithoutNotify(string.Empty);
        UpdateSendButton(_input.text);

        Canvas.ForceUpdateCanvases();
        BindMessages();
        if(orders == null && !(messages.Count > 0 && messages[0] is MarketChatLine)) _messages.ScrollToEnd();
    }

    private void BindMessages()
    {
        int count = _showingOrders ? _filteredOrders.Count : _history.Count;
        _messages.SetData(count, SelectPrefab, BindMessage, UnbindMessage, MeasureMessage);
        _messages.verticalNormalizedPosition = 1f;
    }

    private ChatLine GetMessage(int index) => _showingOrders ? _filteredOrders[index] : _history[index];

    private string SelectPrefab(int index) => GetMessage(index) is RunOrderChatLine or MarketChatLine
        ? AddressableKeys.MainMenuChatCardBubble_Prefab
        : AddressableKeys.MainMenuChatTextBubble_Prefab;

    private void BindMessage(RectTransform view, int index)
    {
        ChatLine message = GetMessage(index);
        bool canAccept = _orders != null && _orders.HasCapacity;
        Action<string> cardAction = message is MarketChatLine ? _purchaseProduct : _acceptOrder;
        view.GetComponent<MainMenuChatBubble>().Bind(message, _sprites, !_showingOrders && _showSender, view.rect.width, canAccept, cardAction);
    }

    private static float MeasureMessage(RectTransform view, int index)
    {
        LayoutRebuilder.ForceRebuildLayoutImmediate(view);
        return LayoutUtility.GetPreferredHeight(view);
    }

    private static void UnbindMessage(RectTransform view, int index)
    {
        EventSystem events = EventSystem.current;
        GameObject selected = events != null ? events.currentSelectedGameObject : null;
        if(selected != null && selected.transform.IsChildOf(view)) events.SetSelectedGameObject(null);
    }

    private void Send()
    {
        string text = _input.text.Trim();
        if(text.Length == 0) return;

        _submit(text);
        _input.text = string.Empty;
        _messages.SetCount(_history.Count);
        _messages.ScrollToEnd();
    }

    private void UpdateSendButton(string text) => _send.interactable = !string.IsNullOrWhiteSpace(text);

    private void ShowOrders()
    {
        _chatAnchor = _messages.GetScrollAnchor(out _chatAnchorOffset);
        _input.DeactivateInputField();
        SetOrderMode(true);
        FilterOrders(null);
    }

    private void FilterOrders(OrderStatus? status)
    {
        _orderFilter = status;
        _messages.ClearBinding();
        _filteredOrders.Clear();
        foreach(ChatLine message in _history)
        {
            if(message is RunOrderChatLine order && (!status.HasValue || order.OrderInfo.Status == status.Value))
                _filteredOrders.Add(order);
        }

        _orderSummary.ShowEmpty(_filteredOrders.Count == 0);
        BindMessages();
    }

    private void RequestBack()
    {
        if(!_showingOrders)
        {
            BackRequested?.Invoke();
            return;
        }

        _messages.ClearBinding();
        _filteredOrders.Clear();
        SetOrderMode(false);
        BindMessages();
        if(_chatAnchor >= 0) _messages.ScrollTo(_chatAnchor, _chatAnchorOffset);
    }

    private void SetOrderMode(bool showOrders)
    {
        _showingOrders = showOrders;
        _title.text = showOrders ? "委托大全" : _chatTitle;
        _composer.gameObject.SetActive(!showOrders);
        _orderToolbar.gameObject.SetActive(_orders != null && !showOrders);
        if(showOrders) _orderSummary.Show();
        else _orderSummary.Close();

        var viewport = (RectTransform)_messages.transform;
        viewport.offsetMin = new Vector2(viewport.offsetMin.x, showOrders ? 0f : _composerHeight);
        float toolbarHeight = showOrders ? _orderSummary.Height : _orders != null ? _orderToolbar.rect.height : 0f;
        viewport.offsetMax = new Vector2(viewport.offsetMax.x,
            -((RectTransform)_title.transform.parent).rect.height - toolbarHeight);

        if(_orders != null) UpdateOrderCounts();
    }

    private void AcceptOrder(string id) => _orders.TryAccept(id);

    private void PurchaseProduct(string id)
    {
        if(_purchase(id)) RefreshMessages();
    }

    private void RefreshOrders()
    {
        UpdateOrderCounts();
        RefreshMessages();
    }

    private void RefreshMessages()
    {
        if(!_showingOrders || !_orderFilter.HasValue)
        {
            _messages.RefreshVisible();
            return;
        }

        int anchor = _messages.GetScrollAnchor(out float offset);
        RunOrderChatLine order = anchor >= 0 ? _filteredOrders[anchor] : null;
        FilterOrders(_orderFilter);
        if(anchor < 0 || _filteredOrders.Count == 0) return;

        int newIndex = _filteredOrders.IndexOf(order);
        if(newIndex >= 0) _messages.ScrollTo(newIndex, offset);
        else if(anchor > 0) _messages.ScrollTo(Mathf.Min(anchor, _filteredOrders.Count - 1));
    }

    private void UpdateOrderCounts()
    {
        int waiting = _orders.Count(OrderStatus.WaitingPickup);
        int carrying = _orders.Count(OrderStatus.Carrying);
        if(_showingOrders)
            _orderSummary.UpdateCounts(_orders.Count(OrderStatus.Available), waiting, carrying, _orders.Count(OrderStatus.Completed));
        else
            _orderCounts.text = $"已接 {_orders.AcceptedCount}/{_orders.AcceptanceLimit} · 待取 {waiting} · 携带中 {carrying}";
    }
}
