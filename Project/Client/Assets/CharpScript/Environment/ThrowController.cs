using UnityEngine;

internal sealed class ThrowController
{
    // 同跑道正前方进入这个距离才允许掀人。
    private const float Reach = 3f;
    // 掀不骑车同学要扣的生命值。
    private const int HealthCost = 1;

    private readonly Player _player;
    private readonly TrackPath _track;
    private readonly GameUI _ui;
    private readonly FollowCamera _camera;
    private Obstacle _target;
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

    // 判定区内有骑车同学就先掀车，没有才掀不骑车同学。
    private Obstacle FindTarget()
    {
        if(!_player.TryPredictMovement(0f, out MovementPathPosition playerPosition, out _, out _)) return null;

        Obstacle nearest = null;
        float nearestGap = float.PositiveInfinity;
        Obstacle pedestrian = null;
        float pedestrianGap = float.PositiveInfinity;
        bool canPay = GameState.Instance.Health > HealthCost;
        var active = Obstacle.Active;
        for(int i = 0; i < active.Count; i++)
        {
            Obstacle obstacle = active[i];
            if(obstacle is not IThrowable throwable || throwable.Thrown || !obstacle.IsReady || !obstacle.isActiveAndEnabled) continue;
            if(!InReach(obstacle, playerPosition, out float gap)) continue;

            if(!throwable.ThrowCostsHealth)
            {
                if(gap >= nearestGap) continue;
                nearest = obstacle;
                nearestGap = gap;
                continue;
            }

            if(!canPay || gap >= pedestrianGap) continue;
            pedestrian = obstacle;
            pedestrianGap = gap;
        }

        return nearest != null ? nearest : pedestrian;
    }

    private bool InReach(Obstacle obstacle, MovementPathPosition playerPosition, out float gap)
    {
        ObstacleSpawnShape shape = obstacle.GetSpawnShape(_track);
        float center = obstacle.PathPosition.Offset + shape.CenterOffset;
        float halfWidth = Mathf.Max(shape.HalfWidth, _track.LaneWidth * 0.5f);
        gap = _track.GetSignedDistance(playerPosition.Distance, obstacle.PathPosition.Distance);
        return Mathf.Abs(center - playerPosition.Offset) <= halfWidth && gap > 0f && gap <= Reach;
    }

    private void OnThrowRequested()
    {
        if(_target is not IThrowable target) return;

        _target = null;
        _available = false;
        _ui.SetThrowAvailable(false);
        if(target.ThrowCostsHealth && !GameState.Instance.TrySpendHealth(HealthCost)) return;

        _ui.PlayThrowFeedback();
        _camera.Shake();
        _player.PlayThrowAnimation();
        target.Throw(_track);
        if(!target.ThrowCostsHealth) GameState.Instance.CountThrow();
    }
}
