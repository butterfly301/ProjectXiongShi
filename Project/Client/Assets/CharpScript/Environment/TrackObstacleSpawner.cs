using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent, RequireComponent(typeof(TrackPath)), DefaultExecutionOrder(200)]
public sealed class TrackObstacleSpawner : MonoBehaviour
{
    // 难度曲线：跑满这些米数达到生成密度上限，骑车同学的权重同步涨到满值。
    private const float DensityRampMeters = 600f;
    private const float MaxDensityScale = 1.7f;
    private const float CyclistWeightStart = 0.4f;

    [SerializeField, InspectorName("目标玩家")] private Player _player;
    [SerializeField, InspectorName("玩家相机")] private Camera _viewCamera;
    [SerializeField, InspectorName("障碍物种类与权重")] private ObstacleSpawnEntry[] _obstacles = Array.Empty<ObstacleSpawnEntry>();
    [SerializeField, InspectorName("稀疏")] private ObstacleDensitySettings _sparse = new ObstacleDensitySettings();
    [SerializeField, InspectorName("正常")] private ObstacleDensitySettings _normal = new ObstacleDensitySettings { BaseChance = 40f, Duration = 18f, Cooldown = 8f, SpawnInterval = 2.5f, Count = new Vector2Int(1, 2) };
    [SerializeField, InspectorName("困难")] private ObstacleDensitySettings _hard = new ObstacleDensitySettings { BaseChance = 10f, ChanceGrowth = 3f, Duration = 10f, Cooldown = 25f, SpawnInterval = 1.5f, Count = new Vector2Int(2, 3) };
    [SerializeField, InspectorName("模式抽取间隔（秒）"), Min(0.1f)] private float _modeCheckInterval = 1f;
    [SerializeField, InspectorName("前方生成距离（最小/最大米）")] private Vector2 _spawnAhead = new Vector2(18f, 32f);
    [SerializeField, InspectorName("反应时间（秒）"), Min(0f)] private float _reactionTime = 0.6f;
    [SerializeField, InspectorName("碰撞安全余量（米）"), Min(0f)] private float _safetyMargin = 0.1f;
    [SerializeField, InspectorName("同时存在数量上限"), Range(1, 64)] private int _maxAlive = 24;
    [SerializeField, InspectorName("最长存在时间（秒）"), Min(1f)] private float _maxLifetime = 30f;
    [SerializeField, InspectorName("每个名额的布局尝试次数"), Range(1, 32)] private int _placementAttempts = 12;
    [SerializeField, InspectorName("使用固定随机种子")] private bool _useFixedSeed;
    [SerializeField, InspectorName("随机种子")] private int _seed = 12345;
    private TrackPath _track;
    private System.Random _random;
    private ObstacleModeScheduler _scheduler;
    private ObstacleSpawnSafety _safety;
    private Transform _container;
    private readonly List<Spawned> _spawned = new List<Spawned>(32);
    private Obstacle[] _templates;
    private string[] _poolKeys;
    private int[] _alivePerType;
    private bool _pending;
    private float _nextSpawn;
    private int _lastMode = -1;

    private readonly struct Spawned
    {
        public readonly Obstacle Instance;
        public readonly float CreatedAt;
        public readonly int TypeIndex;
        public Spawned(Obstacle instance, int typeIndex) { Instance = instance; TypeIndex = typeIndex; CreatedAt = Time.time; }
    }

    public ObstacleModeScheduler Scheduler => _scheduler;
    public int AliveCount => _spawned.Count;
    public int SpawnedCount { get; private set; }
    public int RejectedCount { get; private set; }
    public int LimitedCount { get; private set; }
    public bool PoolsReady { get; private set; }
    public bool PoolInitializationFailed { get; private set; }

    private void OnEnable()
    {
        _pending = true;
        if(!Application.isPlaying) return;
        try { PreparePools(); }
        catch(Exception error) { Debug.LogError("障碍物对象池初始化失败：" + error.Message, this); enabled = false; }
    }

    public void PreparePools()
    {
        if(_spawned.Count != 0) throw new InvalidOperationException("预热前须先归还此生成器的活动实例。");
        PoolsReady = false; PoolInitializationFailed = true;
        _track = GetComponent<TrackPath>();
        if(_obstacles == null || _obstacles.Length == 0) throw new InvalidOperationException("请配置障碍物资源和数量上限。");
        _templates = new Obstacle[_obstacles.Length];
        _poolKeys = new string[_obstacles.Length];
        _alivePerType = new int[_obstacles.Length];
        _spawned.Capacity = Mathf.Max(_spawned.Capacity, _maxAlive);
        for(int i = 0; i < _obstacles.Length; i++)
        {
            var entry = _obstacles[i];
            if(entry == null || !(entry.Weight >= 0f && entry.Weight < float.PositiveInfinity) || entry.MaxAlive < 0 || entry.MaxAlive > 64) throw new InvalidOperationException("权重须为非负有限数，每类上限须为0–64。");
            if(entry.MaxAlive == 0) continue;
            if(entry.Prefab == null || !entry.Prefab.RuntimeKeyIsValid()) throw new InvalidOperationException("请指定已登记到 Addressables 的障碍物预制体。");
            string key = entry.Prefab.RuntimeKey.ToString();
            for(int j = 0; j < i; j++) if(_poolKeys[j] == key) throw new InvalidOperationException("同一个障碍物资源不能重复配置。");
            var root = PoolMgr.Instance.Prewarm(key, entry.MaxAlive);
            var prefab = root.GetComponent<Obstacle>();
            if(prefab == null || !(prefab is RunningStudentObstacle || prefab is WalkingCoupleObstacle || prefab is FallenLeavesObstacle || prefab is StrayFootballObstacle || prefab is CyclistObstacle) || prefab.transform.localScale != Vector3.one || !prefab.gameObject.activeSelf || !prefab.enabled) throw new InvalidOperationException("请使用启用且根节点缩放为1的五类障碍物预制体。");
            for(int j = 0; j < i; j++) if(_templates[j] != null && _templates[j].GetType() == prefab.GetType()) throw new InvalidOperationException("每一种障碍物只能配置一项上限。");
            var shape = prefab.GetSpawnShape(_track);
            if(!(shape.HalfWidth > 0f && shape.HalfWidth < float.PositiveInfinity) || !(shape.HalfLength > 0f && shape.HalfLength < float.PositiveInfinity) || !(shape.Speed >= 0f && shape.Speed < float.PositiveInfinity)) throw new InvalidOperationException("障碍物占用尺寸或速度无效。");
            _poolKeys[i] = key; _templates[i] = prefab;
        }
        PoolsReady = true; PoolInitializationFailed = false;
    }

    public int TypeAliveCount(int index)
    {
        if(_templates == null || index < 0 || index >= _templates.Length || _templates[index] == null) return 0;
        int count = 0;
        var type = _templates[index].GetType();
        var active = Obstacle.Active;
        for(int i = 0; i < active.Count; i++)
            if(active[i] != null && active[i].Track == _track && active[i].GetType() == type) count++;
        return count;
    }

    public int PoolIdleCount(int index)
    {
        if(_poolKeys == null || index < 0 || index >= _poolKeys.Length || _poolKeys[index] == null) return 0;
        return PoolMgr.Instance.TryGetCounts(_poolKeys[index], out _, out int idle) ? idle : 0;
    }

    public void Init(Player player, Camera viewCamera = null)
    {
        _track = GetComponent<TrackPath>();
        if(player == null || !player.IsInitialized || !ReferenceEquals(player.MovementPath, _track)) throw new InvalidOperationException("生成器需要已初始化且使用此跑道的玩家。");
        if(_track.NeedsBake || _track.LaneCount < 2) throw new InvalidOperationException("请先生成至少两道的跑道，留出无需跳跃的躲避空间。");
        if(!(_spawnAhead.x > 0f && _spawnAhead.y >= _spawnAhead.x && _spawnAhead.y < float.PositiveInfinity) || (_track.Closed && _spawnAhead.y >= _track.Length * 0.45f) || !(_reactionTime >= 0f && _reactionTime < float.PositiveInfinity) || !(_maxLifetime > 0f && _maxLifetime < float.PositiveInfinity) || _maxAlive < 1 || _maxAlive > 64 || _placementAttempts < 1 || _placementAttempts > 32) throw new InvalidOperationException("生成距离、反应时间、生命周期或数量限制无效；闭环前方距离须小于周长45%。");
        if(!(player.SpeedCeiling > 0f) || !(player.LaneChangeSpeed > 0f)) throw new InvalidOperationException("生成器需要玩家具备前进和换道速度。");
        Cleanup();
        PreparePools();
        _player = player; _viewCamera = viewCamera != null ? viewCamera : Camera.main;
        _random = new System.Random(_useFixedSeed ? _seed : Environment.TickCount);
        _scheduler = new ObstacleModeScheduler(new[] { _sparse, _normal, _hard }, _modeCheckInterval, _random);
        _safety = new ObstacleSpawnSafety(_track, player.Effects, player.CollisionRadius, _safetyMargin);
        _container = new GameObject("GeneratedObstacles").transform;
        // 不挂在场景跑道下，保证停用/卸载跑道时能先归还实例，避免层级停用中重设父节点。
        DontDestroyOnLoad(_container.gameObject);
        _lastMode = -1; SpawnedCount = 0; RejectedCount = 0; LimitedCount = 0; _pending = false;
    }

    private void LateUpdate()
    {
        try
        {
            if(_pending) Init(_player, _viewCamera);
            Prune();
            // 眩晕/道歉暂停期间停止调度和概率计时，已有障碍物继续自己的行为。
            if(!_player.isActiveAndEnabled || _player.IsPaused) return;
            _scheduler.Tick(Time.deltaTime);
            if(_scheduler.ActiveMode != _lastMode) { _lastMode = _scheduler.ActiveMode; _nextSpawn = _scheduler.Clock; }
            var mode = _scheduler.Current;
            if(mode == null || _scheduler.Clock < _nextSpawn) return;
            _nextSpawn = _scheduler.Clock + mode.SpawnInterval / Mathf.Lerp(1f, MaxDensityScale, Mathf.Clamp01(_player.DistanceMeters / DensityRampMeters));
            int count = _random.Next(mode.Count.x, mode.Count.y + 1);
            for(int i = 0; i < count && _spawned.Count < _maxAlive; i++) TrySpawn();
        }
        catch(Exception error)
        {
            Debug.LogError("障碍物生成器停止：" + error.Message, this);
            enabled = false;
        }
    }

    private bool TypeAvailable(int index) => _templates[index] != null && _alivePerType[index] < _obstacles[index].MaxAlive && TypeAliveCount(index) < _obstacles[index].MaxAlive;

    private int ChooseType()
    {
        double total = 0d;
        for(int i = 0; i < _obstacles.Length; i++) if(TypeAvailable(i)) total += WeightOf(i);
        if(total <= 0d) return -1;
        double value = _random.NextDouble() * total;
        for(int i = 0; i < _obstacles.Length; i++)
        {
            if(!TypeAvailable(i) || WeightOf(i) <= 0f) continue;
            value -= WeightOf(i);
            if(value < 0d) return i;
        }
        return -1;
    }

    private float WeightOf(int index)
    {
        float weight = _obstacles[index].Weight;
        if(_templates[index] is not CyclistObstacle) return weight;
        return weight * Mathf.Lerp(CyclistWeightStart, 1f, Mathf.Clamp01(_player.DistanceMeters / DensityRampMeters));
    }

    private void TrySpawn()
    {
        if(!_player.TryPredictMovement(0f, out var playerPosition, out _, out _)) return;
        // 一次抽取一种类型；安全拒绝不会偷偷改抽其它类型，权重语义保持稳定。
        int typeIndex = ChooseType();
        if(typeIndex < 0) { LimitedCount++; return; }
        var prefab = _templates[typeIndex];
        var shape = prefab.GetSpawnShape(_track);
        if(shape.LaneCount > _track.LaneCount) { RejectedCount++; return; }
        for(int attempt = 0; attempt < _placementAttempts; attempt++)
        {
            MovementPathPosition placement;
            if(prefab is StrayFootballObstacle football)
            {
                if(!_player.TryPredictMovement(football.WarningDuration, out placement, out _, out _)) break;
            }
            else
            {
                float ahead = Mathf.Lerp(_spawnAhead.x, _spawnAhead.y, (float)_random.NextDouble());
                float distance = playerPosition.Distance + ahead;
                if(!_track.Closed && distance + shape.HalfLength >= _track.Length) continue;
                int lane = _random.Next(_track.LaneCount - shape.LaneCount + 1);
                placement = new MovementPathPosition(distance, _track.GetLaneOffset(lane));
            }

            if(!_safety.CanSpawn(prefab, placement, playerPosition, _reactionTime, _player.LaneChangeSpeed, _player.SpeedCeiling))
            {
                if(prefab is StrayFootballObstacle) break;
                continue;
            }

            _track.Evaluate(placement.Distance, placement.Offset, out var point, out var forward);
            if(!PoolMgr.Instance.TryGet(_poolKeys[typeIndex], out var root, _container)) { LimitedCount++; return; }
            var instance = root.GetComponent<Obstacle>();
            try
            {
                instance.BindPoolLease(this);
                _spawned.Add(new Spawned(instance, typeIndex)); _alivePerType[typeIndex]++;
                instance.transform.SetPositionAndRotation(point, Quaternion.LookRotation(forward));
                if(instance is StrayFootballObstacle ball) ball.Launch(_player, _track, _viewCamera);
                else instance.Init(_track, _viewCamera);
                SpawnedCount++;
            }
            catch { PoolMgr.Instance.Return(_poolKeys[typeIndex], root); throw; }
            return;
        }
        RejectedCount++;
    }

    private void Prune()
    {
        for(int i = _spawned.Count - 1; i >= 0; i--)
        {
            var entry = _spawned[i];
            if(entry.Instance == null) { RemoveRecord(i); continue; }
            if(entry.Instance.isActiveAndEnabled && Time.time - entry.CreatedAt < _maxLifetime) continue;
            entry.Instance.Recycle();
        }
    }

    internal void OnObstacleReturned(Obstacle obstacle)
    {
        for(int i = _spawned.Count - 1; i >= 0; i--)
            if(ReferenceEquals(_spawned[i].Instance, obstacle)) { RemoveRecord(i); return; }
    }

    private void RemoveRecord(int index)
    {
        _alivePerType[_spawned[index].TypeIndex]--;
        _spawned.RemoveAt(index);
    }

    private void OnDisable() { _pending = false; _scheduler = null; Cleanup(); }
    private void Cleanup()
    {
        for(int i = _spawned.Count - 1; i >= 0; i--)
        {
            var entry = _spawned[i];
            if(entry.Instance != null) entry.Instance.Recycle();
            else RemoveRecord(i);
        }
        if(_container != null) { _container.gameObject.SetActive(false); Destroy(_container.gameObject); _container = null; }
    }
}
