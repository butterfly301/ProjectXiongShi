public readonly struct ObstacleSpawnShape
{
    public readonly int LaneCount;
    public readonly float CenterOffset;
    public readonly float HalfWidth;
    public readonly float HalfLength;
    public readonly float Speed;

    public ObstacleSpawnShape(int laneCount, float centerOffset, float halfWidth, float halfLength, float speed)
    {
        LaneCount = laneCount;
        CenterOffset = centerOffset;
        HalfWidth = halfWidth;
        HalfLength = halfLength;
        Speed = speed;
    }
}
