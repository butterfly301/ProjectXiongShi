using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;

#if UNITY_EDITOR
[ExecuteAlways]
#endif
[DisallowMultipleComponent, RequireComponent(typeof(SplineContainer), typeof(TrackPath))]
public sealed class TrackNodePath : MonoBehaviour
{
    [SerializeField, HideInInspector] private SplineContainer _output;
    [SerializeField, HideInInspector] private List<TrackPathNode> _nodes = new List<TrackPathNode>();
    [SerializeField, HideInInspector] private List<TrackCurveGroup> _groups = new List<TrackCurveGroup>();
    [SerializeField, HideInInspector] private bool _closed;
    [SerializeField, HideInInspector] private int _nextId = 1;
    [NonSerialized] private List<TrackPathSegment> _segments;
    [NonSerialized] private int _segmentHash;

    public SplineContainer Output => _output;
    public IReadOnlyList<TrackPathNode> Nodes => _nodes;
    public IReadOnlyList<TrackCurveGroup> Groups => _groups;
    public bool Closed => _closed;

    public int DataHash
    {
        get
        {
            unchecked
            {
                int hash = _closed ? 19 : 17;
                foreach(var node in _nodes)
                {
                    hash = hash * 31 + node.Id;
                    hash = hash * 31 + Mathf.RoundToInt(node.Position.x * 10000f);
                    hash = hash * 31 + Mathf.RoundToInt(node.Position.y * 10000f);
                    hash = hash * 31 + Mathf.RoundToInt(node.Position.z * 10000f);
                }
                foreach(var group in _groups)
                {
                    hash = hash * 31 + group.Count;
                    for(int i = 0; i < group.Count; i++) hash = hash * 31 + group[i];
                }
                return hash;
            }
        }
    }

    private void Reset() => _output = GetComponent<SplineContainer>();

#if UNITY_EDITOR
    private void OnEnable()
    {
        if(!Application.isPlaying && _output != null) _output.hideFlags |= HideFlags.HideInInspector;
    }

    private void OnDestroy()
    {
        if(!Application.isPlaying && _output != null) _output.hideFlags &= ~HideFlags.HideInInspector;
    }
#endif

    public int IndexOf(int id)
    {
        for(int i = 0; i < _nodes.Count; i++)
            if(_nodes[i].Id == id) return i;
        return -1;
    }

    public bool IsControl(int id)
    {
        foreach(var group in _groups)
            for(int i = 1; i < group.Count - 1; i++)
                if(group[i] == id) return true;
        return false;
    }

    public void SetPosition(int id, Vector3 position)
    {
        RequireEditMode();
        ValidatePosition(position);
        int index = IndexOf(id);
        if(index < 0) throw new ArgumentException("节点不存在。");
        _nodes[index] = new TrackPathNode(id, position);
        _segments = null;
    }

    public void SetHeight(float height)
    {
        RequireEditMode();
        if(!Finite(height)) throw new ArgumentException("高度必须是有限数值。");
        for(int i = 0; i < _nodes.Count; i++)
        {
            Vector3 position = _nodes[i].Position;
            position.y = height;
            _nodes[i] = new TrackPathNode(_nodes[i].Id, position);
        }
        _segments = null;
    }

    public int InsertNode(int index, Vector3 position)
    {
        RequireEditMode();
        ValidatePosition(position);
        if(index < 0 || index > _nodes.Count || _nodes.Count >= 10000) throw new ArgumentOutOfRangeException(nameof(index));
        int id = _nextId++;
        _nodes.Insert(index, new TrackPathNode(id, position));
        RemoveInvalidGroups();
        return id;
    }

    public void DeleteNodes(IReadOnlyCollection<int> ids)
    {
        RequireEditMode();
        var selected = new HashSet<int>(ids);
        int remaining = 0;
        foreach(var node in _nodes)
            if(!selected.Contains(node.Id)) remaining++;
        if(remaining < 2) throw new InvalidOperationException("至少保留两个节点。");
        _nodes.RemoveAll(node => selected.Contains(node.Id));
        RemoveInvalidGroups();
    }

    public void SetClosed(bool closed)
    {
        RequireEditMode();
        _closed = closed;
        RemoveInvalidGroups();
    }

    public void GroupNodes(int[] orderedIds)
    {
        RequireEditMode();
        if(orderedIds == null || (orderedIds.Length != 3 && orderedIds.Length != 4))
            throw new InvalidOperationException("请选择连续的三个或四个节点。");
        var group = new TrackCurveGroup(orderedIds);
        _groups.Add(group);
        _segments = null;
        try { ValidateTopology(); }
        catch { _groups.Remove(group); throw; }
    }

    public void UngroupTouching(IReadOnlyCollection<int> ids)
    {
        RequireEditMode();
        var selected = new HashSet<int>(ids);
        _groups.RemoveAll(group =>
        {
            foreach(int id in selected) if(group.Contains(id)) return true;
            return false;
        });
        _segments = null;
    }

    public void Ungroup(int index)
    {
        RequireEditMode();
        _groups.RemoveAt(index);
        _segments = null;
    }

    public void SetNodes(IReadOnlyList<Vector3> positions, bool closed)
    {
        RequireEditMode();
        if(positions == null || positions.Count < 2 || positions.Count > 10000)
            throw new ArgumentException("节点数量应为 2–10000。");
        foreach(Vector3 position in positions) ValidatePosition(position);
        _nodes.Clear(); _groups.Clear();
        foreach(Vector3 position in positions) _nodes.Add(new TrackPathNode(_nextId++, position));
        _closed = closed;
        _output = GetComponent<SplineContainer>();
        _segments = null;
    }

    public void ImportSpline(SplineContainer source)
    {
        RequireEditMode();
        if(source == null || source.Splines.Count != 1 || source.Spline.Count < 2)
            throw new InvalidOperationException("请指定一条至少有两个锚点的中心线。");
        ImportSpline(source.Spline, source.transform.localToWorldMatrix);
    }

    public void ImportSpline(Spline spline, Matrix4x4 sourceLocalToWorld)
    {
        RequireEditMode();
        if(spline == null || spline.Count < 2) throw new InvalidOperationException("至少需要两个锚点。");
        var nodes = new List<TrackPathNode>();
        var groups = new List<TrackCurveGroup>();
        int nextId = _nextId;
        Matrix4x4 matrix = transform.worldToLocalMatrix * sourceLocalToWorld;
        int curveCount = spline.Closed ? spline.Count : spline.Count - 1;
        int startId = nextId++;
        nodes.Add(new TrackPathNode(startId, matrix.MultiplyPoint3x4(spline.GetCurve(0).P0)));
        for(int i = 0; i < curveCount; i++)
        {
            BezierCurve curve = spline.GetCurve(i);
            Vector3 p0 = matrix.MultiplyPoint3x4(curve.P0), p1 = matrix.MultiplyPoint3x4(curve.P1);
            Vector3 p2 = matrix.MultiplyPoint3x4(curve.P2), p3 = matrix.MultiplyPoint3x4(curve.P3);
            int firstControl = 0, secondControl = 0;
            bool straight = IsStraight(p0, p1, p2, p3);
            if(!straight)
            {
                firstControl = nextId++; secondControl = nextId++;
                nodes.Add(new TrackPathNode(firstControl, p1));
                nodes.Add(new TrackPathNode(secondControl, p2));
            }
            int endId = spline.Closed && i == curveCount - 1 ? nodes[0].Id : nextId++;
            if(endId != nodes[0].Id) nodes.Add(new TrackPathNode(endId, p3));
            if(!straight) groups.Add(new TrackCurveGroup(new[] { startId, firstControl, secondControl, endId }));
            startId = endId;
        }
        var previousNodes = _nodes; var previousGroups = _groups;
        bool previousClosed = _closed;
        _nodes = nodes; _groups = groups; _closed = spline.Closed; _segments = null;
        try { ValidateTopology(); }
        catch { _nodes = previousNodes; _groups = previousGroups; _closed = previousClosed; throw; }
        _nextId = nextId;
        _output = GetComponent<SplineContainer>();
    }

    public IReadOnlyList<TrackPathSegment> GetSegments()
    {
        int hash = DataHash;
        if(_segments != null && _segmentHash == hash) return _segments;
        ValidateTopology();
        var segments = new List<TrackPathSegment>();
        int index = 0, covered = 0, edgeCount = _closed ? _nodes.Count : _nodes.Count - 1;
        while(covered < edgeCount)
        {
            TrackCurveGroup group = null;
            foreach(var item in _groups) if(item[0] == _nodes[index].Id) { group = item; break; }
            int count = group != null ? group.Count : 2;
            int next = (index + count - 1) % _nodes.Count;
            if(covered + count - 1 > edgeCount) throw new InvalidOperationException("组合超出了路线范围。");
            Vector3 a = _nodes[index].Position, b = _nodes[next].Position;
            if((a - b).sqrMagnitude < 0.000001f) throw new InvalidOperationException("路径段的起点和终点不能重合。");
            BezierCurve curve;
            if(count == 3) curve = new BezierCurve(a, _nodes[(index + 1) % _nodes.Count].Position, b);
            else if(count == 4) curve = new BezierCurve(a, _nodes[(index + 1) % _nodes.Count].Position, _nodes[(index + 2) % _nodes.Count].Position, b);
            else curve = new BezierCurve(a, a + (b - a) / 3f, b - (b - a) / 3f, b);
            segments.Add(new TrackPathSegment(_nodes[index].Id, _nodes[next].Id, count, curve));
            covered += count - 1;
            index = next;
        }
        _segments = segments; _segmentHash = hash;
        return _segments;
    }

    public void SynchronizeSpline()
    {
        RequireEditMode();
        if(_output == null || _output.gameObject != gameObject)
            throw new InvalidOperationException("派生中心线必须位于同一跑道根节点。");
        IReadOnlyList<TrackPathSegment> segments = GetSegments();
        var knots = new List<BezierKnot> { new BezierKnot(segments[0].Curve.P0) };
        for(int i = 0; i < segments.Count; i++)
        {
            BezierCurve curve = segments[i].Curve;
            BezierKnot start = knots[knots.Count - 1];
            start.TangentOut = curve.P1 - curve.P0;
            knots[knots.Count - 1] = start;
            if(_closed && i == segments.Count - 1)
            {
                BezierKnot first = knots[0]; first.TangentIn = curve.P2 - curve.P3; knots[0] = first;
            }
            else knots.Add(new BezierKnot(curve.P3, curve.P2 - curve.P3, Unity.Mathematics.float3.zero));
        }
        var spline = new Spline(knots, _closed);
        spline.SetTangentMode(TangentMode.Broken);
        _output.Splines = new[] { spline };
    }

    public List<string> GetJoinWarnings(float thresholdDegrees = 1f)
    {
        var warnings = new List<string>();
        var segments = GetSegments();
        int joins = _closed ? segments.Count : segments.Count - 1;
        for(int i = 0; i < joins; i++)
        {
            BezierCurve a = segments[i].Curve, b = segments[(i + 1) % segments.Count].Curve;
            Vector3 incoming = EndpointDirection(a, false), outgoing = EndpointDirection(b, true);
            float angle = Vector3.Angle(incoming, outgoing);
            if(angle > thresholdDegrees) warnings.Add($"节点 {IndexOf(segments[i].EndId)} 接头方向变化 {angle:F1}°，请调整控制点使切线对齐；急折角可能无法生成跑道。");
        }
        return warnings;
    }

    private static Vector3 EndpointDirection(BezierCurve curve, bool start)
    {
        Vector3 direction = start ? curve.P1 - curve.P0 : curve.P3 - curve.P2;
        if(direction.sqrMagnitude < 0.000000000001f) direction = start ? curve.P2 - curve.P0 : curve.P3 - curve.P1;
        if(direction.sqrMagnitude < 0.000000000001f) direction = curve.P3 - curve.P0;
        return direction;
    }

    private void ValidateTopology()
    {
        if(_nodes.Count < 2 || _nodes.Count > 10000) throw new InvalidOperationException("至少需要两个节点，最多 10000 个。");
        var ids = new HashSet<int>();
        foreach(var node in _nodes)
        {
            ValidatePosition(node.Position);
            if(node.Id <= 0 || !ids.Add(node.Id)) throw new InvalidOperationException("节点 ID 无效或重复。");
            if(Mathf.Abs(node.Position.y - _nodes[0].Position.y) > 0.001f) throw new InvalidOperationException("所有节点必须位于同一高度。");
        }
        var occupied = new bool[_closed ? _nodes.Count : _nodes.Count - 1];
        foreach(var group in _groups)
        {
            if(!IsConsecutive(group)) throw new InvalidOperationException("组合只能引用三个或四个连续节点；闭环首节点只能作为端点。");
            int start = IndexOf(group[0]);
            for(int i = 0; i < group.Count - 1; i++)
            {
                int edge = (start + i) % _nodes.Count;
                if(occupied[edge]) throw new InvalidOperationException("组合内部不能重叠，相邻组合只能共享端点。");
                occupied[edge] = true;
            }
        }
    }

    private bool IsConsecutive(TrackCurveGroup group)
    {
        if(group == null || (group.Count != 3 && group.Count != 4) || group.Count > _nodes.Count) return false;
        int start = IndexOf(group[0]);
        if(start < 0 || (!_closed && start + group.Count > _nodes.Count)) return false;
        for(int i = 0; i < group.Count; i++)
        {
            int index = (start + i) % _nodes.Count;
            if(_nodes[index].Id != group[i] || (index == 0 && i > 0 && i < group.Count - 1)) return false;
        }
        return true;
    }

    private void RemoveInvalidGroups()
    {
        _groups.RemoveAll(group => !IsConsecutive(group));
        _segments = null;
    }

    private static bool IsStraight(Vector3 a, Vector3 p, Vector3 q, Vector3 b)
    {
        Vector3 delta = b - a;
        float length = delta.sqrMagnitude;
        if(length < 0.000001f) return false;
        return Vector3.Cross(delta, p - a).sqrMagnitude / length < 0.00000001f && Vector3.Cross(delta, q - a).sqrMagnitude / length < 0.00000001f &&
               Vector3.Dot(p - a, delta) >= 0f && Vector3.Dot(p - a, delta) <= length && Vector3.Dot(q - a, delta) >= 0f && Vector3.Dot(q - a, delta) <= length;
    }

    private static void RequireEditMode()
    {
        if(Application.isPlaying) throw new InvalidOperationException("请在编辑模式修改节点与组合。");
    }

    private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    private static void ValidatePosition(Vector3 position)
    {
        if(!Finite(position.x) || !Finite(position.y) || !Finite(position.z)) throw new ArgumentException("节点坐标必须是有限数值。");
    }
}
