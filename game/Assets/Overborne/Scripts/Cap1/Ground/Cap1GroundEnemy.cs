using System;
using UnityEngine;

/// <summary>
/// Enemigo a pie para el Capítulo I (adaptado para Androides Penitenciales sin requerir NavMesh).
/// </summary>
[RequireComponent(typeof(CharacterController))]
public sealed class Cap1GroundEnemy : MonoBehaviour
{
    [Header("Estadísticas")]
    [SerializeField] float maxHp = 65f;
    [SerializeField] float moveSpeed = 4.2f;
    [SerializeField] float attackRange = 2.0f;
    [SerializeField] float attackDamage = 15f;
    [SerializeField] int creditReward = 15;

    [Header("Combate a Distancia")]
    [SerializeField] bool isRanged;
    [SerializeField] float preferredRangedDistance = 9.5f;
    [SerializeField] float projectileSpeed = 19f;
    [SerializeField] Material projectileMaterial;

    CharacterController controller;
    Animation legacyAnim;
    Cap1GroundPlayerController targetPlayer;

    float hp;
    float verticalVelocity;
    float attackTimer;
    float spawnDelayTimer;
    float strafeSign = 1f;
    float strafeTimer;
    Vector3 knockbackVel;
    bool dead;

    public event Action<Cap1GroundEnemy> OnDied;

    public void SetSpawnDelay(float seconds)
    {
        spawnDelayTimer = Mathf.Max(0f, seconds);
    }

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        legacyAnim = GetComponentInChildren<Animation>();
        hp = maxHp;
        attackTimer = UnityEngine.Random.Range(0.7f, 1.8f);
        strafeTimer = UnityEngine.Random.Range(1.2f, 2.5f);
        strafeSign = UnityEngine.Random.value < 0.5f ? -1f : 1f;
        EnsureExpandedHitbox();
    }

    void EnsureExpandedHitbox()
    {
        // Hitbox de impacto ~50% más generoso que el CharacterController para disparos precisos
        var hitboxGo = new GameObject("Hitbox");
        hitboxGo.transform.SetParent(transform, false);
        var hitCol = hitboxGo.AddComponent<CapsuleCollider>();
        hitCol.isTrigger = true;
        hitCol.radius = 0.80f;
        hitCol.height = 2.2f;
        hitCol.center = new Vector3(0f, 1.05f, 0f);
    }

    public void Configure(float enemyHp, float speed, float dmg, bool ranged, int credits, Material projMat = null)
    {
        maxHp = enemyHp;
        hp = enemyHp;
        moveSpeed = speed;
        attackDamage = dmg;
        isRanged = ranged;
        creditReward = credits;
        if (projMat != null)
            projectileMaterial = projMat;
        if (ranged && attackRange < 12f)
            attackRange = 14f;
    }

    void Update()
    {
        if (dead) return;

        if (spawnDelayTimer > 0f)
        {
            spawnDelayTimer -= Time.deltaTime;
            PlayClipIfIdle("Reposo", "Alerta");
            return;
        }

        var mgr = Cap1RunManager.Instance;
        if (mgr != null && (mgr.Session.IsGameOver || mgr.Session.IsChapterCompleted))
            return;

        if (targetPlayer == null)
            targetPlayer = FindAnyObjectByType<Cap1GroundPlayerController>();
        if (targetPlayer == null) return;

        Vector3 toPlayer = targetPlayer.transform.position - transform.position;
        toPlayer.y = 0f;
        float dist = toPlayer.magnitude;
        Vector3 dirToPlayer = dist > 0.01f ? toPlayer / dist : Vector3.forward;

        // Comprobar línea de visión: si hay un muro de por medio, navegar por los nodos del circuito
        bool hasLineOfSight = HasLineOfSightTo(targetPlayer.transform.position);
        Vector3 navTarget = hasLineOfSight ? targetPlayer.transform.position : ResolveLoopNavTarget(targetPlayer.transform.position);
        Vector3 toNav = navTarget - transform.position;
        toNav.y = 0f;
        Vector3 dirToNav = toNav.sqrMagnitude > 0.01f ? toNav.normalized : dirToPlayer;

        // Rotar hacia el objetivo visible o dirección de avance
        Vector3 lookDir = hasLineOfSight ? dirToPlayer : dirToNav;
        Quaternion targetRot = Quaternion.LookRotation(lookDir, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 10f);

        // Movimiento
        Vector3 desiredMove = Vector3.zero;
        if (!hasLineOfSight)
        {
            desiredMove = dirToNav * moveSpeed;
        }
        else if (isRanged)
        {
            strafeTimer -= Time.deltaTime;
            if (strafeTimer <= 0f)
            {
                strafeSign = -strafeSign;
                strafeTimer = UnityEngine.Random.Range(1.4f, 2.8f);
            }

            Vector3 strafe = Vector3.Cross(Vector3.up, dirToPlayer) * strafeSign;
            if (dist > preferredRangedDistance + 1.5f)
                desiredMove = (dirToPlayer + strafe * 0.4f).normalized * moveSpeed;
            else if (dist < preferredRangedDistance - 2.2f)
                desiredMove = (-dirToPlayer * 0.8f + strafe * 0.5f).normalized * moveSpeed;
            else
                desiredMove = strafe * (moveSpeed * 0.65f);
        }
        else
        {
            if (dist > attackRange * 0.85f)
                desiredMove = dirToPlayer * moveSpeed;
        }

        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;
        verticalVelocity += -20f * Time.deltaTime;

        knockbackVel = Vector3.Lerp(knockbackVel, Vector3.zero, Time.deltaTime * 8f);
        Vector3 motion = desiredMove + knockbackVel + Vector3.up * verticalVelocity;
        controller.Move(motion * Time.deltaTime);

        // Animación
        if (desiredMove.sqrMagnitude > 0.25f)
            PlayClipIfIdle("Marcha", "Carrera", "Alerta");
        else
            PlayClipIfIdle("Reposo", "Alerta");

        // Ataque (solo si tiene línea de visión o está en rango melee directo)
        attackTimer -= Time.deltaTime;
        if (attackTimer <= 0f && hasLineOfSight && dist <= attackRange + 0.5f)
        {
            if (isRanged)
            {
                FireAtPlayer(dirToPlayer);
                attackTimer = UnityEngine.Random.Range(1.35f, 2.55f);
            }
            else
            {
                MeleeAttack();
                attackTimer = UnityEngine.Random.Range(0.95f, 1.5f);
            }
        }
    }

    static readonly Vector3[] LoopWaypoints =
    {
        new(-19f, 0f, -19f), // Sala 1
        new(0f, 0f, -18f),   // Pasillo 1-2
        new(19f, 0f, -19f),  // Sala 2
        new(19f, 0f, 0f),    // Pasillo 2-3
        new(19f, 0f, 19f),   // Sala 3
        new(8.5f, 0f, 19f),  // Pasillo 3-4
        new(0f, 0f, 19f),    // Sala 4
        new(-8.5f, 0f, 19f), // Pasillo 4-5
        new(-19f, 0f, 19f),  // Sala 5
        new(-19f, 0f, 0f)    // Pasillo 5-1
    };

    bool HasLineOfSightTo(Vector3 targetPos)
    {
        Vector3 a = transform.position + Vector3.up * 1.0f;
        Vector3 b = targetPos + Vector3.up * 1.0f;
        if (Physics.Linecast(a, b, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider != null &&
                hit.collider.GetComponentInParent<Cap1GroundPlayerController>() == null &&
                hit.collider.GetComponentInParent<Cap1GroundEnemy>() == null)
                return false;
        }
        return true;
    }

    Vector3 ResolveLoopNavTarget(Vector3 playerPos)
    {
        int myIdx = ClosestLoopIndex(transform.position);
        int targetIdx = ClosestLoopIndex(playerPos);
        if (myIdx == targetIdx)
            return playerPos;

        int n = LoopWaypoints.Length;
        int cwDist = (targetIdx - myIdx + n) % n;
        int ccwDist = (myIdx - targetIdx + n) % n;
        int step = cwDist <= ccwDist ? 1 : -1;
        int nextIdx = (myIdx + step + n) % n;

        // Si ya estamos muy cerca del waypoint actual, avanzar al siguiente del circuito
        if (Vector3.Distance(transform.position, LoopWaypoints[myIdx]) < 2.2f)
            return LoopWaypoints[nextIdx];

        return HasLineOfSightTo(LoopWaypoints[nextIdx]) ? LoopWaypoints[nextIdx] : LoopWaypoints[myIdx];
    }

    static int ClosestLoopIndex(Vector3 pos)
    {
        int best = 0;
        float bestSqr = float.MaxValue;
        for (int i = 0; i < LoopWaypoints.Length; i++)
        {
            float d = (pos - LoopWaypoints[i]).sqrMagnitude;
            if (d < bestSqr)
            {
                bestSqr = d;
                best = i;
            }
        }
        return best;
    }

    void FireAtPlayer(Vector3 dir)
    {
        PlayClip("Disparo", "Ataque");

        float spread = UnityEngine.Random.Range(-5f, 5f);
        Vector3 shotDir = Quaternion.Euler(0f, spread, 0f) * dir;

        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Cap1_EnemyGroundShot";
        go.transform.position = transform.position + Vector3.up * 1.05f + shotDir * 0.85f;
        go.transform.localScale = Vector3.one * 0.28f;

        var mr = go.GetComponent<MeshRenderer>();
        if (mr != null && projectileMaterial != null)
            mr.sharedMaterial = projectileMaterial;

        var col = go.GetComponent<Collider>();
        if (col != null)
            Destroy(col);

        var proj = go.AddComponent<Cap1GroundProjectile>();
        proj.Launch(shotDir, projectileSpeed, attackDamage, 2.4f, false);
    }

    void MeleeAttack()
    {
        PlayClip("Ataque", "Golpe");
        if (targetPlayer != null)
            targetPlayer.TakeDamage(attackDamage);
    }

    public void TakeDamage(float amount, Vector3 impulse)
    {
        if (dead || amount <= 0f) return;
        hp -= amount;
        knockbackVel += impulse;
        PlayClip("Impacto");

        if (hp > 0f) return;

        dead = true;
        Cap1FlightVfx.SpawnDebrisBurst(transform.position + Vector3.up * 0.9f, new Color(0.92f, 0.38f, 0.28f), 12, 0.24f);

        if (creditReward > 0 && Cap1RunManager.Instance != null)
            Cap1RunManager.Instance.Session.AddCredits(creditReward);

        OnDied?.Invoke(this);
        Destroy(gameObject);
    }

    void PlayClip(params string[] candidates)
    {
        if (legacyAnim == null) return;
        for (int i = 0; i < candidates.Length; i++)
        {
            if (legacyAnim.GetClip(candidates[i]) != null)
            {
                legacyAnim.CrossFade(candidates[i], 0.08f);
                return;
            }
        }
    }

    void PlayClipIfIdle(params string[] candidates)
    {
        if (legacyAnim == null || legacyAnim.isPlaying) return;
        PlayClip(candidates);
    }
}
