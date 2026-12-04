using UnityEngine;
using UnityEngine.UI;

[AddComponentMenu("UI/Extensions/Slider")]
[DisallowMultipleComponent]
public sealed class UISlider : MonoBehaviour
{
    [SerializeField] private Slider _slider;

    public float MinValue => _slider.minValue;
    public float MaxValue => _slider.maxValue;
    public Slider.SliderEvent ValueChanged => _slider.onValueChanged;

    public float Value
    {
        get => _slider.value;
        set => _slider.value = value;
    }

    public float NormalizedValue
    {
        get => _slider.normalizedValue;
        set => _slider.normalizedValue = value;
    }

    public bool Interactable
    {
        get => _slider.interactable;
        set => _slider.interactable = value;
    }

    public void SetValueWithoutNotify(float value) => _slider.SetValueWithoutNotify(value);
}
