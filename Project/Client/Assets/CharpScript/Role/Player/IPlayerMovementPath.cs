using UnityEngine;

public interface IPlayerMovementPath
{
    int LaneCount { get; }

    // 跑道编号从玩家左侧向右侧递增。
    int GetLane(Vector3 position);
    MovementPathPosition Project(Vector3 position, float nearDistance = float.NaN, float searchDistance = 3f);
    void EvaluateMove(MovementPathPosition position, float distance, int targetLane, float laneChangeDistance, out MovementPathPosition next, out Vector3 destination, out Vector3 forward);
}
