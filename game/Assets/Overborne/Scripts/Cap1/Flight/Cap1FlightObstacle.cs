using UnityEngine;

/// <summary>
/// Obstáculo o basura espacial en rutas de vuelo A -> B.
/// Se desplaza con velocidad inversamente proporcional a su tamaño, gira lentamente
/// y puede destruirse con disparos de la nave.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public sealed class Cap1FlightObstacle : MonoBehaviour
{
    [SerializeField] float maxHp = 35f;
    [SerializeField] float collisionDamage = 25f;
    [SerializeField] int creditRewardOnDestroy = 5;
    [SerializeField] Vector3 spinSpeed = new(5f, 8f, 4f);
    [SerializeField] Vector2 driftVelocity = Vector2.zero;
    [SerializeField] Vector2 minBounds = new(14f, -8.5f);
    [SerializeField] Vector2 maxBounds = new(192f, 8.5f);

    float hp;
    bool destroyed;

    public float CollisionDamage => collisionDamage;

    void Awake()
    {
        hp = maxHp;
        var rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.isKinematic = true;
        EnsureTriggerCollider();
    }

    public void Configure(float obstacleHp, float damage, int credits, Vector3 spin, Vector2 drift, Vector2 boundsMin, Vector2 boundsMax)
    {
        maxHp = obstacleHp;
        hp = obstacleHp;
        collisionDamage = damage;
        creditRewardOnDestroy = credits;
        spinSpeed = spin;
        driftVelocity = drift;
        minBounds = boundsMin;
        maxBounds = boundsMax;
    }

    void Update()
    {
        transform.Rotate(spinSpeed * Time.deltaTime, Space.Self);

        if (driftVelocity.sqrMagnitude > 0.0001f)
        {
            Vector3 pos = transform.position;
            pos.x += driftVelocity.x * Time.deltaTime;
            pos.y += driftVelocity.y * Time.deltaTime;
            pos.z = 0f;

            if (pos.x < minBounds.x)
            {
                pos.x = minBounds.x;
                driftVelocity.x = Mathf.Abs(driftVelocity.x);
            }
            else if (pos.x > maxBounds.x)
            {
                pos.x = maxBounds.x;
                driftVelocity.x = -Mathf.Abs(driftVelocity.x);
            }

            if (pos.y < minBounds.y)
            {
                pos.y = minBounds.y;
                driftVelocity.y = Mathf.Abs(driftVelocity.y);
            }
            else if (pos.y > maxBounds.y)
            {
                pos.y = maxBounds.y;
                driftVelocity.y = -Mathf.Abs(driftVelocity.y);
            }

            transform.position = pos;
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (destroyed || other == null) return;
        var otherObs = other.GetComponentInParent<Cap1FlightObstacle>();
        if (otherObs == null || otherObs == this) return;

        Vector2 normal = new Vector2(
            transform.position.x - otherObs.transform.position.x,
            transform.position.y - otherObs.transform.position.y);
        if (normal.sqrMagnitude < 0.0001f)
            normal = Vector2.up;
        normal.Normalize();

        float speed = Mathf.Max(0.8f, driftVelocity.magnitude);
        driftVelocity = normal * speed;
        transform.position += new Vector3(normal.x, normal.y, 0f) * 0.12f;
    }

    public void TakeDamage(float amount)
    {
        if (destroyed || amount <= 0f) return;
        hp -= amount;
        if (hp > 0f) return;

        destroyed = true;
        float cubeSize = Mathf.Clamp(transform.localScale.x * 0.45f, 0.15f, 0.34f);
        Cap1FlightVfx.SpawnDebrisBurst(transform.position, new Color(0.60f, 0.65f, 0.72f), 12, cubeSize);

        if (creditRewardOnDestroy > 0 && Cap1RunManager.Instance != null)
            Cap1RunManager.Instance.Session.AddCredits(creditRewardOnDestroy);

        Destroy(gameObject);
    }

    void EnsureTriggerCollider()
    {
        var colliders = GetComponentsInChildren<Collider>();
        if (colliders.Length > 0)
        {
            for (int i = 0; i < colliders.Length; i++)
            {
                if (colliders[i] is MeshCollider mc && !mc.convex)
                    mc.convex = true;
                colliders[i].isTrigger = true;
            }
            return;
        }

        var sphere = gameObject.AddComponent<SphereCollider>();
        sphere.isTrigger = true;
        sphere.radius = 1.2f;
    }
}
