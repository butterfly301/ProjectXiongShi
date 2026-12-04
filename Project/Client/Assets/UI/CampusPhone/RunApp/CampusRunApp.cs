using System;
using System.Collections.Generic;
using CampusPhoneUI;
using UnityEngine;
using UnityEngine.UIElements;

internal sealed class CampusRunApp : IDisposable
{
    private enum Screen { Home, Records, Notices, Detail, Ready, Running, Result }
    private enum Filter { All, Valid, Invalid }

    private const string Hidden = "is-hidden";
    private const string Selected = "run-selected";
    private static readonly string[] TabTitles = { "青跑", "跑步记录", "消息" };
    private static readonly (string Date, string Distance, string Time, string Pace, bool Valid)[] Records =
    {
        ("11月09日", "2.41", "16:12", "6′43″", true),
        ("11月07日", "1.28", "08:45", "6′50″", false),
        ("11月05日", "2.16", "15:33", "7′12″", true)
    };

    private readonly VisualElement _root;
    private readonly VisualElement _tabs;
    private readonly VisualElement _recordList;
    private readonly VisualElement _noticeList;
    private readonly ScrollView _scroll;
    private readonly Button _back;
    private readonly Label _title;
    private readonly Label _detailKicker;
    private readonly Label _detailTitle;
    private readonly Label _detailBody;
    private readonly Label _homeRequirement;
    private readonly Label _readyMode;
    private readonly Label _readyRequirement;
    private readonly Label _runPoints;
    private readonly Label _resultStatus;
    private readonly Label _resultNote;
    private readonly Button _pause;
    private readonly Button _finish;
    private readonly Action _close;
    private readonly VisualElement[] _pages;
    private readonly Button[] _tabButtons;
    private readonly Button[] _filterButtons;
    private readonly Button[] _modeButtons;
    private readonly CampusRunMap[] _maps;
    private readonly (Button Button, bool Valid)[] _recordRows;
    private readonly List<(Button Button, Action Click)> _bindings = new List<(Button, Action)>();
    private Screen _screen;
    private Screen _tab;
    private bool _paused;

    public CampusRunApp(VisualElement root, Action close)
    {
        _root = root;
        _close = close;
        _tabs = root.Q("run-tabs");
        _scroll = root.Q<ScrollView>("run-scroll");
        _back = root.Q<Button>("run-back");
        _title = root.Q<Label>("run-title");
        _detailKicker = root.Q<Label>("run-detail-kicker");
        _detailTitle = root.Q<Label>("run-detail-title");
        _detailBody = root.Q<Label>("run-detail-body");
        _homeRequirement = root.Q<Label>("run-home-requirement");
        _readyMode = root.Q<Label>("run-ready-mode");
        _readyRequirement = root.Q<Label>("run-ready-requirement");
        _runPoints = root.Q<Label>("run-run-points");
        _resultStatus = root.Q<Label>("run-result-status");
        _resultNote = root.Q<Label>("run-result-note");
        _pause = root.Q<Button>("run-demo-pause");
        _finish = root.Q<Button>("run-demo-finish");
        _recordList = root.Q("run-record-list");
        _noticeList = root.Q("run-notice-list");
        _pages = new[] { root.Q("run-home"), root.Q("run-records"), root.Q("run-notices"), root.Q("run-detail"), root.Q("run-ready"), root.Q("run-running"), root.Q("run-result") };
        _tabButtons = new[] { root.Q<Button>("run-tab-home"), root.Q<Button>("run-tab-records"), root.Q<Button>("run-tab-notices") };
        _filterButtons = new[] { root.Q<Button>("run-filter-all"), root.Q<Button>("run-filter-valid"), root.Q<Button>("run-filter-invalid") };
        _modeButtons = new[] { root.Q<Button>("run-mode-score"), root.Q<Button>("run-mode-free") };
        _maps = new[] { root.Q<CampusRunMap>("run-map-home"), root.Q<CampusRunMap>("run-map-ready"), root.Q<CampusRunMap>("run-map-running"), root.Q<CampusRunMap>("run-map-result") };
        _recordRows = new (Button, bool)[Records.Length];
        var recent = Records[0];
        root.Q<Label>("run-recent-value").text = recent.Date + " · " + recent.Distance + " 公里";
        SetDemoMetrics(root, "running");
        SetDemoMetrics(root, "result");
        _root.RegisterCallback<GeometryChangedEvent>(ApplyViewport);

        Bind(_back, Back);
        Bind(_tabButtons[0], () => ShowTab(Screen.Home));
        Bind(_tabButtons[1], () => ShowTab(Screen.Records));
        Bind(_tabButtons[2], () => ShowTab(Screen.Notices));
        Bind(_filterButtons[0], () => FilterRecords(Filter.All));
        Bind(_filterButtons[1], () => FilterRecords(Filter.Valid));
        Bind(_filterButtons[2], () => FilterRecords(Filter.Invalid));
        Bind(_modeButtons[0], () => SetMode(true));
        Bind(_modeButtons[1], () => SetMode(false));
        Bind(root.Q<Button>("run-open-ready"), () => Show(Screen.Ready, "跑前准备"));
        Bind(root.Q<Button>("run-open-recent"), OpenRecentRecords);
        Bind(root.Q<Button>("run-demo-start"), StartRun);
        Bind(_pause, () => SetPaused(!_paused));
        Bind(_finish, () => Show(Screen.Result, "跑步详情"));
        Bind(root.Q<Button>("run-demo-home"), () => ShowTab(Screen.Home));
        Bind(root.Q<Button>("run-open-rules"), () => ShowDetail("校园跑指南", "有效跑步规则",
            "里程要求\n单次至少完成 2.00 公里。\n\n开放时段\n每天 06:00—22:00。\n\n有效配速\n每公里 5′00″ 至 10′00″。\n\n点位要求\n依次通过图上的三个点位。\n\n计次方式\n每天最多计入一次有效成绩。"));
        Bind(root.Q<Button>("run-open-venue"), () => ShowDetail("校园跑指南", "校田径场",
            "计分路线\n从校区西门附近的 1 号点出发，沿校园道路依次通过 2 号和 3 号点。\n\n开放时段\n每天 06:00—22:00。\n\n现场提醒\n请留意现场围栏和临时活动安排。"));

        BuildRecords();
        AddNotice("校田径场延时开放", "11月08日 · 场地公告", "本周起，校田径场夜间开放至 22:00。请从西门进场，并留意现场照明与关闭时间。");
        AddNotice("秋季学期计次提醒", "11月01日 · 学期通知", "本学期目标为 30 次有效跑步。每天最多计一次，点开跑步记录可查看每次的计次结果。");
        AddNotice("配速建议", "10月29日 · 运动提示", "检测到您的配速过于稳定。青跑建议您欣赏沿途风景。");
    }

    public void Open()
    {
        _root.RemoveFromClassList(Hidden);
        SetMode(true);
        FilterRecords(Filter.All);
        ShowTab(Screen.Home);
    }

    public void Close()
    {
        _root.AddToClassList(Hidden);
    }

    public void Dispose()
    {
        Close();
        _root.UnregisterCallback<GeometryChangedEvent>(ApplyViewport);
        foreach(var binding in _bindings)
            binding.Button.clicked -= binding.Click;

        _pages[(int)_screen].AddToClassList(Hidden);
        _recordList.Clear();
        _noticeList.Clear();
    }

    private void BuildRecords()
    {
        for(int i = 0; i < Records.Length; i++)
        {
            var record = Records[i];
            string status = record.Valid ? "有效" : "未计次";
            string reason = record.Valid ? "已计入本学期成绩。" : "本次里程不足 2.00 公里。";
            Button button = AddRow(_recordList, record.Distance + " 公里", record.Date + " · " + record.Time, status,
                () => ShowDetail(record.Date + " · 跑步记录", record.Distance + " 公里",
                    $"耗时  {record.Time}\n平均配速  {record.Pace} / 公里\n场地  校田径场\n\n{status}\n{reason}"));
            button.name = "run-record-" + i;
            button.EnableInClassList("run-item-invalid", !record.Valid);
            _recordRows[i] = (button, record.Valid);
        }
    }

    private void AddNotice(string title, string subtitle, string body)
    {
        AddRow(_noticeList, title, subtitle, "›", () => ShowDetail(subtitle, title, body));
    }

    private Button AddRow(VisualElement list, string title, string subtitle, string status, Action click)
    {
        Button button = new Button();
        button.AddToClassList("run-button");
        button.AddToClassList("run-item");
        VisualElement copy = new VisualElement { pickingMode = PickingMode.Ignore };
        copy.AddToClassList("run-item-copy");
        AddLabel(copy, title, "run-item-title");
        AddLabel(copy, subtitle, "run-copy");
        button.Add(copy);
        AddLabel(button, status, "run-tag");
        list.Add(button);
        Bind(button, click);
        return button;
    }

    private static void AddLabel(VisualElement parent, string value, string style)
    {
        Label label = new Label(value) { pickingMode = PickingMode.Ignore };
        label.AddToClassList(style);
        parent.Add(label);
    }

    private void Bind(Button button, Action click)
    {
        button.clicked += click;
        _bindings.Add((button, click));
    }

    private void ApplyViewport(GeometryChangedEvent change)
    {
        _root.EnableInClassList("run-compact", change.newRect.height < 720f);
    }

    private void SetMode(bool scoring)
    {
        _modeButtons[0].EnableInClassList(Selected, scoring);
        _modeButtons[1].EnableInClassList(Selected, !scoring);
        foreach(CampusRunMap map in _maps)
            map.SetScoring(scoring);

        _homeRequirement.text = scoring ? "最低 2.00 公里 · 06:00—22:00" : "自由记录里程与配速";
        _readyMode.text = scoring ? "计分跑" : "自由跑";
        _readyRequirement.text = scoring ? "目标 2.00 公里 · 依次通过 3 个点位" : "按自己的节奏跑，记录里程与配速。";
        _runPoints.text = scoring ? "已通过 1 / 3 个点位" : "自由跑";
        _resultStatus.text = scoring ? "未达标" : "自由跑";
        _resultStatus.EnableInClassList("run-tag-warning", scoring);
        _resultNote.text = scoring ? "里程不足 2.00 公里 · 点位 1 / 3 · 演示成绩" : "自由跑仅记录运动数据 · 演示成绩";
    }

    private static void SetDemoMetrics(VisualElement root, string page)
    {
        root.Q<Label>("run-" + page + "-distance").text = "1.26";
        root.Q<Label>("run-" + page + "-time").text = "08:28";
        root.Q<Label>("run-" + page + "-pace").text = "6′43″";
    }

    private void StartRun()
    {
        Show(Screen.Running, "跑步中");
        SetPaused(false);
    }

    private void SetPaused(bool paused)
    {
        _paused = paused;
        _title.text = paused ? "已暂停" : "跑步中";
        _pause.text = paused ? "继续" : "暂停";
        _finish.EnableInClassList(Hidden, !paused);
    }

    private void FilterRecords(Filter filter)
    {
        for(int i = 0; i < _filterButtons.Length; i++)
            _filterButtons[i].EnableInClassList(Selected, i == (int)filter);
        foreach(var row in _recordRows)
            row.Button.EnableInClassList(Hidden, filter != Filter.All && row.Valid != (filter == Filter.Valid));
    }

    private void OpenRecentRecords()
    {
        FilterRecords(Filter.All);
        ShowTab(Screen.Records);
    }

    private void ShowTab(Screen tab)
    {
        _tab = tab;
        for(int i = 0; i < _tabButtons.Length; i++)
            _tabButtons[i].EnableInClassList(Selected, i == (int)tab);
        Show(tab, TabTitles[(int)tab]);
    }

    private void ShowDetail(string kicker, string title, string body)
    {
        _detailKicker.text = kicker;
        _detailTitle.text = title;
        _detailBody.text = body;
        Show(Screen.Detail, "详情");
    }

    private void Show(Screen screen, string title)
    {
        _pages[(int)_screen].AddToClassList(Hidden);
        _screen = screen;
        _pages[(int)screen].RemoveFromClassList(Hidden);
        bool tab = (int)screen < TabTitles.Length;
        _tabs.EnableInClassList(Hidden, !tab);
        _back.text = tab ? "‹ 桌面" : "‹ 返回";
        _title.text = title;
        _scroll.scrollOffset = Vector2.zero;
    }

    private void Back()
    {
        if((int)_screen < TabTitles.Length)
            _close();
        else if(_screen == Screen.Running)
            Show(Screen.Ready, "跑前准备");
        else
            ShowTab(_tab);
    }
}
