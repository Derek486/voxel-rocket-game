using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public sealed class GroundCheckpoint : MonoBehaviour
{
    [SerializeField] Transform arrival;
    [SerializeField] Renderer indicator;
    [SerializeField] Material idle, reached;

    void OnTriggerEnter(Collider other)
    {
        if (!other.TryGetComponent<CrewSession>(out var crew) || !crew.CanSetCheckpoint) return;
        crew.SetCheckpoint(arrival);
        indicator.sharedMaterial = reached;
    }

    public void ResetCheckpoint() => indicator.sharedMaterial = idle;
}
