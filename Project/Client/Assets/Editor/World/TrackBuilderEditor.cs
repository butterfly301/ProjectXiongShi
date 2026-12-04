using System;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(TrackBuilder))]
public sealed class TrackBuilderEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var builder = (TrackBuilder)target;
        EditorGUILayout.HelpBox("编辑中心线与道数、道宽后点击生成。材质修改会直接应用；纹理重复尺寸以米为单位。", MessageType.Info);
        serializedObject.Update();
        EditorGUI.BeginDisabledGroup(Application.isPlaying);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_path"), new GUIContent("路径组件"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_shoulderWidth"), new GUIContent("外圈宽度（米）"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_edgeWidth"), new GUIContent("边沿宽度（米）"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_lineWidth"), new GUIContent("标线宽度（米）"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_showFinishLine"), new GUIContent("显示终点线"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_finishDistance"), new GUIContent("终点线距离（米）"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_textureWorldSize"), new GUIContent("纹理重复尺寸（米）", "X：横向；Y：纵向。贴图在材质内设置。"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_generateColliders"), new GUIContent("生成碰撞"));
        EditorGUI.EndDisabledGroup();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_surfaceMaterial"), new GUIContent("路面材质"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_alternateSurfaceMaterial"), new GUIContent("交替道材质"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_markingMaterial"), new GUIContent("标线材质"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_edgeMaterial"), new GUIContent("边沿材质"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_shoulderMaterial"), new GUIContent("外圈材质"));
        if(serializedObject.ApplyModifiedProperties()) TrackMeshBuilder.ApplyMaterials(builder);
        EditorGUILayout.Space();
        if(builder.NeedsRebuild)
            EditorGUILayout.HelpBox("尚未生成，或中心线/几何参数已变化，请更新跑道后再运行。", MessageType.Warning);
        else
            EditorGUILayout.LabelField($"{builder.Path.LaneCount} 道 · 总长 {builder.Path.Length:F2} 米 · 路面宽 {builder.Path.LaneCount * builder.Path.LaneWidth:F2} 米");

        using(new EditorGUI.DisabledScope(Application.isPlaying))
        {
            if(GUILayout.Button("生成 / 更新跑道", GUILayout.Height(30f)))
            {
                try { TrackMeshBuilder.Generate(builder); }
                catch(Exception exception) { Debug.LogError(exception.Message, builder); }
            }
        }
        string editLabel = builder.Path != null && builder.Path.NodeSource != null ? "编辑中心线节点与组合" : "选择中心线（使用场景样条工具编辑）";
        if(builder.Path != null && builder.Path.Centerline != null && GUILayout.Button(editLabel))
        {
            if(builder.Path.NodeSource != null)
            {
                TrackNodeEditing.Select(builder.Path.NodeSource);
                return;
            }
            Selection.activeGameObject = builder.Path.Centerline.gameObject;
            UnityEditor.EditorTools.ToolManager.SetActiveContext<UnityEditor.Splines.SplineToolContext>();
            UnityEditor.EditorTools.ToolManager.SetActiveTool<UnityEditor.Splines.SplineMoveTool>();
            SceneView.FrameLastActiveSceneView();
        }
        if(builder.Surface != null && builder.Surface.sharedMesh != null)
            EditorGUILayout.ObjectField("已生成路面", builder.Surface.sharedMesh, typeof(Mesh), false);
    }
}
