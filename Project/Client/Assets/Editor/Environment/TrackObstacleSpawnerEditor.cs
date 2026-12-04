using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(TrackObstacleSpawner))]
public sealed class TrackObstacleSpawnerEditor : Editor
{
    private static readonly string[] Modes = { "稀疏", "正常", "困难" };
    private static readonly string[] ModeFields = { "Enabled", "BaseChance", "ChanceGrowth", "Duration", "Cooldown", "SpawnInterval", "Count" };
    private static readonly Dictionary<string, string> Labels = new Dictionary<string, string>
    {
        {"_player", "目标玩家"}, {"_viewCamera", "玩家相机"}, {"_obstacles", "障碍物种类与权重"},
        {"_sparse", "稀疏"}, {"_normal", "正常"}, {"_hard", "困难"}, {"_modeCheckInterval", "模式抽取间隔（秒）"},
        {"_spawnAhead", "前方距离（最小/最大米）"}, {"_reactionTime", "反应时间（秒）"}, {"_safetyMargin", "安全余量（米）"},
        {"_maxAlive", "同时存在数量上限"}, {"_maxLifetime", "最长存在时间（秒）"}, {"_placementAttempts", "每个名额的布局尝试次数"},
        {"_useFixedSeed", "使用固定随机种子"}, {"_seed", "随机种子"}, {"Enabled", "启用"}, {"BaseChance", "初始概率（%）"},
        {"ChanceGrowth", "每秒增加概率（百分点）"}, {"Duration", "持续时间（秒）"}, {"Cooldown", "结束后冷却（秒）"},
        {"SpawnInterval", "生成间隔（秒）"}, {"Count", "每次数量（最小/最大）"}
    };

    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox("三种持续模式互斥，未进入的可用模式累积概率至100%；结束后进入各自冷却。布局不安全时跳过生成，始终优先保留可到达的连续空道。", MessageType.Info);
        serializedObject.Update();
        using(new EditorGUI.DisabledScope(Application.isPlaying))
        {
            var property = serializedObject.GetIterator();
            bool enter = true;
            while(property.NextVisible(enter))
            {
                enter = false;
                if(property.name == "m_Script") continue;
                if(property.name == "_obstacles") DrawEntries(property);
                else if(property.name == "_sparse" || property.name == "_normal" || property.name == "_hard") DrawMode(property);
                else Draw(property);
            }
        }
        serializedObject.ApplyModifiedProperties();
        var spawner = (TrackObstacleSpawner)target;
        if(Application.isPlaying && spawner.Scheduler != null)
        {
            var scheduler = spawner.Scheduler;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("当前模式", scheduler.ActiveMode < 0 ? "等待抽取" : Modes[scheduler.ActiveMode]);
            EditorGUILayout.LabelField("剩余持续时间", scheduler.Remaining.ToString("F1") + " 秒");
            for(int i = 0; i < 3; i++) EditorGUILayout.LabelField(Modes[i], scheduler.Chance(i).ToString("F1") + "%　冷却 " + scheduler.CooldownRemaining(i).ToString("F1") + " 秒");
            EditorGUILayout.LabelField("对象池", spawner.PoolsReady ? "开局预热完成" : "未就绪");
            EditorGUILayout.LabelField("生成 / 存活 / 安全跳过 / 池满跳过", spawner.SpawnedCount + " / " + spawner.AliveCount + " / " + spawner.RejectedCount + " / " + spawner.LimitedCount);
            Repaint();
        }
    }

    private static void Draw(SerializedProperty property)
    {
        string label = Labels.TryGetValue(property.name, out var text) ? text : property.displayName;
        EditorGUILayout.PropertyField(property, new GUIContent(label, property.tooltip), true);
    }

    private void DrawEntries(SerializedProperty entries)
    {
        entries.isExpanded = EditorGUILayout.Foldout(entries.isExpanded, Labels["_obstacles"], true);
        if(!entries.isExpanded) return;
        using(new EditorGUI.IndentLevelScope())
        {
            int size = Mathf.Max(0, EditorGUILayout.IntField("种类数量", entries.arraySize));
            if(size != entries.arraySize) entries.arraySize = size;
            for(int i = 0; i < entries.arraySize; i++)
            {
                var entry = entries.GetArrayElementAtIndex(i);
                EditorGUILayout.PropertyField(entry.FindPropertyRelative("Prefab"), new GUIContent("障碍物 " + (i + 1)));
                EditorGUILayout.PropertyField(entry.FindPropertyRelative("Weight"), new GUIContent("抽取权重"));
                EditorGUILayout.PropertyField(entry.FindPropertyRelative("MaxAlive"), new GUIContent("上限 / 预热数量", "同一跑道上的同类障碍最大同时存在数量；开局按此数量预热，0表示禁用。"));
                if(Application.isPlaying)
                {
                    var spawner = (TrackObstacleSpawner)target;
                    EditorGUILayout.LabelField("跑道存活 / 池内闲置", spawner.TypeAliveCount(i) + " / " + spawner.PoolIdleCount(i));
                }
            }
        }
    }

    private static void DrawMode(SerializedProperty property)
    {
        property.isExpanded = EditorGUILayout.Foldout(property.isExpanded, Labels[property.name], true);
        if(!property.isExpanded) return;
        using(new EditorGUI.IndentLevelScope())
            foreach(string field in ModeFields) Draw(property.FindPropertyRelative(field));
    }
}
