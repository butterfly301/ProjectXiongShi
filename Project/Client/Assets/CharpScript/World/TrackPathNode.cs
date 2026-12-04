using System;
using UnityEngine;

[Serializable]
public struct TrackPathNode
{
    [SerializeField] private int _id;
    [SerializeField] private Vector3 _position;

    public int Id => _id;
    public Vector3 Position => _position;

    public TrackPathNode(int id, Vector3 position)
    {
        _id = id;
        _position = position;
    }
}
