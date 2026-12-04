using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(Obstacle), true), CanEditMultipleObjects]
public sealed class ObstacleEditor : Editor
{
    private static readonly Dictionary<string, string> Labels = new Dictionary<string, string>
    {
        {"_track", "跑道"}, {"_viewCamera", "玩家相机"}, {"_outOfViewDelay", "离开视野后回收/销毁（秒）"},
        {"_speed", "散步速度（米/秒）"}, {"_escapeSpeed", "逃跑速度（米/秒）"}, {"_stunDuration", "眩晕时长（秒）"},
        {"_slowMultiplier", "速度倍率"}, {"_slowDuration", "减速持续（秒）"}, {"_patchLength", "落叶长度（米）"},
        {"_targetPlayer", "预测目标玩家"}, {"_warningDuration", "预警和飞行时长（秒）"},
        {"_warningStartRadius", "红圈初始半径（米）"}, {"_warningMinRadius", "红圈最小半径（米）"},
        {"_ballRadius", "足球半径（米）"}, {"_incomingOffset", "足球来向偏移（米）"}, {"_arcHeight", "飞行弧高（米）"}
    };

    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox("使用已生成的跑道；足球还需指定已初始化的玩家。落点生成后锁定，后续操作或新碰撞会改变实际到达位置。", MessageType.Info);
        serializedObject.Update();
        using(new EditorGUI.DisabledScope(Application.isPlaying))
        {
            var property = serializedObject.GetIterator();
            bool enter = true;
            while(property.NextVisible(enter))
            {
                enter = false;
                if(property.name == "m_Script") continue;
                string label = Labels.TryGetValue(property.name, out string value) ? value : property.displayName;
                EditorGUILayout.PropertyField(property, new GUIContent(label, property.tooltip), true);
            }
        }
        serializedObject.ApplyModifiedProperties();
    }
}
