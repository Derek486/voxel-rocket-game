using UnityEngine;

public sealed class PlaygroundStation : MonoBehaviour
{
    [SerializeField] string title;
    [SerializeField] Transform arrival;
    [SerializeField] bool cabin, flight;
    [SerializeField] PlaygroundEnemySlot[] enemies;
    public string Title => title;
    public Transform Arrival => arrival;
    public bool Cabin => cabin;
    public bool Flight => flight;
    public PlaygroundEnemySlot[] Enemies => enemies;

    public void ResetStation(CrewSession crew, bool ai)
    {
        crew.ClearCheckpointUnder(transform);
        foreach (var item in GetComponentsInChildren<ResourcePickup>(true)) item.gameObject.SetActive(true);
        foreach (var door in GetComponentsInChildren<SlidingDoor>(true)) door.ResetDoor();
        foreach (var checkpoint in GetComponentsInChildren<GroundCheckpoint>(true)) checkpoint.ResetCheckpoint();
        foreach (var preview in GetComponentsInChildren<AnimationReview>(true)) preview.ResetReview();
        foreach (var slot in enemies)
        {
            if (slot.SpawnOnStart) slot.Spawn(crew, ai);
            else slot.Remove();
        }
    }
}
