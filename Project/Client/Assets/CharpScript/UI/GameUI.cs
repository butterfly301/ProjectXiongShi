using System;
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

    private GameState _state;

    internal event Action ThrowRequested;

    private void Awake() => _throwButton.onClick.AddListener(OnThrowButtonClicked);

    private void OnEnable()
    {
        _state = GameState.Instance;
        _state.MetersChanged += OnMetersChanged;
        _state.ThrowCountChanged += OnThrowCountChanged;
        _state.HealthChanged += OnHealthChanged;
        OnMetersChanged(_state.Meters);
        OnThrowCountChanged(_state.ThrowCount);
        OnHealthChanged(_state.Health);
        SetThrowAvailable(false);
    }

    private void OnDisable()
    {
        _state.MetersChanged -= OnMetersChanged;
        _state.ThrowCountChanged -= OnThrowCountChanged;
        _state.HealthChanged -= OnHealthChanged;
    }

    internal void SetThrowAvailable(bool available)
    {
        _throwButton.interactable = available;
        _throwButtonGroup.alpha = available ? 1f : 0.45f;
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
