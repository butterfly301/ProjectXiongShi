using UnityEditor;
using UnityEditor.UI;

[CustomEditor(typeof(VirtualList)), CanEditMultipleObjects]
public sealed class VirtualListEditor : ScrollRectEditor
{
    public override void OnInspectorGUI()
    {
        base.OnInspectorGUI();

        serializedObject.Update();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_rowHeight"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_spacing"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_padding"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_bufferRows"));
        serializedObject.ApplyModifiedProperties();
    }
}
