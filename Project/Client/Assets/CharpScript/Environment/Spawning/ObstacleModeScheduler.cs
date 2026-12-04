using System;
using UnityEngine;

public sealed class ObstacleModeScheduler
{
    private readonly ObstacleDensitySettings[] _settings;
    private readonly System.Random _random;
    private readonly float _checkInterval;
    private readonly float[] _chances = new float[3];
    private readonly float[] _readyAt = new float[3];
    private float _nextSelection;
    private float _endsAt;
    private int _guaranteedCursor;

    public int ActiveMode { get; private set; } = -1;
    public float Clock { get; private set; }
    public float Remaining => ActiveMode < 0 ? 0f : Mathf.Max(0f, _endsAt - Clock);
    public ObstacleDensitySettings Current => ActiveMode < 0 ? null : _settings[ActiveMode];
    public float Chance(int index) => _chances[index];
    public float CooldownRemaining(int index) => Mathf.Max(0f, _readyAt[index] - Clock);

    public ObstacleModeScheduler(ObstacleDensitySettings[] settings, float checkInterval, System.Random random)
    {
        if(settings == null || settings.Length != 3 || random == null || !(checkInterval > 0f && checkInterval < float.PositiveInfinity)) throw new ArgumentException("需要三种密度、正抽取间隔和随机源。");
        _settings = settings; _random = random; _checkInterval = checkInterval; _nextSelection = checkInterval;
        for(int i = 0; i < 3; i++)
        {
            if(settings[i] == null) throw new ArgumentException("密度配置缺失。");
            settings[i].Validate();
            _chances[i] = settings[i].BaseChance;
        }
    }

    public void Tick(float deltaTime)
    {
        if(!(deltaTime > 0f && deltaTime < float.PositiveInfinity)) return;
        Clock += deltaTime;
        for(int i = 0; i < 3; i++)
        {
            if(!_settings[i].Enabled || i == ActiveMode) continue;
            float eligible = Mathf.Min(deltaTime, Mathf.Max(0f, Clock - _readyAt[i]));
            _chances[i] = Mathf.Min(100f, _chances[i] + _settings[i].ChanceGrowth * eligible);
        }

        if(ActiveMode >= 0 && Clock >= _endsAt)
        {
            _readyAt[ActiveMode] = Clock + _settings[ActiveMode].Cooldown;
            ActiveMode = -1;
            _nextSelection = Clock + _checkInterval;
        }

        if(ActiveMode >= 0 || Clock < _nextSelection) return;
        _nextSelection = Clock + _checkInterval;
        int chosen = Choose();
        if(chosen < 0) return;
        ActiveMode = chosen;
        _endsAt = Clock + _settings[chosen].Duration;
        _chances[chosen] = _settings[chosen].BaseChance;
        _guaranteedCursor = (chosen + 1) % 3;
    }

    private int Choose()
    {
        // 100% 为保底，不参与权重归一化；多个保底轮流进入，未进入者保留100%。
        for(int n = 0; n < 3; n++)
        {
            int i = (_guaranteedCursor + n) % 3;
            if(_settings[i].Enabled && Clock >= _readyAt[i] && _chances[i] >= 100f) return i;
        }

        int selected = -1, passed = 0;
        for(int i = 0; i < 3; i++)
        {
            if(!_settings[i].Enabled || Clock < _readyAt[i] || _random.NextDouble() * 100d >= _chances[i]) continue;
            if(_random.Next(++passed) == 0) selected = i;
        }
        return selected;
    }
}
