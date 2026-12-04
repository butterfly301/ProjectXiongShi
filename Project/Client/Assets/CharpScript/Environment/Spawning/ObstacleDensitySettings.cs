using System;
using UnityEngine;

[Serializable]
public sealed class ObstacleDensitySettings
{
    [InspectorName("启用")] public bool Enabled = true;
    [InspectorName("初始概率（%）"), Range(0f, 100f)] public float BaseChance = 20f;
    [InspectorName("每秒增加概率（百分点）"), Min(0.01f)] public float ChanceGrowth = 5f;
    [InspectorName("持续时间（秒）"), Min(0.1f)] public float Duration = 12f;
    [InspectorName("结束后冷却（秒）"), Min(0f)] public float Cooldown = 10f;
    [InspectorName("生成间隔（秒）"), Min(0.1f)] public float SpawnInterval = 4f;
    [InspectorName("每次生成数量（最小/最大）")] public Vector2Int Count = new Vector2Int(1, 1);

    internal void Validate()
    {
        if(!Enabled) return;
        if(!(BaseChance >= 0f && BaseChance <= 100f) || !PositiveFinite(ChanceGrowth) || !PositiveFinite(Duration) || !(Cooldown >= 0f && Cooldown < float.PositiveInfinity) || !PositiveFinite(SpawnInterval) || Count.x < 1 || Count.y < Count.x || Count.y > 16)
            throw new ArgumentException("密度参数无效：概率0–100，增量/持续/间隔须为正有限数，冷却非负，每次数量1–16。");
    }

    private static bool PositiveFinite(float value) => value > 0f && value < float.PositiveInfinity;
}
