using UnityEngine;

[DisallowMultipleComponent]
public sealed class EnemyAlertView : MonoBehaviour
{
    private const int RangeSegments = 24;
    private static readonly int[] RangeTriangles = CreateRangeTriangles();

    [SerializeField] private MeshFilter _range;
    [SerializeField] private UISlider _marker;

    private readonly Vector3[] _vertices = new Vector3[RangeSegments + 2];
    private Camera _camera;
    private Mesh _rangeMesh;

    private Vector3 RangeLift => Vector3.up * _range.transform.localPosition.y;

    internal void Show(Camera camera, EnemyWatchRange range)
    {
        _camera = camera;
        BuildRange(range);
        SetProgress(0f);
        _range.gameObject.SetActive(true);
        gameObject.SetActive(true);
        FaceCamera();
    }

    internal void SetProgress(float progress) => _marker.SetValueWithoutNotify(progress);
    internal void HideRange() => _range.gameObject.SetActive(false);

    internal void Hide()
    {
        gameObject.SetActive(false);
        _camera = null;
    }

    internal bool IsRangeVisible(Plane[] planes, EnemyWatchRange range)
    {
        var bounds = new Bounds(range.Origin, Vector3.zero);
        for(int i = 0; i <= RangeSegments; i++)
            bounds.Encapsulate(range.EvaluateArc(i / (float)RangeSegments));

        bounds.center += RangeLift;
        return GeometryUtility.TestPlanesAABB(planes, bounds);
    }

    private void LateUpdate() => FaceCamera();
    private void FaceCamera() => _marker.transform.rotation = _camera.transform.rotation;
    private void OnDestroy() => Destroy(_rangeMesh);

    private void BuildRange(EnemyWatchRange range)
    {
        Matrix4x4 worldToLocal = _range.transform.worldToLocalMatrix;
        Vector3 lift = RangeLift;
        _vertices[0] = worldToLocal.MultiplyPoint3x4(range.Origin + lift);
        for(int i = 0; i <= RangeSegments; i++)
            _vertices[i + 1] = worldToLocal.MultiplyPoint3x4(range.EvaluateArc(i / (float)RangeSegments) + lift);

        if(_rangeMesh == null)
        {
            _rangeMesh = new Mesh { name = "Enemy sight sector", vertices = _vertices, triangles = RangeTriangles };
            _range.sharedMesh = _rangeMesh;
        }
        else
        {
            _rangeMesh.vertices = _vertices;
            _rangeMesh.RecalculateBounds();
        }
    }

    private static int[] CreateRangeTriangles()
    {
        var triangles = new int[RangeSegments * 3];
        for(int i = 0; i < RangeSegments; i++)
        {
            int triangle = i * 3;
            triangles[triangle] = 0;
            triangles[triangle + 1] = i + 1;
            triangles[triangle + 2] = i + 2;
        }

        return triangles;
    }
}
