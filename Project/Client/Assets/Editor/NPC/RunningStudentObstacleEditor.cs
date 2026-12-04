using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(RunningStudentObstacle)), CanEditMultipleObjects]
public sealed class RunningStudentObstacleEditor : Editor
{
    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox("挂在角色根节点并指定已生成的跑道。首次可见后，连续离开玩家相机视野达到延时才销毁。", MessageType.Info);
        serializedObject.Update();
        using(new EditorGUI.DisabledScope(Application.isPlaying))
        {
            Draw("_track", "跑道");
            Draw("_viewCamera", "玩家相机");
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_modelSlots"), new GUIContent("模型挂点"), true);
            Draw("_speed", "慢跑速度（米/秒）");
            Draw("_outOfViewDelay", "离开视野后回收/销毁（秒）");
            Draw("_collisionPauseDuration", "碰撞暂停时长（秒）");
        }
        serializedObject.ApplyModifiedProperties();
    }

    private void Draw(string name, string label)
    {
        var property = serializedObject.FindProperty(name);
        EditorGUILayout.PropertyField(property, new GUIContent(label, property.tooltip));
    }
}
