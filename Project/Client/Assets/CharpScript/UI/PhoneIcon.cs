using System;
using UnityEngine;
using UnityEngine.UI;

[AddComponentMenu("UI/Phone Icon")]
[RequireComponent(typeof(CanvasRenderer))]
public sealed class PhoneIcon : MaskableGraphic
{
    [Serializable]
    public sealed class StrokePath
    {
        public Vector2[] points;
    }

    [SerializeField] private StrokePath[] _paths = Array.Empty<StrokePath>();
    [SerializeField] private float _strokeWidth = 1.8f;
    [SerializeField] private float _viewBox = 24f;

    public void SetPaths(StrokePath[] paths, float strokeWidth, float viewBox)
    {
        _paths = paths;
        _strokeWidth = strokeWidth;
        _viewBox = viewBox;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = rectTransform.rect;
        float scale = Mathf.Min(rect.width, rect.height) / _viewBox;
        float radius = _strokeWidth * scale * 0.5f;
        Vector2 origin = rect.center + new Vector2(-_viewBox, _viewBox) * scale * 0.5f;

        foreach(StrokePath path in _paths)
        {
            for(int i = 0; i < path.points.Length; i++)
            {
                Vector2 point = origin + Vector2.Scale(path.points[i], new Vector2(scale, -scale));
                AddDisc(mesh, point, radius);
                if(i == 0) continue;

                Vector2 previous = origin + Vector2.Scale(path.points[i - 1], new Vector2(scale, -scale));
                Vector2 direction = (point - previous).normalized;
                Vector2 normal = new Vector2(-direction.y, direction.x) * radius;
                int first = mesh.currentVertCount;
                AddVertex(mesh, previous - normal);
                AddVertex(mesh, previous + normal);
                AddVertex(mesh, point + normal);
                AddVertex(mesh, point - normal);
                mesh.AddTriangle(first, first + 1, first + 2);
                mesh.AddTriangle(first, first + 2, first + 3);
            }
        }
    }

    private void AddDisc(VertexHelper mesh, Vector2 center, float radius)
    {
        const int segments = 10;
        int first = mesh.currentVertCount;
        AddVertex(mesh, center);
        for(int i = 0; i <= segments; i++)
        {
            float angle = i * Mathf.PI * 2f / segments;
            AddVertex(mesh, center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
        }
        for(int i = 0; i < segments; i++)
            mesh.AddTriangle(first, first + i + 1, first + i + 2);
    }

    private void AddVertex(VertexHelper mesh, Vector2 point)
    {
        UIVertex vertex = UIVertex.simpleVert;
        vertex.position = point;
        vertex.color = color;
        mesh.AddVert(vertex);
    }
}
