using UnityEngine;

[DefaultExecutionOrder(100)]
public class RunTestBootstrap : MonoBehaviour
{
    [SerializeField] private Player _player;
    [SerializeField] private TrackPath _track;
    [SerializeField] private RunTestTrack _trackSettings;
    [SerializeField] private FollowCamera _camera;
    [SerializeField] private GameUI _gameUI;
    [SerializeField, Min(0f)] private float _startDistance = 19.5f;
    [SerializeField, Min(0)] private int _startLane = 2;
    [SerializeField, InspectorName("递手机同学")] private NormalStudentSpawner _students;
    [SerializeField, Range(1, 4)] private int _maxPhones = 4;
    [SerializeField, Min(1)] private int _minTargetMeters = 100;
    [SerializeField, Min(1)] private int _maxTargetMeters = 250;
    private EnemySpawner _enemies;

    private void Awake() => _gameUI.gameObject.SetActive(false);

    private void Start()
    {
        var spawner = _track.GetComponent<TrackObstacleSpawner>();
        if(spawner != null && spawner.PoolInitializationFailed)
            throw new System.InvalidOperationException("障碍物对象池初始化失败，玩家未启动。请先修正生成器配置。");

        var builder = _track.GetComponent<TrackBuilder>();
        if(builder != null && builder.NeedsRebuild)
            throw new System.InvalidOperationException("请先生成 RunTest 跑道。");

        _track.Evaluate(_startDistance, _track.GetLaneOffset(_startLane), out Vector3 position, out Vector3 forward);
        var controller = _player.GetComponent<CharacterController>();
        bool enabled = controller.enabled;
        controller.enabled = false;
        _player.transform.SetPositionAndRotation(position + Vector3.up * 0.06f, Quaternion.LookRotation(forward, Vector3.up));
        controller.enabled = enabled;
        var canvas = UIMgr.GetCanvas(gameObject.scene);
        if(!canvas.TryGetComponent<UIMgr>(out _)) canvas.gameObject.AddComponent<UIMgr>();
        GameMgr.StartRun(_player, _track, _camera, _gameUI, _maxPhones, _minTargetMeters, _maxTargetMeters);
        if(_trackSettings.EnemyTestEnabled)
        {
            _enemies = new EnemySpawner(_track, _player, _camera.GetComponent<Camera>(), _trackSettings.MaxEnemies, OnPlayerCaught);
            _enemies.Start();
        }

        _students.Init(_track);
        if(spawner != null) spawner.BindStudents(_students);
    }

    private void LateUpdate()
    {
        _enemies?.Tick();
        _students.Tick(_player);
    }

    private void OnDisable() => _enemies?.ReleaseAll();

    private void OnDestroy() => GameState.Instance.EndRun(_player);

    private static void OnPlayerCaught(Player player)
    {
        // TODO: 游戏流程提供本局失败入口后，在这里转交抓捕结果。
        Debug.Log("玩家被追击保安抓住。", player);
    }
}
