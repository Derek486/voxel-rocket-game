using UnityEngine;

/// <summary>
/// Proyectil simple para el nivel de vuelo A -> B del Capítulo I (jugador o centinela).
/// </summary>
[RequireComponent(typeof(SphereCollider))]
[RequireComponent(typeof(Rigidbody))]
public sealed class Cap1ShipProjectile : MonoBehaviour
{
    Vector3 velocity;
    float damage;
    float lifeRemaining;
    bool fromPlayer;
    Color sparkColor;

    public void Launch(Vector3 dir, float speed, float dmg, float lifetime, bool isPlayerShot)
    {
        velocity = dir.normalized * speed;
        damage = dmg;
        lifeRemaining = lifetime;
        fromPlayer = isPlayerShot;

        var mr = GetComponent<MeshRenderer>();
        sparkColor = mr != null && mr.sharedMaterial != null
            ? mr.sharedMaterial.color
            : (isPlayerShot ? new Color(0.24f, 0.85f, 1f) : new Color(1f, 0.35f, 0.25f));

        var rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.isKinematic = true;

        var col = GetComponent<SphereCollider>();
        col.isTrigger = true;
        if (col.radius <= 0.01f)
            col.radius = 0.42f;
    }

    void Update()
    {
        transform.position += velocity * Time.deltaTime;
        lifeRemaining -= Time.deltaTime;
        if (lifeRemaining <= 0f)
            Destroy(gameObject);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other == null) return;

        if (fromPlayer)
        {
            var obstacle = other.GetComponentInParent<Cap1FlightObstacle>();
            if (obstacle != null)
            {
                Cap1FlightVfx.SpawnSparkBurst(transform.position, sparkColor, 7);
                obstacle.TakeDamage(damage);
                Destroy(gameObject);
                return;
            }

            var sentinel = other.GetComponentInParent<Cap1FlightSentinel>();
            if (sentinel != null)
            {
                Cap1FlightVfx.SpawnSparkBurst(transform.position, sparkColor, 7);
                sentinel.TakeDamage(damage);
                Destroy(gameObject);
                return;
            }
        }
        else
        {
            var ship = other.GetComponentInParent<Cap1ShipFlightController>();
            if (ship != null)
            {
                Cap1FlightVfx.SpawnSparkBurst(transform.position, sparkColor, 7);
                ship.ApplyHazardDamage(damage);
                Destroy(gameObject);
            }
        }
    }
}
