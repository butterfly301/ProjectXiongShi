using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent, DefaultExecutionOrder(100)]
public class Obstacle : MonoBehaviour, IPool
{
    private static readonly List<Obstacle> ActiveInstances = new List<Obstacle>(32);
    [SerializeField] protected TrackPath _track;
    [SerializeField, Tooltip("留空时使用 MainCamera，不受 Scene 视图影响。")] protected Camera _viewCamera;
    [SerializeField, Min(0f), Tooltip("首次可见后，连续离开视锥达到延时才回收；未入池实例销毁。")] protected float _outOfViewDelay = 3f;
    private static readonly Plane[] ActivePlanes = new Plane[6];
    private static Camera ActivePlaneCamera;
    private static int ActivePlaneFrame = -1;
    private Renderer[] _renderers;
    protected Rigidbody _body;
    protected Collider _trigger;
    protected MovementPathPosition _pathPosition;
    protected int _lane;
    protected float _heightOffset;
    private bool _initializePending;
    private bool _hasBeenSeen;
    private float _invisibleTime;
    private const float VisibilityCheckInterval = 0.25f;
    private float _lastVisibilityCheck;
    private float _nextVisibilityCheck;
    private bool _pooledInstance;
    private TrackObstacleSpawner _spawnOwner;
    private bool _recycling;
    protected bool Initialized { get; private set; }
    protected virtual bool VisibilityCleanupEnabled => true;
    protected virtual bool ConsumeTriggerOnHit => true;
    public static IReadOnlyList<Obstacle> Active => ActiveInstances;
    public TrackPath Track => _track;
    public bool IsReady => Initialized;
    public MovementPathPosition PathPosition => _pathPosition;
    public virtual float CurrentSpeed => 0f;
    public virtual bool IsThreatTo(RunnerEffects runner) => Initialized && _trigger.enabled;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRegistry() => ActiveInstances.Clear();

    protected virtual void Awake() => CacheComponents();
    protected virtual void OnEnable()
    {
        _recycling = false;
        Initialized = false; _initializePending = true;
        if(!ActiveInstances.Contains(this)) ActiveInstances.Add(this);
    }

    internal void BindPoolLease(TrackObstacleSpawner owner)
    {
        if(!_pooledInstance || owner == null || _spawnOwner != null) throw new InvalidOperationException("对象池租借信息无效或已绑定。");
        _spawnOwner = owner;
    }

    public void Recycle()
    {
        if(_recycling) return;
        _recycling = true;
        try
        {
            if(_pooledInstance) PoolMgr.Instance.Return(gameObject);
            else Destroy(gameObject);
        }
        catch { _recycling = false; throw; }
    }

    public void OnPoolInit()
    {
        CacheComponents();
        _pooledInstance = true;
        ResetPooledState();
    }

    public void OnPoolGet() => _recycling = false;

    public void OnPoolReturn()
    {
        var owner = _spawnOwner;
        _spawnOwner = null; _recycling = true;
        ResetPooledState();
        if(owner != null) owner.OnObstacleReturned(this);
    }

    public void OnPoolDestroy() => OnPoolReturn();

    private void ResetPooledState()
    {
        Initialized = false; _initializePending = false;
        _hasBeenSeen = false; _invisibleTime = 0f;
        ResetVisibilityCheckSchedule();
        _track = null; _viewCamera = null; _pathPosition = default; _lane = 0; _heightOffset = 0f;
        if(_trigger != null) _trigger.enabled = false;
        ActiveInstances.Remove(this);
        OnPoolReset();
    }

    protected virtual void OnPoolReset() { }

    public virtual ObstacleSpawnShape GetSpawnShape(TrackPath track)
    {
        var collider = _trigger != null ? _trigger : GetComponent<Collider>();
        if(collider is CapsuleCollider capsule && capsule.direction == 1) return new ObstacleSpawnShape(1, capsule.center.x, capsule.radius, capsule.radius + Mathf.Abs(capsule.center.z), 0f);
        if(collider is SphereCollider sphere) return new ObstacleSpawnShape(1, sphere.center.x, sphere.radius, sphere.radius + Mathf.Abs(sphere.center.z), 0f);
        if(collider is BoxCollider box) return new ObstacleSpawnShape(1, box.center.x, box.size.x * 0.5f, box.size.z * 0.5f + Mathf.Abs(box.center.z), 0f);
        throw new InvalidOperationException("此障碍物需要实现生成占用描述。");
    }

    protected void Update()
    {
        if(!_initializePending || Initialized) return;
        _initializePending = false;
        try { Init(_track, _viewCamera); }
        catch(Exception error) { Debug.LogError(GetType().Name + " 初始化失败：" + error.Message, this); enabled = false; }
    }

    public virtual void Init(TrackPath track, Camera viewCamera = null)
    {
        if(track == null) throw new ArgumentNullException(nameof(track), "请指定跑道或在首帧前调用 Init。");
        if(track.NeedsBake) throw new InvalidOperationException("请先生成跑道。");
        if(!NonNegativeFinite(_outOfViewDelay)) throw new InvalidOperationException("视野延时必须为非负有限数值。");
        Initialized = false; _initializePending = false;
        CacheComponents();
        _track = track; _viewCamera = viewCamera != null ? viewCamera : Camera.main;
        var projected = track.Project(transform.position);
        _lane = track.GetLane(transform.position);
        _pathPosition = new MovementPathPosition(projected.Distance, track.GetLaneOffset(_lane));
        track.Evaluate(_pathPosition.Distance, _pathPosition.Offset, out var ground, out _);
        _heightOffset = transform.position.y - ground.y;
        PlaceOnTrack(_pathPosition.Offset);
        _hasBeenSeen = false; _invisibleTime = 0f;
        ResetVisibilityCheckSchedule();
        OnInitialized();
        Initialized = true; _initializePending = false;
    }

    private void CacheComponents()
    {
        if(_body == null) _body = GetComponent<Rigidbody>();
        if(_trigger == null) _trigger = GetComponent<Collider>();
        if(_body == null || _trigger == null) throw new InvalidOperationException("需要 Rigidbody 和触发器 Collider。");
        if(_renderers == null) _renderers = GetComponentsInChildren<Renderer>(true);
        _body.useGravity = false; _body.isKinematic = true; _body.interpolation = RigidbodyInterpolation.Interpolate;
        _trigger.isTrigger = true; _trigger.enabled = true;
    }

    protected virtual void OnInitialized() { }
    protected virtual void Step(float deltaTime) { }
    protected virtual bool CanHit(RunnerEffects runner) => true;

    protected virtual bool DamagesRunner => true;
    protected virtual void OnRunnerContact(RunnerEffects runner) { }

    protected void PlaceOnTrack(float offset)
    {
        _pathPosition = new MovementPathPosition(_pathPosition.Distance, offset);
        _track.Evaluate(_pathPosition.Distance, offset, out var ground, out var forward);
        _body.position = ground + Vector3.up * _heightOffset;
        _body.rotation = Quaternion.LookRotation(forward, Vector3.up);
    }

    protected void MoveAlongTrack(float speed, float deltaTime, float laneSpeed = 0f)
    {
        _track.EvaluateMove(_pathPosition, speed * deltaTime, _lane, laneSpeed * deltaTime, out _pathPosition, out var destination, out var forward);
        _body.MovePosition(destination + Vector3.up * _heightOffset);
        _body.MoveRotation(Quaternion.LookRotation(forward, Vector3.up));
    }

    protected void FixedUpdate()
    {
        if(Initialized) Step(Time.fixedDeltaTime);
    }

    protected void LateUpdate()
    {
        if(!Initialized || !VisibilityCleanupEnabled || _viewCamera == null || !_viewCamera.isActiveAndEnabled) return;
        float now = Time.time;
        if(now < _nextVisibilityCheck) return;
        float elapsed = now - _lastVisibilityCheck;
        _lastVisibilityCheck = now;
        _nextVisibilityCheck = now + VisibilityCheckInterval;
        if(IsInPlayerView()) { _hasBeenSeen = true; _invisibleTime = 0f; return; }
        if(!_hasBeenSeen) return;
        _invisibleTime += elapsed;
        if(_invisibleTime >= _outOfViewDelay) Recycle();
    }

    private void ResetVisibilityCheckSchedule()
    {
        _lastVisibilityCheck = Time.time;
        float phase = ((uint)GetInstanceID() & 7u) * (VisibilityCheckInterval / 8f);
        _nextVisibilityCheck = Time.time + phase;
    }

    protected bool IsInPlayerView()
    {
        Plane[] planes = GetFrustumPlanes(_viewCamera);
        if(_renderers.Length == 0)
        {
            var bounds = _trigger.enabled ? _trigger.bounds : new Bounds(transform.position, Vector3.zero);
            return GeometryUtility.TestPlanesAABB(planes, bounds);
        }
        foreach(var renderer in _renderers)
            if(renderer != null && renderer.enabled && renderer.gameObject.activeInHierarchy && (_viewCamera.cullingMask & (1 << renderer.gameObject.layer)) != 0 && GeometryUtility.TestPlanesAABB(planes, renderer.bounds)) return true;
        return false;
    }

    private static Plane[] GetFrustumPlanes(Camera camera)
    {
        if(ActivePlaneFrame != Time.frameCount || !ReferenceEquals(ActivePlaneCamera, camera))
        {
            GeometryUtility.CalculateFrustumPlanes(camera, ActivePlanes);
            ActivePlaneCamera = camera;
            ActivePlaneFrame = Time.frameCount;
        }
        return ActivePlanes;
    }

    protected void OnTriggerEnter(Collider other)
    {
        if(!Initialized || !isActiveAndEnabled || !_trigger.enabled || other.isTrigger) return;
        var runner = other.GetComponentInParent<RunnerEffects>();
        if(runner == null || !runner.isActiveAndEnabled || !CanHit(runner)) return;

        if(ConsumeTriggerOnHit) _trigger.enabled = false;
        if(DamagesRunner && runner.GetComponentInParent<Player>() != null) GameState.Instance.TryDamage();
        OnRunnerContact(runner);
    }

    protected virtual void OnDisable() { Initialized = false; ActiveInstances.Remove(this); }
    protected static bool NonNegativeFinite(float value) => value >= 0f && !float.IsInfinity(value);
}
