using UnityEngine;

[RequireComponent(typeof(Collider))]
public sealed class Merchant : WorldInteraction
{
    [SerializeField] MerchantCatalog catalog;
    [Tooltip("Volumen local que contiene las posiciones de atraque de la ubicación.")]
    [SerializeField] Bounds serviceArea;

    public MerchantCatalog Catalog => catalog;
    internal bool HasEngineering => catalog != null && catalog.Engineering;

    internal bool CanService(ShipSystems ship) => isActiveAndEnabled && ship.Boarding.Parked &&
        ship.gameObject.scene == gameObject.scene &&
        serviceArea.Contains(transform.InverseTransformPoint(ship.Flight.Body.position));

    public override string Prompt(CrewSession crew) => crew.CanExplore && !crew.InputBlocked &&
        catalog != null && catalog.IsConfigured ? "Comerciar" : null;

    public override void Use(CrewSession crew) => crew.OpenTrade(this);

    void OnDrawGizmosSelected()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(serviceArea.center, serviceArea.size);
    }
}
