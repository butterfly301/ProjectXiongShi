using System;
using UnityEngine;

[RequireComponent(typeof(CapsuleCollider), typeof(Rigidbody))]
public sealed class RunningStudentObstacle : NpcObstacle
{
    [SerializeField, Min(0f)] private float _speed = 3f;
    [SerializeField, Min(0f)] private float _collisionPauseDuration = 1.5f;
    [SerializeField, Min(0.1f)] private float _pushLaneSpeed = 4f;

    private readonly StateMechine _states = new StateMechine();
    private float _pauseUntil;
    private bool _playerHit;
    public bool IsPaused => Initialized && _states.CurrentState is RunningStudentPausedState;
    public override float CurrentSpeed => IsPaused ? 0f : _speed;
    protected override bool ConsumeTriggerOnHit => false;
    internal bool HasPauseElapsed => Time.time >= _pauseUntil;
    internal float PushLaneSpeed => _pushLaneSpeed;
    internal bool IsChangingLane => !Mathf.Approximately(_pathPosition.Offset, _track.GetLaneOffset(_lane));

    protected override void Awake()
    {
        base.Awake();
        _states.AddState(new RunningStudentRunState(this));
        _states.AddState(new RunningStudentPausedState(this, _states));
    }

    public override ObstacleSpawnShape GetSpawnShape(TrackPath track)
    {
        var shape = base.GetSpawnShape(track);
        float shift = Initialized && IsChangingLane
            ? (_track.GetLaneOffset(_lane) - _pathPosition.Offset) / transform.lossyScale.x
            : 0f;
        return new ObstacleSpawnShape(1, shape.CenterOffset + shift * 0.5f, shape.HalfWidth + Mathf.Abs(shift) * 0.5f, shape.HalfLength, _speed);
    }

    protected override void OnInitialized()
    {
        if(!NonNegativeFinite(_speed) || !NonNegativeFinite(_collisionPauseDuration) || !(_pushLaneSpeed >= 0.1f) || float.IsInfinity(_pushLaneSpeed))
            throw new InvalidOperationException("请配置有效的跑步速度、暂停时间和被推挤换道速度。");
        base.OnInitialized();
        _pauseUntil = 0f;
        _playerHit = false;
        _states.Init<RunningStudentRunState>();
    }

    protected override void Step(float deltaTime)
    {
        _states.Update();
        if(!IsPaused || IsChangingLane) MoveAlongTrack(CurrentSpeed, deltaTime, _pushLaneSpeed);
    }

    internal void PushToLane(int lane) => _lane = lane;

    public override bool IsThreatTo(RunnerEffects runner) => base.IsThreatTo(runner) && CanHit(runner);

    protected override bool CanHit(RunnerEffects runner) => !_playerHit || runner.TryGetComponent<ChasingEnemy>(out _);

    protected override void OnRunnerContact(RunnerEffects runner)
    {
        if(runner.TryGetComponent<ChasingEnemy>(out var enemy))
        {
            enemy.OnStudentContact(this);
            return;
        }

        _playerHit = true;
        if(!runner.PauseFor(_collisionPauseDuration)) return;

        _pauseUntil = Time.time + _collisionPauseDuration;
        _states.ChangeState<RunningStudentPausedState>();
    }

    protected override void OnPoolReset()
    {
        base.OnPoolReset();
        _pauseUntil = 0f;
        _playerHit = false;
    }
}
