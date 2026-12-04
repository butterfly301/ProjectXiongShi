using System.Collections.Generic;

public class DataMgr
{
    private readonly Dictionary<string, MarketProduct> _productsById = new Dictionary<string, MarketProduct>();

    public IReadOnlyList<GroupChat> GroupChats { get; }
    public OrderBook Orders { get; } = new OrderBook(4);
    public IReadOnlyCollection<MarketProduct> Products => _productsById.Values;

    public DataMgr()
    {
        var orders = new RunOrderGroup { Name = "跑步互助群", SpriteName = "nav-messages" };
        AddOrder(orders, new OrderInfo("run-01", "代跑一圈", "老张", "avatar-zhang", "今晚复习走不开，手机在外道交给你。", 6m, OrderStatus.Available));
        AddOrder(orders, new OrderInfo("run-02", "操场代跑", "阿飞", "avatar-fei", "我在看台旁边等，跑之前找我取手机。", 4m, OrderStatus.WaitingPickup));
        AddOrder(orders, new OrderInfo("run-03", "晚间校园跑", "孙学姐", "avatar-sun", "已经把手机交给你了，跑完在东侧弯道还我。", 5m, OrderStatus.Carrying));
        AddOrder(orders, new OrderInfo("run-04", "补一圈校园跑", "老张", "avatar-zhang", "下课后在操场入口碰面，麻烦帮我跑一圈。", 6m, OrderStatus.Available));
        AddOrder(orders, new OrderInfo("run-05", "晚课代跑", "阿飞", "avatar-fei", "晚课结束后在看台东侧交手机。", 7m, OrderStatus.Available));

        var market = new GroupChat { Name = "临江大学二手群", SpriteName = "chat-bag" };
        AddProduct(market, new MarketProduct("bag", "多格手机腰包", "容量提升至 6 部", 68m, "product-bag"));
        AddProduct(market, new MarketProduct("shoe", "轻量跑鞋", "移动速度 ×1.15", 98m, "product-shoe"));
        AddProduct(market, new MarketProduct("bike", "校园通勤自行车", "移动速度 ×1.50", 880m, "product-bike"));

        var team = new RunTeamGroup { Name = "校园跑步小队", SpriteName = "run" };
        team.AddMessage(new GroupChatLine { SenderName = "孙学姐", SenderSprite = "avatar-sun", Context = "先在操场热身，到了在群里说一声。" });
        team.AddMessage(new GroupChatLine { SenderName = "老张", SenderSprite = "avatar-zhang", Context = "今天 18:30 在操场集合。" });
        GroupChats = new GroupChat[] { orders, market, team };
    }

    private void AddOrder(RunOrderGroup group, OrderInfo order)
    {
        Orders.Add(order);
        group.AddMessage(new RunOrderChatLine(order));
    }

    private void AddProduct(GroupChat group, MarketProduct product)
    {
        _productsById.Add(product.Id, product);
        group.AddMessage(new MarketChatLine
        {
            SenderName = "二手区版主", SenderSprite = "avatar-manager", Context = product.Name,
            Product = product
        });
    }

    public bool TryPurchaseProduct(string id)
    {
        if(!_productsById.TryGetValue(id, out MarketProduct product) || product.IsPurchased) return false;

        // TODO: 钱包和装备系统提供接口后，在这里接入扣款和发放。
        product.IsPurchased = true;
        return true;
    }

    public void Send(GroupChat chat, string text)
    {
        chat.AddMessage(new GroupChatLine { SenderName = "我", SenderSprite = "avatar-me", Context = text, IsSelf = true });
    }

    public void Send(ClassmateChat chat, string text)
    {
        chat.AddMessage(new ClassmateChatLine { SenderName = "我", SenderSprite = "avatar-me", Context = text, IsSelf = true });
    }

    public IReadOnlyList<ClassmateChat> ClassmateChats { get; } = new ClassmateChat[]
    {
        new ClassmateChat("zhang", "老张", "avatar-zhang", new ClassmateChatLine[]
        {
            new ClassmateChatLine { SenderName = "老张", SenderSprite = "avatar-zhang", Context = "兄弟，别光顾着替别人跑，你自己的次数也记着。", IsSelf = false },
            new ClassmateChatLine { SenderName = "我", SenderSprite = "avatar-me", Context = "记着呢，今天还差一圈。", IsSelf = true },
            new ClassmateChatLine { SenderName = "老张", SenderSprite = "avatar-zhang", Context = "委托发接单区了，跑之前看一眼。", IsSelf = false }
        }),
        new ClassmateChat("fei", "阿飞", "avatar-fei", new ClassmateChatLine[]
        {
            new ClassmateChatLine { SenderName = "阿飞", SenderSprite = "avatar-fei", Context = "新到的装备我发二手区了。", IsSelf = false },
            new ClassmateChatLine { SenderName = "我", SenderSprite = "avatar-me", Context = "好，我去看看跑鞋。", IsSelf = true },
            new ClassmateChatLine { SenderName = "阿飞", SenderSprite = "avatar-fei", Context = "跑鞋和车共用一个槽，挑好的用就行。", IsSelf = false }
        }),
        new ClassmateChat("sun", "孙学姐", "avatar-sun", new ClassmateChatLine[]
        {
            new ClassmateChatLine { SenderName = "孙学姐", SenderSprite = "avatar-sun", Context = "弹药今天又在操场门口等人。", IsSelf = false },
            new ClassmateChatLine { SenderName = "我", SenderSprite = "avatar-me", Context = "我跑完去看看它。", IsSelf = true },
            new ClassmateChatLine { SenderName = "孙学姐", SenderSprite = "avatar-sun", Context = "它的驮包我会发二手区，别在接单区刷屏。", IsSelf = false }
        })
    };
}
