using System;
using System.Collections.Generic;

public enum OrderAcceptResult
{
    Accepted,
    NotFound,
    NotAvailable,
    LimitReached
}

public sealed class OrderBook
{
    private readonly List<OrderInfo> _orders = new List<OrderInfo>();
    private readonly Dictionary<string, OrderInfo> _ordersById = new Dictionary<string, OrderInfo>(StringComparer.Ordinal);

    public int AcceptanceLimit { get; }
    public IReadOnlyList<OrderInfo> Orders { get; }
    public int AcceptedCount => Count(OrderStatus.WaitingPickup) + Count(OrderStatus.Carrying);
    public bool HasCapacity => AcceptedCount < AcceptanceLimit;

    public event Action Changed;

    public OrderBook(int acceptanceLimit)
    {
        if(acceptanceLimit < 1) throw new ArgumentOutOfRangeException(nameof(acceptanceLimit));

        AcceptanceLimit = acceptanceLimit;
        Orders = _orders.AsReadOnly();
    }

    internal void Add(OrderInfo order)
    {
        if((order.Status == OrderStatus.WaitingPickup || order.Status == OrderStatus.Carrying) && !HasCapacity)
            throw new InvalidOperationException("初始化委托时超过接单上限。");

        _ordersById.Add(order.Id, order);
        _orders.Add(order);
    }

    public int Count(OrderStatus status)
    {
        int count = 0;
        foreach(OrderInfo order in _orders)
        {
            if(order.Status == status) count++;
        }
        return count;
    }

    public OrderAcceptResult TryAccept(string id)
    {
        if(!_ordersById.TryGetValue(id, out OrderInfo order)) return OrderAcceptResult.NotFound;
        if(order.Status != OrderStatus.Available) return OrderAcceptResult.NotAvailable;
        if(!HasCapacity) return OrderAcceptResult.LimitReached;

        SetStatus(order, OrderStatus.WaitingPickup);
        return OrderAcceptResult.Accepted;
    }

    public bool TryPickUp(string id) => TryTransition(id, OrderStatus.WaitingPickup, OrderStatus.Carrying);

    public bool TryComplete(string id) => TryTransition(id, OrderStatus.Carrying, OrderStatus.Completed);

    private bool TryTransition(string id, OrderStatus previous, OrderStatus next)
    {
        if(!_ordersById.TryGetValue(id, out OrderInfo order) || order.Status != previous) return false;

        SetStatus(order, next);
        return true;
    }

    private void SetStatus(OrderInfo order, OrderStatus status)
    {
        order.Status = status;
        Changed?.Invoke();
    }
}
