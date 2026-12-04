using System;
using UnityEngine;

public class TriggerCollider : MonoBehaviour
{
    [SerializeField] private Collider _collider;

    public event Action<Collider> Entered;

    public void Open() => _collider.enabled = true;
    public void Close() => _collider.enabled = false;

    private void OnTriggerEnter(Collider other)
    {
        if(isActiveAndEnabled && _collider.enabled)
            Entered?.Invoke(other);
    }
}
