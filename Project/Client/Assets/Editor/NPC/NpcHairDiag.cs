using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 长发诊断：把情侣女生预制体实例化到空场景，打印 HairLong 的世界坐标/包围盒，
/// 并渲染正面、背面、头部特写，用来确认头发到底在不在头上。
/// 批处理：Unity.exe -batchmode -quit -projectPath <工程> -executeMethod NpcHairDiag.Run
/// </summary>
public static class NpcHairDiag
{
    private const string PrefabPath = "Assets/GameRes/Prefabs/Characters/npc_couple_female.prefab";
    // 注意：不能写工程内的 Temp，那是 Unity 的临时目录，退出时会被清掉
    private const string OutDir = "E:/1FairyOnTheTree/CampusRunSimulator/Temp/hair";

    /// <summary>批处理入口：先重新生成 NPC 预制体，再诊断渲染。</summary>
    public static void RebuildAndDiag()
    {
        HotUpdate.Utility.Editor.CampusNpcSetup.Run();
        Run();
    }

    [MenuItem("Jianghu/NPC/诊断长发")]
    public static void Run()
    {
        Directory.CreateDirectory(OutDir);
        var sb = new StringBuilder();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null)
        {
            Debug.LogError("[Diag] 找不到 " + PrefabPath);
            return;
        }

        var go = Object.Instantiate(prefab);
        go.transform.position = Vector3.zero;
        go.transform.rotation = Quaternion.identity;

        var head = FindDeep(go.transform, "Head");
        var hair = FindDeep(go.transform, "HairLong");

        sb.AppendLine("=== Head 骨骼 ===");
        if (head == null) sb.AppendLine("!! 找不到 Head");
        else
        {
            sb.AppendLine("worldPos: " + head.position.ToString("F4"));
            sb.AppendLine("lossyScale: " + head.lossyScale.ToString("F4"));
            sb.AppendLine("euler: " + head.rotation.eulerAngles.ToString("F2"));
        }

        sb.AppendLine();
        sb.AppendLine("=== HairLong ===");
        if (hair == null) sb.AppendLine("!! 预制体里没有 HairLong 节点");
        else
        {
            var mr = hair.GetComponent<MeshRenderer>();
            var mf = hair.GetComponent<MeshFilter>();
            sb.AppendLine("父节点: " + (hair.parent != null ? hair.parent.name : "null"));
            sb.AppendLine("activeInHierarchy: " + hair.gameObject.activeInHierarchy);
            sb.AppendLine("localPos: " + hair.localPosition.ToString("F4") +
                          "  localScale: " + hair.localScale.ToString("F4"));
            sb.AppendLine("worldPos: " + hair.position.ToString("F4"));
            sb.AppendLine("lossyScale: " + hair.lossyScale.ToString("F4"));
            sb.AppendLine("euler: " + hair.rotation.eulerAngles.ToString("F2"));
            if (mr != null)
            {
                sb.AppendLine("renderer.enabled=" + mr.enabled + "  isVisible=" + mr.isVisible);
                sb.AppendLine("material=" + (mr.sharedMaterial != null
                    ? mr.sharedMaterial.name + "  shader=" + mr.sharedMaterial.shader.name
                    : "null"));
                sb.AppendLine("worldBounds center=" + mr.bounds.center.ToString("F4") +
                              "  size=" + mr.bounds.size.ToString("F4"));
                sb.AppendLine("距 Head 中心: " + (head != null ? (mr.bounds.center - head.position).magnitude.ToString("F4") : "-"));
            }

            if (mf != null && mf.sharedMesh != null)
            {
                var mesh = mf.sharedMesh;
                sb.AppendLine("mesh=" + mesh.name + "  verts=" + mesh.vertexCount + "  subMesh=" + mesh.subMeshCount);
                sb.AppendLine("mesh.bounds center=" + mesh.bounds.center.ToString("F4") +
                              "  size=" + mesh.bounds.size.ToString("F4"));
            }
        }

        sb.AppendLine();
        sb.AppendLine("=== 槽位 SMR ===");
        foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            sb.AppendLine(smr.name + "  mesh=" + (smr.sharedMesh != null ? smr.sharedMesh.name : "null") +
                          "  boundsCenter=" + smr.bounds.center.ToString("F3") +
                          "  size=" + smr.bounds.size.ToString("F3"));
        }

        Debug.Log(sb.ToString());
        File.WriteAllText(Path.Combine(OutDir, "diag.txt"), sb.ToString());

        Render(go, head, outDir: OutDir);
        Object.DestroyImmediate(go);
        Debug.Log("[Diag] 完成，输出 " + OutDir);
    }

    /// <summary>渲染游戏里实际用到的情侣障碍物（两人同框），确认女生头发在游戏视角下成立。</summary>
    public static void CoupleShot()
    {
        Directory.CreateDirectory(OutDir);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/GameRes/Prefabs/Created/WalkingCoupleObstacle.prefab");
        if (prefab == null)
        {
            Debug.LogError("[Diag] 找不到情侣障碍物预制体");
            return;
        }

        var go = Object.Instantiate(prefab);
        go.transform.position = Vector3.zero;
        go.transform.rotation = Quaternion.identity;

        var bounds = new Bounds(Vector3.zero, Vector3.zero);
        var first = true;
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            if (r is SkinnedMeshRenderer smr && smr.sharedMesh == null) continue;
            if (first)
            {
                bounds = r.bounds;
                first = false;
            }
            else
            {
                bounds.Encapsulate(r.bounds);
            }
        }

        Debug.Log("[Diag] 情侣包围盒 center=" + bounds.center + " size=" + bounds.size);

        var lightGo = new GameObject("DiagLight");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.3f;
        lightGo.transform.rotation = Quaternion.Euler(42f, 152f, 0f);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.42f, 0.44f, 0.48f);

        var camGo = new GameObject("DiagCam");
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.20f, 0.22f, 0.26f);
        cam.nearClipPlane = 0.02f;
        cam.farClipPlane = 40f;

        // 按横竖两个方向都要装得下来算距离，否则两人同框会被裁掉
        const float fov = 32f;
        const int w = 640, h = 760;
        var halfFov = fov * 0.5f * Mathf.Deg2Rad;
        var needW = bounds.size.x * h / w;
        var dist = Mathf.Max(bounds.size.y, needW) / (2f * Mathf.Tan(halfFov)) * 1.15f;
        Shot(cam, bounds.center, Vector3.forward, dist, fov, w, h, Path.Combine(OutDir, "couple_front.png"));
        Shot(cam, bounds.center, new Vector3(1.2f, 0.25f, 1f), dist, fov, w, h, Path.Combine(OutDir, "couple_three_quarter.png"));
        Shot(cam, bounds.center, Vector3.back, dist, fov, w, h, Path.Combine(OutDir, "couple_back.png"));

        Object.DestroyImmediate(camGo);
        Object.DestroyImmediate(lightGo);
        Object.DestroyImmediate(go);
        Debug.Log("[Diag] 情侣渲染完成，输出 " + OutDir);
    }

    private static void Render(GameObject go, Transform head, string outDir)
    {
        // 灯光与环境
        var lightGo = new GameObject("DiagLight");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.3f;
        lightGo.transform.rotation = Quaternion.Euler(42f, 152f, 0f);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.42f, 0.44f, 0.48f);

        var camGo = new GameObject("DiagCam");
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.20f, 0.22f, 0.26f);
        cam.nearClipPlane = 0.02f;
        cam.farClipPlane = 30f;

        var body = new Bounds(new Vector3(0f, 0.95f, 0f), new Vector3(0.8f, 1.9f, 0.8f));

        // 全身：+Z(正面) / -Z(背面)
        Shot(cam, body.center, Vector3.forward, 3.4f, 32f, 480, 760, Path.Combine(outDir, "full_front.png"));
        Shot(cam, body.center, Vector3.back, 3.4f, 32f, 480, 760, Path.Combine(outDir, "full_back.png"));

        // 头部特写：四个方位
        Vector3 hc = head != null ? head.position + new Vector3(0f, 0.04f, 0f) : new Vector3(0f, 1.56f, 0f);
        Shot(cam, hc, Vector3.forward, 0.85f, 24f, 520, 520, Path.Combine(outDir, "head_front.png"));
        Shot(cam, hc, Vector3.back, 0.85f, 24f, 520, 520, Path.Combine(outDir, "head_back.png"));
        Shot(cam, hc, Vector3.right, 0.85f, 24f, 520, 520, Path.Combine(outDir, "head_left.png"));
        Shot(cam, hc, new Vector3(1f, 0.35f, 1f), 0.85f, 24f, 520, 520, Path.Combine(outDir, "head_three_quarter.png"));

        Object.DestroyImmediate(camGo);
        Object.DestroyImmediate(lightGo);
    }

    private static void Shot(Camera cam, Vector3 focus, Vector3 dir, float dist, float fov,
        int w, int h, string path)
    {
        cam.transform.position = focus + dir.normalized * dist;
        cam.transform.LookAt(focus);
        cam.fieldOfView = fov;
        cam.aspect = (float)w / h;

        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 4;
        cam.targetTexture = rt;
        cam.Render();

        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = prev;

        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        cam.targetTexture = null;
        rt.Release();
        Object.DestroyImmediate(rt);
    }

    private static Transform FindDeep(Transform root, string name)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == name) return t;
        }

        return null;
    }
}
