using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(TrackPath))]
public sealed class TrackPathEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUI.BeginDisabledGroup(Application.isPlaying);
        var path = (TrackPath)target;
        if(path.NodeSource == null)
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_centerline"), new GUIContent("中心线"));
        else
            EditorGUILayout.ObjectField("节点来源", path.NodeSource, typeof(TrackNodePath), false);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_laneCount"), new GUIContent("跑道数量"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_laneWidth"), new GUIContent("每道宽度（米）"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_sampleSpacing"), new GUIContent("采样间距（米）"));
        EditorGUI.EndDisabledGroup();
        serializedObject.ApplyModifiedProperties();
        using(new EditorGUI.DisabledScope(Application.isPlaying))
        {
            if(path.NodeSource == null && GUILayout.Button("启用节点组合编辑（保留当前形状）"))
            {
                try { TrackNodeEditing.Select(TrackNodeEditing.Enable(path)); }
                catch(System.Exception exception) { Debug.LogError(exception.Message, path); }
            }
        }
    }

    private void OnSceneGUI()
    {
        var path = (TrackPath)target;
        if(Event.current.type != EventType.Repaint || !path.Closed || path.NeedsBake) return;

        DrawSpawnRing(path, true, new Color(1f, 0.65f, 0.15f));
        DrawSpawnRing(path, false, new Color(0.2f, 0.9f, 1f));
    }

    private static void DrawSpawnRing(TrackPath path, bool outside, Color color)
    {
        if(!path.TryEvaluateSpawnPoint(0f, outside, out var start, out _)) return;

        int segments = Mathf.Min(path.SampleCount - 1, 256);
        float step = path.Length / segments;
        Vector3 previous = start;
        using(new Handles.DrawingScope(color))
        {
            for(int i = 1; i < segments; i++)
            {
                path.TryEvaluateSpawnPoint(i * step, outside, out var point, out _);
                Handles.DrawLine(previous, point);
                previous = point;
            }

            Handles.DrawLine(previous, start);
        }
    }
}
