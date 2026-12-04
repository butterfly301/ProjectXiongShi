using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 按跑道实际尺寸搭出操场：地面分层、矩形围栏、北侧看台、四角灯杆、内场球门与附属件。
// 每个场建模块先包一层空物体存成预制体，模型作为子物体承担偏移，场景里只动空物体。
public static class SportsFieldBuilder
{
    private const string RootName = "SportsField";
    private const string ModelDir = "Assets/GameRes/Models/SportsField/";
    private const string TrackDir = "Assets/GameRes/RunTestTrack/";
    private const string PartDir = "Assets/GameRes/Prefabs/SportsField";

    // 围栏外包半轴，比外圈 48.1 × 25.6 各留出通道。
    private const float FenceHalfX = 54f;
    private const float FenceHalfZ = 36f;
    // 所有场建模块的标称宽度。
    private const float Module = 4f;
    // 看台所在长边的 Z 坐标。
    private const float StandZ = 30f;
    // 围栏内地坪高度，低于外圈 0.025，高于大地面。
    private const float LotY = -0.06f;

    [MenuItem("Jianghu/操场/搭建操场")]
    public static void Build()
    {
        TrackPath path = Object.FindObjectOfType<TrackPath>();
        if(path == null)
        {
            Debug.LogError("场景里没有跑道，先创建或拖入 ConfigurableTrack。");
            return;
        }

        GameObject old = GameObject.Find(RootName);
        if(old != null)
            Object.DestroyImmediate(old);

        GameObject root = new GameObject(RootName);
        root.transform.position = path.transform.position;

        BuildGround(root.transform);
        BuildFence(root.transform);
        BuildStand(root.transform);
        BuildLights(root.transform);
        BuildProps(root.transform);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("操场搭建完成：" + RootName);
    }

    // 供命令行批处理调用。
    public static void BuildFromCommandLine()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/RunTest.unity");
        Build();
        EditorSceneManager.SaveScene(scene);
        Debug.Log("操场已写入场景。");
    }

    // 空物体做根，模型挂在下层承担偏移与朝向；预制体只存这一层。
    private static GameObject Part(string partName, string glbFile)
    {
        Directory.CreateDirectory(PartDir);
        string assetPath = PartDir + "/" + partName + ".prefab";
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if(prefab != null)
            return prefab;

        GameObject root = new GameObject(partName);
        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(Load(glbFile));
        model.name = Path.GetFileNameWithoutExtension(glbFile);
        model.transform.SetParent(root.transform, false);

        prefab = PrefabUtility.SaveAsPrefabAsset(root, assetPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static void BuildGround(Transform root)
    {
        Transform group = Group(root, "Ground");

        Mesh infield = AssetDatabase.LoadAssetAtPath<Mesh>(TrackDir + "Infield.asset");
        Mesh apron = AssetDatabase.LoadAssetAtPath<Mesh>(TrackDir + "OuterApron.asset");
        Material green = AssetDatabase.LoadAssetAtPath<Material>(TrackDir + "InfieldGreen.mat");
        Material gray = AssetDatabase.LoadAssetAtPath<Material>(TrackDir + "ApronGray.mat");

        MeshObject("Infield", group, infield, green, new Vector3(0f, 0f, 0f));
        MeshObject("Apron", group, apron, gray, new Vector3(0f, -0.025f, 0f));

        GameObject lot = GameObject.CreatePrimitive(PrimitiveType.Plane);
        lot.name = "FenceLot";
        Object.DestroyImmediate(lot.GetComponent<Collider>());
        lot.transform.SetParent(group, false);
        lot.transform.localPosition = new Vector3(0f, LotY, 0f);
        lot.transform.localScale = new Vector3(FenceHalfX * 0.2f, 1f, FenceHalfZ * 0.2f);
        lot.GetComponent<MeshRenderer>().sharedMaterial = gray;
        GameObjectUtility.SetStaticEditorFlags(lot, StaticEditorFlags.BatchingStatic);
    }

    private static void BuildFence(Transform root)
    {
        Transform group = Group(root, "Fence");
        GameObject rail = Part("FenceRail", "perimeter-rail.glb");
        GameObject corner = Part("FenceCorner", "perimeter-corner.glb");

        int alongX = Mathf.RoundToInt(FenceHalfX * 2f / Module);
        for(int i = 0; i < alongX; i++)
        {
            float x = -FenceHalfX + Module * (i + 0.5f);
            Place(rail, group, "Rail_N_" + i, new Vector3(x, 0f, FenceHalfZ), 0f);
            Place(rail, group, "Rail_S_" + i, new Vector3(x, 0f, -FenceHalfZ), 180f);
        }

        int alongZ = Mathf.RoundToInt(FenceHalfZ * 2f / Module);
        for(int i = 0; i < alongZ; i++)
        {
            float z = -FenceHalfZ + Module * (i + 0.5f);
            Place(rail, group, "Rail_E_" + i, new Vector3(FenceHalfX, 0f, z), 90f);
            Place(rail, group, "Rail_W_" + i, new Vector3(-FenceHalfX, 0f, z), 270f);
        }

        Place(corner, group, "Corner_SW", new Vector3(-FenceHalfX, 0f, -FenceHalfZ), 0f);
        Place(corner, group, "Corner_SE", new Vector3(FenceHalfX, 0f, -FenceHalfZ), 90f);
        Place(corner, group, "Corner_NE", new Vector3(FenceHalfX, 0f, FenceHalfZ), 180f);
        Place(corner, group, "Corner_NW", new Vector3(-FenceHalfX, 0f, FenceHalfZ), 270f);
    }

    private static void BuildStand(Transform root)
    {
        Transform group = Group(root, "Stand");
        GameObject bay = Part("StandBay", "seated-stand-bay.glb");
        GameObject stair = Part("StairAisle", "stand-stair-aisle.glb");
        GameObject backRail = Part("BackRailing", "stand-rear-railing.glb");

        const int bays = 15;
        float span = Module * bays;
        for(int i = 0; i < bays; i++)
        {
            float x = -span * 0.5f + Module * (i + 0.5f);
            Place(bay, group, "Bay_" + i.ToString("00"), new Vector3(x, 0f, StandZ), 0f);
            Place(backRail, group, "BackRail_" + i.ToString("00"), new Vector3(x, 0f, StandZ + 1.24f), 0f);
        }

        Place(stair, group, "Stair_W", new Vector3(-span * 0.5f - 0.6f, 0f, StandZ), 0f);
        Place(stair, group, "Stair_E", new Vector3(span * 0.5f + 0.6f, 0f, StandZ), 0f);
    }

    private static void BuildLights(Transform root)
    {
        Transform group = Group(root, "Lights");
        GameObject mast = Part("FloodlightMast", "floodlight-mast.glb");

        float[] xs = { -50f, 50f };
        float[] zs = { -32f, 32f };
        for(int i = 0; i < xs.Length; i++)
        {
            for(int j = 0; j < zs.Length; j++)
            {
                Vector3 pos = new Vector3(xs[i], 0f, zs[j]);
                float yaw = Mathf.Atan2(-pos.x, -pos.z) * Mathf.Rad2Deg;
                Place(mast, group, "Mast_" + i + "_" + j, pos, yaw);
            }
        }
    }

    private static void BuildProps(Transform root)
    {
        Transform group = Group(root, "Props");

        GameObject goal = Part("Goal", "full-size-goal.glb");
        Place(goal, group, "Goal_W", new Vector3(-32f, 0f, 0f), 90f);
        Place(goal, group, "Goal_E", new Vector3(32f, 0f, 0f), 270f);

        GameObject board = Part("Scoreboard", "scoreboard.glb");
        Place(board, group, "Scoreboard", new Vector3(0f, 0f, -30f), 180f);

        GameObject dugout = Part("Dugout", "dugout-shelter.glb");
        Place(dugout, group, "Dugout_W", new Vector3(-12f, 0f, 13.5f), 0f);
        Place(dugout, group, "Dugout_E", new Vector3(12f, 0f, 13.5f), 0f);

        GameObject gate = Part("PedestrianGate", "pedestrian-gate.glb");
        Place(gate, group, "Gate", new Vector3(-22.5f, 0f, FenceHalfZ), 180f);

        GameObject flag = Part("CornerFlag", "corner-flag.glb");
        float flagX = 28.3f;
        float flagZ = 12.4f;
        Place(flag, group, "Flag_NE", new Vector3(flagX, 0f, flagZ), 0f);
        Place(flag, group, "Flag_NW", new Vector3(-flagX, 0f, flagZ), 0f);
        Place(flag, group, "Flag_SE", new Vector3(flagX, 0f, -flagZ), 0f);
        Place(flag, group, "Flag_SW", new Vector3(-flagX, 0f, -flagZ), 0f);
    }

    private static GameObject Load(string fileName)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + fileName);
        if(prefab == null)
            Debug.LogError("缺少模型：" + ModelDir + fileName);
        return prefab;
    }

    private static GameObject Place(GameObject prefab, Transform parent, string name, Vector3 localPosition, float yaw)
    {
        if(prefab == null)
            return null;

        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        return go;
    }

    private static void MeshObject(string name, Transform parent, Mesh mesh, Material material, Vector3 localPosition)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        MeshFilter filter = go.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;
        MeshRenderer renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
    }

    private static Transform Group(Transform parent, string name)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }
}
