using UnityEngine;

public sealed class ResourcePickup : WorldInteraction
{
    [SerializeField] ResourceDefinition resource;
    [SerializeField, Min(1)] int amount = 1;
    [SerializeField] string saveId;
    [SerializeField] bool physicalPresentation;
    int? remaining;
    string prompt;

    public ResourceDefinition Item => resource;
    internal string SaveId => saveId;
    internal int Available => remaining ?? amount;
    void Awake()
    {
        if (!physicalPresentation) PickupPresentation.Attach(transform);
    }
    public override string Prompt(CrewSession crew) =>
        crew.CanExplore ? prompt ??= $"Recoger {resource.nombre} ×{Available}" : null;

    public override void Use(CrewSession crew)
    {
        if (!isActiveAndEnabled || !crew.CanExplore) return;
        int available = Available;
        int taken = crew.Inventory.Collect(resource, available, saveId);
        if (taken == 0) { crew.Notify("No hay espacio en la mochila"); return; }
        remaining = available - taken;
        prompt = null;
        crew.Notify($"+{taken} · {resource.nombre}" + (remaining > 0 ? $" · quedan {remaining}" : ""));
        if (remaining == 0) gameObject.SetActive(false);
    }

    internal void Restore(Backpack inventory)
    {
        if (string.IsNullOrEmpty(saveId)) return;
        remaining = inventory.RemainingPickup(saveId, amount);
        prompt = null;
        gameObject.SetActive(remaining > 0);
    }

    public void ResetPickup()
    {
        remaining = null;
        prompt = null;
        gameObject.SetActive(true);
    }
}
