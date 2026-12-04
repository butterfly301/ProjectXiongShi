using System;
using UnityEngine;

public sealed class ObstacleSpawnSafety
{
    private readonly TrackPath _track;
    private readonly RunnerEffects _runner;
    private readonly float _radius;
    private readonly float _margin;
    private readonly float _minimumScale;

    private readonly struct Footprint
    {
        public readonly float Distance, Offset, HalfWidth, HalfLength, Speed;
        public Footprint(MovementPathPosition position, ObstacleSpawnShape shape, Vector3 scale)
        {
            Distance = position.Distance;
            Offset = position.Offset + shape.CenterOffset * scale.x;
            float horizontalScale = Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
            HalfWidth = shape.HalfWidth * horizontalScale;
            HalfLength = shape.HalfLength * horizontalScale;
            Speed = shape.Speed;
        }
    }

    public ObstacleSpawnSafety(TrackPath track, RunnerEffects runner, float playerRadius, float margin)
    {
        _track = track; _runner = runner; _radius = playerRadius; _margin = margin;
        _minimumScale = MinimumTravelScale(track);
        if(!(_radius > 0f && _radius < float.PositiveInfinity) || !(margin >= 0f && margin < float.PositiveInfinity)) throw new ArgumentException("玩家半径和安全余量无效。");
        if(_minimumScale < 0.05f) throw new InvalidOperationException("跑道转弯过急或外道折返，无法保证障碍物生成安全。");
    }

    public bool CanSpawn(Obstacle prefab, MovementPathPosition position, MovementPathPosition player, float reactionTime, float laneSpeed, float forwardSpeed)
    {
        if(!(laneSpeed > 0f) || !(forwardSpeed > 0f)) return false;
        var proposed = new Footprint(position, prefab.GetSpawnShape(_track), Vector3.one);
        uint occupied = Mask(proposed);
        var active = Obstacle.Active;
        for(int i = 0; i < active.Count; i++)
        {
            var obstacle = active[i];
            if(!Relevant(obstacle)) continue;
            var existing = Capture(obstacle);
            occupied |= Mask(existing);
            if(Mathf.Abs(_track.GetSignedDistance(existing.Distance, proposed.Distance)) <= (existing.HalfLength + proposed.HalfLength + _margin) / _minimumScale && Mathf.Abs(existing.Offset - proposed.Offset) <= existing.HalfWidth + proposed.HalfWidth + _margin) return false;
        }

        // 整段保留同一条空道，避免各排都留空却形成不可连续通过的交错封锁。
        for(int lane = 0; lane < _track.LaneCount; lane++)
        {
            if((occupied & (1u << lane)) != 0) continue;
            float offset = _track.GetLaneOffset(lane);
            float time = reactionTime + Mathf.Abs(offset - player.Offset) / laneSpeed;
            float travel = forwardSpeed * time / _minimumScale;
            if(_track.Closed && travel + _radius / _minimumScale >= _track.Length * 0.45f) continue;
            if(!CanCross(proposed, player, offset, time, travel)) continue;
            bool reachable = true;
            for(int i = 0; i < active.Count; i++)
            {
                var obstacle = active[i];
                if(Relevant(obstacle) && !CanCross(Capture(obstacle), player, offset, time, travel)) { reachable = false; break; }
            }
            if(reachable) return true;
        }
        return false;
    }

    private bool Relevant(Obstacle obstacle) => obstacle != null && obstacle.isActiveAndEnabled && obstacle.IsReady && obstacle.Track == _track && obstacle.IsThreatTo(_runner);
    private Footprint Capture(Obstacle obstacle) => new Footprint(obstacle.PathPosition, obstacle.GetSpawnShape(_track), obstacle.transform.lossyScale);

    private uint Mask(Footprint shape)
    {
        uint mask = 0;
        for(int lane = 0; lane < _track.LaneCount; lane++)
            if(Mathf.Abs(_track.GetLaneOffset(lane) - shape.Offset) <= shape.HalfWidth + _radius + _margin) mask |= 1u << lane;
        return mask;
    }

    private bool CanCross(Footprint obstacle, MovementPathPosition player, float target, float time, float travel)
    {
        float left = Mathf.Min(player.Offset, target) - _radius - _margin;
        float right = Mathf.Max(player.Offset, target) + _radius + _margin;
        if(obstacle.Offset + obstacle.HalfWidth < left || obstacle.Offset - obstacle.HalfWidth > right) return true;
        float gap = _track.GetSignedDistance(player.Distance, obstacle.Distance);
        float clearance = (obstacle.HalfLength + _radius + _margin) / _minimumScale;
        // 用双方行进距离之和保守估算接近距离，覆盖闭环上从后方绕回的高速障碍。
        float closing = obstacle.Speed * time / _minimumScale + travel;
        if(gap >= 0f)
            return gap > travel + clearance && (!_track.Closed || _track.Length - gap > closing + clearance);
        return gap + closing < -clearance;
    }

    private static float MinimumTravelScale(TrackPath track)
    {
        // TODO: World 模块提供跑道自交校验后接入；这里要求各道不发生空间自交。
        // P(s)+offset*right(s) 的导数下界。覆盖各道及其间换道，不依赖只采样几个车道。
        float extent = Mathf.Abs(track.GetLaneOffset(0)) + track.LaneWidth;
        float minimum = float.PositiveInfinity;
        track.Evaluate(track.GetSampleDistance(0), 0f, out var previous, out var previousForward);
        for(int i = 1; i < track.SampleCount; i++)
        {
            float distance = track.GetSampleDistance(i) - track.GetSampleDistance(i - 1);
            track.Evaluate(track.GetSampleDistance(i), 0f, out var point, out var forward);
            float norm = Mathf.Sqrt(Mathf.Max(0f, (1f + Vector3.Dot(previousForward, forward)) * 0.5f));
            if(norm < 0.001f || distance <= 0f) return 0f;
            float scale = Vector3.Distance(previous, point) / distance - extent * Vector3.Distance(previousForward, forward) / (distance * norm);
            minimum = Mathf.Min(minimum, scale);
            previous = point; previousForward = forward;
        }
        return minimum;
    }
}
