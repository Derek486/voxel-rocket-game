using UnityEngine;

/// <summary>
/// Proyectil para combate a pie en el Capítulo I (pistola de Bel o enemigos a distancia).
/// </summary>
[RequireComponent(typeof(SphereCollider))]
[RequireComponent(typeof(Rigidbody))]
public sealed class Cap1GroundProjectile : MonoBehaviour
{
    Vector3 velocity;
    float damage;
    float lifeRemaining;
    bool fromPlayer;
    Color sparkColor;

    public void Launch(Vector3 dir, float speed, float dmg, float lifetime, bool isPlayerShot)
    {
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f) dir = Vector3.forward;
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
            col.radius = 0.25f;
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
        if (other.GetComponent<Cap1GroundPickup>() != null) return;
        if (other.GetComponent<Cap1GroundExtractionPoint>() != null) return;

        if (fromPlayer)
        {
            if (other.GetComponentInParent<Cap1GroundPlayerController>() != null) return;

            var enemy = other.GetComponentInParent<Cap1GroundEnemy>();
            if (enemy != null)
            {
                Cap1FlightVfx.SpawnSparkBurst(transform.position, sparkColor, 6);
                enemy.TakeDamage(damage, velocity.normalized * 4f);
                Destroy(gameObject);
                return;
            }

            var boss = other.GetComponentInParent<Cap1BossController>();
            if (boss != null)
            {
                Cap1FlightVfx.SpawnSparkBurst(transform.position, sparkColor, 7);
                boss.TakeDamage(damage);
                Destroy(gameObject);
                return;
            }
        }
        else
        {
            if (other.GetComponentInParent<Cap1GroundEnemy>() != null) return;

            var player = other.GetComponentInParent<Cap1GroundPlayerController>();
            if (player != null)
            {
                Cap1FlightVfx.SpawnSparkBurst(transform.position, sparkColor, 6);
                player.TakeDamage(damage);
                Destroy(gameObject);
                return;
            }
        }

        // Obstáculo sólido del escenario (no trigger)
        if (!other.isTrigger)
        {
            Cap1FlightVfx.SpawnSparkBurst(transform.position, sparkColor, 5);
            Destroy(gameObject);
        }
    }
}
