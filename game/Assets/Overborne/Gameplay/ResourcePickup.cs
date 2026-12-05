using UnityEngine;

public sealed class ResourcePickup : WorldInteraction
{
    [SerializeField] ResourceDefinition resource;
    [SerializeField, Min(1)] int amount = 1;

    public override string Prompt(CrewSession crew) => $"Recoger {resource.nombre} ×{amount}";

    public override void Use(CrewSession crew)
    {
        if (!isActiveAndEnabled || !crew.Inventory.Add(resource, amount)) return;
        crew.Notify($"+{amount} · {resource.nombre}");
        gameObject.SetActive(false);
    }
}
