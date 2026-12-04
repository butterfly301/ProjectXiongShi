public enum OrderType
{
    
}

public enum OrderStatus
{
    Available,
    WaitingPickup,
    Carrying,
    Completed
}

public sealed class OrderInfo
{
    public string Id { get; }
    public string Title { get; }
    public string Requester { get; }
    public string RequesterSprite { get; }
    public string Description { get; }
    public decimal Reward { get; }
    public OrderStatus Status { get; internal set; }

    public OrderType Type;
    public PhoneTask Task;

    public OrderInfo(string id, string title, string requester, string requesterSprite, string description, decimal reward, OrderStatus status)
    {
        Id = id;
        Title = title;
        Requester = requester;
        RequesterSprite = requesterSprite;
        Description = description;
        Reward = reward;
        Status = status;
    }
}
