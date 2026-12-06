using UnityEngine;

public sealed class ShipCabin : MonoBehaviour
{
    [SerializeField] Transform arrival, reactorSocket, cargoSocket;
    public Transform Arrival => arrival;

    public Transform Socket(ShipUpgradeCategory category) => category switch
    {
        ShipUpgradeCategory.Reactor => reactorSocket,
        ShipUpgradeCategory.Cargo => cargoSocket,
        _ => null
    };
}
