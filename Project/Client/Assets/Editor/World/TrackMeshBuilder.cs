using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class TrackMeshBuilder
{
    public static void Generate(TrackBuilder builder)
    {
        if(Application.isPlaying) throw new InvalidOperationException("请在编辑模式生成跑道。");
        ValidateSettings(builder);
        string folder = OutputFolder(builder);
        TrackPath.BakedData previousPath = builder.Path.CaptureBakedData();
        var meshes = new List<Mesh>();
        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("生成跑道");
        Undo.RecordObjects(new UnityEngine.Object[] { builder, builder.Path }, "生成跑道");
        try
        {
            builder.Path.Bake();
            ValidateBoundaries(builder);
            meshes.Add(BuildSurface(builder));
            meshes.Add(BuildMarkings(builder));
            meshes.Add(BuildSides(builder, true));
            meshes.Add(BuildSides(builder, false));
            MeshFilter[] existing = { builder.Surface, builder.Markings, builder.Edges, builder.Shoulders };
            HashSet<string> sharedPaths = CollectSharedMeshPaths(builder, existing);
            EnsureFolder(folder);
            Transform root = builder.GeneratedRoot;
            if(root == null)
            {
                var created = new GameObject("GeneratedTrack");
                Undo.RegisterCreatedObjectUndo(created, "生成跑道");
                created.transform.SetParent(builder.transform, false);
                root = created.transform;
            }

            var filters = new MeshFilter[4];
            string[] names = { "RunningSurface", "LaneMarkings", "TrackEdges", "Shoulders" };
            for(int i = 0; i < 4; i++)
            {
                Mesh previous = existing[i] != null ? existing[i].sharedMesh : null;
                Mesh mesh = SaveMesh(meshes[i], previous, folder + "/" + names[i] + ".asset", sharedPaths);
                MeshFilter filter = existing[i];
                if(filter == null)
                {
                    var go = new GameObject(names[i], typeof(MeshFilter), typeof(MeshRenderer));
                    Undo.RegisterCreatedObjectUndo(go, "生成跑道");
                    go.transform.SetParent(root, false);
                    filter = go.GetComponent<MeshFilter>();
                }
                Undo.RecordObject(filter, "生成跑道");
                filter.sharedMesh = mesh;
                if(i == 0 || i == 3)
                {
                    var collider = filter.GetComponent<MeshCollider>();
                    if(collider == null) collider = Undo.AddComponent<MeshCollider>(filter.gameObject);
                    Undo.RecordObject(collider, "生成跑道");
                    collider.sharedMesh = null;
                    collider.sharedMesh = mesh;
                    collider.enabled = builder.GenerateColliders && mesh.vertexCount > 0;
                    Record(collider);
                }
                Record(filter);
                filters[i] = filter;
            }
            builder.SetGenerated(root, filters[0], filters[1], filters[2], filters[3]);
            Record(builder);
            Record(builder.Path);
            Record(builder.Path.Centerline);
            ApplyMaterials(builder);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(builder.gameObject.scene);
            Undo.CollapseUndoOperations(undoGroup);
        }
        catch
        {
            builder.Path.RestoreBakedData(previousPath);
            throw;
        }
        finally
        {
            foreach(Mesh mesh in meshes)
                if(mesh != null && !EditorUtility.IsPersistent(mesh)) UnityEngine.Object.DestroyImmediate(mesh);
        }
    }

    public static void ApplyMaterials(TrackBuilder builder)
    {
        MeshFilter[] filters = { builder.Surface, builder.Markings, builder.Edges, builder.Shoulders };
        foreach(var filter in filters)
            if(filter != null) Undo.RecordObject(filter.GetComponent<MeshRenderer>(), "更新跑道材质");
        builder.ApplyMaterials();
        foreach(var filter in filters)
            if(filter != null) Record(filter.GetComponent<MeshRenderer>());
    }

    private static Mesh BuildSurface(TrackBuilder builder)
    {
        var data = new MeshData(2);
        float half = builder.Path.LaneCount * builder.Path.LaneWidth * 0.5f;
        for(int lane = 0; lane < builder.Path.LaneCount; lane++)
            AddStrip(data, builder, -half + lane * builder.Path.LaneWidth, -half + (lane + 1) * builder.Path.LaneWidth, 0f, lane % 2);
        return data.Create("RunningSurface");
    }

    private static Mesh BuildMarkings(TrackBuilder builder)
    {
        var data = new MeshData(1);
        float half = builder.Path.LaneCount * builder.Path.LaneWidth * 0.5f;
        for(int line = 0; line <= builder.Path.LaneCount; line++)
        {
            float center = -half + line * builder.Path.LaneWidth;
            AddStrip(data, builder, Mathf.Max(-half, center - builder.LineWidth * 0.5f), Mathf.Min(half, center + builder.LineWidth * 0.5f), 0.015f, 0);
        }
        if(builder.ShowFinishLine)
        {
            float d = Mathf.Clamp(builder.FinishDistance, 0.1f, builder.Path.Length - 0.1f);
            AddRow(data, builder, d - 0.09f, -half, half, 0.018f);
            AddRow(data, builder, d + 0.09f, -half, half, 0.018f);
            AddQuad(data, data.Vertices.Count - 4, 0);
        }
        return data.Create("LaneMarkings");
    }

    private static Mesh BuildSides(TrackBuilder builder, bool edges)
    {
        var data = new MeshData(1);
        float half = builder.Path.LaneCount * builder.Path.LaneWidth * 0.5f;
        float width = edges ? builder.EdgeWidth : builder.ShoulderWidth;
        if(width > 0f)
        {
            AddStrip(data, builder, -half - width, -half, edges ? 0.004f : -0.045f, 0);
            AddStrip(data, builder, half, half + width, edges ? 0.004f : -0.045f, 0);
        }
        return data.Create(edges ? "TrackEdges" : "Shoulders");
    }

    private static void AddStrip(MeshData data, TrackBuilder builder, float left, float right, float height, int submesh)
    {
        int start = data.Vertices.Count;
        for(int i = 0; i < builder.Path.SampleCount; i++)
        {
            AddRow(data, builder, builder.Path.GetSampleDistance(i), left, right, height);
            if(i > 0) AddQuad(data, start + (i - 1) * 2, submesh);
        }
    }

    private static void AddRow(MeshData data, TrackBuilder builder, float distance, float left, float right, float height)
    {
        builder.Path.EvaluateLocal(distance, left, out Vector3 a, out _);
        builder.Path.EvaluateLocal(distance, right, out Vector3 b, out _);
        data.Vertices.Add(a + Vector3.up * height);
        data.Vertices.Add(b + Vector3.up * height);
        data.Uv.Add(new Vector2(left / builder.TextureWorldSize.x, distance / builder.TextureWorldSize.y));
        data.Uv.Add(new Vector2(right / builder.TextureWorldSize.x, distance / builder.TextureWorldSize.y));
    }

    private static void AddQuad(MeshData data, int a, int submesh)
    {
        var triangles = data.Triangles[submesh];
        triangles.Add(a); triangles.Add(a + 2); triangles.Add(a + 1);
        triangles.Add(a + 2); triangles.Add(a + 3); triangles.Add(a + 1);
    }

    private static void ValidateSettings(TrackBuilder builder)
    {
        if(builder.Path == null) throw new InvalidOperationException("请指定 TrackPath 中心线组件。");
        if(builder.Path.gameObject != builder.gameObject)
            throw new InvalidOperationException("TrackPath 应位于同一个跑道根节点。外部曲线请通过 TrackPath 的中心线字段指定。");
        if(!Positive(builder.TextureWorldSize.x) || !Positive(builder.TextureWorldSize.y) || !Positive(builder.LineWidth))
            throw new InvalidOperationException("纹理重复尺寸和标线宽度必须是有限的正数。");
        if(!NonNegative(builder.EdgeWidth) || !NonNegative(builder.ShoulderWidth) || !NonNegative(builder.FinishDistance))
            throw new InvalidOperationException("边沿、外圈宽度和终点距离必须是有限的非负数。");
        if(builder.ShoulderWidth < builder.EdgeWidth || builder.LineWidth > builder.Path.LaneWidth * 0.5f)
            throw new InvalidOperationException("外圈宽度应不小于边沿宽度，标线不应超过道宽的一半。");
    }

    private static void ValidateBoundaries(TrackBuilder builder)
    {
        TrackPath path = builder.Path;
        if((long)path.SampleCount * (path.LaneCount + 1) * 2 > 500000)
            throw new InvalidOperationException("网格过密，请增大采样间距或减少跑道数量。");
        float half = path.LaneCount * path.LaneWidth * 0.5f + builder.ShoulderWidth;
        int count = path.SampleCount;
        var left = new Vector3[count];
        var right = new Vector3[count];
        for(int i = 0; i < count; i++)
        {
            float distance = path.GetSampleDistance(i);
            path.EvaluateLocal(distance, -half, out left[i], out _);
            path.EvaluateLocal(distance, half, out right[i], out _);
            if(i == 0) continue;
            if(Vector3.Cross(left[i] - left[i - 1], right[i - 1] - left[i - 1]).y <= 0.000001f ||
               Vector3.Cross(right[i] - left[i], right[i - 1] - left[i]).y <= 0.000001f)
                throw new InvalidOperationException("弯道过急，跑道内侧出现折叠，请放缓弯曲或减小宽度。");
        }
        for(int i = 0; i < count - 1; i++)
            for(int j = i + 2; j < count - 1; j++)
            {
                if(path.Closed && i == 0 && j == count - 2) continue;
                if(Intersects(left[i], left[i + 1], left[j], left[j + 1]) || Intersects(right[i], right[i + 1], right[j], right[j + 1]) ||
                   Intersects(left[i], left[i + 1], right[j], right[j + 1]) || Intersects(right[i], right[i + 1], left[j], left[j + 1]))
                    throw new InvalidOperationException("跑道边界发生交叉，请拉开相邻路段或调整宽度。");
            }
    }

    private static bool Intersects(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        if(Mathf.Max(a.x, b.x) < Mathf.Min(c.x, d.x) || Mathf.Max(c.x, d.x) < Mathf.Min(a.x, b.x) ||
           Mathf.Max(a.z, b.z) < Mathf.Min(c.z, d.z) || Mathf.Max(c.z, d.z) < Mathf.Min(a.z, b.z)) return false;
        float abC = Cross(b - a, c - a), abD = Cross(b - a, d - a);
        float cdA = Cross(d - c, a - c), cdB = Cross(d - c, b - c);
        return abC * abD <= 0f && cdA * cdB <= 0f;
    }

    private static float Cross(Vector3 a, Vector3 b) => a.x * b.z - a.z * b.x;
    private static bool Positive(float value) => NonNegative(value) && value > 0f;
    private static bool NonNegative(float value) => !float.IsNaN(value) && !float.IsInfinity(value) && value >= 0f;

    private static string OutputFolder(TrackBuilder builder)
    {
        var id = GlobalObjectId.GetGlobalObjectIdSlow(builder);
        if(id.identifierType == 0 || id.assetGUID.ToString() == "00000000000000000000000000000000")
            throw new InvalidOperationException("请先保存场景或预制体，再生成可持久保存的跑道。");
        return "Assets/GeneratedTracks/" + Hash128.Compute(id.ToString());
    }

    private static void EnsureFolder(string folder)
    {
        string[] parts = folder.Split('/');
        string parent = parts[0];
        for(int i = 1; i < parts.Length; i++)
        {
            string next = parent + "/" + parts[i];
            if(!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(parent, parts[i]);
            parent = next;
        }
    }

    private static HashSet<string> CollectSharedMeshPaths(TrackBuilder builder, MeshFilter[] owned)
    {
        var paths = new HashSet<string>(StringComparer.Ordinal);
        var filters = new HashSet<MeshFilter>(owned);
        var colliders = new HashSet<MeshCollider>();
        foreach(var filter in owned)
            if(filter != null && filter.GetComponent<MeshCollider>() != null) colliders.Add(filter.GetComponent<MeshCollider>());

        foreach(var filter in Resources.FindObjectsOfTypeAll<MeshFilter>())
            if(!filters.Contains(filter) && filter.sharedMesh != null) paths.Add(AssetDatabase.GetAssetPath(filter.sharedMesh));
        foreach(var collider in Resources.FindObjectsOfTypeAll<MeshCollider>())
            if(!colliders.Contains(collider) && collider.sharedMesh != null) paths.Add(AssetDatabase.GetAssetPath(collider.sharedMesh));

        // 未加载的场景、预制体和配置也可能持有旧网格，不能只检查当前场景。
        string owner = AssetDatabase.GUIDToAssetPath(GlobalObjectId.GetGlobalObjectIdSlow(builder).assetGUID.ToString());
        var otherAssets = new List<string>();
        foreach(string guid in AssetDatabase.FindAssets("t:Scene t:Prefab t:ScriptableObject", new[] { "Assets" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if(path != owner) otherAssets.Add(path);
        }
        if(otherAssets.Count > 0)
            foreach(string dependency in AssetDatabase.GetDependencies(otherAssets.ToArray(), true)) paths.Add(dependency);
        return paths;
    }

    private static Mesh SaveMesh(Mesh mesh, Mesh previous, string path, HashSet<string> sharedPaths)
    {
        string previousPath = AssetDatabase.GetAssetPath(previous);
        string folder = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        if(previousPath.StartsWith(folder + "/", StringComparison.Ordinal)) path = previousPath;
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(existing != null && sharedPaths.Contains(path))
        {
            path = AssetDatabase.GenerateUniqueAssetPath(path);
            existing = null;
        }
        if(existing == null)
        {
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
        Undo.RegisterCompleteObjectUndo(existing, "更新跑道网格");
        EditorUtility.CopySerialized(mesh, existing);
        EditorUtility.SetDirty(existing);
        return existing;
    }

    private static void Record(UnityEngine.Object target)
    {
        EditorUtility.SetDirty(target);
        if(PrefabUtility.IsPartOfPrefabInstance(target)) PrefabUtility.RecordPrefabInstancePropertyModifications(target);
    }

    private sealed class MeshData
    {
        public readonly List<Vector3> Vertices = new List<Vector3>();
        public readonly List<Vector2> Uv = new List<Vector2>();
        public readonly List<int>[] Triangles;

        public MeshData(int submeshes)
        {
            Triangles = new List<int>[submeshes];
            for(int i = 0; i < submeshes; i++) Triangles[i] = new List<int>();
        }

        public Mesh Create(string name)
        {
            for(int i = 0; i < Vertices.Count; i++)
            {
                Vector3 vertex = Vertices[i]; Vector2 uv = Uv[i];
                if(!Finite(vertex.x) || !Finite(vertex.y) || !Finite(vertex.z) || !Finite(uv.x) || !Finite(uv.y))
                    throw new InvalidOperationException("网格或 UV 数值超出范围，请调整道宽或纹理重复尺寸。");
            }
            foreach(var triangles in Triangles)
                for(int i = 0; i < triangles.Count; i += 3)
                {
                    float area = Vector3.Cross(Vertices[triangles[i + 1]] - Vertices[triangles[i]], Vertices[triangles[i + 2]] - Vertices[triangles[i]]).y;
                    if(!Finite(area) || area <= 0f)
                        throw new InvalidOperationException("生成的网格出现折叠或退化三角形，请调整中心线、道宽或标线宽度。");
                }
            var mesh = new Mesh { name = name, indexFormat = Vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(Vertices);
            mesh.SetUVs(0, Uv);
            mesh.subMeshCount = Triangles.Length;
            for(int i = 0; i < Triangles.Length; i++) mesh.SetTriangles(Triangles[i], i, false);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
