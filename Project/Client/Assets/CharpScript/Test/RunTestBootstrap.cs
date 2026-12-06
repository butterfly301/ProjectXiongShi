using UnityEngine;

[DefaultExecutionOrder(100)]
public class RunTestBootstrap : MonoBehaviour
{
    [SerializeField] private Player _player;
    [SerializeField] private TrackPath _track;
    [SerializeField] private FollowCamera _camera;
    [SerializeField] private GameUI _gameUI;
    [SerializeField, Min(0f)] private float _startDistance = 19.5f;
    [SerializeField, Min(0)] private int _startLane = 2;
    private ThrowController _throws;
    private TrackObstacleSpawner _spawner;
    private Vector3 _startPosition;
    private Vector3 _startForward;

    private void Awake() => _gameUI.gameObject.SetActive(false);

    private void Start()
    {
        var spawner = _track.GetComponent<TrackObstacleSpawner>();
        if(spawner != null && spawner.PoolInitializationFailed)
            throw new System.InvalidOperationException("障碍物对象池初始化失败，玩家未启动。请先修正生成器配置。");
        _spawner = spawner;

        var builder = _track.GetComponent<TrackBuilder>();
        if(builder != null && builder.NeedsRebuild)
            throw new System.InvalidOperationException("请先生成 RunTest 跑道。");

        _track.Evaluate(_startDistance, _track.GetLaneOffset(_startLane), out Vector3 position, out Vector3 forward);
        var controller = _player.GetComponent<CharacterController>();
        bool enabled = controller.enabled;
        controller.enabled = false;
        _startPosition = position + Vector3.up * 0.06f;
        _startForward = forward;
        _player.transform.SetPositionAndRotation(_startPosition, Quaternion.LookRotation(forward, Vector3.up));
        controller.enabled = enabled;
        var canvas = UIMgr.GetCanvas(gameObject.scene);
        if(!canvas.TryGetComponent<UIMgr>(out _)) canvas.gameObject.AddComponent<UIMgr>();
        _gameUI.StartRequested += OnStartRequested;
        _gameUI.RestartRequested += OnRestartRequested;
        GameMgr.StartRun(_player, _track, _camera, _gameUI);
        _throws = new ThrowController(_player, _track, _gameUI, _camera);
    }

    private void LateUpdate()
    {
        _throws?.Tick();
    }

    private void OnDisable()
    {
        _throws?.Release();
        _throws = null;
    }

    private void OnStartRequested() => GameMgr.StartRunning(_player);

    private void OnRestartRequested()
    {
        _player.Restart(_startPosition, _startForward, _startLane);
        _camera.Init(_player.transform);
        _spawner?.Restart();
        GameMgr.Restart(_player);
    }

    private void OnDestroy()
    {
        _gameUI.StartRequested -= OnStartRequested;
        _gameUI.RestartRequested -= OnRestartRequested;
        GameState.Instance.EndRun(_player);
    }
}
