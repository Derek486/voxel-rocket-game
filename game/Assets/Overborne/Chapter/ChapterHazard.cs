using UnityEngine;

public sealed class ChapterHazard : MonoBehaviour
{
    [SerializeField, Min(1)] int damage = 12;
    [SerializeField, Min(.1f)] float interval = 1.5f;
    [SerializeField] bool pulsing;
    [SerializeField] Renderer warning;
    [SerializeField] Light glow;
    float groundHitAt, shipHitAt;
    bool Hot => !pulsing || Mathf.Repeat(Time.time, 4) > 2.15f;

    void Update()
    {
        if (warning != null) warning.enabled = Hot;
        if (glow != null) glow.intensity = Hot ? 3 : .45f;
    }

    void OnTriggerStay(Collider other)
    {
        if (!Hot) return;
        if (Time.time >= shipHitAt && other.attachedRigidbody != null &&
            other.attachedRigidbody.TryGetComponent<ShipSystems>(out var ship))
        {
            shipHitAt = Time.time + interval;
            ship.Damage(damage, other.ClosestPoint(transform.position), Vector3.up);
        }
        else if (Time.time >= groundHitAt && other.TryGetComponent<GroundActor>(out var actor) && actor.Faction == 0)
        {
            groundHitAt = Time.time + interval;
            actor.TakeDamage(damage);
        }
    }
}
