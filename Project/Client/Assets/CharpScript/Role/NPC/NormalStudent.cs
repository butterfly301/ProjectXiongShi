using UnityEngine;

public class NormalStudent : NPC
{
    [SerializeField] private TriggerCollider _trigger;
    [SerializeField] private Renderer _model;

    public bool PhoneTaken { get; private set; }
    internal Renderer Model => _model;

    private void OnEnable() => _trigger.Entered += GivePhone;
    private void OnDisable() => _trigger.Entered -= GivePhone;

    private void GivePhone(Collider other)
    {
        var player = other.GetComponentInParent<Player>();
        if(player == null || !GameState.Instance.TryAddPhone(player)) return;

        PhoneTaken = true;
        _trigger.Close();
    }
}
