using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameUI : MonoBehaviour
{
    private static readonly Color HeartFull = new Color(1f, 0.29f, 0.24f);
    private static readonly Color HeartLost = new Color(1f, 1f, 1f, 0.18f);

    [SerializeField] private Image[] _hearts;
    [SerializeField] private TMP_Text _metersText;
    [SerializeField] private TMP_Text _throwCountText;
    [SerializeField] private Button _throwButton;
    [SerializeField] private CanvasGroup _throwButtonGroup;
    [SerializeField] private GameObject _throwShadow;
    [SerializeField] private GameObject _topBar;
    [SerializeField] private GameObject _startOverlay;
    [SerializeField] private GameObject _page1;
    [SerializeField] private GameObject _page2;
    [SerializeField] private Button _startButton;
    [SerializeField] private Button _page2Button;
    [SerializeField] private GameObject _resultPanel;
    [SerializeField] private TMP_Text _resultBody;
    [SerializeField] private Button _retryButton;
    [SerializeField] private AudioSource _cheerSource;

    private GameState _state;
    private Tween _startBreath;

    internal event Action ThrowRequested;
    internal event Action StartRequested;
    internal event Action RestartRequested;

    private void Awake()
    {
        _throwButton.onClick.AddListener(OnThrowButtonClicked);
        _startButton.onClick.AddListener(OnStartButtonClicked);
        _page2Button.onClick.AddListener(OnPage2Clicked);
        _retryButton.onClick.AddListener(OnRetryButtonClicked);
    }

    private void OnEnable()
    {
        _state = GameState.Instance;
        _state.MetersChanged += OnMetersChanged;
        _state.ThrowCountChanged += OnThrowCountChanged;
        _state.HealthChanged += OnHealthChanged;
        _state.RunEnded += OnRunEnded;
        OnMetersChanged(_state.Meters);
        OnThrowCountChanged(_state.ThrowCount);
        OnHealthChanged(_state.Health);
        _resultPanel.SetActive(false);
        _startOverlay.SetActive(true);
        _page1.SetActive(true);
        _page2.SetActive(false);
        _topBar.SetActive(false);
        SetThrowVisible(false);
        SetThrowAvailable(false);
        _startButton.transform.localScale = Vector3.one;
        _startBreath?.Kill();
        _startBreath = _startButton.transform.DOScale(1.07f, 0.85f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo);
    }

    private void OnDisable()
    {
        _state.MetersChanged -= OnMetersChanged;
        _state.ThrowCountChanged -= OnThrowCountChanged;
        _state.HealthChanged -= OnHealthChanged;
        _state.RunEnded -= OnRunEnded;
        _startBreath?.Kill();
        _startBreath = null;
        _startButton.transform.localScale = Vector3.one;
    }

    private void SetThrowVisible(bool visible)
    {
        _throwButton.gameObject.SetActive(visible);
        _throwShadow.SetActive(visible);
    }

    internal void SetThrowAvailable(bool available)
    {
        _throwButton.interactable = available;
        _throwButtonGroup.alpha = available ? 1f : 0.45f;
    }

    private void OnStartButtonClicked()
    {
        _startBreath?.Kill();
        _startBreath = null;
        _startButton.transform.localScale = Vector3.one;
        _page1.SetActive(false);
        _page2.SetActive(true);
    }

    private void OnPage2Clicked()
    {
        _startOverlay.SetActive(false);
        _topBar.SetActive(true);
        SetThrowVisible(true);
        StartRequested?.Invoke();
    }

    private void OnRunEnded()
    {
        _resultBody.text = "兹授予 <b>雄狮哥</b> 同学：" + System.Environment.NewLine
            + "在福建师范大学操场校园跑整治行动中，累计奔跑 <b>" + Mathf.FloorToInt(_state.Meters)
            + "</b> 米，果断清理违规自行车 <b>" + _state.ThrowCount + "</b> 辆，特发此状，以资鼓励！";
        SetThrowVisible(false);
        _cheerSource.Play();
        _resultPanel.SetActive(true);
    }

    private void OnRetryButtonClicked()
    {
        _resultPanel.SetActive(false);
        RestartRequested?.Invoke();
    }

    private void OnThrowButtonClicked() => ThrowRequested?.Invoke();

    private void OnMetersChanged(float meters) => _metersText.text = $"{Mathf.FloorToInt(meters)} m";

    private void OnThrowCountChanged(int count) => _throwCountText.text = count.ToString();

    private void OnHealthChanged(int health)
    {
        for(int i = 0; i < _hearts.Length; i++)
            _hearts[i].color = i < health ? HeartFull : HeartLost;
    }
}
