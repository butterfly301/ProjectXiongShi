using System;
using UnityEngine;

[Serializable]
public struct FloatRange
{
    public float MaxValue;
    public float CurrentValue;
    public float MinValue;

    public FloatRange(float maxValue, float currentValue, float minValue)
    {
        MaxValue = maxValue;
        CurrentValue = currentValue;
        MinValue = minValue;
    }

    public void SetCurrent(float value)
    {
        CurrentValue = Mathf.Clamp(value, MinValue, MaxValue);
    }

    public void AddCurrent(float delta)
    {
        SetCurrent(CurrentValue + delta);
    }

    public void ClampCurrent()
    {
        SetCurrent(CurrentValue);
    }

    public void SetMaxValue(float value)
    {
        MaxValue = value;
        if(MinValue > MaxValue)
            MinValue = MaxValue;

        ClampCurrent();
    }

    public void SetMinValue(float value)
    {
        MinValue = value;
        if(MinValue > MaxValue)
            MaxValue = MinValue;

        ClampCurrent();
    }
}
