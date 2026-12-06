using System;
using UnityEngine;

public sealed class GameState : BaseInstance<GameState>
{
    private const int MaxHealth = 3;
    private const float InvincibleSeconds = 1.2f;

    private Player _player;
    private float _invincibleUntil;
    private bool _running;

    internal event Action<float> MetersChanged;
    internal event Action<int> ThrowCountChanged;
    internal event Action<int> HealthChanged;
    internal event Action RunEnded;

    internal int Health { get; private set; }
    internal int ThrowCount { get; private set; }
    internal float Meters { get; private set; }
    internal bool IsRunning => _running;
    internal bool IsInvincible => Time.time < _invincibleUntil;

    internal void StartRun(Player player)
    {
        if(!ReferenceEquals(_player, null)) _player.DistanceChanged -= OnDistanceChanged;

        _player = player;
        _player.DistanceChanged += OnDistanceChanged;
        _running = true;
        Health = MaxHealth;
        ThrowCount = 0;
        Meters = 0f;
        _invincibleUntil = 0f;
        MetersChanged?.Invoke(Meters);
        ThrowCountChanged?.Invoke(ThrowCount);
        HealthChanged?.Invoke(Health);
    }

    internal void EndRun(Player player)
    {
        if(ReferenceEquals(_player, null) || !ReferenceEquals(_player, player)) return;

        _player.DistanceChanged -= OnDistanceChanged;
        _player = null;
        _running = false;
    }

    internal bool TryDamage()
    {
        if(!_running || IsInvincible) return false;

        Health--;
        _invincibleUntil = Time.time + InvincibleSeconds;
        HealthChanged?.Invoke(Health);
        if(Health > 0) return true;

        _running = false;
        _player.Hold();
        RunEnded?.Invoke();
        return true;
    }

    internal void CountThrow()
    {
        if(!_running) return;

        ThrowCount++;
        ThrowCountChanged?.Invoke(ThrowCount);
    }

    // 主动消耗生命值，不给无敌帧，也不允许把自己扣死。
    internal bool TrySpendHealth(int amount)
    {
        if(!_running || Health <= amount) return false;

        Health -= amount;
        HealthChanged?.Invoke(Health);
        return true;
    }

    private void OnDistanceChanged(float distance)
    {
        Meters = distance;
        MetersChanged?.Invoke(Meters);
    }
}
