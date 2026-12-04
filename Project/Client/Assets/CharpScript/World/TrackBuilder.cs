using UnityEngine;

[DisallowMultipleComponent, RequireComponent(typeof(TrackPath))]
public sealed class TrackBuilder : MonoBehaviour
{
    [SerializeField, InspectorName("路径组件")] private TrackPath _path;
    [SerializeField, InspectorName("外圈宽度（米）"), Min(0f)] private float _shoulderWidth = 2f;
    [SerializeField, InspectorName("边沿宽度（米）"), Min(0f)] private float _edgeWidth = 0.18f;
    [SerializeField, InspectorName("标线宽度（米）"), Min(0.01f)] private float _lineWidth = 0.1f;
    [SerializeField, InspectorName("显示终点线")] private bool _showFinishLine = true;
    [SerializeField, InspectorName("终点线距离（米）"), Min(0f)] private float _finishDistance = 22.5f;
    [SerializeField, InspectorName("纹理重复尺寸（米）"), Tooltip("X：横向重复尺寸；Y：纵向重复尺寸。贴图在材质内设置，Wrap Mode 使用 Repeat。")] private Vector2 _textureWorldSize = new Vector2(2f, 2f);
    [SerializeField, InspectorName("生成碰撞")] private bool _generateColliders = true;
    [SerializeField, InspectorName("路面材质")] private Material _surfaceMaterial;
    [SerializeField, InspectorName("交替道材质")] private Material _alternateSurfaceMaterial;
    [SerializeField, InspectorName("标线材质")] private Material _markingMaterial;
    [SerializeField, InspectorName("边沿材质")] private Material _edgeMaterial;
    [SerializeField, InspectorName("外圈材质")] private Material _shoulderMaterial;
    [SerializeField, HideInInspector] private Transform _generatedRoot;
    [SerializeField, HideInInspector] private MeshFilter _surface;
    [SerializeField, HideInInspector] private MeshFilter _markings;
    [SerializeField, HideInInspector] private MeshFilter _edges;
    [SerializeField, HideInInspector] private MeshFilter _shoulders;
    [SerializeField, HideInInspector] private int _buildHash;

    public TrackPath Path => _path;
    public float ShoulderWidth => _shoulderWidth;
    public float EdgeWidth => _edgeWidth;
    public float LineWidth => _lineWidth;
    public bool ShowFinishLine => _showFinishLine;
    public float FinishDistance => _finishDistance;
    public Vector2 TextureWorldSize => _textureWorldSize;
    public bool GenerateColliders => _generateColliders;
    public Transform GeneratedRoot => _generatedRoot;
    public MeshFilter Surface => _surface;
    public MeshFilter Markings => _markings;
    public MeshFilter Edges => _edges;
    public MeshFilter Shoulders => _shoulders;
    public bool NeedsRebuild => _path == null || _path.NeedsBake || _buildHash != GeometryHash || _surface == null || _surface.sharedMesh == null;

    public int GeometryHash
    {
        get
        {
            unchecked
            {
                int hash = _path != null ? _path.SourceHash : 0;
                hash = hash * 31 + _shoulderWidth.GetHashCode();
                hash = hash * 31 + _edgeWidth.GetHashCode();
                hash = hash * 31 + _lineWidth.GetHashCode();
                hash = hash * 31 + _finishDistance.GetHashCode();
                hash = hash * 31 + _textureWorldSize.GetHashCode();
                hash = hash * 31 + (_generateColliders ? 1 : 0);
                return hash * 31 + (_showFinishLine ? 1 : 0);
            }
        }
    }

    private void Reset() => _path = GetComponent<TrackPath>();

    public void SetGenerated(Transform root, MeshFilter surface, MeshFilter markings, MeshFilter edges, MeshFilter shoulders)
    {
        _generatedRoot = root;
        _surface = surface;
        _markings = markings;
        _edges = edges;
        _shoulders = shoulders;
        _buildHash = GeometryHash;
        ApplyMaterials();
    }

    public void ApplyMaterials()
    {
        if(_surface != null)
            _surface.GetComponent<MeshRenderer>().sharedMaterials = new[] { _surfaceMaterial, _alternateSurfaceMaterial != null ? _alternateSurfaceMaterial : _surfaceMaterial };
        SetMaterial(_markings, _markingMaterial);
        SetMaterial(_edges, _edgeMaterial);
        SetMaterial(_shoulders, _shoulderMaterial);
    }

    private static void SetMaterial(MeshFilter mesh, Material material)
    {
        if(mesh != null) mesh.GetComponent<MeshRenderer>().sharedMaterial = material;
    }
}
