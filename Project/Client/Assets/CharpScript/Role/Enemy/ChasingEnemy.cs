using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ChasingEnemy : MonoBehaviour, IPool
{
    [SerializeField] private Rigidbody _body;
    [SerializeField] private CapsuleCollider _bodyCollider;
    [SerializeField] private TriggerCollider _catchTrigger;
    [SerializeField] private RunnerEffects _effects;
    [SerializeField] private AnimExpand _animation;
    [SerializeField] private EnemyAlertView _alertView;
    [SerializeField, Min(1f)] private float _followDistance = 9f;
    [SerializeField, Min(0f)] private float _distanceGain = 0.35f;
    [SerializeField, Min(0f)] private float _laneReactionTime = 0.4f;
    [SerializeField, Min(0.1f)] private float _laneSpeed = 3.5f;
    [SerializeField, Min(0.1f)] private float _lookAheadTime = 1.2f;
    [SerializeField, Min(0f)] private float _obstacleReactionTime = 0.9f;
    [SerializeField, Min(0.1f)] private float _obstacleBraking = 4f;
    [SerializeField, Range(0.05f, 1f)] private float _studentHitSpeedMultiplier = 0.5f;
    [SerializeField, Min(0.1f)] private float _studentHitSlowDuration = 1f;
    [SerializeField, Min(0.1f), Tooltip("警戒扇形的最大半径，受最外道内侧边界限制。")]
    private float _sightDistance = 1.8f;
    [SerializeField, Range(1f, 180f)] private float _sightAngle = 120f;
    [SerializeField, Min(0.1f)] private float _alertGain = 220f;
    [SerializeField, Min(0f)] private float _alertLoss = 20f;
    [SerializeField, Min(0f)] private float _alertLossDelay = 0.65f;
    [SerializeField, Min(0.1f)] private float _chaseDuration = 12f;

    private const float MinimumGap = 0.25f;
    private const float EntryGap = 1.5f;
    private const float MaximumAlert = 100f;
    private readonly StateMechine _states = new StateMechine();
    private TrackPath _track;
    private Player _player;
    private EnemyAvoidance _avoidance;
    private MovementPathPosition _position;
    private MovementPathPosition _playerPosition;
    private float _lastPlayerDistance;
    private float _gap;
    private int _observedLane;
    private int _followLane;
    private int _targetLane;
    private float _followAt;
    private float _avoidAt;
    private bool _catchPending;
    private bool _yielding;
    private EnemyWatchRange _watchRange;
    private float _alert;
    private float _lastSeenAt;
    private float _chaseUntil;

    public event Action<Player> Caught;
    internal event Action<ChasingEnemy> Returned;
    public bool HasCaughtPlayer => _player != null && _states.CurrentState is EnemyCaughtState;
    public float Alertness => _alert;
    internal float DistanceOnTrack => _position.Distance;

    private void Awake()
    {
        _states.AddState(new EnemyWatchState(this));
        _states.AddState(new EnemyEnterTrackState(this));
        _states.AddState(new EnemyChaseState(this));
        _states.AddState(new EnemyInterruptedState(this));
        _states.AddState(new EnemyCaughtState(this));
    }

    internal void Init(TrackPath track, Player player, MovementPathPosition station, Camera viewCamera)
    {
        if(!ReferenceEquals(player.MovementPath, track) || !player.TryPredictMovement(0f, out _playerPosition, out _, out _))
            throw new InvalidOperationException("追击敌人需要已初始化且在同一跑道上的玩家。");

        _track = track;
        _player = player;
        float radius = _bodyCollider.radius * Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.z));
        _avoidance = new EnemyAvoidance(track, _effects, radius);
        _position = station;
        _targetLane = track.GetLaneAtOffset(station.Offset);
        _watchRange = new EnemyWatchRange(track, station, _sightDistance, _sightAngle);
        transform.SetPositionAndRotation(_watchRange.Origin, Quaternion.LookRotation(_watchRange.Forward, Vector3.up));
        Physics.SyncTransforms();
        _states.Init<EnemyWatchState>();
        _alertView.Show(viewCamera, _watchRange);
    }

    internal bool IsSightRangeVisible(TrackPath track, MovementPathPosition station, Plane[] planes) =>
        _alertView.IsRangeVisible(planes, new EnemyWatchRange(track, station, _sightDistance, _sightAngle));

    public void OnPoolInit() => ResetLease();
    public void OnPoolGet() { }

    public void OnPoolReturn()
    {
        ResetLease();
        var returned = Returned;
        Returned = null;
        Caught = null;
        returned?.Invoke(this);
    }

    public void OnPoolDestroy() => OnPoolReturn();

    private void ResetLease()
    {
        _player = null;
        _track = null;
        _avoidance = null;
        _watchRange = default;
        _alert = 0f;
        _chaseUntil = 0f;
        _avoidAt = 0f;
        _catchPending = false;
        _alertView.Hide();
        _catchTrigger.Close();
        _bodyCollider.enabled = false;
        _effects.enabled = false;
    }

    private void OnEnable() => _catchTrigger.Entered += OnCatchContact;

    private void OnDisable()
    {
        _catchTrigger.Entered -= OnCatchContact;
        _catchTrigger.Close();
        _effects.enabled = false;
        _catchPending = false;
    }

    private void FixedUpdate()
    {
        if(HasCaughtPlayer) return;
        if(_chaseUntil > 0f && Time.time >= _chaseUntil)
        {
            PoolMgr.Instance.Return(gameObject);
            return;
        }

        if(_player == null || !_player.TryPredictMovement(0f, out _playerPosition, out _, out _)) return;

        if(_states.CurrentState is EnemyChaseState || _states.CurrentState is EnemyInterruptedState)
            UpdateChaseState();

        _states.Update();
    }

    private void UpdateChaseState()
    {
        _gap += _track.GetSignedDistance(_lastPlayerDistance, _playerPosition.Distance);
        _lastPlayerDistance = _playerPosition.Distance;
        bool caught = _catchPending;
        _catchPending = false;
        if(_effects.IsMovementLocked)
            _states.ChangeState<EnemyInterruptedState>();
        else if(caught)
            _states.ChangeState<EnemyCaughtState>();
        else
            _states.ChangeState<EnemyChaseState>();
    }

    internal void BeginWatching()
    {
        _lastSeenAt = Time.time;
        _yielding = true;
        Play(NpcMotion.Idle);
    }

    internal void Watch()
    {
        if(_watchRange.Contains(_playerPosition, _player.transform.position))
        {
            _lastSeenAt = Time.time;
            // TODO: 手机与角色状态模块提供数据后，在这里调整警惕度增长。
            _alert = Mathf.Min(MaximumAlert, _alert + _alertGain * Time.fixedDeltaTime);
        }
        else if(Time.time >= _lastSeenAt + _alertLossDelay)
            _alert = Mathf.MoveTowards(_alert, 0f, _alertLoss * Time.fixedDeltaTime);

        _alertView.SetProgress(_alert / MaximumAlert);
        if(_alert >= MaximumAlert) _states.ChangeState<EnemyEnterTrackState>();
    }

    internal void BeginEntry()
    {
        _chaseUntil = Time.time + _chaseDuration;
        _alertView.HideRange();
    }

    internal void EnterTrack()
    {
        float gap = _track.GetSignedDistance(_position.Distance, _playerPosition.Distance);
        if(gap < EntryGap || _effects.IsMovementLocked ||
            !_avoidance.CanUseLane(_position, _targetLane, 0f, _laneSpeed, _lookAheadTime, 0f, 0f))
        {
            SetYielding(true);
            return;
        }

        _effects.enabled = true;
        _bodyCollider.enabled = true;
        SetYielding(false);
        _track.EvaluateMove(_position, 0f, _targetLane, _laneSpeed * Time.fixedDeltaTime, out var next, out var ground, out var forward);
        _position = next;
        _body.MovePosition(ground);
        _body.MoveRotation(Quaternion.LookRotation(forward, Vector3.up));
        if(!Mathf.Approximately(_position.Offset, _track.GetLaneOffset(_targetLane))) return;

        _gap = gap;
        _lastPlayerDistance = _playerPosition.Distance;
        _observedLane = _followLane = _targetLane;
        _followAt = Time.time;
        _states.ChangeState<EnemyChaseState>();
    }

    internal void BeginChase()
    {
        _alertView.Hide();
        _catchTrigger.Open();
        _yielding = false;
        Play(NpcMotion.Run);
    }

    internal void Chase()
    {
        UpdateFollowLane();
        float normalSpeed = _player.ForwardSpeedLimit;
        float speed = Mathf.Clamp(normalSpeed + (_gap - _followDistance) * _distanceGain, normalSpeed * 0.5f, normalSpeed * 1.2f);
        speed *= _effects.SpeedMultiplier;
        float available = Mathf.Max(0f, _gap - MinimumGap);
        float playerSpeed = _track.GetProgressSpeed(_playerPosition, _player.ForwardSpeed);
        bool changeLane = PlanLane(ref speed, available, playerSpeed, out int lane);
        _targetLane = lane;

        float dt = Time.fixedDeltaTime;
        _track.EvaluateMove(_position, speed * dt, _targetLane, changeLane ? _laneSpeed * dt : 0f, out var next, out var ground, out var forward);
        float progress = _track.GetSignedDistance(_position.Distance, next.Distance);
        if(progress > available)
        {
            progress = available;
            next = new MovementPathPosition(TrackDistance(_position.Distance + progress), next.Offset);
            _track.Evaluate(next.Distance, next.Offset, out ground, out forward);
        }

        SetYielding(progress <= 0.0001f && Mathf.Abs(next.Offset - _position.Offset) <= 0.0001f);
        _position = next;
        _gap -= progress;
        _body.MovePosition(ground);
        _body.MoveRotation(Quaternion.LookRotation(forward, Vector3.up));
    }

    private void UpdateFollowLane()
    {
        int lane = _track.GetLaneAtOffset(_playerPosition.Offset);
        if(lane != _observedLane)
        {
            _observedLane = lane;
            _followAt = Time.time + _laneReactionTime;
        }

        if(Time.time >= _followAt) _followLane = _observedLane;
    }

    private bool PlanLane(ref float speed, float available, float playerSpeed, out int lane)
    {
        lane = _targetLane;
        if(IsLaneSafe(lane, speed, available, playerSpeed))
        {
            _avoidAt = 0f;
            if(lane == _followLane || Mathf.Abs(_position.Offset - _track.GetLaneOffset(lane)) > 0.01f) return true;

            int follow = lane + Math.Sign(_followLane - lane);
            if(IsLaneSafe(follow, speed, available, playerSpeed)) lane = follow;
            return true;
        }

        if(_avoidAt == 0f) _avoidAt = Time.time + _obstacleReactionTime;
        if(Time.time < _avoidAt) return true;
        if(TryAvoid(speed, available, playerSpeed, out lane)) return true;

        float brakingTime = Time.time - _avoidAt + Time.fixedDeltaTime;
        speed = Mathf.MoveTowards(speed, 0f, _obstacleBraking * brakingTime);
        return TryAvoid(speed, available, playerSpeed, out lane);
    }

    private bool TryAvoid(float speed, float available, float playerSpeed, out int lane)
    {
        int current = _track.GetLaneAtOffset(_position.Offset);
        int direction = _followLane < current ? -1 : 1;
        if(IsLaneSafe(current, speed, available, playerSpeed))
        {
            lane = current;
            return true;
        }

        if(IsLaneSafe(current + direction, speed, available, playerSpeed))
        {
            lane = current + direction;
            return true;
        }

        if(IsLaneSafe(current - direction, speed, available, playerSpeed))
        {
            lane = current - direction;
            return true;
        }

        lane = _targetLane;
        return false;
    }

    private bool IsLaneSafe(int lane, float speed, float available, float playerSpeed) => lane >= 0 && lane < _track.LaneCount &&
        _avoidance.CanUseLane(_position, lane, speed, _laneSpeed, _lookAheadTime, available, playerSpeed);

    internal void OnStudentContact(RunningStudentObstacle student)
    {
        if(student.Track != _track || !(_states.CurrentState is EnemyChaseState || _states.CurrentState is EnemyEnterTrackState)) return;

        _effects.SlowFor(_studentHitSpeedMultiplier, _studentHitSlowDuration);
        if(student.IsChangingLane) return;

        float offset = student.PathPosition.Offset;
        int current = _track.GetLaneAtOffset(offset);
        int direction = offset < _position.Offset ? -1 : 1;
        int lane = current + direction;
        if(_avoidance.CanPushStudent(student, lane, _player, _playerPosition)) student.PushToLane(lane);
        else if(_avoidance.CanPushStudent(student, current - direction, _player, _playerPosition)) student.PushToLane(current - direction);
    }

    private void SetYielding(bool yielding)
    {
        if(_yielding == yielding) return;

        _yielding = yielding;
        Play(yielding ? NpcMotion.Idle : NpcMotion.Run);
    }

    private float TrackDistance(float distance) => _track.Closed ? Mathf.Repeat(distance, _track.Length) : distance;

    private void OnCatchContact(Collider other)
    {
        if(other.isTrigger || !(_states.CurrentState is EnemyChaseState) || _player == null || _effects.IsMovementLocked) return;
        if(other.GetComponentInParent<Player>() != _player || !_player.isActiveAndEnabled) return;

        // 等本物理步的障碍物命中回调处理完，再确认抓捕。
        _catchPending = true;
    }

    internal void InterruptChase()
    {
        _avoidAt = 0f;
        _catchTrigger.Close();
        Play(NpcMotion.Idle);
    }

    internal void FinishCatch()
    {
        _catchTrigger.Close();
        _bodyCollider.enabled = false;
        _effects.enabled = false;
        Play(NpcMotion.Idle);
        Caught?.Invoke(_player);
    }

    private void Play(NpcMotion motion) => _animation.SetInteger(nameof(NpcMotion), (int)motion);
}
