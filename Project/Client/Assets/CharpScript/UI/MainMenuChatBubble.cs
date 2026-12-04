using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class MainMenuChatBubble : MonoBehaviour, IPool
{
    [SerializeField] private HorizontalLayoutGroup _row;
    [SerializeField] private Image _avatar;
    [SerializeField] private TMP_Text _sender;
    [SerializeField] private Image _background;
    [SerializeField] private LayoutElement _width;
    [SerializeField] private TMP_Text _body;
    [SerializeField] private MainMenuChatCard _card;
    [SerializeField] private Color _incomingColor;
    [SerializeField] private Color _outgoingColor;

    public void Bind(ChatLine message, IReadOnlyDictionary<string, Sprite> sprites, bool showSender, float rowWidth, bool canAccept, Action<string> cardAction)
    {
        _row.reverseArrangement = message.IsSelf;
        _row.childAlignment = message.IsSelf ? TextAnchor.UpperRight : TextAnchor.UpperLeft;
        _avatar.sprite = sprites[message.SenderSprite];
        _sender.text = message.SenderName;
        _sender.gameObject.SetActive(showSender && !message.IsSelf);
        _background.color = message.IsSelf ? _outgoingColor : _incomingColor;
        _width.minWidth = 0f;
        _width.flexibleWidth = 0f;

        if(message is RunOrderChatLine order)
            _card.Bind(order.OrderInfo, canAccept, cardAction);
        else if(message is MarketChatLine listing)
            _card.Bind(listing.Product, sprites[listing.Product.SpriteName], cardAction);
        else
            _body.text = message.Context;

        if(_card != null) _width.preferredWidth = Mathf.Max(0f, Mathf.Min(rowWidth - 42f, 400f));
        else
        {
            float bodyWidth = _body.GetPreferredValues(_body.text).x + 24f;
            float senderWidth = _sender.gameObject.activeSelf ? _sender.GetPreferredValues(_sender.text).x : 0f;
            _width.preferredWidth = Mathf.Min(Mathf.Max(bodyWidth, senderWidth), (rowWidth + 24f) * 0.7f);
        }
    }

    void IPool.OnPoolInit() { }
    void IPool.OnPoolGet() { }
    void IPool.OnPoolReturn() => _card?.ClearAction();
    void IPool.OnPoolDestroy() { }
}
