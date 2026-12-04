using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public sealed class CampusPhone : MonoBehaviour
{
    private const string Hidden = "is-hidden";
    private static readonly string[] Weekdays = { "星期日", "星期一", "星期二", "星期三", "星期四", "星期五", "星期六" };

    [SerializeField] private UIDocument _document;

    private readonly List<(Button Button, Action Click)> _bindings = new List<(Button, Action)>(5);
    private VisualElement _desktop;
    private VisualElement _app;
    private VisualElement _page;
    private Label _title;
    private Label _time;
    private Label _date;
    private ScrollView _content;
    private CampusRunApp _runApp;
    private IVisualElementScheduledItem _clock;
    private DateTime _displayed;

    private void OnEnable()
    {
        VisualElement root = _document.rootVisualElement;
        _desktop = root.Q("desktop");
        _app = root.Q("app");
        _title = root.Q<Label>("app-title");
        _time = root.Q<Label>("time");
        _date = root.Q<Label>("date");
        _content = root.Q<ScrollView>("app-content");

        _runApp = new CampusRunApp(root.Q("campus-run"), ShowDesktop);
        Bind(root.Q<Button>("open-run"), OpenRun);
        BindApp(root, "chat", "群聊");
        BindApp(root, "profile", "个人信息管理");
        BindApp(root, "news", "校园新闻");
        Bind(root.Q<Button>("back-home"), ShowDesktop);

        _displayed = default;
        _clock = _desktop.schedule.Execute(RefreshClock).Every(1000);
        ShowDesktop();
    }

    private void OnDisable()
    {
        _clock.Pause();
        _runApp.Dispose();
        foreach(var binding in _bindings)
            binding.Button.clicked -= binding.Click;
        _bindings.Clear();
    }

    private void BindApp(VisualElement root, string id, string title)
    {
        VisualElement page = root.Q(id + "-page");
        Bind(root.Q<Button>("open-" + id), () => Open(page, title));
    }

    private void Bind(Button button, Action click)
    {
        button.clicked += click;
        _bindings.Add((button, click));
    }

    private void Open(VisualElement page, string title)
    {
        _desktop.AddToClassList(Hidden);
        _app.RemoveFromClassList(Hidden);
        _title.text = title;
        _page = page;
        _page.RemoveFromClassList(Hidden);
        _content.scrollOffset = Vector2.zero;
        _clock.Pause();
    }

    private void OpenRun()
    {
        _desktop.AddToClassList(Hidden);
        _runApp.Open();
        _clock.Pause();
    }

    private void ShowDesktop()
    {
        _page?.AddToClassList(Hidden);
        _page = null;
        _app.AddToClassList(Hidden);
        _runApp.Close();
        _desktop.RemoveFromClassList(Hidden);
        RefreshClock();
        _clock.Resume();
    }

    private void RefreshClock()
    {
        DateTime now = DateTime.Now;
        if(now.Hour != _displayed.Hour || now.Minute != _displayed.Minute || _displayed == default)
            _time.text = now.ToString("HH:mm", CultureInfo.InvariantCulture);
        if(now.Date != _displayed.Date)
            _date.text = now.ToString("M月d日", CultureInfo.InvariantCulture) + "  " + Weekdays[(int)now.DayOfWeek];
        _displayed = now;
    }
}
