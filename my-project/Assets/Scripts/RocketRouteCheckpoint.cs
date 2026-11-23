using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class RocketRouteCheckpoint : MonoBehaviour
{
    [SerializeField] private RocketRoute ruta;
    [SerializeField] private Renderer[] indicadores = new Renderer[0];
    [SerializeField] private Material pendiente;
    [SerializeField] private Material alcanzado;
    public bool Alcanzado { get; private set; }

    public void Configure(RocketRoute route, Renderer[] markers, Material waiting, Material reached)
    {
        ruta = route; indicadores = markers; pendiente = waiting; alcanzado = reached;
        GetComponent<BoxCollider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other) { Check(other); }
    // Stay permite activar un punto solapado despues de cruzar el anterior.
    void OnTriggerStay(Collider other) { Check(other); }

    void Check(Collider other)
    {
        if (Alcanzado || ruta == null) return;
        var ship = RocketRouteTags.FindShip(other);
        if (ship != null) ruta.TryReach(this, ship);
    }

    public void SetReached(bool reached)
    {
        Alcanzado = reached;
        foreach (var marker in indicadores)
            if (marker != null) marker.sharedMaterial = reached ? alcanzado : pendiente;
    }
}
