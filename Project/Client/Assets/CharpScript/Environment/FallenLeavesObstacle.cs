using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider), typeof(Rigidbody))]
public sealed class FallenLeavesObstacle : Obstacle
{
    [SerializeField, Range(0.05f, 1f)] private float _slowMultiplier = 0.5f;
    [SerializeField, Min(0f)] private float _slowDuration = 2f;
    [SerializeField, Min(0.1f)] private float _patchLength = 2f;
    [SerializeField, HideInInspector] private Transform _visual;
    private readonly HashSet<RunnerEffects> _affectedRunners = new HashSet<RunnerEffects>();

    protected override bool ConsumeTriggerOnHit => false;
    protected override bool DamagesRunner => false;
    public override bool IsThreatTo(RunnerEffects runner) => base.IsThreatTo(runner) && !_affectedRunners.Contains(runner);

    public override ObstacleSpawnShape GetSpawnShape(TrackPath track) => new ObstacleSpawnShape(1, 0f, Mathf.Max(0.1f, track.LaneWidth - 0.1f) * 0.5f, _patchLength * 0.5f, 0f);

    protected override void OnInitialized()
    {
        if(!(_slowMultiplier > 0f && _slowMultiplier <= 1f) || !NonNegativeFinite(_slowDuration) || !(_patchLength >= 0.1f) || float.IsInfinity(_patchLength)) throw new InvalidOperationException("请设置有效落叶尺寸、减速比例与时间。");
        _affectedRunners.Clear();
        _heightOffset = 0f; PlaceOnTrack(_pathPosition.Offset);
        var box = (BoxCollider)_trigger; box.center = Vector3.up * 0.2f; box.size = new Vector3(Mathf.Max(0.1f, _track.LaneWidth - 0.1f), 0.4f, _patchLength);
        if(_visual != null) _visual.localScale = new Vector3(box.size.x, 1f, _patchLength);
    }

    protected override void OnRunnerContact(RunnerEffects runner)
    {
        if(_affectedRunners.Add(runner)) runner.SlowFor(_slowMultiplier, _slowDuration);
    }

    protected override void OnPoolReset() => _affectedRunners.Clear();
}
