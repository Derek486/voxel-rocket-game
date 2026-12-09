using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class RocketFuelPickup : MonoBehaviour
{
    [SerializeField] private RocketRoute ruta;
    [SerializeField, Min(1)] private float cantidad = 100f;
    [SerializeField] private Transform visual;
    [SerializeField, Min(0)] private float velocidadGiro = 55f;
    public bool Recogido { get; private set; }

    void Awake()
    {
        if (visual != null) PickupPresentation.Attach(transform, visual);
    }

    public void Configure(RocketRoute route, Transform model, float amount = 100)
    {
        ruta = route; visual = model; cantidad = amount;
        GetComponent<BoxCollider>().isTrigger = true;
    }

    void Update()
    {
        // Solo rota el modelo: el trigger permanece estable y alineado con la ruta XY.
        if (visual != null && !Recogido) visual.Rotate(Vector3.up, velocidadGiro * Time.deltaTime, Space.Self);
    }

    void OnTriggerEnter(Collider other) { TryCollect(other); }
    void OnTriggerStay(Collider other) { TryCollect(other); }

    void TryCollect(Collider other)
    {
        if (Recogido || ruta == null) return;
        var ship = RocketRouteTags.FindShip(other);
        if (ship == null || !ruta.CanCollect(ship)) return;
        float restored = ship.RestaurarCombustible(cantidad);
        if (restored <= 0) return; // No desperdiciar recargas con el deposito lleno.
        Recogido = true; // Antes de desactivar: una sola recarga para todos los colliders de la nave.
        ruta.NotifyFuel(restored);
        gameObject.SetActive(false);
    }

    public void ResetPickup()
    {
        Recogido = false;
        if (visual != null) visual.localRotation = Quaternion.identity;
        gameObject.SetActive(true);
    }
}
