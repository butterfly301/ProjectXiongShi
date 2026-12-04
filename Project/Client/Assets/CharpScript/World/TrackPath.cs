using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;

[DisallowMultipleComponent, RequireComponent(typeof(SplineContainer))]
public sealed class TrackPath : MonoBehaviour, IPlayerMovementPath
{
    [SerializeField, InspectorName("中心线"), Tooltip("用于生成和移动计算的单条中心线。")] private SplineContainer _centerline;
    [SerializeField, HideInInspector] private TrackNodePath _nodeSource;
    [SerializeField, InspectorName("跑道数量"), Range(1, 32)] private int _laneCount = 5;
    [SerializeField, InspectorName("每道宽度（米）"), Min(0.1f)] private float _laneWidth = 1.22f;
    [SerializeField, InspectorName("采样间距（米）"), Range(0.05f, 2f)] private float _sampleSpacing = 0.35f;
    [SerializeField, HideInInspector] private Vector3[] _positions = Array.Empty<Vector3>();
    [SerializeField, HideInInspector] private Vector3[] _forwards = Array.Empty<Vector3>();
    [SerializeField, HideInInspector] private float[] _distances = Array.Empty<float>();
    [SerializeField, HideInInspector] private int _sourceHash;
    [SerializeField, HideInInspector] private bool _closed;
    private bool _validated;
    private int _outsideSign;

    public SplineContainer Centerline => _centerline;
    public TrackNodePath NodeSource => _nodeSource;
    public int LaneCount => _laneCount;
    public float LaneWidth => _laneWidth;
    public bool Closed => _closed;
    public float Length { get { EnsureReady(); return _distances[_distances.Length - 1]; } }
    public int SampleCount { get { EnsureReady(); return _positions.Length; } }
    public bool NeedsBake => _positions.Length < 2 || _sourceHash != SourceHash;

    public int SourceHash
    {
        get
        {
            unchecked
            {
                int hash = 17;
                if(_nodeSource != null) hash = hash * 31 + _nodeSource.DataHash;
                hash = hash * 31 + _laneCount;
                hash = hash * 31 + Quantize(_laneWidth);
                hash = hash * 31 + Quantize(_sampleSpacing);
                if(_centerline == null || _centerline.Splines.Count != 1)
                    return hash;

                Spline spline = _centerline.Spline;
                hash = hash * 31 + (spline.Closed ? 1 : 0);
                Matrix4x4 matrix = transform.worldToLocalMatrix * _centerline.transform.localToWorldMatrix;
                for(int i = 0; i < 16; i++)
                    hash = hash * 31 + Quantize(matrix[i]);
                for(int i = 0; i < spline.Count; i++)
                {
                    BezierKnot knot = spline[i];
                    hash = HashVector(hash, knot.Position);
                    hash = HashVector(hash, knot.TangentIn);
                    hash = HashVector(hash, knot.TangentOut);
                    for(int j = 0; j < 4; j++)
                        hash = hash * 31 + Quantize(knot.Rotation.value[j]);
                }
                return hash;
            }
        }
    }

    private void Reset() => _centerline = GetComponent<SplineContainer>();
    private void OnEnable() => _validated = false;
    private void OnValidate() => _validated = false;

    public void BindNodes(TrackNodePath source)
    {
        if(Application.isPlaying) throw new InvalidOperationException("请在编辑模式设置节点来源。");
        if(source == null || source.gameObject != gameObject) throw new ArgumentException("节点组件应位于同一跑道根节点。");
        _nodeSource = source;
        _centerline = source.Output;
        _validated = false;
    }

    public readonly struct BakedData
    {
        internal readonly Vector3[] Positions;
        internal readonly Vector3[] Forwards;
        internal readonly float[] Distances;
        internal readonly int SourceHash;
        internal readonly bool Closed;

        internal BakedData(Vector3[] positions, Vector3[] forwards, float[] distances, int sourceHash, bool closed)
        {
            Positions = positions;
            Forwards = forwards;
            Distances = distances;
            SourceHash = sourceHash;
            Closed = closed;
        }
    }

    public BakedData CaptureBakedData() => new BakedData(_positions, _forwards, _distances, _sourceHash, _closed);

    public void RestoreBakedData(BakedData data)
    {
        _positions = data.Positions;
        _forwards = data.Forwards;
        _distances = data.Distances;
        _sourceHash = data.SourceHash;
        _closed = data.Closed;
        _validated = false;
    }

    // 仅在编辑器生成时更新；运行期间读取序列化采样，不重建曲线或网格。
    public void Bake()
    {
        if(Application.isPlaying)
            throw new InvalidOperationException("请在编辑模式生成跑道。");
        ValidateTransform();
        if(_nodeSource != null)
        {
            _nodeSource.SynchronizeSpline();
            _centerline = _nodeSource.Output;
        }
        if(_centerline == null || _centerline.Splines.Count != 1 || _centerline.Spline.Count < 2)
            throw new InvalidOperationException("请指定一条至少包含两个控制点的中心线。");
        if(_laneCount < 1 || _laneCount > 32 || !Finite(_laneWidth) || _laneWidth < 0.1f || !Finite(_sampleSpacing) || _sampleSpacing < 0.05f || _sampleSpacing > 2f)
            throw new InvalidOperationException("道数应为 1–32，道宽至少 0.1 米，采样间距应为 0.05–2 米。");

        var positions = new List<Vector3>();
        var forwards = new List<Vector3>();
        var distances = new List<float>();
        Spline spline = _centerline.Spline;
        Matrix4x4 matrix = transform.worldToLocalMatrix * _centerline.transform.localToWorldMatrix;
        int curves = spline.Closed ? spline.Count : spline.Count - 1;
        float length = 0f;
        for(int curveIndex = 0; curveIndex < curves; curveIndex++)
        {
            BezierCurve curve = spline.GetCurve(curveIndex);
            Vector3 p0 = matrix.MultiplyPoint3x4(curve.P0), p1 = matrix.MultiplyPoint3x4(curve.P1);
            Vector3 p2 = matrix.MultiplyPoint3x4(curve.P2), p3 = matrix.MultiplyPoint3x4(curve.P3);
            float upperLength = Vector3.Distance(p0, p1) + Vector3.Distance(p1, p2) + Vector3.Distance(p2, p3);
            if(!Finite(upperLength) || upperLength < 0.001f || upperLength / _sampleSpacing > 10000f)
                throw new InvalidOperationException("中心线包含重合控制点、无效坐标或过长的曲线段。");
            int steps = Mathf.Max(2, Mathf.CeilToInt(upperLength / _sampleSpacing));
            if(positions.Count + steps + 1 > 10000)
                throw new InvalidOperationException("采样数量超过 10000，请增加采样间距或缩短路线。");

            for(int i = curveIndex == 0 ? 0 : 1; i <= steps; i++)
            {
                float t = i / (float)steps;
                Vector3 point = matrix.MultiplyPoint3x4(CurveUtility.EvaluatePosition(curve, t));
                Vector3 tangent = matrix.MultiplyVector(CurveUtility.EvaluateTangent(curve, t));
                if(tangent.sqrMagnitude < 0.0000001f)
                    tangent = matrix.MultiplyVector(CurveUtility.EvaluatePosition(curve, Mathf.Min(1f, t + 0.001f)) - CurveUtility.EvaluatePosition(curve, Mathf.Max(0f, t - 0.001f)));
                if(!Finite(point.x) || !Finite(point.y) || !Finite(point.z) || tangent.sqrMagnitude < 0.0000001f)
                    throw new InvalidOperationException("中心线存在无法确定前进方向的点。");
                if(positions.Count > 0)
                {
                    if(Mathf.Abs(point.y - positions[0].y) > 0.001f)
                        throw new InvalidOperationException("当前跑道支持平面中心线，请将控制点放在同一高度。");
                    float step = Vector3.Distance(positions[positions.Count - 1], point);
                    if(step < 0.00001f) continue;
                    length += step;
                }

                positions.Add(point);
                forwards.Add(Vector3.ProjectOnPlane(tangent, Vector3.up).normalized);
                distances.Add(length);
            }
        }
        if(length < 1f)
            throw new InvalidOperationException("中心线总长至少为 1 米。");
        _positions = positions.ToArray();
        _forwards = forwards.ToArray();
        _distances = distances.ToArray();
        _closed = spline.Closed;
        _outsideSign = CalculateOutsideSign();
        _sourceHash = SourceHash;
        _validated = true;
    }

    public float GetLaneOffset(int lane) => (Mathf.Clamp(lane, 0, _laneCount - 1) - (_laneCount - 1) * 0.5f) * _laneWidth;
    public int GetLane(Vector3 position) => GetLaneAtOffset(Project(position).Offset);
    internal int GetLaneAtOffset(float offset) => Mathf.Clamp(Mathf.RoundToInt(offset / _laneWidth + (_laneCount - 1) * 0.5f), 0, _laneCount - 1);
    public float GetSampleDistance(int index) { EnsureReady(); return _distances[index]; }

    // distance 使用中心线里程，两圈与对应的边缘车道中心相隔一道宽。
    public bool TryEvaluateSpawnPoint(float distance, bool outside, out Vector3 position, out Vector3 forward)
    {
        if(!TryGetSidePosition(distance, outside, out var side))
        {
            position = forward = default;
            return false;
        }

        Evaluate(side.Distance, side.Offset, out position, out forward);
        return true;
    }

    internal bool TryGetSidePosition(float distance, bool outside, out MovementPathPosition position)
    {
        EnsureReady();
        if(_outsideSign == 0)
        {
            position = default;
            return false;
        }

        float offset = GetLaneOffset(_laneCount - 1) + _laneWidth;
        position = new MovementPathPosition(NormalizeDistance(distance), offset * (outside ? _outsideSign : -_outsideSign));
        return true;
    }

    public void Evaluate(float distance, float offset, out Vector3 position, out Vector3 forward)
    {
        EvaluateLocal(distance, offset, out Vector3 local, out Vector3 direction);
        position = transform.TransformPoint(local);
        forward = transform.TransformDirection(direction);
    }

    public void EvaluateLocal(float distance, float offset, out Vector3 position, out Vector3 forward)
    {
        EnsureReady();
        distance = NormalizeDistance(distance);
        int index = FindSegment(distance);
        float t = Mathf.InverseLerp(_distances[index], _distances[index + 1], distance);
        forward = Vector3.Lerp(_forwards[index], _forwards[index + 1], t).normalized;
        position = Vector3.Lerp(_positions[index], _positions[index + 1], t) + Vector3.Cross(Vector3.up, forward) * offset;
    }

    public MovementPathPosition Project(Vector3 position, float nearDistance = float.NaN, float searchDistance = 3f)
    {
        EnsureReady();
        Vector3 point = transform.InverseTransformPoint(position);
        float best = float.PositiveInfinity, distance = 0f, offset = 0f;
        int segments = _positions.Length - 1;
        if(float.IsNaN(nearDistance))
        {
            for(int i = 0; i < segments; i++)
                ProjectSegment(point, i, ref best, ref distance, ref offset);
        }
        else
        {
            nearDistance = NormalizeDistance(nearDistance);
            int start = FindSegment(nearDistance);
            ProjectSegment(point, start, ref best, ref distance, ref offset);
            for(int direction = -1; direction <= 1; direction += 2)
            {
                float covered = 0f;
                for(int step = 1; step < segments; step++)
                {
                    int i = start + direction * step;
                    if(!_closed && (i < 0 || i >= segments)) break;
                    i = (i % segments + segments) % segments;
                    covered += _distances[i + 1] - _distances[i];
                    ProjectSegment(point, i, ref best, ref distance, ref offset);
                    if(covered > searchDistance) break;
                }
            }
        }
        // 用曲线切线细化折线投影，避免外侧道在采样段之间产生累计进度误差。
        for(int i = 0; i < 3; i++)
        {
            EvaluateLocal(distance, 0f, out Vector3 center, out Vector3 forward);
            offset = Vector3.Dot(point - center, Vector3.Cross(Vector3.up, forward));
            float correction = Vector3.Dot(point - center, forward) / DistanceScale(distance, offset);
            distance = NormalizeDistance(distance + correction);
        }
        EvaluateLocal(distance, 0f, out Vector3 finalCenter, out Vector3 finalForward);
        offset = Vector3.Dot(point - finalCenter, Vector3.Cross(Vector3.up, finalForward));
        return new MovementPathPosition(distance, offset);
    }

    public void EvaluateMove(MovementPathPosition position, float distance, int targetLane, float laneChangeDistance, out MovementPathPosition next, out Vector3 destination, out Vector3 forward)
    {
        float offset = Mathf.MoveTowards(position.Offset, GetLaneOffset(targetLane), laneChangeDistance);
        float midOffset = (position.Offset + offset) * 0.5f;
        float step = distance / DistanceScale(position.Distance, midOffset);
        EvaluateLocal(position.Distance, midOffset, out Vector3 origin, out _);
        for(int i = 0; i < 4 && Mathf.Abs(distance) > 0.000001f; i++)
        {
            if(!_closed && (position.Distance + step < 0f || position.Distance + step > Length)) break;
            EvaluateLocal(position.Distance + step, midOffset, out Vector3 candidate, out _);
            float actual = Vector3.Distance(origin, candidate);
            if(actual < 0.000001f) break;
            step *= Mathf.Abs(distance) / actual;
        }
        next = new MovementPathPosition(NormalizeDistance(position.Distance + step), offset);
        Evaluate(next.Distance, offset, out destination, out forward);
    }

    internal float GetProgressSpeed(MovementPathPosition position, float speed) => speed / DistanceScale(position.Distance, position.Offset);

    private float DistanceScale(float distance, float offset)
    {
        float a = _closed ? distance - 0.1f : Mathf.Max(0f, distance - 0.1f);
        float b = _closed ? distance + 0.1f : Mathf.Min(Length, distance + 0.1f);
        EvaluateLocal(a, offset, out Vector3 before, out _);
        EvaluateLocal(b, offset, out Vector3 after, out _);
        return Mathf.Max(0.05f, Vector3.Distance(before, after) / Mathf.Max(0.0001f, b - a));
    }

    private void ProjectSegment(Vector3 point, int index, ref float best, ref float distance, ref float offset)
    {
        Vector3 delta = _positions[index + 1] - _positions[index];
        Vector3 horizontal = point - _positions[index];
        horizontal.y = 0f;
        float t = Mathf.Clamp01(Vector3.Dot(horizontal, delta) / delta.sqrMagnitude);
        Vector3 center = _positions[index] + delta * t;
        float error = (new Vector2(point.x - center.x, point.z - center.z)).sqrMagnitude;
        if(error >= best) return;
        best = error;
        distance = Mathf.Lerp(_distances[index], _distances[index + 1], t);
        Vector3 forward = Vector3.Lerp(_forwards[index], _forwards[index + 1], t).normalized;
        offset = Vector3.Dot(point - center, Vector3.Cross(Vector3.up, forward));
    }

    private int FindSegment(float distance)
    {
        int low = 0, high = _distances.Length - 2;
        while(low < high)
        {
            int mid = (low + high + 1) / 2;
            if(_distances[mid] <= distance) low = mid;
            else high = mid - 1;
        }
        return low;
    }

    internal float GetSignedDistance(float from, float to)
    {
        float gap = to - from;
        if(!_closed) return gap;

        float length = Length;
        return Mathf.Repeat(gap + length * 0.5f, length) - length * 0.5f;
    }

    private float NormalizeDistance(float distance) => _closed ? Mathf.Repeat(distance, _distances[_distances.Length - 1]) : Mathf.Clamp(distance, 0f, _distances[_distances.Length - 1]);

    private void EnsureReady()
    {
        if(_validated) return;
        ValidateTransform();
        if(NeedsBake || _positions.Length != _forwards.Length || _positions.Length != _distances.Length)
            throw new InvalidOperationException("中心线或跑道参数已修改，请先点击 TrackBuilder 的“生成/更新跑道”。");
        _outsideSign = CalculateOutsideSign();
        _validated = true;
    }

    private int CalculateOutsideSign()
    {
        if(!_closed) return 0;

        // XZ 平面有向面积的符号对应 Evaluate 中横向偏移的外侧方向。
        Vector3 origin = _positions[0];
        double area = 0d;
        for(int i = 1; i < _positions.Length - 1; i++)
        {
            Vector3 a = _positions[i] - origin;
            Vector3 b = _positions[i + 1] - origin;
            area += (double)a.x * b.z - (double)a.z * b.x;
        }

        return Math.Sign(area);
    }

    private void ValidateTransform()
    {
        if((transform.lossyScale - Vector3.one).sqrMagnitude > 0.00001f || Vector3.Dot(transform.up, Vector3.up) < 0.9999f)
            throw new InvalidOperationException("跑道根节点应保持缩放 (1,1,1) 且水平，可平移或绕 Y 轴旋转。");
    }

    private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    private static int Quantize(float value) => Mathf.RoundToInt(value * 10000f);
    private static int HashVector(int hash, Unity.Mathematics.float3 value)
    {
        unchecked { return ((hash * 31 + Quantize(value.x)) * 31 + Quantize(value.y)) * 31 + Quantize(value.z); }
    }
}
