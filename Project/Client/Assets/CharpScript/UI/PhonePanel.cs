using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public sealed class PhonePanel : MonoBehaviour
{
    [Serializable]
    public sealed class Page
    {
        public string Id;
        public string Title;
        public string Subtitle;
        public string App;
        public string HeaderAction;
        public string PrefabKey;
    }

    [Serializable]
    public sealed class RecordRow
    {
        public string Status;
        public GameObject View;
    }

    [Serializable]
    public sealed class ReplyPanel
    {
        public string Id;
        public GameObject View;
    }

    [Serializable]
    public sealed class ActionEvent : UnityEvent<string> { }

    [SerializeField] private RectTransform _safeArea;
    [SerializeField] private RectTransform _header;
    [SerializeField] private RectTransform _heading;
    [SerializeField] private RectTransform _pagesRoot;
    [SerializeField] private Image _headerSurface;
    [SerializeField] private Image _statusSurface;
    [SerializeField] private Image _navSurface;
    [SerializeField] private Image _navDivider;
    [SerializeField] private GameObject _statusStrip;
    [SerializeField] private TMP_Text _title;
    [SerializeField] private TMP_Text _subtitle;
    [SerializeField] private Button _back;
    [SerializeField] private Button _headerAction;
    [SerializeField] private GameObject _noticeIcon;
    [SerializeField] private GameObject _moreIcon;
    [SerializeField] private Graphic[] _qingNav;
    [SerializeField] private Graphic[] _chatNav;
    [SerializeField] private GameObject _chatNavHighlight;
    [SerializeField] private Page[] _pages;
    [SerializeField] private GameObject[] _banners;
    [SerializeField] private Image[] _bannerDots;
    [SerializeField] private RecordRow[] _recordRows;
    [SerializeField] private Image[] _recordFilterBackgrounds;
    [SerializeField] private TMP_Text[] _recordFilterLabels;
    [SerializeField] private GameObject _newOrders;
    [SerializeField] private GameObject _queuedOrders;
    [SerializeField] private Image[] _orderTabBackgrounds;
    [SerializeField] private TMP_Text[] _orderTabLabels;
    [SerializeField] private ReplyPanel[] _replyPanels;
    [SerializeField] private UnityEvent _opened = new UnityEvent();
    [SerializeField] private UnityEvent _closed = new UnityEvent();
    [SerializeField] private ActionEvent _actionRequested = new ActionEvent();
    [SerializeField] private ActionEvent _pageChanged = new ActionEvent();

    private readonly List<string> _qingHistory = new List<string> { "home" };
    private readonly List<string> _chatHistory = new List<string> { "chats" };
    private readonly Dictionary<string, GameObject> _instances = new Dictionary<string, GameObject>();
    private readonly HashSet<string> _loading = new HashSet<string>();
    private string _app = "qing";

    private static readonly Color Green = new Color32(23, 131, 77, 255);
    private static readonly Color Muted = new Color32(99, 113, 104, 255);
    private static readonly Color PaleGreen = new Color32(232, 243, 236, 255);
    private static readonly Color NavMuted = new Color32(117, 128, 120, 255);

    public event Action<GameObject> PageLoaded;

    public ActionEvent ActionRequested => _actionRequested;
    public ActionEvent PageChanged => _pageChanged;
    public UnityEvent Opened => _opened;
    public UnityEvent Closed => _closed;

    private List<string> History => _app == "qing" ? _qingHistory : _chatHistory;
    private Page CurrentPage => _pages.Single(page => page.Id == History[History.Count - 1]);

    private void Start()
    {
        ApplySafeArea();
        EnsurePage(CurrentPage);
        ApplyPage();
    }

    public void Open()
    {
        gameObject.SetActive(true);
        ApplySafeArea();
        EnsurePage(CurrentPage);
        ApplyPage();
        _opened.Invoke();
    }

    public void Close()
    {
        _closed.Invoke();
        gameObject.SetActive(false);
    }

    public void ShowPage(string id)
    {
        Page next = _pages.Single(page => page.Id == id);
        _app = next.App;
        if(History[History.Count - 1] != id)
            History.Add(id);
        EnsurePage(next);
        ApplyPage();
    }

    public void Back()
    {
        if(History.Count == 1)
        {
            Close();
            return;
        }
        History.RemoveAt(History.Count - 1);
        EnsurePage(CurrentPage);
        ApplyPage();
    }

    public void SelectQing()
    {
        SelectApp("qing");
    }

    public void SelectChat()
    {
        SelectApp("chat");
    }

    public void HeaderAction()
    {
        ShowPage(CurrentPage.HeaderAction);
    }

    public void ShowBanner(string value)
    {
        int selected = int.Parse(value);
        for(int i = 0; i < _banners.Length; i++)
        {
            _banners[i].SetActive(i == selected);
            _bannerDots[i].color = i == selected ? Green : new Color32(176, 192, 181, 255);
        }
    }

    public void FilterRecords(string filter)
    {
        foreach(RecordRow row in _recordRows)
            row.View.SetActive(filter == "all" || (filter == "valid" ? row.Status == "valid" : row.Status != "valid"));

        int selected = filter == "all" ? 0 : filter == "valid" ? 1 : 2;
        ApplyTabs(_recordFilterBackgrounds, _recordFilterLabels, selected);
    }

    public void SelectOrderTab(string tab)
    {
        bool showNew = tab == "new";
        _newOrders.SetActive(showNew);
        _queuedOrders.SetActive(!showNew);
        ApplyTabs(_orderTabBackgrounds, _orderTabLabels, showNew ? 0 : 1);
    }

    public void ToggleReplies(string id)
    {
        GameObject view = _replyPanels.Single(panel => panel.Id == id).View;
        view.SetActive(!view.activeSelf);
    }

    public void ResetNavigation()
    {
        _qingHistory.RemoveRange(1, _qingHistory.Count - 1);
        _chatHistory.RemoveRange(1, _chatHistory.Count - 1);
        _app = "qing";
        foreach(GameObject view in _instances.Values) view.GetComponent<PhonePageView>().ResetScroll();
        ApplyPage();
    }

    public void HideReplies(string id)
    {
        _replyPanels.Single(panel => panel.Id == id).View.SetActive(false);
    }

    public void RequestAction(string action)
    {
        _actionRequested.Invoke(action);
    }

    public void ApplySafeArea()
    {
        Rect safe = Screen.safeArea;
        _safeArea.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
        _safeArea.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
        _safeArea.offsetMin = Vector2.zero;
        _safeArea.offsetMax = Vector2.zero;
    }

    private void SelectApp(string app)
    {
        bool reset = _app == app;
        _app = app;
        if(reset)
        {
            History.RemoveRange(1, History.Count - 1);
        }
        EnsurePage(CurrentPage);
        ApplyPage();
    }

    private void EnsurePage(Page page)
    {
        if(_instances.ContainsKey(page.Id) || _loading.Contains(page.Id)) return;
        LoadPage(page);
    }

    private async void LoadPage(Page page)
    {
        _loading.Add(page.Id);
        GameObject view = await ResMgr.Instance.LoadPrefabAsync(page.PrefabKey);
        _loading.Remove(page.Id);
        view.transform.SetParent(_pagesRoot, false);
        view.SetActive(false);
        _instances.Add(page.Id, view);
        PageLoaded?.Invoke(view);
        ApplyPage();
    }

    private void ApplyPage()
    {
        Page current = CurrentPage;
        foreach(KeyValuePair<string, GameObject> instance in _instances)
            instance.Value.SetActive(instance.Key == current.Id);

        bool qing = _app == "qing";
        bool home = current.Id == "home";
        _statusStrip.SetActive(true);
        Color paper = home ? (Color)new Color32(241, 246, 237, 255) : Color.white;
        _headerSurface.color = paper;
        _statusSurface.color = paper;
        _navSurface.color = home ? (Color)new Color32(252, 254, 249, 255) : Color.white;
        _navDivider.color = home ? new Color32(224, 231, 220, 255) : new Color32(232, 237, 232, 255);
        float statusHeight = ((RectTransform)_statusStrip.transform).rect.height;
        float headerHeight = home ? 44f : 59f;
        _header.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, headerHeight);
        _header.anchoredPosition = new Vector2(0f, -statusHeight);
        _pagesRoot.offsetMax = new Vector2(0f, -statusHeight - headerHeight);
        _title.text = current.Title;
        _title.fontSize = 18f;
        _title.color = home ? new Color32(37, 61, 49, 255) : new Color32(32, 41, 35, 255);
        float titleTop = current.Subtitle.Length > 0 ? 3f : (headerHeight - _title.rectTransform.rect.height) * 0.5f;
        _title.rectTransform.anchoredPosition = new Vector2(0f, -titleTop);
        _heading.offsetMin = new Vector2(home ? 24f : History.Count > 1 ? 65f : 12f, 0f);
        _heading.offsetMax = new Vector2(home ? -24f : current.Id == "market" ? -100f : -12f, 0f);
        _subtitle.text = current.Subtitle;
        _subtitle.gameObject.SetActive(current.Subtitle.Length > 0);
        ((RectTransform)_back.transform).anchoredPosition = new Vector2(home ? 4f : 12f, -(headerHeight - 44f) * 0.5f);
        _back.gameObject.SetActive(History.Count > 1);
        _chatNavHighlight.SetActive(!home && !qing);
        ApplyNavigation(_qingNav, qing);
        ApplyNavigation(_chatNav, !qing);
        Canvas.ForceUpdateCanvases();
        _pageChanged.Invoke(current.Id);
    }

    private static void ApplyNavigation(Graphic[] graphics, bool selected)
    {
        foreach(Graphic graphic in graphics)
        {
            if(graphic is TMP_Text label)
            {
                label.color = selected ? Green : NavMuted;
                label.fontStyle = selected ? FontStyles.Bold : FontStyles.Normal;
            }
            else
                graphic.color = new Color(0f, 0f, 0f, selected ? 1f : 0.62f);
        }
    }

    private static void ApplyTabs(Image[] backgrounds, TMP_Text[] labels, int selected)
    {
        for(int i = 0; i < backgrounds.Length; i++)
        {
            backgrounds[i].color = i == selected ? PaleGreen : Color.white;
            labels[i].color = i == selected ? Green : Muted;
        }
    }
}
