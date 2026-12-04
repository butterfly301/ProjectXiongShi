using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(PosterBoard))]
public sealed class PosterBoardEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_width"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_height"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_clearance"));
        if(serializedObject.ApplyModifiedProperties())
        {
            var board = (PosterBoard)target;
            Transform[] parts = board.GetComponentsInChildren<Transform>(true);
            Undo.RecordObjects(parts, "调整宣传板尺寸");
            board.ApplyDimensions();
            foreach(Transform part in parts)
            {
                PrefabUtility.RecordPrefabInstancePropertyModifications(part);
                EditorUtility.SetDirty(part);
            }
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(board.gameObject.scene);
        }
    }
}
