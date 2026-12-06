using UnityEngine;

internal sealed class ThrowController
{
    // 同跑道正前方进入这个距离才允许扔车。
    private const float Reach = 3f;

    private readonly Player _player;
    private readonly TrackPath _track;
    private readonly GameUI _ui;
    private readonly FollowCamera _camera;
    private CyclistObstacle _target;
    private bool _available;

    public ThrowController(Player player, TrackPath track, GameUI ui, FollowCamera camera)
    {
        _player = player;
        _track = track;
        _ui = ui;
        _camera = camera;
        _ui.ThrowRequested += OnThrowRequested;
    }

    public void Release() => _ui.ThrowRequested -= OnThrowRequested;

    public void Tick()
    {
        _target = GameState.Instance.IsRunning ? FindTarget() : null;

        bool available = _target != null;
        if(_available == available) return;

        _available = available;
        _ui.SetThrowAvailable(available);
    }

    private CyclistObstacle FindTarget()
    {
        if(!_player.TryPredictMovement(0f, out MovementPathPosition playerPosition, out _, out _)) return null;

        CyclistObstacle nearest = null;
        float nearestGap = float.PositiveInfinity;
        var active = Obstacle.Active;
        for(int i = 0; i < active.Count; i++)
        {
            if(active[i] is not CyclistObstacle cyclist || cyclist.Thrown || !cyclist.IsReady || !cyclist.isActiveAndEnabled) continue;
            if(Mathf.Abs(cyclist.PathPosition.Offset - playerPosition.Offset) > _track.LaneWidth * 0.5f) continue;

            float gap = _track.GetSignedDistance(playerPosition.Distance, cyclist.PathPosition.Distance);
            if(gap <= 0f || gap > Reach || gap >= nearestGap) continue;

            nearest = cyclist;
            nearestGap = gap;
        }

        return nearest;
    }

    private void OnThrowRequested()
    {
        if(_target == null) return;

        CyclistObstacle target = _target;
        _target = null;
        _available = false;
        _ui.SetThrowAvailable(false);
        _ui.PlayThrowFeedback();
        _camera.Shake();
        _player.PlayThrowAnimation();
        target.Throw(_track);
        GameState.Instance.CountThrow();
    }
}
