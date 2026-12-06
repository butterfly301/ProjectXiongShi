using System;
using UnityEngine;

[RequireComponent(typeof(BoxCollider), typeof(Rigidbody))]
public sealed class WalkingCoupleObstacle : NpcObstacle
{
    [SerializeField, Min(0f)] private float _speed = 1.5f;
    [SerializeField, Min(0f)] private float _escapeSpeed = 8f;
    [SerializeField, Min(0f)] private float _stunDuration = 1.5f;

    private readonly StateMechine _states = new StateMechine();

    public bool IsEscaping => Initialized && _states.CurrentState is WalkingCoupleEscapeState;
    public override float CurrentSpeed => Thrown ? 0f : IsEscaping ? _escapeSpeed : _speed;
    public int FirstLane => _lane;
    public override ObstacleSpawnShape GetSpawnShape(TrackPath track) => new ObstacleSpawnShape(2, track.LaneWidth * 0.5f, track.LaneWidth * 0.5f + 0.45f, 0.45f, _speed);

    protected override void Awake()
    {
        base.Awake();
        _states.AddState(new WalkingCoupleWalkState(this));
        _states.AddState(new WalkingCoupleEscapeState(this));
    }

    protected override void OnInitialized()
    {
        if(_track.LaneCount < 2) throw new InvalidOperationException("情侣需要至少两条跑道。");
        if(!NonNegativeFinite(_speed) || !NonNegativeFinite(_escapeSpeed) || _escapeSpeed <= _speed || !NonNegativeFinite(_stunDuration)) throw new InvalidOperationException("请设置有效速度、眩晕时长，逃跑速度须大于散步速度。");
        _lane = Mathf.Clamp(_lane, 0, _track.LaneCount - 2);
        // 根节点始终在第一条道，重新启用时不会把两道之间的位置误判成下一条道。
        PlaceOnTrack(_track.GetLaneOffset(_lane));
        PositionModelSlot(0, Vector3.zero);
        PositionModelSlot(1, Vector3.right * _track.LaneWidth);
        var box = (BoxCollider)_trigger; box.center = new Vector3(_track.LaneWidth * 0.5f, 1f, 0f); box.size = new Vector3(_track.LaneWidth + 0.9f, 2f, 0.9f);
        base.OnInitialized();
        _states.Init<WalkingCoupleWalkState>();
    }

    protected override void Step(float deltaTime)
    {
        if(Thrown) return;
        MoveAlongTrack(CurrentSpeed, deltaTime);
    }

    protected override void OnRunnerContact(RunnerEffects runner)
    {
        runner.StunFor(_stunDuration);
        _states.ChangeState<WalkingCoupleEscapeState>();
    }
}
