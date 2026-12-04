using System;
using UnityEngine;
using UnityEngine.AddressableAssets;

[Serializable]
public sealed class ObstacleSpawnEntry
{
    [InspectorName("障碍物预制体")] public AssetReferenceGameObject Prefab;
    [InspectorName("抽取权重"), Min(0f)] public float Weight = 1f;
    [InspectorName("同时存在上限"), Range(0, 64)] public int MaxAlive = 4;
}
