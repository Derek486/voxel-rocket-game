using UnityEngine;

public sealed class PlaygroundShipDisplay : MonoBehaviour
{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    [SerializeField] ShipUpgradeCatalog catalog;
    [SerializeField, Range(1, 5)] int tier = 1;

    void Start()
    {
        var state = new ShipUpgradeState();
        foreach (var category in ShipUpgradeCatalog.Categories) state = state.With(category, tier);
        GetComponent<ShipVisualAssembler>().AssembleDisplay(catalog, state);
    }
#endif
}
