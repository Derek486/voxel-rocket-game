using UnityEngine;

/// <summary>Se coloca junto a cada collider solido; no requiere un Rigidbody estatico.</summary>
[RequireComponent(typeof(BoxCollider))]
public class RocketRouteObstacle : MonoBehaviour
{
    [SerializeField] private RocketRoute ruta;
    public void Configure(RocketRoute route) { ruta = route; }

    void OnCollisionEnter(Collision collision)
    {
        var ship = RocketRouteTags.FindShip(collision.collider);
        if (ship != null && ruta != null && !ship.TryGetComponent<ShipSystems>(out _))
            ruta.Crash(ship, "Impacto con " + (transform.parent != null ? transform.parent.name : name));
    }
}
