using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class TrackNodeEditing
{
    private static readonly HashSet<UnityEngine.Splines.SplineContainer> DerivedOutputs = new HashSet<UnityEngine.Splines.SplineContainer>();

    static TrackNodeEditing()
    {
        EditorApplication.delayCall += RefreshVisibility;
        EditorApplication.hierarchyChanged += RefreshVisibility;
        Undo.undoRedoPerformed += RefreshVisibility;
        ObjectChangeEvents.changesPublished += OnObjectChanges;
        EditorApplication.playModeStateChanged += state =>
        {
            if(state == PlayModeStateChange.EnteredEditMode) RefreshVisibility();
        };
    }

    public static void HideOutput(TrackNodePath source)
    {
        if(Application.isPlaying || source.Output == null) return;
        DerivedOutputs.Add(source.Output);
        if((source.Output.hideFlags & HideFlags.HideInInspector) == 0) source.Output.hideFlags |= HideFlags.HideInInspector;
    }

    private static void OnObjectChanges(ref ObjectChangeEventStream stream)
    {
        for(int i = 0; i < stream.length; i++)
        {
            if(stream.GetEventType(i) != ObjectChangeKind.ChangeGameObjectStructure) continue;
            RefreshVisibility();
            return;
        }
    }

    private static void RefreshVisibility()
    {
        if(Application.isPlaying || EditorApplication.isCompiling) return;
        foreach(var source in Resources.FindObjectsOfTypeAll<TrackNodePath>())
        {
            var path = source.GetComponent<TrackPath>();
            if(path != null && path.NodeSource == source) HideOutput(source);
        }

        DerivedOutputs.RemoveWhere(output =>
        {
            if(output == null) return true;
            var path = output.GetComponent<TrackPath>();
            bool derived = path != null && path.NodeSource != null && path.NodeSource.Output == output;
            if(!derived) output.hideFlags &= ~HideFlags.HideInInspector;
            return !derived;
        });
    }

    public static TrackNodePath Enable(TrackPath path)
    {
        if(Application.isPlaying) throw new InvalidOperationException("请在编辑模式启用节点编辑。");
        if(path.NodeSource != null)
        {
            HideOutput(path.NodeSource);
            return path.NodeSource;
        }
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        try
        {
            var source = path.GetComponent<TrackNodePath>();
            if(source == null) source = Undo.AddComponent<TrackNodePath>(path.gameObject);
            Undo.RecordObjects(new UnityEngine.Object[] { source, source.GetComponent<UnityEngine.Splines.SplineContainer>(), path }, "启用跑道节点编辑");
            if(source.Nodes.Count < 2) source.ImportSpline(path.Centerline);
            path.BindNodes(source);
            source.SynchronizeSpline();
            HideOutput(source);
            Record(source);
            Record(source.Output);
            Record(path);
            Undo.CollapseUndoOperations(group);
            return source;
        }
        catch
        {
            Undo.RevertAllDownToGroup(group);
            throw;
        }
    }

    public static void Edit(TrackNodePath source, string label, Action action)
    {
        if(Application.isPlaying) throw new InvalidOperationException("请在编辑模式修改节点。");
        var path = source.GetComponent<TrackPath>();
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(label);
        Undo.RecordObjects(new UnityEngine.Object[] { source, source.Output, path }, label);
        try
        {
            action();
            source.SynchronizeSpline();
            if(path.NodeSource != source) path.BindNodes(source);
            HideOutput(source);
            Record(source);
            Record(source.Output);
            Record(path);
            Undo.CollapseUndoOperations(group);
            SceneView.RepaintAll();
        }
        catch
        {
            Undo.FlushUndoRecordObjects();
            Undo.RevertAllDownToGroup(group);
            throw;
        }
    }

    public static void Select(TrackNodePath source)
    {
        Selection.activeGameObject = source.gameObject;
        UnityEditor.EditorTools.ToolManager.SetActiveContext<UnityEditor.EditorTools.GameObjectToolContext>();
        Tools.current = Tool.Move;
        if(SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.drawGizmos = true;
        SceneView.FrameLastActiveSceneView();
    }

    private static void Record(UnityEngine.Object target)
    {
        EditorUtility.SetDirty(target);
        if(PrefabUtility.IsPartOfPrefabInstance(target)) PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        var component = target as Component;
        if(component != null && component.gameObject.scene.IsValid()) EditorSceneManager.MarkSceneDirty(component.gameObject.scene);
    }
}
