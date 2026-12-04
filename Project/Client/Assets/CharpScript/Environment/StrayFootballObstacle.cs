using System;
using UnityEngine;

[RequireComponent(typeof(SphereCollider), typeof(Rigidbody))]
public sealed class StrayFootballObstacle : Obstacle
{
    private enum Phase { Warning, Impact, Rebound, Resting }

    private const int GroundBounces = 3;
    private const float GroundRestitution = 0.55f;
    private const float GroundFriction = 0.65f;
    private const float RestDuration = 0.25f;
    private const float DeflectSpeed = 4.5f;
    private const float DeflectLift = 2.4f;

    [SerializeField] private Player _targetPlayer;
    [SerializeField, Range(0.25f, 10f)] private float _warningDuration = 2f;
    [SerializeField, Min(0f)] private float _stunDuration = 1.5f;
    [SerializeField, Min(0.01f)] private float _warningStartRadius = 0.9f;
    [SerializeField, Min(0.01f)] private float _warningMinRadius = 0.35f;
    [SerializeField, Min(0.01f)] private float _ballRadius = 0.3f;
    [SerializeField] private Vector3 _incomingOffset = new Vector3(6f, 6f, 8f);
    [SerializeField, Min(0f)] private float _arcHeight = 2f;
    [SerializeField, HideInInspector] private Transform _ballVisual;
    [SerializeField, HideInInspector] private Transform _warningVisual;
    private Phase _phase;
    private float _started;
    private float _impactHeight;
    private float _settledAt;
    private int _bounces;
    public bool HasLanded { get; private set; }
    public Vector3 LandingPoint { get; private set; }
    public MovementPathPosition PredictedPosition { get; private set; }
    public float Progress => Mathf.Clamp01((Time.time - _started) / _warningDuration);
    public float WarningRadius => Mathf.Lerp(_warningStartRadius, _warningMinRadius, Progress);
    public Vector3 BallPosition => _ballVisual.position;
    public float WarningDuration => _warningDuration;
    public override bool IsThreatTo(RunnerEffects runner) => Initialized && (_phase == Phase.Warning || _phase == Phase.Impact);
    public override ObstacleSpawnShape GetSpawnShape(TrackPath track) => new ObstacleSpawnShape(1, 0f, _ballRadius, _ballRadius, 0f);
    protected override bool VisibilityCleanupEnabled => _phase == Phase.Resting;

    public void Launch(Player player, TrackPath track, Camera viewCamera = null)
    {
        _targetPlayer = player;
        Init(track, viewCamera);
    }

    protected override void OnInitialized()
    {
        if(_targetPlayer == null || !_targetPlayer.IsInitialized || !ReferenceEquals(_targetPlayer.MovementPath, _track)) throw new InvalidOperationException("足球需要已初始化且使用同一跑道的玩家。");
        if(!(_warningDuration >= 0.25f && _warningDuration <= 10f) || !NonNegativeFinite(_stunDuration) || !(_ballRadius > 0f) || !NonNegativeFinite(_ballRadius) || !NonNegativeFinite(_warningStartRadius) || !(_warningMinRadius >= _ballRadius && _warningStartRadius >= _warningMinRadius) || !NonNegativeFinite(_arcHeight) || !NonNegativeFinite(_incomingOffset.sqrMagnitude)) throw new InvalidOperationException("请设置有效足球半径、预警时长与轨迹参数。");
        if(_ballVisual == null || _warningVisual == null) throw new InvalidOperationException("请使用包含足球和红圈的预制体。");
        if(!_targetPlayer.TryPredictMovement(_warningDuration, out var predicted, out var ground, out var forward)) throw new InvalidOperationException("无法预测玩家到达位置。");
        PredictedPosition = predicted; LandingPoint = ground; _pathPosition = predicted;
        _body.position = ground; _body.rotation = Quaternion.LookRotation(forward, Vector3.up);
        var sphere = (SphereCollider)_trigger; sphere.radius = _ballRadius; sphere.center = Vector3.up * _ballRadius; sphere.enabled = false;
        _ballVisual.localScale = Vector3.one * (_ballRadius * 2f);
        _warningVisual.gameObject.SetActive(true);
        _warningVisual.localPosition = Vector3.up * 0.025f;
        _impactHeight = _targetPlayer.HeadPosition.y - _targetPlayer.transform.position.y + _ballRadius;
        _started = Time.time;
        _phase = Phase.Warning;
        _bounces = 0;
        HasLanded = false;
        UpdateWarning(0f);
    }

    private void UpdateWarning(float progress)
    {
        float radius = Mathf.Lerp(_warningStartRadius, _warningMinRadius, progress);
        _warningVisual.localScale = new Vector3(radius, 1f, radius);
        _ballVisual.localPosition = Vector3.Lerp(_incomingOffset, Vector3.up * _impactHeight, progress) + Vector3.up * (_arcHeight * 4f * progress * (1f - progress));
    }

    protected override void Step(float deltaTime)
    {
        if(_phase == Phase.Warning)
        {
            float progress = Progress;
            UpdateWarning(progress);
            if(progress < 1f) return;

            _phase = Phase.Impact;
            _warningVisual.gameObject.SetActive(false);
            // 留一个物理步接收命中回调，下次 Step 再处理未命中。
            _trigger.enabled = true;
            return;
        }

        if(_phase == Phase.Impact)
        {
            _trigger.enabled = false;
            BeginRebound(_body.position + Vector3.up * _impactHeight, Vector3.down * 4f);
        }
        else if(_phase == Phase.Rebound)
            BounceOnGround();
        else if(Time.time - _settledAt >= RestDuration)
            Recycle();
    }

    protected override bool CanHit(RunnerEffects runner) => _phase == Phase.Impact;

    protected override void OnRunnerContact(RunnerEffects runner)
    {
        runner.StunFor(_stunDuration);
        float side = Mathf.Sign(_pathPosition.Offset);
        Vector3 velocity = _body.rotation * Vector3.right * (side * DeflectSpeed) + Vector3.up * DeflectLift;
        Vector3 impactPoint = _targetPlayer != null && runner == _targetPlayer.Effects
            ? _targetPlayer.HeadPosition + Vector3.up * _ballRadius
            : BallPosition;
        BeginRebound(impactPoint, velocity);
    }

    private void BeginRebound(Vector3 position, Vector3 velocity)
    {
        _phase = Phase.Rebound;
        _ballVisual.localPosition = Vector3.zero;
        _body.position = position;
        _body.isKinematic = false;
        _body.useGravity = true;
        _body.velocity = velocity;
        _body.angularVelocity = _body.rotation * Vector3.right * 8f;
    }

    private void BounceOnGround()
    {
        // 预警落点所在的平面用于地面接触，回弹阶段只保留刚体运动。
        float floor = LandingPoint.y + _ballRadius;
        Vector3 position = _body.position;
        Vector3 velocity = _body.velocity;
        if(position.y > floor || velocity.y > 0f) return;

        position.y = floor;
        _body.position = position;
        HasLanded = true;
        if(_bounces == GroundBounces)
        {
            _phase = Phase.Resting;
            _settledAt = Time.time;
            StopBody();
            return;
        }

        _bounces++;
        _body.velocity = new Vector3(velocity.x * GroundFriction, -velocity.y * GroundRestitution, velocity.z * GroundFriction);
        _body.angularVelocity *= GroundFriction;
    }

    private void StopBody()
    {
        if(_body.isKinematic) return;

        _body.velocity = Vector3.zero;
        _body.angularVelocity = Vector3.zero;
        _body.useGravity = false;
        _body.isKinematic = true;
    }

    protected override void OnPoolReset()
    {
        StopBody();
        _targetPlayer = null;
        _phase = Phase.Warning;
        _started = 0f;
        _impactHeight = 0f;
        _settledAt = 0f;
        _bounces = 0;
        HasLanded = false;
        LandingPoint = default;
        PredictedPosition = default;
        _warningVisual.gameObject.SetActive(false);
        _ballVisual.localPosition = _incomingOffset;
    }

    protected override void OnDisable()
    {
        StopBody();
        _trigger.enabled = false;
        _warningVisual.gameObject.SetActive(false);
        base.OnDisable();
    }
}
