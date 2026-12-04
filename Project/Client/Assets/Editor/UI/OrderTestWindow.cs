using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;

public sealed class OrderTestWindow : EditorWindow
{
    private static readonly string[] Tabs = { "委托", "商品" };

    private DataMgr _sample;
    private int _tab;
    private Vector2 _scroll;
    private string _feedback;
    private MessageType _feedbackType;

    [MenuItem("Jianghu/数据/委托测试")]
    public static void Open()
    {
        var window = GetWindow<OrderTestWindow>("委托测试");
        window.minSize = new Vector2(440f, 300f);
    }

    private void OnEnable() => _sample = new DataMgr();

    private void OnInspectorUpdate()
    {
        if(EditorApplication.isPlaying) Repaint();
    }

    private void OnGUI()
    {
        bool playing = EditorApplication.isPlaying;
        DataMgr data = playing ? GameMgr.Instance.dataMgr : _sample;
        using(new EditorGUILayout.HorizontalScope())
        {
            EditorGUILayout.LabelField(playing ? "游戏运行数据" : "编辑器样例", EditorStyles.boldLabel);
            if(!playing && GUILayout.Button("重置样例", GUILayout.Width(90f)))
            {
                _sample = new DataMgr();
                data = _sample;
                _feedback = null;
            }
        }

        int tab = GUILayout.Toolbar(_tab, Tabs);
        if(tab != _tab)
        {
            _tab = tab;
            _scroll = Vector2.zero;
        }

        if(_tab == 0) DrawOrders(data.Orders, playing);
        else DrawProducts(data.Products);
    }

    private void DrawOrders(OrderBook orders, bool playing)
    {
        EditorGUILayout.LabelField($"已接 {orders.AcceptedCount} / {orders.AcceptanceLimit}", EditorStyles.boldLabel);
        EditorGUILayout.LabelField($"待接 {orders.Count(OrderStatus.Available)}    待取 {orders.Count(OrderStatus.WaitingPickup)}    携带中 {orders.Count(OrderStatus.Carrying)}    已完成 {orders.Count(OrderStatus.Completed)}");
        if(!string.IsNullOrEmpty(_feedback)) EditorGUILayout.HelpBox(_feedback, _feedbackType);

        using(var scroll = new EditorGUILayout.ScrollViewScope(_scroll))
        {
            _scroll = scroll.scrollPosition;
            foreach(OrderInfo order in orders.Orders)
                DrawOrder(orders, order, playing);
        }
    }

    private void DrawProducts(IReadOnlyCollection<MarketProduct> products)
    {
        EditorGUILayout.LabelField($"商品 {products.Count} 件", EditorStyles.boldLabel);
        using(var scroll = new EditorGUILayout.ScrollViewScope(_scroll))
        {
            _scroll = scroll.scrollPosition;
            foreach(MarketProduct product in products)
            {
                using(new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    EditorGUILayout.LabelField($"{product.Name} · {(product.IsPurchased ? "已购买" : "未购买")}", EditorStyles.boldLabel);
                    EditorGUILayout.LabelField($"ID {product.Id}    价格 ¥{product.Price.ToString("0.00", CultureInfo.InvariantCulture)}");
                    EditorGUILayout.LabelField($"展示说明  {product.Description}", EditorStyles.wordWrappedLabel);
                    EditorGUILayout.LabelField($"图片资源  {product.SpriteName}");
                    string capacity = product.PhoneCapacity?.ToString(CultureInfo.InvariantCulture) ?? "未配置";
                    string speed = product.SpeedMultiplier?.ToString("0.##", CultureInfo.InvariantCulture) ?? "未配置";
                    EditorGUILayout.LabelField($"数值配置  手机容量 {capacity}    速度倍率 {speed}");
                }
            }
        }
    }

    private void DrawOrder(OrderBook orders, OrderInfo order, bool playing)
    {
        using(new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            using(new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField($"{order.Title} · {StatusLabel(order.Status)}", EditorStyles.boldLabel);
                if(order.Status == OrderStatus.Available && GUILayout.Button("尝试接单", GUILayout.Width(90f)))
                    ShowAcceptResult(order, orders.TryAccept(order.Id));
                else if(!playing && order.Status == OrderStatus.WaitingPickup && GUILayout.Button("模拟取手机", GUILayout.Width(90f)))
                    ShowFeedback($"{order.Title}：{(orders.TryPickUp(order.Id) ? "已取到手机" : "当前无法取手机")}");
                else if(!playing && order.Status == OrderStatus.Carrying && GUILayout.Button("模拟完成", GUILayout.Width(90f)))
                    ShowFeedback($"{order.Title}：{(orders.TryComplete(order.Id) ? "已完成，释放一个接单名额" : "当前无法完成")}");
            }

            EditorGUILayout.LabelField($"{order.Id}    委托人 {order.Requester}    报酬 ¥{order.Reward.ToString("0.00", CultureInfo.InvariantCulture)}");
            EditorGUILayout.LabelField(order.Description, EditorStyles.wordWrappedLabel);
        }
    }

    private void ShowAcceptResult(OrderInfo order, OrderAcceptResult result)
    {
        string message = result switch
        {
            OrderAcceptResult.Accepted => "已接单，等待领取手机",
            OrderAcceptResult.LimitReached => "已达到接单上限",
            OrderAcceptResult.NotAvailable => "此委托当前不可接",
            _ => "未找到该委托"
        };
        ShowFeedback($"{order.Title}：{message}", result == OrderAcceptResult.Accepted ? MessageType.Info : MessageType.Warning);
    }

    private void ShowFeedback(string message, MessageType type = MessageType.Info)
    {
        _feedback = message;
        _feedbackType = type;
    }

    private static string StatusLabel(OrderStatus status) => status switch
    {
        OrderStatus.Available => "待接",
        OrderStatus.WaitingPickup => "待取",
        OrderStatus.Carrying => "携带中",
        OrderStatus.Completed => "已完成",
        _ => throw new System.ArgumentOutOfRangeException(nameof(status))
    };
}
