using UnityEngine;

public class NormalStudent : NPC
{
    [SerializeField] private Renderer _model;

    public bool PhoneTaken { get; private set; }
    internal Renderer Model => _model;
}
