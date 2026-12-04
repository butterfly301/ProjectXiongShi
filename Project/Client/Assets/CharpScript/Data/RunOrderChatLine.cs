public class RunOrderChatLine : GroupChatLine
{
    public OrderInfo OrderInfo { get; }

    public RunOrderChatLine(OrderInfo order)
    {
        OrderInfo = order;
        SenderName = order.Requester;
        SenderSprite = order.RequesterSprite;
        Context = order.Description;
    }
}
