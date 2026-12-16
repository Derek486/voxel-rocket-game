using UnityEngine;

/// <summary>
/// Adaptación táctica de Floating_Sentinel para niveles de vuelo A -> B del Capítulo I:
/// se desplaza entre puntos aleatorios, esquiva obstáculos, usa animaciones existentes
/// y dispara con cadencia irregular hacia la nave.
/// </summary>
public sealed class Cap1FlightSentinel : MonoBehaviour
{
    [Header("Combate")]
    [SerializeField] float maxHp = 55f;
    [SerializeField] float collisionDamage = 30f;
    [SerializeField] float projectileDamage = 18f;
    [SerializeField] float projectileSpeed = 26f;
    [SerializeField] float activationRange = 48f;
    [SerializeField] int creditReward = 15;
    [SerializeField] Material enemyProjectileMaterial;

    [Header("Movimiento y Evasión")]
    [SerializeField] float moveSpeed = 5.5f;
    [SerializeField] float patrolRadiusX = 11f;
    [SerializeField] float minPatrolY = -7.2f;
    [SerializeField] float maxPatrolY = 7.2f;
    [SerializeField] float avoidanceRadius = 3.2f;
    [SerializeField] float avoidanceForce = 9f;

    float hp;
    Vector3 anchorPos;
    Vector3 currentWaypoint;
    float waypointPauseTimer;
    float fireTimer;
    int burstRemaining;
    float burstTimer;
    bool destroyed;

    Cap1ShipFlightController targetShip;
    Animation legacyAnim;
    string idleClip;
    string moveClip;
    string attackClip;

    public float CollisionDamage => collisionDamage;

    void Awake()
    {
        hp = maxHp;
        anchorPos = transform.position;
        fireTimer = Random.Range(0.9f, 2.5f);
        EnsureTriggerCollider();
        DiscoverAnimations();
        PickNewWaypoint();
    }

    public void Configure(Material projMat)
    {
        if (projMat != null)
            enemyProjectileMaterial = projMat;
    }

    void DiscoverAnimations()
    {
        legacyAnim = GetComponentInChildren<Animation>();
        if (legacyAnim == null) return;

        foreach (AnimationState state in legacyAnim)
        {
            if (state == null || string.IsNullOrEmpty(state.name)) continue;
            string lower = state.name.ToLowerInvariant();
            if (lower.Contains("reposo") || lower.Contains("idle")) idleClip ??= state.name;
            else if (lower.Contains("marcha") || lower.Contains("alerta") || lower.Contains("move")) moveClip ??= state.name;
            else if (lower.Contains("ataque") || lower.Contains("disparo") || lower.Contains("attack")) attackClip ??= state.name;
        }

        string startClip = moveClip ?? idleClip;
        if (!string.IsNullOrEmpty(startClip))
            legacyAnim.CrossFade(startClip, 0.2f);
    }

    void Update()
    {
        if (destroyed) return;

        if (targetShip == null)
            targetShip = FindAnyObjectByType<Cap1ShipFlightController>();

        UpdateMovement();
        UpdateCombat();
    }

    void UpdateMovement()
    {
        if (waypointPauseTimer > 0f)
        {
            waypointPauseTimer -= Time.deltaTime;
            if (waypointPauseTimer <= 0f)
                PickNewWaypoint();
            return;
        }

        Vector3 pos = transform.position;
        Vector3 toWaypoint = currentWaypoint - pos;
        toWaypoint.z = 0f;

        if (toWaypoint.magnitude < 0.85f)
        {
            waypointPauseTimer = Random.Range(0.25f, 0.95f);
            PlayClipIfIdle(idleClip ?? moveClip);
            return;
        }

        Vector3 desiredDir = toWaypoint.normalized;
        Vector3 avoid = ComputeObstacleAvoidance(pos);
        Vector3 finalDir = (desiredDir * moveSpeed + avoid * avoidanceForce);
        finalDir.z = 0f;

        if (finalDir.sqrMagnitude > 0.001f)
        {
            Vector3 step = Vector3.ClampMagnitude(finalDir, moveSpeed) * Time.deltaTime;
            pos += step;
            pos.y = Mathf.Clamp(pos.y, minPatrolY, maxPatrolY);
            pos.z = 0f;
            transform.position = pos;

            // Orientar suavemente hacia el jugador si está cerca, o hacia donde se mueve
            Vector3 lookTarget = targetShip != null && Vector3.Distance(pos, targetShip.transform.position) < activationRange
                ? (targetShip.transform.position - pos)
                : finalDir;
            lookTarget.z = 0f;
            if (lookTarget.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(lookTarget.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 5f);
            }
        }

        PlayClipIfIdle(moveClip ?? idleClip);
    }

    Vector3 ComputeObstacleAvoidance(Vector3 pos)
    {
        Vector3 repulsion = Vector3.zero;
        Collider[] hits = Physics.OverlapSphere(pos, avoidanceRadius);
        for (int i = 0; i < hits.Length; i++)
        {
            var col = hits[i];
            if (col == null) continue;
            if (col.transform.IsChildOf(transform)) continue;

            bool isHazard = col.GetComponentInParent<Cap1FlightObstacle>() != null ||
                            col.GetComponentInParent<Cap1FlightSentinel>() != null;
            if (!isHazard) continue;

            Vector3 away = pos - col.ClosestPoint(pos);
            away.z = 0f;
            float dist = away.magnitude;
            if (dist < 0.05f)
                away = (pos - col.transform.position);
            away.z = 0f;

            if (away.sqrMagnitude > 0.0001f)
                repulsion += away.normalized * (1f - Mathf.Clamp01(dist / avoidanceRadius));
        }
        return repulsion;
    }

    void PickNewWaypoint()
    {
        for (int attempt = 0; attempt < 6; attempt++)
        {
            float rx = anchorPos.x + Random.Range(-patrolRadiusX, patrolRadiusX);
            float ry = Random.Range(minPatrolY, maxPatrolY);
            Vector3 candidate = new(rx, ry, 0f);
            if (!IsBlockedByObstacle(candidate))
            {
                currentWaypoint = candidate;
                return;
            }
        }
        currentWaypoint = new Vector3(anchorPos.x, Random.Range(minPatrolY, maxPatrolY), 0f);
    }

    bool IsBlockedByObstacle(Vector3 point)
    {
        Collider[] hits = Physics.OverlapSphere(point, 1.8f);
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i] != null && hits[i].GetComponentInParent<Cap1FlightObstacle>() != null)
                return true;
        }
        return false;
    }

    void UpdateCombat()
    {
        if (targetShip == null || !targetShip.IsFlightActive)
            return;

        float dist = Vector3.Distance(transform.position, targetShip.transform.position);
        if (dist > activationRange)
            return;

        if (burstRemaining > 0)
        {
            burstTimer -= Time.deltaTime;
            if (burstTimer <= 0f)
            {
                FireAtShip();
                burstRemaining--;
                burstTimer = 0.22f;
            }
            return;
        }

        fireTimer -= Time.deltaTime;
        if (fireTimer <= 0f)
        {
            // Ráfaga irregular de 1 o 2 disparos y pausa aleatoria
            burstRemaining = Random.value < 0.35f ? 2 : 1;
            burstTimer = 0f;
            fireTimer = Random.Range(1.25f, 3.1f);
        }
    }

    void FireAtShip()
    {
        if (legacyAnim != null && !string.IsNullOrEmpty(attackClip))
            legacyAnim.CrossFade(attackClip, 0.1f);

        Vector3 dir = (targetShip.transform.position - transform.position);
        dir.z = 0f;
        if (dir.sqrMagnitude < 0.01f)
            dir = Vector3.left;

        // Ligera dispersión orgánica
        float spread = Random.Range(-7f, 7f);
        dir = Quaternion.Euler(0f, 0f, spread) * dir.normalized;

        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Cap1_SentinelBolt";
        go.transform.position = transform.position + dir * 1.4f;
        go.transform.localScale = Vector3.one * 0.42f;

        var renderer = go.GetComponent<MeshRenderer>();
        if (renderer != null && enemyProjectileMaterial != null)
            renderer.sharedMaterial = enemyProjectileMaterial;

        var col = go.GetComponent<Collider>();
        if (col != null)
            Destroy(col);

        var proj = go.AddComponent<Cap1ShipProjectile>();
        proj.Launch(dir, projectileSpeed, projectileDamage, 3.2f, false);
    }

    void PlayClipIfIdle(string clip)
    {
        if (legacyAnim == null || string.IsNullOrEmpty(clip)) return;
        if (!legacyAnim.isPlaying)
            legacyAnim.CrossFade(clip, 0.2f);
    }

    public void TakeDamage(float amount)
    {
        if (destroyed || amount <= 0f) return;
        hp -= amount;
        if (hp > 0f) return;

        destroyed = true;
        Cap1FlightVfx.SpawnDebrisBurst(transform.position, new Color(0.95f, 0.42f, 0.25f), 14, 0.28f);
        if (creditReward > 0 && Cap1RunManager.Instance != null)
            Cap1RunManager.Instance.Session.AddCredits(creditReward);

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
        sphere.radius = 1.4f;
    }
}
