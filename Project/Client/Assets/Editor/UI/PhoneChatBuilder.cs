using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

namespace HotUpdate.Utility.Editor
{
    public static class PhoneChatBuilder
    {
        private const string RootPath = "Assets/UI/Phone";
        private const string PrefabPath = RootPath + "/PhonePanel.prefab";
        private const string ArtPath = RootPath + "/Art/";
        private static readonly Color Ink = Hex("#202923");
        private static readonly Color Muted = Hex("#69766d");
        private static readonly Color Green = Hex("#17834d");
        private static readonly Color Deep = Hex("#10623a");
        private static readonly Color Soft = Hex("#eaf4ed");
        private static readonly Color Line = Hex("#e8ede8");
        private static readonly Color GroupBackground = Hex("#f0f3ef");
        private static readonly string[] PageIds =
        {
            "chats", "orders", "market", "zhang", "fei", "sun", "orders-summary"
        };

        // Static content follows Phone.html initialOrders, products, replies.market and messages.
        private static readonly Order[] Orders =
        {
            new Order("a1", "老张", "zhang", "¥3.00", "carrying", "老地方，手机已经给你了。"),
            new Order("a2", "小林", "guest", "¥4.00", "carrying", "白色手机壳，麻烦了。"),
            new Order("a3", "周同学", "guest", "¥4.00", "queued", "在外道等你，穿灰色卫衣。"),
            new Order("a4", "小陈", "guest", "¥6.00", "queued", "东侧弯道，黑色手机壳。"),
            new Order("a5", "阿杰", "zhang", "¥4.00", "queued", "先放队列，我在看台旁边等。"),
            new Order("a6", "小周", "guest", "¥6.00", "new", "复习走不开，今晚能帮跑一圈吗？手机在外道交给你。"),
            new Order("a7", "小许", "zhang", "¥4.00", "new", "刚下课，已经到操场外道了。")
        };

        public static string Build()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                TMP_FontAsset regular = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RootPath + "/Fonts/CampusSans-Regular.asset");
                TMP_FontAsset bold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RootPath + "/Fonts/CampusSans-Bold.asset");
                Sprite round = AssetDatabase.LoadAllAssetsAtPath(RootPath + "/Shapes/Round12.asset").OfType<Sprite>().Single();
                new Builder(root, regular, bold, round).Build();
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                return "聊天 UI 已生成：7 个聊天页面，保留主页与外壳；" + PrefabPath;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private sealed class Builder
        {
            private readonly GameObject _root;
            private readonly PhonePanel _panel;
            private readonly SerializedObject _serialized;
            private readonly RectTransform _pagesRoot;
            private readonly TMP_FontAsset _regular;
            private readonly TMP_FontAsset _bold;
            private readonly Sprite _round;
            private readonly List<PhonePanel.Page> _pages = new List<PhonePanel.Page>();

            public Builder(GameObject root, TMP_FontAsset regular, TMP_FontAsset bold, Sprite round)
            {
                _root = root;
                _regular = regular;
                _bold = bold;
                _round = round;
                _panel = root.GetComponent<PhonePanel>();
                _serialized = new SerializedObject(_panel);
                _pagesRoot = root.GetComponentsInChildren<RectTransform>(true).Single(rect => rect.name == "Pages");
            }

            public void Build()
            {
                PreserveHome();
                // Rebuilding replaces only the seven pages owned by this source.
                foreach(RectTransform page in _pagesRoot.Cast<Transform>().Cast<RectTransform>()
                    .Where(rect => PageIds.Any(id => rect.name == "Page_" + id)).ToArray())
                    Object.DestroyImmediate(page.gameObject);

                BuildChats();
                BuildOrders();
                BuildMarket();
                BuildConversation("zhang", "老张", new[]
                {
                    "兄弟，别光顾着替别人跑，你自己的次数也记着。", "记着呢。", "委托发接单区了，跑之前看一眼。"
                }, new[] { false, true, false }, new[] { "记着呢，跑完给你发消息。", "手机拿稳，我到外道找你。" });
                BuildConversation("fei", "阿飞", new[]
                {
                    "新到的装备我发二手区了，自己看。", "跑鞋和车共用一个槽，挑好的用就行。"
                }, new[] { false, false }, new[] { "看到了，我去二手区看看。", "先帮我留意容量装备。" });
                BuildConversation("sun", "孙学姐", new[]
                {
                    "弹药今天又在操场门口等人。", "它的驮包我会发二手区，别在接单区刷屏。"
                }, new[] { false, false }, new[] { "替我摸摸弹药。", "忙完这圈就过去。" });
                BuildOrderSummary();
                RegisterPages();
                BindSurfaces();
                _serialized.ApplyModifiedPropertiesWithoutUndo();

                foreach(RectTransform page in _pagesRoot.Cast<Transform>().Cast<RectTransform>()
                    .Where(rect => PageIds.Any(id => rect.name == "Page_" + id)).ToArray())
                {
                    LayoutRebuilder.ForceRebuildLayoutImmediate(page);
                    page.gameObject.SetActive(false);
                }
                PhonePageBuilder.Extract(_root);
            }

            private void PreserveHome()
            {
                SerializedProperty pages = _serialized.FindProperty("_pages");
                SerializedProperty home = Enumerable.Range(0, pages.arraySize).Select(pages.GetArrayElementAtIndex)
                    .Single(item => item.FindPropertyRelative("Id").stringValue == "home");
                _pages.Add(new PhonePanel.Page
                {
                    Id = "home",
                    Title = home.FindPropertyRelative("Title").stringValue,
                    Subtitle = home.FindPropertyRelative("Subtitle").stringValue,
                    App = home.FindPropertyRelative("App").stringValue,
                    HeaderAction = home.FindPropertyRelative("HeaderAction").stringValue,
                    PrefabKey = home.FindPropertyRelative("PrefabKey").stringValue
                });
            }

            private void BuildChats()
            {
                Screen page = Page("chats", "聊天", GroupBackground);
                GroupEntry(page.Content, "orders", "跑步互助群", "2 条待接委托 · 3 部手机待取", "nav-messages", "去接单", Hex("#dcebdc"));
                GroupEntry(page.Content, "market", "临江大学二手群", "手机腰包、跑鞋和自行车，接龙购买", "chat-bag", "", Hex("#e6ece5"));
                RectTransform label = Vertical(page.Content, "PeopleHeading", 0f, new RectOffset(19, 19, 17, 8));
                Text(label, "Label", "同学消息", 12f, Muted);
                Contact(page.Content, "zhang", "老张", "委托发接单区了，跑之前看一眼。");
                Contact(page.Content, "fei", "阿飞", "跑鞋和车共用一个槽，挑好的用就行。");
                Contact(page.Content, "sun", "孙学姐", "它的驮包我会发二手区，别在接单区刷屏。");
            }

            private void GroupEntry(RectTransform parent, string id, string title, string subtitle, string icon, string action, Color plate)
            {
                RectTransform row = Horizontal(parent, "Group_" + id, 13f, new RectOffset(19, 19, 15, 15));
                Image background = Surface(row, Color.white);
                RectTransform badge = Node(row, "GroupIcon");
                Size(badge, 46f, 46f);
                Rounded(badge, plate, 10f);
                Image image = Picture(badge, "Icons/" + icon);
                image.color = icon == "nav-messages" ? Color.black : Hex("#305a3d");
                Inset(image.rectTransform, 11f, 11f, 11f, 11f);
                RectTransform copy = Vertical(row, "Copy", 5f);
                Flexible(copy);
                Text(copy, "Name", title, 15f, Ink, true);
                Text(copy, "Preview", subtitle, 12f, Muted);
                if(action.Length > 0)
                {
                    TMP_Text caption = Text(row, "Action", action, 12f, Green);
                    Size(caption.rectTransform, 36f, 36f);
                    caption.alignment = TextAlignmentOptions.MidlineRight;
                }
                Chevron(row);
                Navigate(Clickable(row, background), id);
                Divider(row);
            }

            private void Contact(RectTransform parent, string id, string name, string preview)
            {
                RectTransform row = Horizontal(parent, "Conversation_" + id, 13f, new RectOffset(19, 19, 17, 17));
                row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
                Image background = Surface(row, Color.white);
                Avatar(row, id, 43f);
                RectTransform copy = Vertical(row, "Copy", 5f);
                Flexible(copy);
                Text(copy, "Name", name, 14f, Ink, true);
                TMP_Text message = Text(copy, "Preview", preview, 12f, Muted);
                message.enableWordWrapping = false;
                message.overflowMode = TextOverflowModes.Ellipsis;
                TMP_Text time = Text(row, "Time", "16:35", 10f, Muted);
                Size(time.rectTransform, 37f, 38f);
                time.alignment = TextAlignmentOptions.TopRight;
                Navigate(Clickable(row, background), id);
                Divider(row);
            }

            private void BuildOrders()
            {
                Screen page = Page("orders", "跑步互助群", GroupBackground, 58f);
                RectTransform toolbar = Horizontal(page.Root, "GroupToolbar", 12f, new RectOffset(16, 16, 7, 7));
                Top(toolbar, 58f);
                Surface(toolbar, Hex("#f8faf6"));
                TMP_Text count = Text(toolbar, "Capacity", "携带 2 / 4 部 · 待取 3 部", 12f, Hex("#526956"));
                Flexible(count.rectTransform);
                Button summary = CaptionButton(toolbar, "OrderSummary", "委托汇总", Color.clear, Green, 44f, 12f);
                Width((RectTransform)summary.transform, 64f);
                Navigate(summary, "orders-summary");
                Divider(toolbar, Hex("#dce5db"));
                Intro(page.Content, "接单后先排队，到操场领取手机才占用容量。");
                foreach(Order order in Orders)
                {
                    RectTransform bubble = GroupMessage(page.Content, "Order_" + order.Id, order.Person, order.Name, order.Note, out TMP_Text body);
                    RectTransform footer = Horizontal(bubble, "Footer", 8f, new RectOffset(0, 0, 10, 0));
                    RectTransform price = Horizontal(footer, "Price", 4f);
                    Flexible(price);
                    Text(price, "Amount", order.Price, 21f, Green, true);
                    Text(price, "Unit", "/ 圈", 11f, Muted);
                    string status = order.Status == "new" ? "接单" : order.Status == "queued" ? "已接单" : "进行中";
                    bool available = order.Status == "new";
                    Button accept = CaptionButton(footer, "Accept", status, available ? Soft : Hex("#f1f3f1"), available ? Deep : Hex("#7b897e"), 44f, 13f);
                    Width((RectTransform)accept.transform, 84f);
                    accept.interactable = available;
                    DividerAtTop(footer);
                }
            }

            private void BuildMarket()
            {
                Screen page = Page("market", "临江大学二手群", GroupBackground, bottom: 113f);
                HeaderLink(page.Root, "MyEquipment", "我的装备");
                Intro(page.Content, "商品价格另收 5% 服务费，合计金额在购买前列明。");
                Product(page.Content, "bag6", "bag", "多格手机腰包", "容量提升至 6 部", "¥68.00");
                Product(page.Content, "shoes", "shoe", "轻量跑鞋", "移动速度 ×1.15", "¥98.00");
                Product(page.Content, "bike", "bike", "校园通勤自行车", "移动速度 ×1.50", "¥880.00");
                GroupMessage(page.Content, "Reply_manager", "manager", "二手区版主", "接龙价加 5% 服务费，结算时一起扣。", out TMP_Text managerReply);
                GroupMessage(page.Content, "Reply_fei", "fei", "阿飞", "先到先得，买完就是你的了。", out TMP_Text feiReply);
                Compose(page, true, new[] { "我先看看。", "收到，谢谢。" });
            }

            private void Product(RectTransform parent, string id, string art, string title, string effect, string price)
            {
                RectTransform margin = Vertical(parent, "ProductMargin_" + id, 0f, new RectOffset(15, 15, 12, 0));
                RectTransform card = Horizontal(margin, "Product_" + id, 17f, new RectOffset(17, 17, 17, 17));
                Image background = Rounded(card, Color.white, 10f);
                Image product = Picture(card, "product-" + art);
                Size(product.rectTransform, 64f, 64f);
                RectTransform copy = Vertical(card, "Copy", 0f);
                Flexible(copy);
                Text(copy, "Name", title, 15f, Ink, true);
                RectTransform effectMargin = Vertical(copy, "EffectMargin", 0f, new RectOffset(0, 0, 6, 0));
                Text(effectMargin, "Effect", effect, 12f, Muted);
                RectTransform priceMargin = Vertical(copy, "PriceMargin", 0f, new RectOffset(0, 0, 10, 0));
                Text(priceMargin, "Price", price, 11f, Green);
                Chevron(card);
                Clickable(card, background);
            }

            private void BuildConversation(string id, string title, string[] messages, bool[] outgoing, string[] phrases)
            {
                Screen page = Page(id, title, GroupBackground, bottom: 113f);
                VerticalLayoutGroup layout = page.Content.GetComponent<VerticalLayoutGroup>();
                layout.padding = new RectOffset(16, 16, 20, 39);
                layout.spacing = 19f;
                for(int i = 0; i < messages.Length; i++)
                    ConversationBubble(page.Content, "Message_" + i, id, messages[i], outgoing[i], out TMP_Text body);
                Compose(page, false, phrases);
            }

            private RectTransform GroupMessage(RectTransform parent, string name, string person, string author, string value, out TMP_Text body)
            {
                RectTransform margin = Vertical(parent, name, 0f, new RectOffset(14, 14, 17, 0));
                RectTransform row = Horizontal(margin, "Message", 9f);
                row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
                Avatar(row, person, 32f);
                RectTransform copy = Vertical(row, "Body", 5f);
                Flexible(copy);
                Text(copy, "Author", author, 11f, Hex("#637168"));
                RectTransform bubble = Vertical(copy, "Bubble", 12f, new RectOffset(14, 14, 13, 13));
                Rounded(bubble, Color.white, 10f);
                BubbleCorner(bubble, Color.white, false, 0f);
                body = Text(bubble, "Text", value, 13f, Ink, lineHeight: 1.7f);
                return bubble;
            }

            private RectTransform ConversationBubble(RectTransform parent, string name, string person, string value, bool outgoing, out TMP_Text body)
            {
                RectTransform row = Horizontal(parent, name, 9f);
                HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
                layout.childAlignment = TextAnchor.UpperLeft;
                if(outgoing)
                    BubbleSpace(row, "LeadingSpace");
                else
                    Avatar(row, person, 34f);
                RectTransform bubble = Vertical(row, "Bubble", 0f, new RectOffset(13, 13, 11, 11));
                Color color = outgoing ? Hex("#d9edce") : Color.white;
                Rounded(bubble, color, 11f);
                BubbleCorner(bubble, color, outgoing, 3f);
                Outline border = bubble.gameObject.AddComponent<Outline>();
                border.effectColor = outgoing ? Hex("#cde1c1") : Hex("#e4eae3");
                border.effectDistance = new Vector2(0.5f, -0.5f);
                body = Text(bubble, "Text", value, 13f, Ink, lineHeight: 1.9f);
                LayoutElement size = bubble.GetComponent<LayoutElement>();
                size.minWidth = 0f;
                size.flexibleWidth = 0f;
                if(outgoing)
                    Avatar(row, "me", 34f);
                else
                    BubbleSpace(row, "TrailingSpace");
                return row;
            }

            private void Compose(Screen page, bool group, string[] phrases)
            {
                RectTransform dock = Node(page.Root, "Composer");
                Bottom(dock, 113f);
                Surface(dock, Color.white);
                DividerAtTop(dock);
                RectTransform quickViewport = Node(dock, "ShortcutViewport");
                Inset(quickViewport, 16f, 12f, 16f, 65f);
                quickViewport.gameObject.AddComponent<RectMask2D>();
                Surface(quickViewport, Color.clear).raycastTarget = true;
                ScrollRect quickScroll = quickViewport.gameObject.AddComponent<ScrollRect>();
                quickScroll.horizontal = true;
                quickScroll.vertical = false;
                quickScroll.movementType = ScrollRect.MovementType.Clamped;
                RectTransform quick = Horizontal(quickViewport, "QuickReplies", 7f);
                quick.anchorMin = Vector2.zero;
                quick.anchorMax = new Vector2(0f, 1f);
                quick.pivot = new Vector2(0f, 0.5f);
                quick.sizeDelta = Vector2.zero;
                ContentSizeFitter fit = quick.gameObject.AddComponent<ContentSizeFitter>();
                fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
                fit.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
                quickScroll.viewport = quickViewport;
                quickScroll.content = quick;
                foreach(string phrase in phrases)
                {
                    Button shortcut = CaptionButton(quick, "Phrase", phrase, Hex("#f2f6f1"), Hex("#56705d"), 36f, 11f);
                    TMP_Text caption = shortcut.GetComponentInChildren<TMP_Text>();
                    caption.enableWordWrapping = false;
                    Width((RectTransform)shortcut.transform, caption.GetPreferredValues(phrase).x + 20f);
                }
                RectTransform form = Horizontal(dock, "ReplyForm", 8f);
                Inset(form, 16f, 58f, 16f, 11f);
                TMP_InputField input = Input(form, group ? "写回复…" : "发消息…");
                Flexible((RectTransform)input.transform);
                Button send = CaptionButton(form, "Send", "发送", Green, Color.white, 44f, 13f);
                Width((RectTransform)send.transform, 58f);

                RectTransform template;
                TMP_Text message;
                if(group)
                {
                    RectTransform bubble = GroupMessage(page.Content, "OutgoingTemplate", "me", "临江同学", "", out message);
                    template = (RectTransform)bubble.parent.parent.parent;
                }
                else
                    template = ConversationBubble(page.Content, "OutgoingTemplate", "me", "", true, out message);
                PhoneChatBubble outgoing = template.gameObject.AddComponent<PhoneChatBubble>();
                SerializedObject bubbleBinding = new SerializedObject(outgoing);
                bubbleBinding.FindProperty("_text").objectReferenceValue = message;
                bubbleBinding.ApplyModifiedPropertiesWithoutUndo();
                template.gameObject.SetActive(false);

                PhoneChatComposer composer = dock.gameObject.AddComponent<PhoneChatComposer>();
                SerializedObject binding = new SerializedObject(composer);
                binding.FindProperty("_input").objectReferenceValue = input;
                binding.FindProperty("_content").objectReferenceValue = page.Content;
                binding.FindProperty("_scroll").objectReferenceValue = page.Scroll;
                binding.FindProperty("_outgoing").objectReferenceValue = outgoing;
                binding.ApplyModifiedPropertiesWithoutUndo();
                UnityEventTools.AddPersistentListener(send.onClick, composer.Send);
                UnityEventTools.AddPersistentListener(input.onSubmit, composer.Send);
                Button[] shortcuts = quick.GetComponentsInChildren<Button>();
                for(int i = 0; i < phrases.Length; i++)
                    UnityEventTools.AddStringPersistentListener(shortcuts[i].onClick, input.SetTextWithoutNotify, phrases[i]);
            }

            private TMP_InputField Input(RectTransform parent, string placeholder)
            {
                RectTransform root = Node(parent, "MessageInput");
                Image background = Rounded(root, Hex("#f8faf7"), 8f);
                Outline border = root.gameObject.AddComponent<Outline>();
                border.effectColor = Hex("#dbe5dc");
                border.effectDistance = new Vector2(0.5f, -0.5f);
                Height(root, 44f);
                TMP_InputField input = root.gameObject.AddComponent<TMP_InputField>();
                RectTransform viewport = Node(root, "TextArea");
                Inset(viewport, 12f, 8f, 12f, 8f);
                viewport.gameObject.AddComponent<RectMask2D>();
                TMP_Text entered = Text(viewport, "Text", "", 13f, Ink);
                Fill(entered.rectTransform);
                entered.alignment = TextAlignmentOptions.MidlineLeft;
                TMP_Text hint = Text(viewport, "Placeholder", placeholder, 13f, Muted);
                Fill(hint.rectTransform);
                hint.alignment = TextAlignmentOptions.MidlineLeft;
                input.textViewport = viewport;
                input.textComponent = entered;
                input.placeholder = hint;
                input.fontAsset = _regular;
                input.pointSize = 13f;
                input.characterLimit = 160;
                input.lineType = TMP_InputField.LineType.SingleLine;
                input.contentType = TMP_InputField.ContentType.Standard;
                input.richText = false;
                input.customCaretColor = true;
                input.caretColor = Green;
                input.selectionColor = Hex("#cbe3d2");
                input.targetGraphic = background;
                background.raycastTarget = true;
                return input;
            }

            private void BuildOrderSummary()
            {
                Screen page = Page("orders-summary", "委托", Hex("#f5f7f5"), 49f);
                Navigate(HeaderLink(page.Root, "FindOrders", "去接单"), "orders");
                RectTransform tabs = Horizontal(page.Root, "OrderFilters", 25f, new RectOffset(20, 20, 0, 0));
                Top(tabs, 49f);
                Surface(tabs, Color.white);
                Divider(tabs);
                ToggleGroup group = tabs.gameObject.AddComponent<ToggleGroup>();
                group.allowSwitchOff = false;
                string[] statuses = { "queued", "carrying", "done" };
                string[] labels = { "待取 3", "携带中 2", "已完成 0" };
                for(int i = 0; i < statuses.Length; i++)
                {
                    RectTransform list = Vertical(page.Content, "Orders_" + statuses[i], 8f, new RectOffset(0, 0, 8, 0));
                    int index = 0;
                    foreach(Order order in Orders.Where(item => item.Status == statuses[i]))
                    {
                        index++;
                        SummaryOrder(list, order, i == 0 ? "待取第 " + index + " 位" : "携带中");
                    }
                    if(i == 2)
                    {
                        RectTransform empty = Vertical(list, "Empty", 0f, new RectOffset(20, 20, 54, 54));
                        TMP_Text caption = Text(empty, "Caption", "还没有完成的委托", 13f, Muted);
                        caption.alignment = TextAlignmentOptions.Center;
                    }
                    Toggle tab = Filter(tabs, labels[i], i == 0);
                    tab.group = group;
                    UnityEventTools.AddPersistentListener(tab.onValueChanged, list.gameObject.SetActive);
                    list.gameObject.SetActive(i == 0);
                }
            }

            private void SummaryOrder(RectTransform parent, Order order, string status)
            {
                RectTransform card = Vertical(parent, "Order_" + order.Id, 12f, new RectOffset(20, 20, 18, 18));
                Surface(card, Color.white);
                RectTransform head = Horizontal(card, "Heading", 10f);
                Avatar(head, order.Person, 36f);
                RectTransform identity = Vertical(head, "Identity", 3f);
                Flexible(identity);
                Text(identity, "Name", order.Name, 14f, Ink, true);
                Text(identity, "Status", status, 11f, Muted);
                Text(head, "Price", order.Price, 21f, Green, true);
                Text(card, "Note", order.Note, 12f, Muted, lineHeight: 1.9f);
            }

            private Toggle Filter(RectTransform parent, string caption, bool selected)
            {
                RectTransform root = Node(parent, "Filter_" + caption);
                Height(root, 48f);
                Image target = Surface(root, Color.clear);
                target.raycastTarget = true;
                TMP_Text normal = Text(root, "Label", caption, 14f, Muted);
                Width(root, Mathf.Max(44f, normal.GetPreferredValues(caption).x + 4f));
                Fill(normal.rectTransform);
                normal.alignment = TextAlignmentOptions.Center;
                TMP_Text active = Text(root, "SelectedLabel", caption, 14f, Ink, true);
                Fill(active.rectTransform);
                active.alignment = TextAlignmentOptions.Center;
                RectTransform underline = Node(root, "SelectedUnderline");
                underline.anchorMin = underline.anchorMax = new Vector2(0.5f, 0f);
                underline.pivot = new Vector2(0.5f, 0f);
                underline.sizeDelta = new Vector2(18f, 3f);
                Rounded(underline, Green, 2f);
                Toggle toggle = root.gameObject.AddComponent<Toggle>();
                toggle.targetGraphic = target;
                toggle.graphic = active;
                toggle.toggleTransition = Toggle.ToggleTransition.None;
                toggle.SetIsOnWithoutNotify(selected);
                underline.gameObject.SetActive(selected);
                UnityEventTools.AddPersistentListener(toggle.onValueChanged, underline.gameObject.SetActive);
                return toggle;
            }

            private Button HeaderLink(RectTransform parent, string name, string caption)
            {
                Button button = CaptionButton(parent, name, caption, Color.clear, Green, 59f, 13f);
                RectTransform rect = (RectTransform)button.transform;
                rect.anchorMin = rect.anchorMax = Vector2.one;
                rect.pivot = Vector2.one;
                rect.sizeDelta = new Vector2(100f, 59f);
                rect.anchoredPosition = new Vector2(0f, 59f);
                return button;
            }

            private void Intro(RectTransform parent, string value)
            {
                RectTransform inset = Vertical(parent, "Introduction", 0f, new RectOffset(18, 18, 14, 2));
                Text(inset, "Text", value, 12f, Hex("#637168"), lineHeight: 1.7f);
            }

            private Screen Page(string id, string title, Color background, float top = 0f, float bottom = 0f)
            {
                RectTransform root = Node(_pagesRoot, "Page_" + id);
                Fill(root);
                Surface(root, background);
                RectTransform scrollRoot = Node(root, "ScrollView");
                Inset(scrollRoot, 0f, top, 0f, bottom);
                ScrollRect scroll = scrollRoot.gameObject.AddComponent<ScrollRect>();
                scroll.horizontal = false;
                scroll.vertical = true;
                scroll.movementType = ScrollRect.MovementType.Clamped;
                scroll.scrollSensitivity = 26f;
                RectTransform viewport = Node(scrollRoot, "Viewport");
                Fill(viewport);
                Surface(viewport, Color.clear).raycastTarget = true;
                viewport.gameObject.AddComponent<RectMask2D>();
                RectTransform content = Vertical(viewport, "Content", 0f);
                content.anchorMin = new Vector2(0f, 1f);
                content.anchorMax = Vector2.one;
                content.pivot = new Vector2(0.5f, 1f);
                content.sizeDelta = Vector2.zero;
                ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
                fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                scroll.viewport = viewport;
                scroll.content = content;
                _pages.Add(new PhonePanel.Page
                {
                    Id = id, Title = title, Subtitle = "", App = "chat", HeaderAction = ""
                });
                return new Screen { Root = root, Content = content, Scroll = scroll };
            }

            private void RegisterPages()
            {
                SerializedProperty pages = _serialized.FindProperty("_pages");
                pages.arraySize = _pages.Count;
                for(int i = 0; i < _pages.Count; i++)
                {
                    PhonePanel.Page page = _pages[i];
                    SerializedProperty item = pages.GetArrayElementAtIndex(i);
                    item.FindPropertyRelative("Id").stringValue = page.Id;
                    item.FindPropertyRelative("Title").stringValue = page.Title;
                    item.FindPropertyRelative("Subtitle").stringValue = page.Subtitle;
                    item.FindPropertyRelative("App").stringValue = page.App;
                    item.FindPropertyRelative("HeaderAction").stringValue = page.HeaderAction;
                }
            }

            private void BindSurfaces()
            {
                Image[] images = _root.GetComponentsInChildren<Image>(true);
                _serialized.FindProperty("_headerSurface").objectReferenceValue = images.Single(image => image.name == "AppHeader");
                _serialized.FindProperty("_statusSurface").objectReferenceValue = images.Single(image => image.name == "PersonalCampusStatus");
                Image nav = images.Single(image => image.name == "BottomNavigation");
                _serialized.FindProperty("_navSurface").objectReferenceValue = nav;
                _serialized.FindProperty("_navDivider").objectReferenceValue = nav.GetComponentsInChildren<Image>(true).Single(image => image.name == "Divider");
                RectTransform chatTab = nav.GetComponentsInChildren<RectTransform>(true).Single(rect => rect.name == "Tab_聊天");
                Image highlight = chatTab.GetComponentsInChildren<Image>(true).Single(image => image.name == "Selected");
                RectTransform marker = highlight.rectTransform;
                marker.anchorMin = marker.anchorMax = new Vector2(0.5f, 1f);
                marker.pivot = new Vector2(0.5f, 1f);
                marker.sizeDelta = new Vector2(48f, 29f);
                marker.anchoredPosition = new Vector2(0f, -1.75f);
                highlight.color = Soft;
                highlight.pixelsPerUnitMultiplier = 1f;
                highlight.gameObject.SetActive(false);
                _serialized.FindProperty("_chatNavHighlight").objectReferenceValue = highlight.gameObject;
            }

            private TMP_Text Text(Transform parent, string name, string value, float size, Color color, bool bold = false, float lineHeight = 1.5f)
            {
                RectTransform root = Node(parent, name);
                TextMeshProUGUI text = root.gameObject.AddComponent<TextMeshProUGUI>();
                text.font = bold ? _bold : _regular;
                text.fontSize = size;
                text.text = value;
                text.color = color;
                text.raycastTarget = false;
                text.richText = false;
                text.enableWordWrapping = true;
                text.overflowMode = TextOverflowModes.Overflow;
                text.alignment = TextAlignmentOptions.TopLeft;
                text.lineSpacing = lineHeight * text.font.faceInfo.pointSize - text.font.faceInfo.lineHeight;
                LayoutElement sizing = root.GetComponent<LayoutElement>();
                sizing.minWidth = 0f;
                sizing.minHeight = size * lineHeight;
                return text;
            }

            private Image Picture(RectTransform parent, string name)
            {
                RectTransform root = Node(parent, name.Replace('/', '_'));
                Image image = Surface(root, Color.white);
                image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath + name + ".png");
                image.preserveAspect = true;
                return image;
            }

            private void Avatar(RectTransform parent, string id, float size)
            {
                RectTransform clip = Node(parent, "Avatar_" + id);
                Size(clip, size, size);
                clip.gameObject.AddComponent<RectMask2D>();
                Image portrait = Picture(clip, "avatar-" + id);
                Fill(portrait.rectTransform);
            }

            private void Chevron(RectTransform parent)
            {
                Image image = Picture(parent, "Icons/chevron");
                image.color = Hex("#879289");
                Size(image.rectTransform, 17f, 17f);
            }

            private Image Rounded(RectTransform root, Color color, float radius)
            {
                Image image = Surface(root, color);
                image.sprite = _round;
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = _round.border.x / radius;
                return image;
            }

            private void BubbleCorner(RectTransform bubble, Color color, bool right, float radius)
            {
                RectTransform corner = Node(bubble, "LeadingCorner");
                corner.GetComponent<LayoutElement>().ignoreLayout = true;
                corner.anchorMin = corner.anchorMax = new Vector2(right ? 1f : 0f, 1f);
                corner.pivot = corner.anchorMin;
                corner.sizeDelta = new Vector2(22f, 22f);
                corner.anchoredPosition = Vector2.zero;
                if(radius == 0f)
                    Surface(corner, color);
                else
                    Rounded(corner, color, radius);
            }

            private Button CaptionButton(RectTransform parent, string name, string caption, Color background, Color foreground, float height, float fontSize)
            {
                RectTransform root = Node(parent, name);
                Height(root, height);
                Image image = Rounded(root, background, 7f);
                Button button = Clickable(root, image);
                TMP_Text label = Text(root, "Caption", caption, fontSize, foreground);
                Inset(label.rectTransform, 4f, 0f, 4f, 0f);
                label.alignment = TextAlignmentOptions.Center;
                return button;
            }

            private void Navigate(Button button, string id)
            {
                UnityEventTools.AddStringPersistentListener(button.onClick, _panel.ShowPage, id);
            }
        }

        private static RectTransform Node(Transform parent, string name)
        {
            RectTransform rect = (RectTransform)new GameObject(name, typeof(RectTransform), typeof(LayoutElement)).transform;
            rect.SetParent(parent, false);
            rect.localScale = Vector3.one;
            return rect;
        }

        private static RectTransform Vertical(Transform parent, string name, float spacing)
        {
            return Vertical(parent, name, spacing, new RectOffset());
        }

        private static RectTransform Vertical(Transform parent, string name, float spacing, RectOffset padding)
        {
            RectTransform root = Node(parent, name);
            VerticalLayoutGroup layout = root.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = padding;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return root;
        }

        private static RectTransform Horizontal(Transform parent, string name, float spacing)
        {
            return Horizontal(parent, name, spacing, new RectOffset());
        }

        private static RectTransform Horizontal(Transform parent, string name, float spacing, RectOffset padding)
        {
            RectTransform root = Node(parent, name);
            HorizontalLayoutGroup layout = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = padding;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return root;
        }

        private static Image Surface(RectTransform root, Color color)
        {
            Image image = root.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Button Clickable(RectTransform root, Image image)
        {
            Button button = root.gameObject.AddComponent<Button>();
            image.raycastTarget = true;
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.85f, 0.9f, 0.85f, 0.75f);
            colors.disabledColor = Color.white;
            colors.fadeDuration = 0.1f;
            button.colors = colors;
            return button;
        }

        private static void Divider(RectTransform parent)
        {
            Divider(parent, Line);
        }

        private static void Divider(RectTransform parent, Color color)
        {
            RectTransform line = Node(parent, "Divider");
            Bottom(line, 1f);
            line.GetComponent<LayoutElement>().ignoreLayout = true;
            Surface(line, color);
        }

        private static void DividerAtTop(RectTransform parent)
        {
            RectTransform line = Node(parent, "Divider");
            Top(line, 1f);
            line.GetComponent<LayoutElement>().ignoreLayout = true;
            Surface(line, Line);
        }

        private static void Fill(RectTransform rect)
        {
            Inset(rect, 0f, 0f, 0f, 0f);
        }

        private static void Inset(RectTransform rect, float left, float top, float right, float bottom)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        private static void Top(RectTransform rect, float height)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(0f, height);
            rect.anchoredPosition = Vector2.zero;
        }

        private static void Bottom(RectTransform rect, float height)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.sizeDelta = new Vector2(0f, height);
            rect.anchoredPosition = Vector2.zero;
        }

        private static void Size(RectTransform rect, float width, float height)
        {
            Width(rect, width);
            Height(rect, height);
        }

        private static void Width(RectTransform rect, float width)
        {
            LayoutElement element = rect.gameObject.GetComponent<LayoutElement>();
            element.minWidth = width;
            element.preferredWidth = width;
            element.flexibleWidth = 0f;
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        }

        private static void Height(RectTransform rect, float height)
        {
            LayoutElement element = rect.gameObject.GetComponent<LayoutElement>();
            element.minHeight = height;
            element.preferredHeight = height;
            element.flexibleHeight = 0f;
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        }

        private static void BubbleSpace(RectTransform parent, string name)
        {
            RectTransform space = Node(parent, name);
            Flexible(space);
            LayoutElement element = space.GetComponent<LayoutElement>();
            element.minWidth = 31f;
            element.preferredWidth = 31f;
        }

        private static void Flexible(RectTransform rect)
        {
            LayoutElement element = rect.gameObject.GetComponent<LayoutElement>();
            element.minWidth = 0f;
            element.preferredWidth = 0f;
            element.flexibleWidth = 1f;
        }

        private static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString(value, out Color color);
            return color;
        }

        private sealed class Screen
        {
            public RectTransform Root;
            public RectTransform Content;
            public ScrollRect Scroll;
        }

        private sealed class Order
        {
            public readonly string Id;
            public readonly string Name;
            public readonly string Person;
            public readonly string Price;
            public readonly string Status;
            public readonly string Note;

            public Order(string id, string name, string person, string price, string status, string note)
            {
                Id = id;
                Name = name;
                Person = person;
                Price = price;
                Status = status;
                Note = note;
            }
        }
    }
}
