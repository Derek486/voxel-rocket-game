using UnityEngine;

public interface IShipDamageTarget
{
    void ReceiveShipHit(float damage, Vector3 position, Vector3 normal);
}

[RequireComponent(typeof(ShipSystems))]
public sealed class ShipWeaponMount : MonoBehaviour
{
    [SerializeField] Material pulseMaterial;
    [SerializeField, Min(1)] float referenceRange = 16;
    readonly RaycastHit[] hits = new RaycastHit[32];
    ShipSystems ship;
    float nextPulse;
    public float Range => referenceRange * ship.Stats.AttackRangeMultiplier;

    void Awake() => ship = GetComponent<ShipSystems>();

    // A flight-path pulse and damage receiver are the integration point for future space combat.
    public bool TryFire(out float damage)
    {
        damage = 0;
        if (Time.time < nextPulse || ship.Integrity <= 0 || !ship.Flight.VueloHabilitado ||
            !ship.Visuals.Shoot(out var muzzle, out var color)) return false;
        nextPulse = Time.time + 1 / ship.Stats.FireRate;
        Vector3 direction = NaveController.DireccionDeProa(ship.Flight.AnguloActual);
        Vector3 origin = new Vector3(muzzle.x, muzzle.y, ship.Flight.Body.position.z);
        Vector3 end = origin + direction * Range;
        RaycastHit nearest = default;
        float distance = Range;
        int count = Physics.RaycastNonAlloc(origin, direction, hits, Range, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            var hit = hits[i];
            if (hit.collider.attachedRigidbody == ship.Flight.Body || hit.distance >= distance) continue;
            nearest = hit;
            distance = hit.distance;
            end = hit.point;
        }
        if (nearest.collider != null)
        {
            var target = nearest.collider.GetComponentInParent<IShipDamageTarget>();
            if (target != null)
            {
                damage = ship.Stats.BaseDamage;
                target.ReceiveShipHit(damage, nearest.point, nearest.normal);
            }
        }
        var pulse = new GameObject("Pulso de nave").AddComponent<LineRenderer>();
        pulse.sharedMaterial = pulseMaterial;
        pulse.startColor = color;
        pulse.endColor = Color.Lerp(color, Color.white, .5f);
        pulse.startWidth = .11f;
        pulse.endWidth = .05f;
        pulse.SetPosition(0, muzzle);
        pulse.SetPosition(1, end);
        Destroy(pulse.gameObject, .09f);
        return true;
    }
}
