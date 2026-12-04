using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Splines;

public static class TrackAuthoring
{
    public const string PrefabPath = "Assets/GameRes/Prefabs/Environments/ConfigurableTrack.prefab";

    [MenuItem("Jianghu/跑道/创建可编辑跑道")]
    public static void CreateInScene()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if(prefab == null) prefab = CreateDefaultPrefab();
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        Undo.RegisterCreatedObjectUndo(instance, "创建跑道");
        Selection.activeGameObject = instance;
    }

    public static GameObject CreateDefaultPrefab()
    {
        if(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null)
            throw new InvalidOperationException("默认跑道预制体已存在，不会覆盖。");
        Scene preview = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject("ConfigurableTrack");
            SceneManager.MoveGameObjectToScene(root, preview);
            var spline = root.AddComponent<SplineContainer>();
            spline.Spline = CreateOval();
            var path = root.AddComponent<TrackPath>();
            var pathData = new SerializedObject(path);
            pathData.FindProperty("_centerline").objectReferenceValue = spline;
            pathData.ApplyModifiedPropertiesWithoutUndo();
            TrackNodeEditing.Enable(path);
            var builder = root.AddComponent<TrackBuilder>();
            var data = new SerializedObject(builder);
            data.FindProperty("_path").objectReferenceValue = path;
            SetMaterial(data, "_surfaceMaterial", "TrackRed");
            SetMaterial(data, "_alternateSurfaceMaterial", "TrackRedAlternate");
            SetMaterial(data, "_markingMaterial", "LaneWhite");
            SetMaterial(data, "_edgeMaterial", "EdgeGray");
            SetMaterial(data, "_shoulderMaterial", "ApronGray");
            data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally { EditorSceneManager.ClosePreviewScene(preview); }

        GameObject contents = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            TrackMeshBuilder.Generate(contents.GetComponent<TrackBuilder>());
            PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(contents); }
        return AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
    }

    public static Spline CreateOval()
    {
        const float half = 22.5f, radius = 20.55f, y = 0.02f;
        float handle = radius * 0.55228475f;
        var knots = new[]
        {
            new BezierKnot(new Vector3(-half, y, radius), new Vector3(-handle, 0, 0), new Vector3(15, 0, 0)),
            new BezierKnot(new Vector3(half, y, radius), new Vector3(-15, 0, 0), new Vector3(handle, 0, 0)),
            new BezierKnot(new Vector3(half + radius, y, 0), new Vector3(0, 0, handle), new Vector3(0, 0, -handle)),
            new BezierKnot(new Vector3(half, y, -radius), new Vector3(handle, 0, 0), new Vector3(-15, 0, 0)),
            new BezierKnot(new Vector3(-half, y, -radius), new Vector3(15, 0, 0), new Vector3(-handle, 0, 0)),
            new BezierKnot(new Vector3(-half - radius, y, 0), new Vector3(0, 0, -handle), new Vector3(0, 0, handle))
        };
        var spline = new Spline(knots, true);
        spline.SetTangentMode(TangentMode.Broken);
        return spline;
    }

    private static void SetMaterial(SerializedObject data, string field, string material)
    {
        data.FindProperty(field).objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>("Assets/GameRes/RunTestTrack/" + material + ".mat");
    }
}
