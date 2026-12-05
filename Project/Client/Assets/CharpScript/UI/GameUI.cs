using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameUI : MonoBehaviour
{
    [SerializeField] private TMP_Text _metersText;
    [SerializeField] private TMP_Text _throwCountText;
    [SerializeField] private TMP_Text _healthText;
    [SerializeField] private Button _throwButton;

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

    internal void SetThrowAvailable(bool available) => _throwButton.interactable = available;

    private void OnThrowButtonClicked() => ThrowRequested?.Invoke();

    private void OnMetersChanged(float meters) => _metersText.text = $"{Mathf.FloorToInt(meters)} 米";

    private void OnThrowCountChanged(int count) => _throwCountText.text = $"{count} 辆";

    private void OnHealthChanged(int health) => _healthText.text = health.ToString();
}
