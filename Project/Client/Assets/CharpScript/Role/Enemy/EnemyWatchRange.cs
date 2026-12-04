using UnityEngine;

internal readonly struct EnemyWatchRange
{
    private readonly float _laneOffset;
    private readonly float _halfWidth;
    private readonly float _radius;
    private readonly float _halfAngle;
    private readonly float _cosine;
    private readonly Vector3 _right;

    internal Vector3 Origin { get; }
    internal Vector3 Forward { get; }

    internal EnemyWatchRange(TrackPath track, MovementPathPosition station, float radius, float angle)
    {
        _laneOffset = track.GetLaneOffset(track.GetLaneAtOffset(station.Offset));
        _halfWidth = track.LaneWidth * 0.5f;
        _radius = Mathf.Min(radius, Mathf.Abs(station.Offset - _laneOffset) + _halfWidth);
        _halfAngle = angle * 0.5f * Mathf.Deg2Rad;
        _cosine = Mathf.Cos(_halfAngle);

        track.Evaluate(station.Distance, station.Offset, out var origin, out _);
        track.Evaluate(station.Distance, _laneOffset, out var laneCenter, out _);
        Origin = origin;
        Forward = (laneCenter - origin).normalized;
        _right = Vector3.Cross(Vector3.up, Forward);
    }

    internal bool Contains(MovementPathPosition position, Vector3 worldPosition)
    {
        if(Mathf.Abs(position.Offset - _laneOffset) > _halfWidth) return false;

        Vector3 offset = worldPosition - Origin;
        offset.y = 0f;
        float distanceSquared = offset.sqrMagnitude;
        return distanceSquared <= _radius * _radius && Vector3.Dot(Forward, offset) >= Mathf.Sqrt(distanceSquared) * _cosine;
    }

    internal Vector3 EvaluateArc(float fraction)
    {
        float angle = (fraction * 2f - 1f) * _halfAngle;
        return Origin + (_right * Mathf.Sin(angle) + Forward * Mathf.Cos(angle)) * _radius;
    }
}
