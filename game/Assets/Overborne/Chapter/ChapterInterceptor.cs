using UnityEngine;

// Un pulso por patrulla: el trazo fino fija la trayectoria antes de disparar.
public sealed class ChapterInterceptor : MonoBehaviour, IShipDamageTarget
{
    public string id, beatId;
    [Min(1)] public float integrity = 20, damage = 8, period = 3;
    public LineRenderer warning;
    public Transform bolt;
    public AudioClip pulse, impact;
    public ParticleSystem sparks;
    ChapterSession chapter;
    ShipSystems ship;
    Vector3 origin, course;
    float health, next, remaining;

    internal void Deploy(ChapterSession session, ShipSystems target, bool active)
    {
        if (chapter == null) origin = transform.position;
        chapter = session;
        ship = target;
        gameObject.SetActive(active);
        health = integrity;
        remaining = 0;
        warning.enabled = false;
        bolt.gameObject.SetActive(false);
        next = Time.time + 2.3f;
    }

    void Update()
    {
        if (Time.deltaTime <= 0 || ship.Integrity <= 0) return;
        var delta = ship.Flight.Body.position - transform.position;
        if (remaining > 0)
        {
            float step = Mathf.Min(remaining, 10 * Time.deltaTime);
            if (Physics.SphereCast(bolt.position, .16f, course, out var hit, step, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.rigidbody == ship.Flight.Body) ship.Damage(damage, hit.point, hit.normal);
                remaining = 0;
            }
            else
            {
                bolt.position += step * course;
                remaining -= step;
            }
            if (remaining <= 0) bolt.gameObject.SetActive(false);
        }
        if (warning.enabled)
        {
            if (Time.time < next) return;
            warning.enabled = false;
            remaining = 20;
            bolt.position = transform.position + course * 1.6f;
            bolt.gameObject.SetActive(true);
            chapter.PlayEffect(pulse);
            next = Time.time + period;
            return;
        }
        // El pulso es hijo de la patrulla. No desplazar su origen durante el disparo.
        if (remaining > 0) return;
        transform.position = origin + Vector3.up * (Mathf.Sin(Time.time * 1.1f + origin.x) * 1.35f);
        if (delta.sqrMagnitude > 324 || Time.time < next - .85f) return;
        course = delta.normalized;
        warning.SetPosition(0, transform.position);
        warning.SetPosition(1, transform.position + course * 20);
        warning.enabled = true;
        next = Time.time + .85f;
    }

    public void ReceiveShipHit(float amount, Vector3 position, Vector3 normal)
    {
        if (!isActiveAndEnabled || amount <= 0 || !float.IsFinite(amount)) return;
        health -= amount;
        chapter.PlayEffect(impact);
        var burst = Instantiate(sparks, position, Quaternion.LookRotation(normal), transform.parent);
        if (health <= 0) burst.transform.localScale = Vector3.one * 2.5f;
        if (health > 0) return;
        gameObject.SetActive(false);
        chapter.Down(this);
    }
}
