using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Splines;

[CustomEditor(typeof(TrackNodePath))]
public sealed class TrackNodePathEditor : Editor
{
    private readonly HashSet<int> _selected = new HashSet<int>();
    private int _activeId;
    private string _error;
    private Vector2 _scroll;
    private bool _showNodes = true;
    private bool _showGroups = true;
    private bool _oldToolsHidden;
    private bool _hidTools;

    private TrackNodePath Source => (TrackNodePath)target;

    private void OnEnable()
    {
        TrackNodeEditing.HideOutput(Source);
        _oldToolsHidden = Tools.hidden;
        Undo.undoRedoPerformed += Refresh;
    }

    private void OnDisable()
    {
        Undo.undoRedoPerformed -= Refresh;
        if(_hidTools) Tools.hidden = _oldToolsHidden;
    }

    private void Refresh()
    {
        if(target == null) return;
        _selected.RemoveWhere(id => Source.IndexOf(id) < 0);
        Repaint(); SceneView.RepaintAll();
    }

    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox("未组合节点按直线连接。选中连续三点组成二次贝塞尔，中间点只控制弯曲；四点组合包含两个控制点。Ctrl 多选，Shift 连选。", MessageType.Info);
        using(new EditorGUI.DisabledScope(Application.isPlaying))
        {
            if(Source.Nodes.Count < 2)
            {
                if(GUILayout.Button("从现有中心线导入（保留形状）")) Run("导入中心线", () => Source.ImportSpline(Source.GetComponent<TrackPath>().Centerline), true);
                if(GUILayout.Button("新建 30 米直线")) Run("新建中心线", () => Source.SetNodes(new[] { new Vector3(0, 0.02f, 0), new Vector3(0, 0.02f, 30) }, false), true);
                DrawError();
                return;
            }

            EditorGUI.BeginChangeCheck();
            bool closed = EditorGUILayout.Toggle("闭合路线", Source.Closed);
            if(EditorGUI.EndChangeCheck()) Run("切换闭合路线", () => Source.SetClosed(closed), true);
            EditorGUI.BeginChangeCheck();
            float height = EditorGUILayout.FloatField("中心线高度（米）", Source.Nodes[0].Position.y);
            if(EditorGUI.EndChangeCheck()) Run("修改中心线高度", () => Source.SetHeight(height));
            EditorGUILayout.LabelField($"{Source.Nodes.Count} 个节点 · {Source.Groups.Count} 个曲线组 · 已选 {_selected.Count} 个");

            EditorGUILayout.BeginHorizontal();
            bool selectAll = GUILayout.Button("全选"), clear = GUILayout.Button("清空选择"), editScene = GUILayout.Button("编辑场景节点");
            EditorGUILayout.EndHorizontal();
            if(selectAll) { foreach(var node in Source.Nodes) _selected.Add(node.Id); SceneView.RepaintAll(); }
            if(clear) { _selected.Clear(); SceneView.RepaintAll(); }
            if(editScene) TrackNodeEditing.Select(Source);

            EditorGUILayout.BeginHorizontal();
            bool insert = GUILayout.Button("选中节点后插入");
            bool delete;
            using(new EditorGUI.DisabledScope(_selected.Count == 0 || Source.Nodes.Count - _selected.Count < 2)) delete = GUILayout.Button("删除选中节点");
            EditorGUILayout.EndHorizontal();
            if(insert) InsertAfter(Source.IndexOf(_activeId) >= 0 ? Source.IndexOf(_activeId) : Source.Nodes.Count - 1);
            if(delete) DeleteSelection();

            EditorGUILayout.BeginHorizontal();
            bool quadratic, cubic;
            using(new EditorGUI.DisabledScope(_selected.Count != 3)) quadratic = GUILayout.Button("三点组合");
            using(new EditorGUI.DisabledScope(_selected.Count != 4)) cubic = GUILayout.Button("四点组合");
            bool ungroup;
            using(new EditorGUI.DisabledScope(_selected.Count == 0)) ungroup = GUILayout.Button("取消选中组合");
            EditorGUILayout.EndHorizontal();
            if(quadratic || cubic) GroupSelection();
            if(ungroup) Run("取消曲线组合", () => Source.UngroupTouching(_selected), true);

            _showNodes = EditorGUILayout.Foldout(_showNodes, "节点（相对跑道根节点的 X / Z 坐标）", true);
            if(_showNodes) DrawNodes();
            _showGroups = EditorGUILayout.Foldout(_showGroups, "曲线组合", true);
            if(_showGroups) DrawGroups();
            DrawError();
            try
            {
                foreach(string warning in Source.GetJoinWarnings()) EditorGUILayout.HelpBox(warning, MessageType.Warning);
            }
            catch(Exception exception) { EditorGUILayout.HelpBox(exception.Message, MessageType.Error); }

            var builder = Source.GetComponent<TrackBuilder>();
            if(builder != null && GUILayout.Button("生成 / 更新跑道", GUILayout.Height(28f)))
            {
                try { TrackMeshBuilder.Generate(builder); _error = null; }
                catch(Exception exception) { _error = exception.Message; }
            }
        }
    }

    private void DrawNodes()
    {
        Action pending = null;
        _scroll = EditorGUILayout.BeginScrollView(_scroll, GUILayout.MaxHeight(340f));
        for(int i = 0; i < Source.Nodes.Count; i++)
        {
            TrackPathNode node = Source.Nodes[i];
            EditorGUILayout.BeginHorizontal();
            bool selected = EditorGUILayout.Toggle(_selected.Contains(node.Id), GUILayout.Width(18f));
            if(selected != _selected.Contains(node.Id))
            {
                if(Event.current.shift && _activeId != 0) SelectRange(node.Id);
                else if(selected) { _selected.Add(node.Id); _activeId = node.Id; }
                else _selected.Remove(node.Id);
                SceneView.RepaintAll();
            }
            GUILayout.Label($"{i} {(Source.IsControl(node.Id) ? "控制" : "锚点")}", GUILayout.Width(65f));
            EditorGUI.BeginChangeCheck();
            float previousLabelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = 12f;
            float x = EditorGUILayout.FloatField("X", node.Position.x);
            float z = EditorGUILayout.FloatField("Z", node.Position.z);
            EditorGUIUtility.labelWidth = previousLabelWidth;
            if(EditorGUI.EndChangeCheck()) Run("移动中心线节点", () => Source.SetPosition(node.Id, new Vector3(x, node.Position.y, z)));
            bool insert = GUILayout.Button("+", GUILayout.Width(22f));
            bool delete;
            using(new EditorGUI.DisabledScope(Source.Nodes.Count <= 2)) delete = GUILayout.Button("−", GUILayout.Width(22f));
            EditorGUILayout.EndHorizontal();
            int index = i;
            if(insert) pending = () => InsertAfter(index);
            if(delete) pending = () => Run("删除中心线节点", () => Source.DeleteNodes(new[] { node.Id }), true);
            if(pending != null) break;
        }
        EditorGUILayout.EndScrollView();
        if(pending != null) pending();
    }

    private void DrawGroups()
    {
        for(int i = 0; i < Source.Groups.Count; i++)
        {
            var group = Source.Groups[i];
            string controls = "";
            for(int j = 1; j < group.Count - 1; j++) controls += (j > 1 ? ", " : "") + Source.IndexOf(group[j]);
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label($"{i + 1}. {(group.Count == 3 ? "二次" : "三次")} {Source.IndexOf(group[0])} → {Source.IndexOf(group[group.Count - 1])}（控制 {controls}）");
            bool select = GUILayout.Button("选择", GUILayout.Width(44f));
            bool remove = GUILayout.Button("取消", GUILayout.Width(44f));
            EditorGUILayout.EndHorizontal();
            if(select)
            {
                _selected.Clear();
                for(int j = 0; j < group.Count; j++) _selected.Add(group[j]);
                _activeId = group[0]; SceneView.RepaintAll();
            }
            if(remove) { int index = i; Run("取消曲线组合", () => Source.Ungroup(index), true); }
        }
    }

    private void InsertAfter(int index)
    {
        Vector3 a = Source.Nodes[index].Position;
        Vector3 next = index + 1 < Source.Nodes.Count ? Source.Nodes[index + 1].Position : Source.Closed ? Source.Nodes[0].Position : a + (a - Source.Nodes[Mathf.Max(0, index - 1)].Position).normalized * 10f;
        Vector3 position = (a + next) * 0.5f;
        Run("插入中心线节点", () =>
        {
            int id = Source.InsertNode(index + 1, position);
            _selected.Clear(); _selected.Add(id); _activeId = id;
        }, true);
    }

    private void DeleteSelection() => Run("删除中心线节点", () => Source.DeleteNodes(_selected), true);

    private void GroupSelection()
    {
        int[] ordered = null;
        for(int start = 0; start < Source.Nodes.Count && ordered == null; start++)
        {
            if(!Source.Closed && start + _selected.Count > Source.Nodes.Count) break;
            var candidate = new int[_selected.Count];
            bool consecutive = true;
            for(int i = 0; i < candidate.Length; i++)
            {
                candidate[i] = Source.Nodes[(start + i) % Source.Nodes.Count].Id;
                if(!_selected.Contains(candidate[i])) consecutive = false;
            }
            if(consecutive) ordered = candidate;
        }
        if(ordered == null) { _error = "请选择沿路线连续的三个或四个节点。"; return; }
        Run("组合中心线曲线", () => Source.GroupNodes(ordered), true);
    }

    private void SelectRange(int id)
    {
        int a = Source.IndexOf(_activeId), b = Source.IndexOf(id);
        if(a < 0) a = b;
        for(int i = Mathf.Min(a, b); i <= Mathf.Max(a, b); i++) _selected.Add(Source.Nodes[i].Id);
    }

    private void Run(string label, Action action, bool structural = false)
    {
        bool success = false;
        try
        {
            TrackNodeEditing.Edit(Source, label, action);
            _selected.RemoveWhere(id => Source.IndexOf(id) < 0);
            _error = null; success = true;
        }
        catch(Exception exception) { _error = exception.Message; }
        Repaint();
        if(success && structural) GUIUtility.ExitGUI();
    }

    private void DrawError()
    {
        if(!string.IsNullOrEmpty(_error)) EditorGUILayout.HelpBox(_error, MessageType.Error);
    }

    private void OnSceneGUI()
    {
        if(Application.isPlaying || Source.Nodes.Count < 2) return;
        try
        {
            foreach(var segment in Source.GetSegments())
            {
                BezierCurve curve = segment.Curve;
                Vector3 a = Source.transform.TransformPoint(curve.P0), b = Source.transform.TransformPoint(curve.P3);
                Handles.DrawBezier(a, b, Source.transform.TransformPoint(curve.P1), Source.transform.TransformPoint(curve.P2), new Color(0.2f, 0.9f, 1f), null, 3f);
            }
            foreach(var group in Source.Groups)
            {
                Handles.color = new Color(1f, 0.65f, 0.15f);
                for(int i = 0; i < group.Count - 1; i++)
                    Handles.DrawDottedLine(Source.transform.TransformPoint(Source.Nodes[Source.IndexOf(group[i])].Position), Source.transform.TransformPoint(Source.Nodes[Source.IndexOf(group[i + 1])].Position), 5f);
            }
        }
        catch { }

        foreach(var node in Source.Nodes)
        {
            Vector3 world = Source.transform.TransformPoint(node.Position);
            Handles.color = _selected.Contains(node.Id) ? Color.yellow : Source.IsControl(node.Id) ? new Color(1f, 0.6f, 0.15f) : Color.cyan;
            if(Handles.Button(world, Quaternion.identity, HandleUtility.GetHandleSize(world) * 0.055f, HandleUtility.GetHandleSize(world) * 0.075f, Handles.DotHandleCap))
            {
                if(Event.current.shift && _activeId != 0) SelectRange(node.Id);
                else
                {
                    if(!Event.current.control && !Event.current.command) _selected.Clear();
                    if(!_selected.Add(node.Id)) _selected.Remove(node.Id);
                }
                _activeId = node.Id; Repaint();
            }
            Handles.Label(world + Vector3.up * HandleUtility.GetHandleSize(world) * 0.08f, $"{Source.IndexOf(node.Id)} {(Source.IsControl(node.Id) ? "控制" : "锚点")}");
        }
        if(_selected.Count > 0)
        {
            Tools.hidden = true; _hidTools = true;
            Vector3 center = Vector3.zero;
            int count = 0;
            foreach(var node in Source.Nodes) if(_selected.Contains(node.Id)) { center += node.Position; count++; }
            if(count > 0)
            {
                center /= count;
                EditorGUI.BeginChangeCheck();
                Vector3 moved = Handles.PositionHandle(Source.transform.TransformPoint(center), Source.transform.rotation);
                if(EditorGUI.EndChangeCheck())
                {
                    Vector3 delta = Source.transform.InverseTransformPoint(moved) - center; delta.y = 0f;
                    Run("移动中心线节点", () =>
                    {
                        for(int i = 0; i < Source.Nodes.Count; i++)
                        {
                            var node = Source.Nodes[i];
                            if(_selected.Contains(node.Id)) Source.SetPosition(node.Id, node.Position + delta);
                        }
                    });
                }
            }
        }
        else if(_hidTools) { Tools.hidden = _oldToolsHidden; _hidTools = false; }
        if(Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
        {
            _selected.Clear(); Event.current.Use(); Repaint(); SceneView.RepaintAll();
        }
    }
}
