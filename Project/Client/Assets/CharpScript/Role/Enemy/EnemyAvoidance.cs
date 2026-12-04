using UnityEngine;

internal sealed class EnemyAvoidance
{
    private const float Margin = 0.12f;

    private readonly TrackPath _track;
    private readonly RunnerEffects _effects;
    private readonly float _radius;

    public EnemyAvoidance(TrackPath track, RunnerEffects effects, float radius)
    {
        _track = track;
        _effects = effects;
        _radius = radius;
    }

    public bool CanUseLane(MovementPathPosition position, int lane, float speed, float laneSpeed, float horizon,
        float availableProgress, float playerProgressSpeed) =>
        CanUseLane(position, lane, speed, laneSpeed, horizon, availableProgress, playerProgressSpeed, _radius, null);

    public bool CanPushStudent(RunningStudentObstacle student, int lane, Player player, MovementPathPosition playerPosition)
    {
        if(lane < 0 || lane >= _track.LaneCount) return false;

        MovementPathPosition position = student.PathPosition;
        float laneSpeed = student.PushLaneSpeed;
        float target = _track.GetLaneOffset(lane);
        float duration = Mathf.Abs(target - position.Offset) / laneSpeed;
        Vector3 scale = student.transform.lossyScale;
        float radius = student.GetSpawnShape(_track).HalfWidth * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
        if(!CanUseLane(position, lane, student.CurrentSpeed, laneSpeed, duration, float.PositiveInfinity, 0f, radius, student)) return false;

        float lateralClearance = radius + player.CollisionRadius + Margin;
        float progressScale = _track.GetProgressSpeed(position, 1f);
        float playerScale = _track.GetProgressSpeed(playerPosition, 1f);
        float distance = _track.GetSignedDistance(position.Distance, playerPosition.Distance);
        float relativeSpeed = player.ForwardSpeed * playerScale - student.CurrentSpeed * progressScale;
        float from = 0f, to = duration;
        if(!TimeInRange(distance, relativeSpeed, lateralClearance * Mathf.Max(progressScale, playerScale), ref from, ref to)) return true;

        // 玩家在推挤结束前仍能继续换道，给可到达的横向空间留余量。
        float startOffset = Mathf.MoveTowards(position.Offset, target, laneSpeed * from);
        float endOffset = Mathf.MoveTowards(position.Offset, target, laneSpeed * to);
        return !TouchesLane(playerPosition.Offset, lateralClearance + player.LaneChangeSpeed * to, startOffset, endOffset);
    }

    private bool CanUseLane(MovementPathPosition position, int lane, float speed, float laneSpeed, float horizon,
        float availableProgress, float playerProgressSpeed, float radius, Obstacle movingObstacle)
    {
        float targetOffset = _track.GetLaneOffset(lane);
        float progressScale = _track.GetProgressSpeed(position, 1f);
        float progressSpeed = speed * progressScale;
        // 到达追击距离下限后，敌人的纵向进度上限随玩家向前移动。
        float limitAt = progressSpeed > playerProgressSpeed
            ? Mathf.Min(horizon, availableProgress / (progressSpeed - playerProgressSpeed))
            : horizon;
        var active = Obstacle.Active;

        for(int i = 0; i < active.Count; i++)
        {
            var obstacle = active[i];
            if(obstacle == movingObstacle || obstacle.Track != _track || !obstacle.isActiveAndEnabled || !obstacle.IsThreatTo(_effects)) continue;

            float from = 0f, to = horizon;
            if(obstacle is StrayFootballObstacle football)
            {
                from = football.WarningDuration * (1f - football.Progress);
                if(from > horizon) continue;
                to = Mathf.Min(horizon, from + Time.fixedDeltaTime);
            }

            var shape = obstacle.GetSpawnShape(_track);
            var scale = obstacle.transform.lossyScale;
            float width = shape.HalfWidth * Mathf.Abs(scale.x);
            float center = obstacle.PathPosition.Offset + shape.CenterOffset * scale.x;
            float firstOffset = Mathf.MoveTowards(position.Offset, targetOffset, laneSpeed * from);
            float lastOffset = Mathf.MoveTowards(position.Offset, targetOffset, laneSpeed * to);
            float lateralClearance = width + radius + Margin;
            if(!TouchesLane(center, lateralClearance, firstOffset, lastOffset)) continue;

            float gap = _track.GetSignedDistance(position.Distance, obstacle.PathPosition.Distance);
            float obstacleScale = _track.GetProgressSpeed(obstacle.PathPosition, 1f);
            float length = shape.HalfLength * Mathf.Abs(scale.z);
            float clearance = (length + radius + Margin) * Mathf.Max(progressScale, obstacleScale);
            float obstacleSpeed = obstacle.CurrentSpeed * obstacleScale;
            if(from <= limitAt && Crosses(gap, obstacleSpeed - progressSpeed, from, Mathf.Min(to, limitAt))) return false;
            if(to > limitAt && Crosses(gap - availableProgress, obstacleSpeed - playerProgressSpeed, Mathf.Max(from, limitAt), to)) return false;

            bool Crosses(float distance, float relativeSpeed, float start, float end)
            {
                if(!TimeInRange(distance, relativeSpeed, clearance, ref start, ref end)) return false;

                float startOffset = Mathf.MoveTowards(position.Offset, targetOffset, laneSpeed * start);
                float endOffset = Mathf.MoveTowards(position.Offset, targetOffset, laneSpeed * end);
                return TouchesLane(center, lateralClearance, startOffset, endOffset);
            }
        }

        return true;
    }

    private static bool TouchesLane(float center, float clearance, float start, float end) =>
        center + clearance >= Mathf.Min(start, end) && center - clearance <= Mathf.Max(start, end);

    private static bool TimeInRange(float gap, float relativeSpeed, float clearance, ref float from, ref float to)
    {
        if(Mathf.Abs(relativeSpeed) < 0.0001f) return Mathf.Abs(gap) <= clearance;

        float start = (-clearance - gap) / relativeSpeed;
        float end = (clearance - gap) / relativeSpeed;
        from = Mathf.Max(from, Mathf.Min(start, end));
        to = Mathf.Min(to, Mathf.Max(start, end));
        return from <= to;
    }
}
