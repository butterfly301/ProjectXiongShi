using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class MainMenuOrderSummary : MonoBehaviour
{
    [SerializeField] private RectTransform _toolbar;
    [SerializeField] private Toggle[] _filters;
    [SerializeField] private TMP_Text[] _labels;
    [SerializeField] private TMP_Text _empty;
    [SerializeField] private Button _findOrders;

    public event Action<OrderStatus?> FilterChanged;
    public event Action ReturnToChatRequested;

    public float Height => _toolbar.rect.height;

    private void Awake()
    {
        for(int i = 0; i < _filters.Length; i++)
        {
            OrderStatus? status = i == 0 ? null : (OrderStatus)(i - 1);
            _filters[i].onValueChanged.AddListener(selected =>
            {
                if(selected) FilterChanged?.Invoke(status);
            });
        }

        _findOrders.onClick.AddListener(() => ReturnToChatRequested?.Invoke());
    }

    public void Show()
    {
        gameObject.SetActive(true);
        _filters[0].SetIsOnWithoutNotify(true);
    }

    public void UpdateCounts(int available, int waiting, int carrying, int completed)
    {
        _labels[0].text = $"全部 {available + waiting + carrying + completed}";
        _labels[1].text = $"待接 {available}";
        _labels[2].text = $"待取 {waiting}";
        _labels[3].text = $"携带中 {carrying}";
        _labels[4].text = $"已完成 {completed}";
    }

    public void Close()
    {
        _empty.gameObject.SetActive(false);
        gameObject.SetActive(false);
    }

    public void ShowEmpty(bool empty) => _empty.gameObject.SetActive(empty);
}
