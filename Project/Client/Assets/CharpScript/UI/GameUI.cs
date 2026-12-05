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
    [SerializeField] private GameObject _topBar;
    [SerializeField] private GameObject _startOverlay;
    [SerializeField] private Button _startButton;

    private GameState _state;
    private Tween _startBreath;

    internal event Action ThrowRequested;
    internal event Action StartRequested;

    private void Awake()
    {
        _throwButton.onClick.AddListener(OnThrowButtonClicked);
        _startButton.onClick.AddListener(OnStartButtonClicked);
    }

    private void OnEnable()
    {
        _state = GameState.Instance;
        _state.MetersChanged += OnMetersChanged;
        _state.ThrowCountChanged += OnThrowCountChanged;
        _state.HealthChanged += OnHealthChanged;
        OnMetersChanged(_state.Meters);
        OnThrowCountChanged(_state.ThrowCount);
        OnHealthChanged(_state.Health);
        _startOverlay.SetActive(true);
        _topBar.SetActive(false);
        _throwButton.gameObject.SetActive(false);
        SetThrowAvailable(false);
        _startButton.transform.localScale = Vector3.one;
        _startBreath?.Kill();
        _startBreath = _startButton.transform.DOScale(1.07f, 0.85f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo);
    }

    private void OnDisable()
    {
        _startBreath?.Kill();
        _startBreath = null;
        _startButton.transform.localScale = Vector3.one;
        _state.MetersChanged -= OnMetersChanged;
        _state.ThrowCountChanged -= OnThrowCountChanged;
        _state.HealthChanged -= OnHealthChanged;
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
        _startOverlay.SetActive(false);
        _topBar.SetActive(true);
        _throwButton.gameObject.SetActive(true);
        StartRequested?.Invoke();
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
