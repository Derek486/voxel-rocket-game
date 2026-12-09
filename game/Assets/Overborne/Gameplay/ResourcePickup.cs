using UnityEngine;

public sealed class ResourcePickup : WorldInteraction
{
    [SerializeField] ResourceDefinition resource;
    [SerializeField, Min(1)] int amount = 1;
    [SerializeField] string saveId;
    int? remaining;

    public ResourceDefinition Item => resource;
    void Awake() => PickupPresentation.Attach(transform);
    public override string Prompt(CrewSession crew) => crew.CanExplore ? $"Recoger {resource.nombre} ×{remaining ?? amount}" : null;

    public override void Use(CrewSession crew)
    {
        if (!isActiveAndEnabled || !crew.CanExplore) return;
        int available = remaining ?? amount;
        int taken = crew.Inventory.Collect(resource, available, saveId);
        if (taken == 0) { crew.Notify("No hay espacio en la mochila"); return; }
        remaining = available - taken;
        crew.Notify($"+{taken} · {resource.nombre}" + (remaining > 0 ? $" · quedan {remaining}" : ""));
        if (remaining == 0) gameObject.SetActive(false);
    }

    internal void Restore(Backpack inventory)
    {
        if (string.IsNullOrEmpty(saveId)) return;
        remaining = inventory.RemainingPickup(saveId, amount);
        gameObject.SetActive(remaining > 0);
    }

    public void ResetPickup()
    {
        remaining = null;
        gameObject.SetActive(true);
    }
}
