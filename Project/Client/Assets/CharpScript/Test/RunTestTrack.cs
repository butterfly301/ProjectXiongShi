using UnityEngine;

[DisallowMultipleComponent]
public sealed class RunTestTrack : MonoBehaviour
{
    [SerializeField, InspectorName("开启敌人测试")] private bool _enableEnemyTest;
    [SerializeField, Min(1), InspectorName("敌人同时存在上限")] private int _maxEnemies = 1;

    public bool EnemyTestEnabled => _enableEnemyTest;
    public int MaxEnemies => _maxEnemies;
}
