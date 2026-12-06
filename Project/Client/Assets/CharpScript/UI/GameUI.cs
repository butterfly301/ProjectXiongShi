using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameUI : MonoBehaviour
{
    private static readonly Color HeartFull = new Color(1f, 0.29f, 0.24f);
    private static readonly Color HeartLost = new Color(1f, 1f, 1f, 0.18f);
    private static readonly Color ThrowDimmed = new Color(0.42f, 0.42f, 0.42f, 1f);

    [SerializeField] private Image[] _hearts;
    [SerializeField] private TMP_Text _metersText;
    [SerializeField] private TMP_Text _throwCountText;
    [SerializeField] private Button _throwButton;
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
    [SerializeField] private AudioSource _bgmSource;
    [SerializeField] private AudioSource _footstepSource;
    [SerializeField] private AudioSource _sfxSource;
    [SerializeField] private AudioClip _screamClip;
    [SerializeField] private AudioClip _crashClip;
    [SerializeField] private AudioClip _hitClip;

    private GameState _state;
    private Tween _startBreath;
    private Image[] _throwGraphics;
    private Color[] _throwColors;
    private float _bgmVolume;
    private int _shownHealth;

    internal event Action ThrowRequested;
    internal event Action StartRequested;
    internal event Action RestartRequested;

    private void Awake()
    {
        _throwGraphics = _throwButton.GetComponentsInChildren<Image>(true);
        _throwColors = new Color[_throwGraphics.Length];
        for(int i = 0; i < _throwGraphics.Length; i++)
            _throwColors[i] = _throwGraphics[i].color;
        _bgmVolume = _bgmSource.volume;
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
        _bgmSource.volume = _bgmVolume;
        _bgmSource.Play();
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
        for(int i = 0; i < _throwGraphics.Length; i++)
        {
            Color color = _throwColors[i];
            _throwGraphics[i].color = available
                ? color
                : new Color(color.r * ThrowDimmed.r, color.g * ThrowDimmed.g, color.b * ThrowDimmed.b, color.a);
        }
    }

    internal void PlayThrowFeedback()
    {
        _sfxSource.PlayOneShot(_screamClip);
        _sfxSource.PlayOneShot(_crashClip);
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
        _footstepSource.Play();
        StartRequested?.Invoke();
    }

    private void OnRunEnded()
    {
        _resultBody.text = "兹授予 <b>雄狮哥</b> 同学：" + System.Environment.NewLine
            + "在福建师范大学操场校园跑整治行动中，累计奔跑 <color=#C81E1E><b>" + Mathf.FloorToInt(_state.Meters)
            + "</b></color> 米，果断清理违规自行车 <color=#C81E1E><b>" + _state.ThrowCount + "</b></color> 辆，特发此状，以资鼓励！";
        SetThrowVisible(false);
        _footstepSource.Stop();
        _bgmSource.DOFade(0f, 0.35f);
        _cheerSource.Play();
        _resultPanel.SetActive(true);
    }

    private void OnRetryButtonClicked()
    {
        _resultPanel.SetActive(false);
        _bgmSource.DOFade(_bgmVolume, 0.35f);
        _footstepSource.Play();
        RestartRequested?.Invoke();
    }

    private void OnThrowButtonClicked() => ThrowRequested?.Invoke();

    private void OnMetersChanged(float meters) => _metersText.text = $"{Mathf.FloorToInt(meters)} m";

    private void OnThrowCountChanged(int count) => _throwCountText.text = count.ToString();

    private void OnHealthChanged(int health)
    {
        for(int i = 0; i < _hearts.Length; i++)
            _hearts[i].color = i < health ? HeartFull : HeartLost;

        if(health < _shownHealth) _sfxSource.PlayOneShot(_hitClip);
        _shownHealth = health;
    }
}
