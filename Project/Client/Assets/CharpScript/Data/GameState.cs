using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class GameState : BaseInstance<GameState>
{
    private readonly List<PhoneTask> _phones = new List<PhoneTask>(4);
    private Player _player;
    private int _phoneNumber;
    private int _maxPhones;
    private int _minTargetMeters;
    private int _maxTargetMeters;

    internal event Action PhoneListChanged;
    internal event Action PhoneProgressChanged;

    internal int PhoneCount => _phones.Count;

    internal (int Meters, int TargetMeters) GetPhoneProgress(int index)
    {
        PhoneTask phone = _phones[index];
        return (phone.Meters, phone.TargetMeters);
    }

    internal void StartRun(Player player, int maxPhones, int minTargetMeters, int maxTargetMeters)
    {
        if(!ReferenceEquals(_player, null)) _player.DistanceChanged -= UpdatePhoneProgress;

        _player = player;
        _maxPhones = maxPhones;
        _minTargetMeters = minTargetMeters;
        _maxTargetMeters = maxTargetMeters;
        _player.DistanceChanged += UpdatePhoneProgress;
        ClearPhones();
    }

    internal void EndRun(Player player)
    {
        if(ReferenceEquals(_player, null) || !ReferenceEquals(_player, player)) return;

        _player.DistanceChanged -= UpdatePhoneProgress;
        _player = null;
        ClearPhones();
    }

    internal bool TryAddPhone(Player player)
    {
        if(_player == null || player != _player) return false;

        foreach(PhoneTask phone in _phones)
        {
            if(!phone.IsComplete) continue;

            StartPhone(phone);
            PhoneProgressChanged?.Invoke();
            return true;
        }

        if(_phones.Count >= _maxPhones) return false;

        var nextPhone = new PhoneTask();
        StartPhone(nextPhone);
        _phones.Add(nextPhone);
        PhoneListChanged?.Invoke();
        return true;
    }

    private void UpdatePhoneProgress(float distance)
    {
        bool changed = false;
        foreach(PhoneTask phone in _phones)
        {
            int meters = Mathf.Min(Mathf.FloorToInt(distance - phone.StartMeters), phone.TargetMeters);
            if(meters == phone.Meters) continue;

            phone.Meters = meters;
            changed = true;
            if(phone.IsComplete)
                Debug.Log($"手机 {phone.Number} 已完成，目标里程 {phone.TargetMeters * 0.001f:0.000} km。", _player);
        }

        if(changed) PhoneProgressChanged?.Invoke();
    }

    private void ClearPhones()
    {
        _phoneNumber = 0;
        _phones.Clear();
        PhoneListChanged?.Invoke();
    }

    private void StartPhone(PhoneTask phone)
    {
        phone.Number = ++_phoneNumber;
        phone.TargetMeters = UnityEngine.Random.Range(_minTargetMeters, _maxTargetMeters + 1);
        phone.Meters = 0;
        phone.StartMeters = _player.DistanceMeters;
    }
}
