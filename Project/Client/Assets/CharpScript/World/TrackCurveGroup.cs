using System;
using UnityEngine;

[Serializable]
public sealed class TrackCurveGroup
{
    [SerializeField] private int[] _nodeIds;

    public int Count => _nodeIds != null ? _nodeIds.Length : 0;
    public int this[int index] => _nodeIds[index];

    public TrackCurveGroup(int[] nodeIds)
    {
        _nodeIds = (int[])nodeIds.Clone();
    }

    public bool Contains(int id)
    {
        for(int i = 0; i < Count; i++)
            if(_nodeIds[i] == id) return true;
        return false;
    }
}
