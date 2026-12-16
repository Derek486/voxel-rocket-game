using UnityEngine;

public sealed class ChapterHazard : MonoBehaviour
{
    [SerializeField, Min(1)] int damage = 12;
    [SerializeField, Min(.1f)] float interval = 1.5f;
    [SerializeField] bool pulsing;
    [SerializeField] Renderer warning;
    [SerializeField] Light glow;
    float groundHitAt, shipHitAt;
    const float ColdSeconds = 2.15f;
    Vector3 fullSize;
    float Phase => Mathf.Repeat(Time.time, 4);
    bool Hot => !pulsing || Phase > ColdSeconds;

    void Awake()
    {
        if (warning) fullSize = warning.transform.localScale;
    }

    void Update()
    {
        // Una franja estrecha anticipa la descarga durante el último segundo seguro.
        float charge = pulsing ? Mathf.Clamp01(Phase - ColdSeconds + 1) : 1;
        if (warning)
        {
            warning.enabled = charge > 0;
            float fill = Hot ? 1 : charge * .45f;
            var size = fullSize;
            if (size.y > size.x) size.y *= fill;
            else size.z *= fill;
            warning.transform.localScale = size;
        }
        if (glow) glow.intensity = Mathf.Lerp(.45f, 3, charge);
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
