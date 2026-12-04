using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace HotUpdate.Utility.Editor
{
    public static partial class PhoneUiBuilder
    {
        public const string RootPath = "Assets/UI/Phone";
        public const string PrefabPath = RootPath + "/PhonePanel.prefab";
        public const string PreviewPath = RootPath + "/PhonePreview.unity";
        private const string ArtPath = RootPath + "/Art";
        private const string FontPath = RootPath + "/Fonts";

        private static readonly Color Ink = Hex("#243c30");
        private static readonly Color Muted = Hex("#65766a");
        private static readonly Color Green = Hex("#17834d");
        private static readonly Color Pale = Hex("#e8f3ec");
        private static readonly Color Line = Hex("#e4ebe5");
        private static readonly Color Background = Hex("#f4f6f4");
        private static readonly Color ChatBackground = Hex("#ededed");
        private static readonly List<PhonePanel.Page> Pages = new List<PhonePanel.Page>();
        private static readonly List<TMP_Text> Texts = new List<TMP_Text>();
        private static readonly List<PhonePanel.RecordRow> RecordRows = new List<PhonePanel.RecordRow>();
        private static readonly List<PhonePanel.ReplyPanel> ReplyPanels = new List<PhonePanel.ReplyPanel>();
        private static readonly List<GameObject> Banners = new List<GameObject>();
        private static readonly List<Image> BannerDots = new List<Image>();
        private static readonly List<Image> RecordFilters = new List<Image>();
        private static readonly List<TMP_Text> RecordFilterLabels = new List<TMP_Text>();
        private static readonly List<Image> OrderTabs = new List<Image>();
        private static readonly List<TMP_Text> OrderTabLabels = new List<TMP_Text>();

        private static Data _data;
        private static PhonePanel _panel;
        private static RectTransform _pagesRoot;
        private static TMP_FontAsset _regular;
        private static TMP_FontAsset _bold;
        private static Sprite _round;
        private static Sprite _fade;
        private static SerializedObject _serialized;

        [MenuItem("Jianghu/UI/生成手机预制体", false, 40)]
        public static void Generate()
        {
            Debug.Log(Build());
        }

        public static string Build()
        {
            ConfigurePortraitPreview();
            Pages.Clear();
            Texts.Clear();
            RecordRows.Clear();
            ReplyPanels.Clear();
            Banners.Clear();
            BannerDots.Clear();
            RecordFilters.Clear();
            RecordFilterLabels.Clear();
            OrderTabs.Clear();
            OrderTabLabels.Clear();
            ResetPreviewBindings();

            string source = Path.GetFullPath(Path.Combine(Application.dataPath, "../../ArtSource/UI/Unity/PhoneData.json"));
            _data = JsonUtility.FromJson<Data>(File.ReadAllText(source));
            Directory.CreateDirectory(RootPath + "/Shapes");
            AssetDatabase.Refresh();
            ConfigureArtwork();
            _round = CreateRoundSprite();
            _fade = CreateFadeSprite();
            _regular = CreateFont("Regular");
            _bold = CreateFont("Bold");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            for(int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene loaded = SceneManager.GetSceneAt(i);
                if(loaded.path == PreviewPath) EditorSceneManager.CloseScene(loaded, true);
            }

            RectTransform root = Node(null, "PhonePanel");
            Canvas canvas = root.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            CanvasScaler scaler = root.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(375f, 812f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f;
            root.gameObject.AddComponent<GraphicRaycaster>();
            FillImage(root, Color.white);
            _panel = root.gameObject.AddComponent<PhonePanel>();
            _serialized = new SerializedObject(_panel);

            RectTransform safeArea = Node(root, "SafeArea");
            Fill(safeArea);
            SetObject("_safeArea", safeArea);
            BuildShell(safeArea);
            BuildHome();
            BuildRecords();
            BuildSemester();
            BuildNotices();
            BuildArticles();
            BuildChats();
            BuildThreads();
            BuildOrderSummary();
            BuildWallet();
            BuildEquipment();
            BuildProducts();
            BuildInfoPages();
            BindCollections();
            _serialized.ApplyModifiedPropertiesWithoutUndo();

            string characters = new string(Texts.SelectMany(text => text.text).Where(character => !char.IsControl(character)).Distinct().ToArray());
            _regular.TryAddCharacters(characters);
            _bold.TryAddCharacters(characters);
            EditorUtility.SetDirty(_regular);
            EditorUtility.SetDirty(_bold);
            canvas.scaleFactor = 1f;
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(root);
            Canvas.ForceUpdateCanvases();
            PrefabUtility.SaveAsPrefabAssetAndConnect(root.gameObject, PrefabPath, InteractionMode.AutomatedAction);
            BuildPreviewScene(scene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, PreviewPath);
            EditorSceneManager.OpenScene(PreviewPath, OpenSceneMode.Single);
            ConfigurePortraitPreview();
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            return "手机 UI 已生成：" + Pages.Count + " 个页面，" + PrefabPath + "；预览场景：" + PreviewPath;
        }

        private static void BuildShell(RectTransform safeArea)
        {
            RectTransform status = Node(safeArea, "PersonalCampusStatus");
            Top(status, 29f);
            FillImage(status, Hex("#f1f6ed"));
            LabelAt(status, "Caption", "16:46", 11f, 21f, 7f, 60f, 18f, Ink, true);
            RectTransform systemIcons = Node(status, "SystemIcons");
            RightAt(systemIcons, 21f, 10f, 74f, 13f);
            Image signal = IconAt(systemIcons, "status-signal", 0f, 0f, 19f, Ink);
            At(signal.rectTransform, 0f, 0f, 19f, 13f);
            Image wifi = IconAt(systemIcons, "status-wifi", 25f, 0f, 18f, Ink);
            At(wifi.rectTransform, 25f, 0f, 18f, 13f);
            Image battery = IconAt(systemIcons, "status-battery", 49f, 0f, 25f, Ink);
            At(battery.rectTransform, 49f, 0f, 25f, 13f);
            SetObject("_statusStrip", status.gameObject);
            SetObject("_statusSurface", status.GetComponent<Image>());

            RectTransform header = Node(safeArea, "AppHeader");
            Top(header, 44f, 29f);
            FillImage(header, Hex("#f1f6ed"));
            Button back = IconButton(header, "BackToPreviousPage", "back", _panel.Back);
            At((RectTransform)back.transform, 4f, 0f, 44f, 44f);
            back.gameObject.SetActive(false);
            RectTransform heading = Node(header, "Heading");
            Inset(heading, 24f, 0f, 24f, 0f);
            TMP_Text title = LabelAt(heading, "Title", "青跑", 18f, 0f, 9f, 245f, 26f, Hex("#253d31"), true);
            TMP_Text subtitle = LabelAt(heading, "Subtitle", "", 11f, 0f, 24f, 245f, 17f, Muted);
            subtitle.gameObject.SetActive(false);
            Button action = PlainButton(header, "HeaderAction", Color.white);
            RightAt((RectTransform)action.transform, 4f, 0f, 44f, 44f);
            Click(action, _panel.HeaderAction);
            Image notice = IconAt((RectTransform)action.transform, "bell", 10f, 10f, 24f, Green);
            Image more = IconAt((RectTransform)action.transform, "more", 10f, 10f, 24f, Ink);
            more.gameObject.SetActive(false);
            action.gameObject.SetActive(false);
            SetObject("_header", header);
            SetObject("_headerSurface", header.GetComponent<Image>());
            SetObject("_heading", heading);
            SetObject("_title", title);
            SetObject("_subtitle", subtitle);
            SetObject("_back", back);
            SetObject("_headerAction", action);
            SetObject("_noticeIcon", notice.gameObject);
            SetObject("_moreIcon", more.gameObject);

            _pagesRoot = Node(safeArea, "Pages");
            Inset(_pagesRoot, 0f, 73f, 0f, 68f);
            SetObject("_pagesRoot", _pagesRoot);
            RectTransform nav = Node(safeArea, "BottomNavigation");
            Bottom(nav, 68f);
            FillImage(nav, Hex("#fcfef9"));
            RectTransform line = Node(nav, "Divider");
            Top(line, 1f);
            FillImage(line, Hex("#e0e7dc"));
            SetObject("_navSurface", nav.GetComponent<Image>());
            SetObject("_navDivider", line.GetComponent<Image>());
            Button qing = BuildNavButton(nav, 0, "青跑", "nav-footprints", true, "_qingNav");
            Button chat = BuildNavButton(nav, 1, "聊天", "nav-messages", false, "_chatNav");
            BuildNavButton(nav, 2, "我的", "nav-user", false, null);
            RectTransform chatHighlight = Rounded((RectTransform)chat.transform, "Selected", Hex("#eaf4ed"), 16f);
            chatHighlight.anchorMin = chatHighlight.anchorMax = new Vector2(0.5f, 1f);
            chatHighlight.pivot = new Vector2(0.5f, 1f);
            chatHighlight.sizeDelta = new Vector2(48f, 29f);
            chatHighlight.anchoredPosition = new Vector2(0f, -1.75f);
            chatHighlight.SetAsFirstSibling();
            chatHighlight.gameObject.SetActive(false);
            SetObject("_chatNavHighlight", chatHighlight.gameObject);
            Image unread = IconAt((RectTransform)chat.transform, "nav-dot", 0f, 0f, 7f, Color.white);
            unread.gameObject.name = "Unread";
            unread.rectTransform.anchorMin = unread.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            unread.rectTransform.pivot = new Vector2(0f, 1f);
            unread.rectTransform.anchoredPosition = new Vector2(13f, 0f);
            Image dot = IconAt(unread.rectTransform, "nav-dot", 2f, 2f, 3f, Hex("#b74539"));
            dot.gameObject.name = "Dot";
            Click(qing, _panel.SelectQing);
            UnityEventTools.AddBoolPersistentListener(chat.onClick, unread.gameObject.SetActive, false);
            Click(chat, _panel.SelectChat);
        }

        private static Button BuildNavButton(RectTransform parent, int index, string text, string iconName, bool selected, string collection)
        {
            Button button = PlainButton(parent, "Tab_" + text, Color.clear);
            RectTransform rect = (RectTransform)button.transform;
            rect.anchorMin = new Vector2(index / 3f, 0f);
            rect.anchorMax = new Vector2((index + 1) / 3f, 1f);
            rect.offsetMin = new Vector2(16f - 32f * index / 3f, 7f);
            rect.offsetMax = new Vector2(16f - 32f * (index + 1) / 3f, -8f);
            bool assetIcon = iconName != "nav-user";
            float iconSize = assetIcon ? 23f : 24f;
            Color muted = Hex("#758078");
            Color iconColor = assetIcon ? new Color(0f, 0f, 0f, selected ? 1f : 0.62f) : muted;
            Image icon = IconAt(rect, iconName, 0f, 0f, iconSize, iconColor);
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            icon.rectTransform.pivot = new Vector2(0.5f, 1f);
            icon.rectTransform.anchoredPosition = new Vector2(0f, -(1.75f + (29f - iconSize) * 0.5f));
            button.targetGraphic = icon;
            TMP_Text label = LabelAt(rect, "Label", text, 11f, 0f, 34.75f, 0f, 16.5f, selected ? Green : muted);
            label.rectTransform.anchorMin = new Vector2(0f, 1f);
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.pivot = new Vector2(0.5f, 1f);
            label.rectTransform.sizeDelta = new Vector2(0f, 16.5f);
            label.rectTransform.anchoredPosition = new Vector2(0f, -34.75f);
            label.alignment = TextAlignmentOptions.Center;
            label.fontStyle = selected ? FontStyles.Bold : FontStyles.Normal;
            if(collection != null)
                SetObjects(collection, new UnityEngine.Object[] { icon, label });
            return button;
        }

        private static void BuildHome()
        {
            Pages.Add(new PhonePanel.Page
            {
                Id = "home", Title = "青跑", Subtitle = "", App = "qing", HeaderAction = "",
                PrefabKey = PhonePageBuilder.PagePath + "/Page_home.prefab"
            });
        }

        private static void BuildBanner(RectTransform parent, string id, string image, string label, string title, string subtitle, bool advert)
        {
            RectTransform slide = Rounded(parent, "Slide_" + id, Color.white, 12f);
            Fill(slide);
            Image photo = Cover(slide, image);
            Fade(slide);
            LabelAt(slide, "Category", label, 10f, 18f, 15f, 258f, 20f, Green, true);
            LabelAt(slide, "Title", title, 22f, 18f, 40f, 266f, 34f, Ink, true);
            LabelAt(slide, "Subtitle", subtitle, 11f, 18f, 79f, 260f, 19f, Muted);
            LabelAt(slide, "Link", advert ? "查看详情  ›" : "查看活动  ›", 10f, 18f, 106f, 160f, 20f, Green, true);
            if(advert) TagAt(slide, "广告", 290f, 12f, Color.white, Muted);
            Button button = slide.gameObject.AddComponent<Button>();
            Navigate(button, "article-" + id);
            button.targetGraphic = photo;
            slide.gameObject.SetActive(!advert);
            Banners.Add(slide.gameObject);
        }

        private static void BuildFeature(RectTransform parent, Article article)
        {
            Button button = PlainButton(parent, "Feature_" + article.id, Color.white);
            RectTransform root = (RectTransform)button.transform;
            LayoutElement sizing = root.gameObject.AddComponent<LayoutElement>();
            sizing.minHeight = 163f;
            sizing.preferredHeight = 163f;
            sizing.flexibleWidth = 1f;
            RectTransform image = Rounded(root, "Cover", Color.white, 8f);
            Inset(image, 0f, 0f, 0f, 76f);
            Cover(image, ArtworkName(article.image));
            TagAt(image, article.category, 5f, 5f, Color.white, Green);
            TMP_Text title = LabelAt(root, "Title", article.title, 12f, 0f, 94f, 153f, 41f, Ink, true);
            title.alignment = TextAlignmentOptions.TopLeft;
            LabelAt(root, "Author", article.author, 9f, 0f, 142f, 153f, 18f, Muted);
            Navigate(button, "article-" + article.id);
        }

        private static void BuildRecords()
        {
            Screen list = Page("records", "跑步记录", "qing", Background);
            RectTransform filters = Row(list.Content, "RecordFilters", 8f, 48f);
            string[] names = { "全部记录", "有效", "未计次" };
            string[] values = { "all", "valid", "other" };
            for(int i = 0; i < names.Length; i++)
            {
                Button filter = TextButton(filters, "Filter_" + values[i], names[i], i == 0 ? Pale : Color.white, i == 0 ? Green : Muted, 48f);
                RecordFilters.Add(filter.GetComponent<Image>());
                RecordFilterLabels.Add(filter.GetComponentInChildren<TMP_Text>());
                StringClick(filter, _panel.FilterRecords, values[i]);
            }
            foreach(Record record in _data.records)
            {
                RectTransform card = Card(list.Content, "Record_" + record.id, 5f);
                RectTransform heading = Row(card, "Heading", 8f, 30f);
                Text(heading, "Date", record.date, 15f, Ink, true);
                TMP_Text distance = Text(heading, "Distance", record.distance + " 公里", 22f, Green, true);
                distance.alignment = TextAlignmentOptions.MidlineRight;
                RectTransform meta = Row(card, "Meta", 8f, 26f);
                Text(meta, "Time", record.time + " 开始 · 用时 " + record.duration, 10f, Muted);
                Text(meta, "Status", RecordStatus(record), 10f, record.status == "valid" ? Green : Hex("#9b6a3c"));
                Navigate(card.gameObject.AddComponent<Button>(), "record-" + record.id);
                RecordRows.Add(new PhonePanel.RecordRow { Status = record.status, View = card.gameObject });
                BuildRecordDetail(record);
            }
        }

        private static void BuildRecordDetail(Record record)
        {
            Screen page = Page("record-" + record.id, "跑步详情", "qing", Color.white);
            Tag(page.Content, record.status == "valid" ? "有效记录" : "本次未计次", record.status == "valid" ? Green : Hex("#9b6a3c"));
            Text(page.Content, "Title", record.date + " 校园跑", 22f, Ink, true);
            Text(page.Content, "Subtitle", record.time + " 开始 · 临江大学操场", 11f, Muted);
            RectTransform metrics = Row(page.Content, "Metrics", 8f, 78f);
            Metric(metrics, record.distance, "公里");
            Metric(metrics, record.duration, "时长");
            Metric(metrics, record.pace, "平均配速");
            RectTransform map = Rounded(page.Content, "RunningRoute", Color.white, 12f);
            Height(map, 162f);
            Cover(map, "run-map");
            RectTransform details = Card(page.Content, "Result", 6f);
            KeyValue(details, "判定结果", record.status == "valid" ? "已计入学期成绩" : "未计入学期成绩");
            KeyValue(details, "当日计次", record.status == "valid" ? "1 次" : "0 次");
            KeyValue(details, "成绩归属", "本人校园跑账号");
            Text(page.Content, "Reason", record.reason + "。每天最多计入一次有效成绩。", 12f, Muted);
        }

        private static void BuildSemester()
        {
            Screen page = Page("semester", "学期记录", "qing", Background);
            Text(page.Content, "Title", "我的学期成绩", 22f, Ink, true);
            Text(page.Content, "Description", "这里记录的是你自己的校园跑成绩。", 12f, Muted);
            SemesterCard(page.Content, _data.semester.title, 18, "进行中");
            SemesterCard(page.Content, "2025—2026学年 下学期", 30, "已达标");
            Text(page.Content, "Footer", "学期结束后，记录会保留在这里。", 11f, Muted);
        }

        private static void SemesterCard(RectTransform parent, string title, int valid, string status)
        {
            RectTransform card = Card(parent, title, 10f);
            Text(card, "Title", title, 14f, Ink, true);
            KeyValue(card, "有效次数", valid + " / 30 次");
            RectTransform progress = Node(card, "Progress");
            Height(progress, 5f);
            Progress(progress, "Track", 0f, 0f, 315f, 5f, valid / 30f);
            Text(card, "Status", status + (valid < 30 ? " · 还需完成 " + (30 - valid) + " 次有效跑步" : " · 已完成本学期要求"), 11f, Green);
        }

        private static void BuildNotices()
        {
            Screen list = Page("notices", "系统通知", "qing", Color.white);
            foreach(Notice notice in _data.notices)
            {
                NoticeRow(list.Content, notice);
                Screen page = Page("notice-" + notice.id, "通知详情", "qing", Color.white);
                Tag(page.Content, notice.type, Green);
                Text(page.Content, "Title", notice.title, 22f, Ink, true);
                Text(page.Content, "Date", notice.date + " · 青跑", 11f, Muted);
                foreach(string paragraph in notice.body) Text(page.Content, "Paragraph", paragraph, 14f, Ink);
            }
        }

        private static void NoticeRow(RectTransform parent, Notice notice)
        {
            RectTransform row = Row(parent, "Notice_" + notice.id, 12f, 76f);
            FillImage(row, Color.white);
            Icon(row, notice.type == "教务通知" ? "record" : "bell", Green, 24f);
            RectTransform words = Vertical(row, "Words", 5f);
            Text(words, "Title", notice.title, 12f, Ink, true);
            Text(words, "Meta", notice.date + " · " + notice.type, 10f, Muted);
            Flexible(words);
            Navigate(row.gameObject.AddComponent<Button>(), "notice-" + notice.id);
        }

        private static void BuildArticles()
        {
            foreach(Article article in _data.articles)
            {
                Screen page = Page("article-" + article.id, article.category, "qing", Color.white);
                if(article.image != null && article.image.Length > 0)
                {
                    RectTransform cover = Rounded(page.Content, "Cover", Color.white, 10f);
                    Height(cover, 194f);
                    Cover(cover, ArtworkName(article.image));
                }
                Tag(page.Content, article.category, article.category == "广告" ? Muted : Green);
                Text(page.Content, "Title", article.title, 23f, Ink, true);
                Text(page.Content, "Author", article.author + " · " + article.date, 11f, Muted);
                Text(page.Content, "Summary", article.summary, 15f, Ink, true);
                if(article.details.Length > 0)
                {
                    RectTransform info = Card(page.Content, "Information", 8f);
                    foreach(Detail detail in article.details) KeyValue(info, detail.label, detail.value);
                }
                foreach(Section section in article.sections)
                {
                    RectTransform paragraph = Vertical(page.Content, "Section", 8f);
                    Text(paragraph, "Heading", section.title, 16f, Ink, true);
                    Text(paragraph, "Body", section.text, 14f, Ink);
                }
                Text(page.Content, "Credit", article.footer, 11f, Muted);
            }
            BuildArticleList("activities", "校园活动", new[] { "autumn", "night" });
            BuildArticleList("discovery", "校园精选", new[] { "autumn", "night", "stretch" });
        }

        private static void BuildArticleList(string id, string title, string[] articles)
        {
            Screen page = Page(id, title, "qing", Background);
            foreach(string articleId in articles)
            {
                Article article = _data.articles.Single(item => item.id == articleId);
                RectTransform card = Card(page.Content, "Article_" + article.id, 8f);
                RectTransform image = Rounded(card, "Cover", Color.white, 8f);
                Height(image, 150f);
                Cover(image, ArtworkName(article.image));
                Tag(card, article.category, Green);
                Text(card, "Title", article.title, 17f, Ink, true);
                Text(card, "Summary", article.summary, 12f, Muted);
                Text(card, "Author", article.author + " · " + article.date, 10f, Muted);
                Navigate(card.gameObject.AddComponent<Button>(), "article-" + article.id);
            }
        }

        private static void BuildChats()
        {
            Screen page = Page("chats", "聊天", "chat", Color.white, padding: 12);
            RectTransform search = Rounded(page.Content, "Search", Hex("#f0f2f0"), 10f);
            Height(search, 48f);
            TMP_InputField input = search.gameObject.AddComponent<TMP_InputField>();
            RectTransform viewport = Node(search, "TextArea");
            Inset(viewport, 14f, 7f, 14f, 7f);
            viewport.gameObject.AddComponent<RectMask2D>();
            TextMeshProUGUI entered = Text(viewport, "InputText", "", 13f, Ink);
            Fill(entered.rectTransform);
            TextMeshProUGUI placeholder = Text(viewport, "Placeholder", "搜索会话或人物", 13f, Muted);
            Fill(placeholder.rectTransform);
            input.textViewport = viewport;
            input.textComponent = entered;
            input.placeholder = placeholder;
            input.fontAsset = _regular;
            _previewSearch = input;
            input.pointSize = 13f;
            input.caretColor = Green;
            input.customCaretColor = true;
            input.selectionColor = Hex("#cbe3d2");
            input.targetGraphic = search.GetComponent<Image>();
            input.targetGraphic.raycastTarget = true;

            RectTransform shortcuts = Row(page.Content, "Shortcuts", 10f, 54f);
            Button wallet = TextButton(shortcuts, "Wallet", "我的钱包  ›", Pale, Green, 54f);
            Navigate(wallet, "wallet");
            Button equipment = TextButton(shortcuts, "Equipment", "我的装备  ›", Hex("#f2f3ed"), Ink, 54f);
            Navigate(equipment, "equipment");
            foreach(Contact contact in _data.contacts)
            {
                RectTransform row = Node(page.Content, "Conversation_" + contact.id);
                Height(row, 80f);
                FillImage(row, contact.id == "orders" || contact.id == "market" ? Hex("#f5f7f4") : Color.white);
                AvatarAt(row, contact.id, 9f, 13f, 50f);
                LabelAt(row, "Name", contact.name, 15f, 71f, 13f, 220f, 25f, Ink, true);
                TMP_Text preview = LabelAt(row, "Preview", contact.preview, 11f, 71f, 44f, 226f, 22f, Muted);
                preview.enableWordWrapping = false;
                preview.overflowMode = TextOverflowModes.Ellipsis;
                TMP_Text time = LabelAt(row, "Time", contact.time, 10f, 263f, 12f, 61f, 20f, Muted);
                time.alignment = TextAlignmentOptions.MidlineRight;
                int unread = contact.id == "orders" ? 2 : contact.id == "market" || contact.id == "zhang" ? 1 : 0;
                RectTransform badge = Rounded(row, "Unread", Hex("#cf5651"), 9f);
                At(badge, 305f, 43f, 18f, 18f);
                TMP_Text count = LabelAt(badge, "Count", unread.ToString(), 10f, 0f, 0f, 18f, 18f, Color.white);
                count.alignment = TextAlignmentOptions.Center;
                badge.gameObject.SetActive(unread > 0);
                PreviewConversations.Add(new PhonePreview.Conversation { Id = contact.id, Preview = preview, Time = time, Badge = badge.gameObject, Unread = count, InitialUnread = unread });
                Navigate(row.gameObject.AddComponent<Button>(), contact.id);
            }
        }

        private static void BuildThreads()
        {
            foreach(Contact contact in _data.contacts)
            {
                bool group = contact.id == "orders" || contact.id == "market";
                Screen page = Page(contact.id, contact.name, "chat", ChatBackground, contact.subtitle, "info-" + contact.id, 12, group ? 58f : 0f, 64f);
                if(group)
                {
                    RectTransform pinned = Node(page.Root, "PinnedSummary");
                    Top(pinned, 58f);
                    FillImage(pinned, Hex("#f6f8f4"));
                    if(contact.id == "orders")
                    {
                        LabelAt(pinned, "Title", "委托汇总", 13f, 14f, 7f, 140f, 23f, Ink, true);
                        _previewOrderSummary = LabelAt(pinned, "Count", "待接 2 单 · 待取 3 部 · 已携带 2 / 4", 10f, 14f, 32f, 300f, 18f, Muted);
                        IconAt(pinned, "chevron", 338f, 18f, 20f, Muted);
                        Navigate(pinned.gameObject.AddComponent<Button>(), "orders-summary");
                    }
                    else
                    {
                        LabelAt(pinned, "Title", "群公告 · 装备接龙", 13f, 14f, 6f, 278f, 23f, Ink, true);
                        LabelAt(pinned, "Description", "服务费 5% · 商品价与服务费一并扣除", 10f, 14f, 31f, 320f, 18f, Muted);
                    }
                }
                TMP_Text time = Text(page.Content, "Timestamp", "11月8日 16:46", 10f, Hex("#7a817c"));
                time.alignment = TextAlignmentOptions.Center;
                Thread thread = _data.threads.Single(item => item.id == contact.id);
                foreach(Message message in thread.messages) MessageBubble(page.Content, message);
                if(contact.id == "orders")
                    foreach(Order order in _data.orders) OrderCard(page.Content, order);
                if(contact.id == "market")
                    foreach(Product product in _data.products) ProductCard(page.Content, product);
                BuildReplyDock(page, contact);
            }
        }

        private static void MessageBubble(RectTransform parent, Message message)
        {
            RectTransform row = Row(parent, "Message_" + message.person, 8f, 0f);
            HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.childAlignment = message.self ? TextAnchor.UpperRight : TextAnchor.UpperLeft;
            if(!message.self) Avatar(row, message.person, 38f);
            RectTransform words = Vertical(row, "MessageContent", 3f);
            Width(words, 267f);
            if(!message.self) Text(words, "Sender", message.name, 10f, Muted);
            RectTransform bubble = Rounded(words, "Bubble", message.self ? Hex("#bde5aa") : Color.white, 8f);
            VerticalLayoutGroup group = bubble.gameObject.AddComponent<VerticalLayoutGroup>();
            SetVertical(group, 0f, 12);
            Text(bubble, "Body", message.text, 14f, Hex("#252c27"));
            if(message.self) Avatar(row, "me", 38f);
        }

        private static void BuildReplyDock(Screen page, Contact contact)
        {
            RectTransform dock = Node(page.Root, "ReplyDock");
            Bottom(dock, 64f);
            FillImage(dock, Hex("#f7f7f7"));
            if(contact.id == "ghost")
            {
                TMP_Text label = LabelAt(dock, "ReadOnly", "此会话仅接收消息", 12f, 12f, 17f, 351f, 28f, Muted);
                label.alignment = TextAlignmentOptions.Center;
                return;
            }
            Button reply = TextButton(dock, "OpenQuickReplies", "点击选择常用回复", Color.white, Muted, 48f);
            Inset((RectTransform)reply.transform, 12f, 8f, 12f, 8f);
            StringClick(reply, _panel.ToggleReplies, contact.id);
            RectTransform choices = Rounded(page.Root, "QuickReplies", Color.white, 12f);
            Bottom(choices, 152f, 64f);
            VerticalLayoutGroup layout = choices.gameObject.AddComponent<VerticalLayoutGroup>();
            SetVertical(layout, 6f, 10);
            Text(choices, "Title", "常用回复", 11f, Muted);
            ReplySet set = _data.replies.Single(item => item.id == contact.id);
            foreach(string phrase in set.phrases)
            {
                Button option = TextButton(choices, "Reply", phrase, Hex("#f0f5f1"), Ink, 48f, 12f);
                StringClick(option, _panel.RequestAction, "reply:" + contact.id + ":" + phrase);
            }
            choices.gameObject.SetActive(false);
            ReplyPanels.Add(new PhonePanel.ReplyPanel { Id = contact.id, View = choices.gameObject });
        }

        private static void OrderCard(RectTransform parent, Order order, bool summary = false)
        {
            RectTransform card = Card(parent, "Order_" + order.id, 8f);
            RectTransform heading = Row(card, "Heading", 8f, 42f);
            Avatar(heading, order.person, 38f);
            RectTransform identity = Vertical(heading, "Client", 2f);
            Flexible(identity);
            Text(identity, "Name", order.name, 14f, Ink, true);
            Text(identity, "Group", order.group + " · 帮跑委托", 10f, Muted);
            TMP_Text rate = Text(heading, "Rate", "¥" + order.rate.ToString("0.00") + " / 圈", 14f, Green, true);
            rate.alignment = TextAlignmentOptions.MidlineRight;
            Text(card, "Note", order.note, 12f, Ink);
            TMP_Text hint = Text(card, "Hint", "接单后进入待取队列，在跑道领取手机。", 10f, Muted);
            Button accept = TextButton(card, "Accept", "接单", Green, Color.white, 48f);
            StringClick(accept, _panel.RequestAction, "accept:" + order.id);
            RectTransform status = Rounded(card, "Status", Pale, 5f);
            Height(status, 28f);
            string caption = order.status == "carrying" ? "已携带 · 跑完本圈后结算" : "待取第 " + (_data.orders.Where(item => item.status == "queued").ToList().IndexOf(order) + 1) + " 部 · 在跑道领取";
            TMP_Text statusText = LabelAt(status, "Caption", caption, 10f, 9f, 2f, 277f, 24f, Green);
            hint.gameObject.SetActive(order.status == "new");
            accept.gameObject.SetActive(order.status == "new");
            status.gameObject.SetActive(order.status != "new");
            PreviewOrders.Add(new PhonePreview.OrderView { Id = order.id, Root = card, Summary = summary, Hint = hint.gameObject, Accept = accept, Status = status.gameObject, StatusText = statusText });
        }

        private static void ProductCard(RectTransform parent, Product product)
        {
            RectTransform card = Card(parent, "Product_" + product.id, 8f);
            RectTransform productRow = Row(card, "Product", 12f, 86f);
            RectTransform art = Rounded(productRow, "Illustration", Hex("#eef3e9"), 10f);
            Width(art, 86f);
            Height(art, 86f);
            Image image = Picture(art, "product-" + product.art);
            Inset(image.rectTransform, 7f, 7f, 7f, 7f);
            RectTransform words = Vertical(productRow, "Description", 4f);
            Flexible(words);
            Text(words, "Name", product.name, 15f, Ink, true);
            Text(words, "Effect", product.effect, 11f, Muted);
            Text(words, "Price", "¥" + product.price.ToString("0.00"), 18f, Green, true);
            Text(card, "Meta", "接龙购买 · 服务费 ¥" + (product.price * 0.05f).ToString("0.00") + " · 合计 ¥" + (product.price * 1.05f).ToString("0.00"), 10f, Muted);
            RectTransform actions = Row(card, "Actions", 8f, 48f);
            Button details = TextButton(actions, "Details", "查看详情", Pale, Green, 48f);
            Navigate(details, "product-" + product.id);
            Button buy = TextButton(actions, "Buy", "接龙购买", Green, Color.white, 48f);
            StringClick(buy, _panel.RequestAction, "buy:" + product.id);
            RegisterPreviewProduct(product, buy);
        }

        private static void BuildOrderSummary()
        {
            Screen page = Page("orders-summary", "委托汇总", "chat", Background);
            RectTransform capacity = Card(page.Content, "Capacity", 7f);
            _previewCapacityCount = KeyValue(capacity, "当前携带", "2 / 4 部");
            _previewCapacityHint = Text(capacity, "Hint", "四格手机包 · 按接单顺序领取，容量满时仍可接单。", 11f, Muted);
            RectTransform tabs = Row(page.Content, "Tabs", 8f, 48f);
            string[] names = { "待接  2", "待取  3" };
            for(int i = 0; i < 2; i++)
            {
                Button tab = TextButton(tabs, "Tab" + i, names[i], i == 0 ? Pale : Color.white, i == 0 ? Green : Muted, 48f);
                OrderTabs.Add(tab.GetComponent<Image>());
                OrderTabLabels.Add(tab.GetComponentInChildren<TMP_Text>());
                StringClick(tab, _panel.SelectOrderTab, i == 0 ? "new" : "queued");
            }
            RectTransform fresh = Vertical(page.Content, "NewOrders", 12f);
            RectTransform queued = Vertical(page.Content, "QueuedOrders", 12f);
            foreach(Order order in _data.orders.Where(order => order.status == "new")) OrderCard(fresh, order, true);
            foreach(Order order in _data.orders.Where(order => order.status == "queued")) OrderCard(queued, order, true);
            _previewNewOrders = fresh;
            _previewQueuedOrders = queued;
            _previewNewCount = OrderTabLabels[0];
            _previewQueuedCount = OrderTabLabels[1];
            queued.gameObject.SetActive(false);
            SetObject("_newOrders", fresh.gameObject);
            SetObject("_queuedOrders", queued.gameObject);
        }

        private static void BuildWallet()
        {
            Screen page = Page("wallet", "我的钱包", "chat", Background);
            RectTransform balance = Rounded(page.Content, "Balance", Green, 14f);
            Height(balance, 190f);
            LabelAt(balance, "Caption", "可用佣金", 12f, 18f, 15f, 280f, 24f, Hex("#d8ebde"));
            _previewBalance = LabelAt(balance, "Amount", "¥128.60", 38f, 18f, 48f, 300f, 57f, Color.white, true);
            _previewPending = LabelAt(balance, "Pending", "本圈预计收益  ¥7.00", 12f, 18f, 119f, 300f, 24f, Color.white);
            LabelAt(balance, "Hint", "跑完本圈后，携带手机的佣金会记入收支。", 10f, 18f, 154f, 310f, 20f, Hex("#d8ebde"));
            RectTransform totals = Row(page.Content, "Totals", 10f, 88f);
            RectTransform income = Card(totals, "Income", 4f);
            Flexible(income);
            Text(income, "Caption", "累计佣金", 11f, Muted);
            _previewIncome = Text(income, "Amount", "¥18.00", 24f, Green, true);
            RectTransform spending = Card(totals, "EquipmentSpending", 4f);
            Flexible(spending);
            Text(spending, "Caption", "装备支出", 11f, Muted);
            _previewSpending = Text(spending, "Amount", "¥174.30", 24f, Ink, true);
            Text(page.Content, "LedgerTitle", "收支明细", 17f, Ink, true);
            _previewLedgerList = Vertical(page.Content, "LedgerEntries", 12f);
            foreach(Ledger entry in _data.ledger)
            {
                RectTransform card = Card(_previewLedgerList, "LedgerEntry", 5f);
                RectTransform row = Row(card, "Main", 8f, 27f);
                Text(row, "Title", entry.title, 13f, Ink, true);
                TMP_Text amount = Text(row, "Amount", (entry.type == "in" ? "+" : "−") + "¥" + entry.amount.ToString("0.00"), 17f, entry.type == "in" ? Green : Ink, true);
                amount.alignment = TextAlignmentOptions.MidlineRight;
                Text(card, "Meta", entry.meta, 10f, Muted);
                Text(card, "Time", entry.time, 10f, Muted);
            }
        }

        private static void BuildEquipment()
        {
            Screen page = Page("equipment", "我的装备", "chat", Background);
            Text(page.Content, "Title", "当前装备", 21f, Ink, true);
            Text(page.Content, "Description", "容量装备决定携带上限，移动装备同槽取优。", 12f, Muted);
            _previewCapacitySlot = EquipmentSlot(page.Content, "capacity", "容量槽", "四格手机包", "当前最多携带 4 部手机", "bag");
            _previewMoveSlot = EquipmentSlot(page.Content, "move", "移动槽", "日常跑鞋", "移动速度 ×1.00", "shoe");
            EquipmentSlot(page.Content, "support", "辅助槽", "暂未装备", "在二手群查看装备与载具", "bag");
            Button market = TextButton(page.Content, "OpenMarket", "去临江大学二手群  ›", Green, Color.white, 48f);
            Navigate(market, "market");
            Button wallet = TextButton(page.Content, "OpenWallet", "查看钱包", Color.white, Green, 48f);
            Navigate(wallet, "wallet");
        }

        private static PhonePreview.EquipmentView EquipmentSlot(RectTransform parent, string id, string slot, string name, string effect, string art)
        {
            RectTransform card = Card(parent, "Equipment_" + id, 7f);
            Text(card, "Slot", slot, 11f, Muted);
            RectTransform row = Row(card, "Item", 12f, 72f);
            Image picture = Picture(row, "product-" + art);
            Width(picture.rectTransform, 66f);
            Height(picture.rectTransform, 66f);
            RectTransform words = Vertical(row, "Words", 5f);
            TMP_Text title = Text(words, "Name", name, 16f, Ink, true);
            TMP_Text description = Text(words, "Effect", effect, 11f, Muted);
            return new PhonePreview.EquipmentView { Name = title, Effect = description, Artwork = picture };
        }

        private static void BuildProducts()
        {
            foreach(Product product in _data.products)
            {
                Screen page = Page("product-" + product.id, "装备详情", "chat", Background);
                RectTransform art = Rounded(page.Content, "ProductArtwork", Hex("#eef3e9"), 14f);
                Height(art, 220f);
                Image image = Picture(art, "product-" + product.art);
                Inset(image.rectTransform, 60f, 20f, 60f, 20f);
                Text(page.Content, "Name", product.name, 24f, Ink, true);
                Text(page.Content, "Effect", product.effect, 15f, Green, true);
                Text(page.Content, "Seller", "来自临江大学二手群", 11f, Muted);
                Text(page.Content, "Description", product.note, 14f, Ink);
                RectTransform price = Card(page.Content, "Price", 8f);
                KeyValue(price, "商品价格", "¥" + product.price.ToString("0.00"));
                KeyValue(price, "交易服务费 5%", "¥" + (product.price * 0.05f).ToString("0.00"));
                KeyValue(price, "合计扣除", "¥" + (product.price * 1.05f).ToString("0.00"));
                Button buy = TextButton(page.Content, "Buy", "接龙购买", Green, Color.white, 52f, 15f);
                StringClick(buy, _panel.RequestAction, "buy:" + product.id);
                RegisterPreviewProduct(product, buy);
                Button wallet = TextButton(page.Content, "Wallet", "可用佣金 ¥128.60  ·  查看钱包  ›", Color.white, Muted, 48f, 12f);
                PreviewWallets.Add(wallet.GetComponentInChildren<TMP_Text>());
                Navigate(wallet, "wallet");
            }
        }

        private static void BuildInfoPages()
        {
            foreach(Contact contact in _data.contacts)
            {
                bool group = contact.id == "orders" || contact.id == "market";
                Screen page = Page("info-" + contact.id, group ? "群信息" : "联系人信息", "chat", Background);
                RectTransform card = Card(page.Content, "Identity", 10f);
                Avatar(card, contact.id, 76f);
                Text(card, "Name", contact.name, 22f, Ink, true);
                Text(card, "Identity", contact.identity, 13f, Muted);
                if(group)
                {
                    KeyValue(card, "群成员", contact.subtitle);
                    KeyValue(card, "群用途", contact.id == "orders" ? "代跑委托与交接" : "装备接龙与交易");
                    Text(page.Content, "NoticeHeading", "群公告", 17f, Ink, true);
                    Text(page.Content, "Notice", contact.id == "orders" ? "委托需点击接单后进入待取队列。按接单顺序在跑道领取手机，容量满时仍可接单。装备交易请前往临江大学二手群。" : "接龙购买一次扣除商品价与 5% 服务费。购买结果以游戏内交易处理为准，代跑委托请前往接单群。", 14f, Ink);
                }
                Button conversation = TextButton(page.Content, "Conversation", "进入会话", Green, Color.white, 48f);
                Navigate(conversation, contact.id);
            }
        }

        private static void ConfigurePortraitPreview()
        {
            Type type = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView");
            EditorWindow window = EditorWindow.GetWindow(type);
            System.Reflection.MethodInfo configure = type.GetMethod("SetCustomResolution", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
            configure.Invoke(window, new object[] { new Vector2(375f, 812f), "Phone 375 × 812" });
            window.Repaint();
        }

        private static void BuildPreviewScene(Scene scene)
        {
            BuildPhonePreview(scene);
        }

        private static Screen Page(string id, string title, string app, Color color, string subtitle = "", string headerAction = "", int padding = 16, float top = 0f, float bottom = 0f)
        {
            RectTransform root = Node(_pagesRoot, "Page_" + id);
            Fill(root);
            FillImage(root, color);
            RectTransform scrollRoot = Node(root, "ScrollView");
            Inset(scrollRoot, 0f, top, 0f, bottom);
            ScrollRect scroll = scrollRoot.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 26f;
            RectTransform viewport = Node(scrollRoot, "Viewport");
            Fill(viewport);
            Image hitArea = FillImage(viewport, Color.clear);
            hitArea.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();
            RectTransform content = Vertical(viewport, "Content", 12f, padding);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;
            ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = content;
            Pages.Add(new PhonePanel.Page { Id = id, Title = title, Subtitle = subtitle, App = app, HeaderAction = headerAction, PrefabKey = PhonePageBuilder.PagePath + "/Page_" + id + ".prefab" });
            return new Screen { Root = root, Content = content };
        }

        private static void BindCollections()
        {
            SerializedProperty pages = _serialized.FindProperty("_pages");
            pages.arraySize = Pages.Count;
            for(int i = 0; i < Pages.Count; i++)
            {
                SerializedProperty item = pages.GetArrayElementAtIndex(i);
                PhonePanel.Page page = Pages[i];
                item.FindPropertyRelative("Id").stringValue = page.Id;
                item.FindPropertyRelative("Title").stringValue = page.Title;
                item.FindPropertyRelative("Subtitle").stringValue = page.Subtitle;
                item.FindPropertyRelative("App").stringValue = page.App;
                item.FindPropertyRelative("HeaderAction").stringValue = page.HeaderAction;
            }
            SetObjects("_banners", Banners.Cast<UnityEngine.Object>().ToArray());
            SetObjects("_bannerDots", BannerDots.Cast<UnityEngine.Object>().ToArray());
            SetObjects("_recordFilterBackgrounds", RecordFilters.Cast<UnityEngine.Object>().ToArray());
            SetObjects("_recordFilterLabels", RecordFilterLabels.Cast<UnityEngine.Object>().ToArray());
            SetObjects("_orderTabBackgrounds", OrderTabs.Cast<UnityEngine.Object>().ToArray());
            SetObjects("_orderTabLabels", OrderTabLabels.Cast<UnityEngine.Object>().ToArray());
            SerializedProperty records = _serialized.FindProperty("_recordRows");
            records.arraySize = RecordRows.Count;
            for(int i = 0; i < RecordRows.Count; i++)
            {
                records.GetArrayElementAtIndex(i).FindPropertyRelative("Status").stringValue = RecordRows[i].Status;
                records.GetArrayElementAtIndex(i).FindPropertyRelative("View").objectReferenceValue = RecordRows[i].View;
            }
            SerializedProperty replies = _serialized.FindProperty("_replyPanels");
            replies.arraySize = ReplyPanels.Count;
            for(int i = 0; i < ReplyPanels.Count; i++)
            {
                replies.GetArrayElementAtIndex(i).FindPropertyRelative("Id").stringValue = ReplyPanels[i].Id;
                replies.GetArrayElementAtIndex(i).FindPropertyRelative("View").objectReferenceValue = ReplyPanels[i].View;
            }
        }

        private static void ConfigureArtwork()
        {
            foreach(string file in Directory.GetFiles(ArtPath, "*.png", SearchOption.AllDirectories))
            {
                string path = file.Replace('\\', '/');
                TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
            }
        }

        private static TMP_FontAsset CreateFont(string weight)
        {
            Font source = AssetDatabase.LoadAssetAtPath<Font>(FontPath + "/NotoSansCJKsc-" + weight + ".otf");
            TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(source, 64, 8, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
            asset.name = "Campus Sans " + weight;
            AssetDatabase.CreateAsset(asset, FontPath + "/CampusSans-" + weight + ".asset");
            asset.material.name = asset.name + " Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            AssetDatabase.AddObjectToAsset(asset.atlasTexture, asset);
            return asset;
        }

        private static Sprite CreateRoundSprite()
        {
            Texture2D texture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            texture.name = "Round12";
            for(int y = 0; y < 64; y++)
                for(int x = 0; x < 64; x++)
                {
                    Vector2 delta = new Vector2(Mathf.Abs(x + 0.5f - 32f) - 20f, Mathf.Abs(y + 0.5f - 32f) - 20f);
                    float distance = new Vector2(Mathf.Max(delta.x, 0f), Mathf.Max(delta.y, 0f)).magnitude + Mathf.Min(Mathf.Max(delta.x, delta.y), 0f) - 12f;
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - distance)));
                }
            texture.Apply();
            AssetDatabase.CreateAsset(texture, RootPath + "/Shapes/Round12.asset");
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, 64f, 64f), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(16f, 16f, 16f, 16f));
            sprite.name = "Round12";
            AssetDatabase.AddObjectToAsset(sprite, texture);
            return sprite;
        }

        private static Sprite CreateFadeSprite()
        {
            Texture2D texture = new Texture2D(128, 1, TextureFormat.RGBA32, false);
            texture.name = "PosterLeftFade";
            texture.wrapMode = TextureWrapMode.Clamp;
            for(int x = 0; x < 128; x++)
            {
                float alpha = 0.88f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.92f, x / 127f)));
                texture.SetPixel(x, 0, new Color(0.98f, 0.99f, 0.97f, alpha));
            }
            texture.Apply();
            AssetDatabase.CreateAsset(texture, RootPath + "/Shapes/PosterLeftFade.asset");
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, 128f, 1f), new Vector2(0.5f, 0.5f));
            sprite.name = "PosterLeftFade";
            AssetDatabase.AddObjectToAsset(sprite, texture);
            return sprite;
        }

        private static RectTransform Node(Transform parent, string name)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform));
            RectTransform rect = (RectTransform)gameObject.transform;
            rect.SetParent(parent, false);
            rect.localScale = Vector3.one;
            return rect;
        }

        private static RectTransform Vertical(Transform parent, string name, float spacing, int padding = 0)
        {
            RectTransform root = Node(parent, name);
            VerticalLayoutGroup layout = root.gameObject.AddComponent<VerticalLayoutGroup>();
            SetVertical(layout, spacing, padding);
            return root;
        }

        private static void SetVertical(VerticalLayoutGroup layout, float spacing, int padding)
        {
            layout.spacing = spacing;
            layout.padding = new RectOffset(padding, padding, padding, padding);
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
        }

        private static RectTransform Row(Transform parent, string name, float spacing, float height)
        {
            RectTransform root = Node(parent, name);
            HorizontalLayoutGroup layout = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            if(height > 0f) Height(root, height);
            return root;
        }

        private static RectTransform Card(Transform parent, string name, float spacing)
        {
            RectTransform root = Rounded(parent, name, Color.white, 12f, true);
            VerticalLayoutGroup layout = root.gameObject.AddComponent<VerticalLayoutGroup>();
            SetVertical(layout, spacing, 14);
            return root;
        }

        private static RectTransform Rounded(Transform parent, string name, Color color, float radius, bool border = false)
        {
            RectTransform root = Node(parent, name);
            Image image = FillImage(root, color);
            image.sprite = _round;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 12f / radius;
            if(border)
            {
                Outline outline = root.gameObject.AddComponent<Outline>();
                outline.effectColor = Line;
                outline.effectDistance = new Vector2(0.5f, -0.5f);
            }
            return root;
        }

        private static Image FillImage(RectTransform root, Color color)
        {
            Image image = root.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static TextMeshProUGUI Text(Transform parent, string name, string value, float size, Color color, bool bold = false)
        {
            RectTransform root = Node(parent, name);
            TextMeshProUGUI text = root.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = bold ? _bold : _regular;
            text.fontSize = size;
            text.text = value;
            text.color = color;
            text.raycastTarget = false;
            text.enableWordWrapping = true;
            text.richText = false;
            text.alignment = TextAlignmentOptions.TopLeft;
            text.lineSpacing = 1f;
            LayoutElement element = root.gameObject.AddComponent<LayoutElement>();
            element.minHeight = size * 1.45f;
            element.flexibleWidth = 1f;
            Texts.Add(text);
            return text;
        }

        private static TMP_Text LabelAt(Transform parent, string name, string value, float size, float x, float y, float width, float height, Color color, bool bold = false)
        {
            TextMeshProUGUI text = Text(parent, name, value, size, color, bold);
            At(text.rectTransform, x, y, width, height);
            text.alignment = TextAlignmentOptions.MidlineLeft;
            return text;
        }

        private static Button PlainButton(Transform parent, string name, Color color)
        {
            RectTransform root = Rounded(parent, name, color, 8f);
            Button button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = root.GetComponent<Image>();
            button.targetGraphic.raycastTarget = true;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.96f, 0.98f, 0.96f);
            colors.pressedColor = new Color(0.84f, 0.90f, 0.85f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.1f;
            button.colors = colors;
            return button;
        }

        private static Button TextButton(Transform parent, string name, string caption, Color background, Color foreground, float height, float size = 13f)
        {
            Button button = PlainButton(parent, name, background);
            RectTransform root = (RectTransform)button.transform;
            Height(root, height);
            Flexible(root);
            TMP_Text text = Text(root, "Caption", caption, size, foreground, true);
            Inset(text.rectTransform, 8f, 3f, 8f, 3f);
            text.alignment = TextAlignmentOptions.Center;
            return button;
        }

        private static Button IconButton(Transform parent, string name, string icon, UnityAction action)
        {
            Button button = PlainButton(parent, name, Color.white);
            IconAt((RectTransform)button.transform, icon, 10f, 10f, 24f, Ink);
            Click(button, action);
            return button;
        }

        private static Image Icon(Transform parent, string name, Color color, float size)
        {
            RectTransform root = Node(parent, "Icon_" + name);
            Width(root, size);
            Height(root, size);
            Image graphic = root.gameObject.AddComponent<Image>();
            graphic.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath + "/Icons/" + name + ".png");
            graphic.color = color;
            graphic.preserveAspect = true;
            graphic.raycastTarget = false;
            return graphic;
        }

        private static Image IconAt(RectTransform parent, string name, float x, float y, float size, Color color)
        {
            Image icon = Icon(parent, name, color, size);
            At(icon.rectTransform, x, y, size, size);
            return icon;
        }

        private static Image Picture(Transform parent, string name)
        {
            RectTransform root = Node(parent, name);
            Image image = FillImage(root, Color.white);
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath + "/" + name + ".png");
            image.preserveAspect = true;
            return image;
        }

        private static Image Cover(RectTransform parent, string name)
        {
            Mask mask = parent.gameObject.GetComponent<Mask>();
            if(mask == null)
            {
                mask = parent.gameObject.AddComponent<Mask>();
                mask.showMaskGraphic = false;
            }
            RectTransform crop = Node(parent, "PhotoCrop");
            Fill(crop);
            Image image = Picture(crop, name);
            Fill(image.rectTransform);
            image.preserveAspect = false;
            AspectRatioFitter ratio = image.gameObject.AddComponent<AspectRatioFitter>();
            ratio.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            ratio.aspectRatio = image.sprite.rect.width / image.sprite.rect.height;
            return image;
        }

        private static void Fade(RectTransform parent)
        {
            RectTransform root = Node(parent, "TextContrastFade");
            Fill(root);
            Image image = FillImage(root, Color.white);
            image.sprite = _fade;
        }

        private static void Avatar(Transform parent, string id, float size)
        {
            Image image = Picture(parent, "avatar-" + id);
            Width(image.rectTransform, size);
            Height(image.rectTransform, size);
        }

        private static void AvatarAt(RectTransform parent, string id, float x, float y, float size)
        {
            Image image = Picture(parent, "avatar-" + id);
            At(image.rectTransform, x, y, size, size);
        }

        private static void Tag(Transform parent, string caption, Color color)
        {
            RectTransform root = Rounded(parent, "Tag", Pale, 5f);
            Height(root, 25f);
            TMP_Text text = Text(root, "Caption", caption, 10f, color, true);
            Inset(text.rectTransform, 8f, 2f, 8f, 2f);
            text.alignment = TextAlignmentOptions.MidlineLeft;
        }

        private static void TagAt(RectTransform parent, string caption, float x, float y, Color background, Color foreground)
        {
            RectTransform root = Rounded(parent, "Tag", background, 4f);
            float width = caption.Length * 10f + 12f;
            At(root, x, y, width, 20f);
            TMP_Text text = LabelAt(root, "Caption", caption, 9f, 0f, 0f, width, 20f, foreground);
            text.alignment = TextAlignmentOptions.Center;
        }

        private static void Progress(RectTransform parent, string name, float x, float y, float width, float height, float value)
        {
            RectTransform track = Rounded(parent, name, Pale, height * 0.5f);
            At(track, x, y, width, height);
            RectTransform fill = Rounded(track, "Fill", Green, height * 0.5f);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(value, 1f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
        }

        private static void Metric(RectTransform parent, string value, string caption)
        {
            RectTransform group = Vertical(parent, caption, 3f);
            Flexible(group);
            TMP_Text number = Text(group, "Value", value, 26f, Green, true);
            number.alignment = TextAlignmentOptions.Center;
            TMP_Text label = Text(group, "Caption", caption, 11f, Muted);
            label.alignment = TextAlignmentOptions.Center;
        }

        private static TMP_Text KeyValue(RectTransform parent, string key, string value)
        {
            RectTransform row = Row(parent, key, 12f, 32f);
            TMP_Text name = Text(row, "Key", key, 11f, Muted);
            Width(name.rectTransform, 90f);
            TMP_Text content = Text(row, "Value", value, 12f, Ink, true);
            content.alignment = TextAlignmentOptions.MidlineRight;
            return content;
        }

        private static void SectionHeading(RectTransform parent, string title, string action, string page)
        {
            RectTransform row = Row(parent, "SectionHeading", 8f, 48f);
            Text(row, "Title", title, 16f, Ink, true);
            Button button = TextButton(row, "More", action + "  ›", Color.white, Muted, 48f, 11f);
            Width((RectTransform)button.transform, 58f);
            Navigate(button, page);
        }

        private static void Navigate(Button button, string target)
        {
            button.targetGraphic = button.GetComponent<Graphic>();
            button.targetGraphic.raycastTarget = true;
            StringClick(button, _panel.ShowPage, target);
        }

        private static void Click(Button button, UnityAction action)
        {
            UnityEventTools.AddPersistentListener(button.onClick, action);
        }

        private static void StringClick(Button button, UnityAction<string> action, string argument)
        {
            UnityEventTools.AddStringPersistentListener(button.onClick, action, argument);
        }

        private static void SetObject(string name, UnityEngine.Object value)
        {
            _serialized.FindProperty(name).objectReferenceValue = value;
        }

        private static void SetObjects(string name, UnityEngine.Object[] values)
        {
            SerializedProperty property = _serialized.FindProperty(name);
            property.arraySize = values.Length;
            for(int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        private static void Fill(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void Inset(RectTransform rect, float left, float top, float right, float bottom)
        {
            Fill(rect);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        private static void At(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void RightAt(RectTransform rect, float right, float top, float width, float height)
        {
            At(rect, 0f, top, width, height);
            rect.anchorMin = rect.anchorMax = Vector2.one;
            rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-right, -top);
        }

        private static void Top(RectTransform rect, float height, float offset = 0f)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(0f, height);
            rect.anchoredPosition = new Vector2(0f, -offset);
        }

        private static void Bottom(RectTransform rect, float height, float offset = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.sizeDelta = new Vector2(0f, height);
            rect.anchoredPosition = new Vector2(0f, offset);
        }

        private static void Height(RectTransform rect, float value)
        {
            LayoutElement element = rect.GetComponent<LayoutElement>();
            if(element == null) element = rect.gameObject.AddComponent<LayoutElement>();
            element.minHeight = value;
            element.preferredHeight = value;
            element.flexibleHeight = 0f;
        }

        private static void Width(RectTransform rect, float value)
        {
            LayoutElement element = rect.GetComponent<LayoutElement>();
            if(element == null) element = rect.gameObject.AddComponent<LayoutElement>();
            element.minWidth = value;
            element.preferredWidth = value;
            element.flexibleWidth = 0f;
        }

        private static void Flexible(RectTransform rect)
        {
            LayoutElement element = rect.GetComponent<LayoutElement>();
            if(element == null) element = rect.gameObject.AddComponent<LayoutElement>();
            element.flexibleWidth = 1f;
        }

        private static string ArtworkName(string image)
        {
            return Path.GetFileNameWithoutExtension(image);
        }

        private static string RecordStatus(Record record)
        {
            return record.status == "valid" ? "有效" : record.status == "invalid" ? "无效" : "当日重复";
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
        }

        [Serializable] private sealed class Data
        {
            public Semester semester;
            public Service[] services;
            public Article[] articles;
            public Contact[] contacts;
            public Product[] products;
            public Order[] orders;
            public Record[] records;
            public Notice[] notices;
            public Ledger[] ledger;
            public Thread[] threads;
            public ReplySet[] replies;
        }
        [Serializable] private sealed class Semester { public string title; public int target; }
        [Serializable] private sealed class Service { public string name; public string icon; public string bg; public string action; public string id; }
        [Serializable] private sealed class Article { public string id; public string category; public string title; public string image; public string author; public string date; public string summary; public Detail[] details; public Section[] sections; public string footer; }
        [Serializable] private sealed class Detail { public string label; public string value; }
        [Serializable] private sealed class Section { public string title; public string text; }
        [Serializable] private sealed class Contact { public string id; public string name; public string subtitle; public string identity; public string time; public string preview; }
        [Serializable] private sealed class Product { public string id; public string slot; public string name; public string effect; public float price; public string art; public string note; }
        [Serializable] private sealed class Order { public string id; public string name; public string person; public string group; public float rate; public string status; public string note; }
        [Serializable] private sealed class Record { public string id; public string date; public string time; public string distance; public string duration; public string pace; public string status; public string reason; }
        [Serializable] private sealed class Notice { public string id; public string title; public string date; public string type; public string[] body; }
        [Serializable] private sealed class Ledger { public string title; public string meta; public float amount; public string type; public string time; }
        [Serializable] private sealed class Thread { public string id; public Message[] messages; }
        [Serializable] private sealed class Message { public string person; public string name; public string text; public bool self; }
        [Serializable] private sealed class ReplySet { public string id; public string[] phrases; }
    }
}
