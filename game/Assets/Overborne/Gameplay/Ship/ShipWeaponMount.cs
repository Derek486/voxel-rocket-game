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
    Ray? aim;

    public float Range => referenceRange * ship.Stats.AttackRangeMultiplier;
    internal bool Aiming => aim.HasValue && ship.Visuals.Turret != null;
    internal bool Deploying => Aiming && !ship.Visuals.Turret.Ready;

    void Awake() => ship = GetComponent<ShipSystems>();

    public void Aim(Ray? pointer, float dt)
    {
        aim = ship.Integrity > 0 && ship.Flight.VueloHabilitado && !ship.Flight.Docking ? pointer : null;
        ship.Visuals.Turret?.Aim(aim, dt);
    }

    public bool TryFire(out float damage)
    {
        damage = 0;
        var turret = ship.Visuals.Turret;
        if (aim is not Ray pointer || Time.time < nextPulse || ship.Integrity <= 0 ||
            !ship.Flight.VueloHabilitado || ship.Flight.Docking || turret == null || !turret.Ready) return false;
        nextPulse = Time.time + 1 / ship.Stats.FireRate;
        turret.Shoot(out var muzzle, out var direction);
        // Project the visible muzzle onto the flight plane along the side camera's view.
        Vector3 origin = muzzle + pointer.direction * ((ship.Flight.Body.position.z - muzzle.z) / pointer.direction.z);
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
        pulse.startColor = turret.Signal;
        pulse.endColor = Color.Lerp(turret.Signal, Color.white, .5f);
        pulse.startWidth = .11f;
        pulse.endWidth = .05f;
        pulse.SetPosition(0, muzzle);
        pulse.SetPosition(1, end + muzzle - origin);
        Destroy(pulse.gameObject, .09f);
        return true;
    }
}
