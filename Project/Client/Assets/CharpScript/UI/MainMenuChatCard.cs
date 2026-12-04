using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class MainMenuChatCard : MonoBehaviour
{
    [SerializeField] private Image _productImage;
    [SerializeField] private TMP_Text _title;
    [SerializeField] private TMP_Text _description;
    [SerializeField] private TMP_Text _price;
    [SerializeField] private TMP_Text _status;
    [SerializeField] private Button _accept;
    [SerializeField] private TMP_Text _acceptLabel;

    private string _actionId;
    private Action<string> _action;

    private void Awake() => _accept.onClick.AddListener(PerformAction);

    public void ClearAction()
    {
        _action = null;
        _actionId = null;
    }

    public void Bind(OrderInfo order, bool hasCapacity, Action<string> acceptOrder)
    {
        _actionId = order.Id;
        _action = acceptOrder;
        _productImage.gameObject.SetActive(false);
        _title.text = order.Title;
        _description.text = order.Description;
        _price.text = Money(order.Reward) + " / 圈";
        bool available = order.Status == OrderStatus.Available;
        _accept.gameObject.SetActive(available);
        _accept.interactable = hasCapacity;
        _acceptLabel.text = hasCapacity ? "接单" : "已达上限";
        _status.gameObject.SetActive(!available);
        _status.text = order.Status switch
        {
            OrderStatus.Available => "待接单",
            OrderStatus.WaitingPickup => "待取手机",
            OrderStatus.Carrying => "携带中",
            OrderStatus.Completed => "已完成",
            _ => throw new System.ArgumentOutOfRangeException()
        };
    }

    public void Bind(MarketProduct product, Sprite artwork, Action<string> purchaseProduct)
    {
        _actionId = product.Id;
        _action = purchaseProduct;
        _productImage.gameObject.SetActive(true);
        _productImage.sprite = artwork;
        _title.text = product.Name;
        _description.text = product.Description;
        _price.text = Money(product.Price);
        _status.text = "已购买";
        _status.gameObject.SetActive(product.IsPurchased);
        _accept.gameObject.SetActive(!product.IsPurchased);
        _accept.interactable = !product.IsPurchased;
        _acceptLabel.text = "购买";
    }

    private void PerformAction() => _action(_actionId);

    private static string Money(decimal amount) => "¥" + amount.ToString("0.00", CultureInfo.InvariantCulture);
}
