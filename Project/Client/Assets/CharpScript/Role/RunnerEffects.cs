using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class RunnerEffects : MonoBehaviour
{
    private readonly struct Slow
    {
        public readonly float Multiplier;
        public readonly float Until;

        public Slow(float multiplier, float until)
        {
            Multiplier = multiplier;
            Until = until;
        }
    }

    private readonly List<Slow> _slows = new List<Slow>(8);
    private float _pauseUntil;
    private float _stunUntil;

    public bool IsMovementLocked => Time.time < MovementLockUntil;
    public bool IsStunned => Time.time < _stunUntil;
    public float SpeedMultiplier => SpeedMultiplierAt(Time.time);
    internal float MovementLockUntil => Mathf.Max(_pauseUntil, _stunUntil);

    public bool PauseFor(float duration) => ExtendLock(ref _pauseUntil, duration);
    public bool StunFor(float duration) => ExtendLock(ref _stunUntil, duration);

    // 再来一局时清空上一局遗留的眩晕与减速。
    internal void ResetEffects()
    {
        _pauseUntil = 0f;
        _stunUntil = 0f;
        _slows.Clear();
    }

    private bool ExtendLock(ref float until, float duration)
    {
        if(!isActiveAndEnabled || !ValidDuration(duration)) return false;

        until = Mathf.Max(until, Time.time + duration);
        return true;
    }

    public bool SlowFor(float multiplier, float duration)
    {
        if(!isActiveAndEnabled || !(multiplier > 0f && multiplier <= 1f) || !ValidDuration(duration)) return false;

        float now = Time.time;
        float until = now + duration;
        PruneSlows(now);
        for(int i = 0; i < _slows.Count; i++)
        {
            if(_slows[i].Multiplier != multiplier) continue;

            _slows[i] = new Slow(multiplier, Mathf.Max(_slows[i].Until, until));
            return true;
        }

        _slows.Add(new Slow(multiplier, until));
        return true;
    }

    internal float SpeedMultiplierAt(float time)
    {
        float multiplier = 1f;
        foreach(Slow slow in _slows)
            if(time < slow.Until) multiplier = Mathf.Min(multiplier, slow.Multiplier);

        return multiplier;
    }

    private void PruneSlows(float time)
    {
        for(int i = _slows.Count - 1; i >= 0; i--)
            if(time >= _slows[i].Until) _slows.RemoveAt(i);
    }

    private void OnDisable()
    {
        _pauseUntil = 0f;
        _stunUntil = 0f;
        _slows.Clear();
    }

    private static bool ValidDuration(float duration) => duration > 0f && !float.IsInfinity(duration);
}
