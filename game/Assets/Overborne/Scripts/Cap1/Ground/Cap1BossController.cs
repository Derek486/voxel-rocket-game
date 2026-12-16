using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Jefe Final del Capítulo I (Órbita Límite):
/// - Barra de vida flotante y partículas ascendentes de jefe.
/// - 4 ataques telegrafiados: Embestida (con stun y aros cruzados), Golpe, Salto (sin LOS) y Rayo Láser barrido (colisiona con coberturas).
/// - Sobrecarga al 50% de vida: aura carmesí e invocación única de 2 centinelas de apoyo.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public sealed class Cap1BossController : MonoBehaviour
{
    enum BossState
    {
        WaitingEntry,
        Chasing,
        TelegraphCharge,
        Charging,
        Stunned,
        TelegraphMelee,
        TelegraphLeap,
        Leaping,
        TelegraphLaser,
        FiringLaser,
        Dead
    }

    [Header("Estadísticas")]
    [SerializeField] float maxHp = 680f;
    [SerializeField] float moveSpeed = 3.6f;
    [SerializeField] float combatRoomEntryZ = -13.0f;

    [Header("Referencias")]
    [SerializeField] Cap1TreasureGate treasureGate;
    [SerializeField] GameObject supportSentinelPrefab;
    [SerializeField] Material enemyProjectileMaterial;

    CharacterController controller;
    Animation legacyAnim;
    Cap1GroundPlayerController targetPlayer;

    BossState state = BossState.WaitingEntry;
    float hp;
    float verticalVelocity;
    float stateTimer;
    float attackCooldown = 1.2f;
    bool overloadTriggered;
    float auraSpawnTimer;
    float sparkTickTimer;

    // Telegraphs & Attack runtime
    Vector3 attackDir;
    float chargeDistance;
    float chargeTraveled;
    Vector3 leapStartPos;
    Vector3 leapTargetPos;
    float laserCurrentAngle;
    float laserSweepDir = 1f;
    int attackCycle;

    // Visuals created dynamically
    Transform hpBarRoot;
    Transform hpBarFill;
    Renderer hpBarFillRenderer;
    GameObject stunRingsRoot;
    GameObject telegraphDisc;
    GameObject telegraphStrip;
    GameObject laserBeamObj;
    Material laserGuideMat;
    Material laserActiveMat;
    Material auraMat;
    readonly List<Cap1GroundEnemy> supportMinions = new();

    public float CurrentHp => hp;
    public float MaxHp => maxHp;

    public event Action OnBossDefeated;
    public event Action<string> OnBossBanner;
    public event Action OnBossHealthChanged;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        legacyAnim = GetComponentInChildren<Animation>();
        hp = maxHp;

        EnsureExpandedHitbox();
        CreateMaterials();
        CreateWorldHealthBar();
        CreateStunRings();
        CreateTelegraphObjects();
    }

    public void Configure(Cap1TreasureGate gate, GameObject sentinelPrefab, Material projMat)
    {
        treasureGate = gate;
        supportSentinelPrefab = sentinelPrefab;
        enemyProjectileMaterial = projMat;
    }

    void EnsureExpandedHitbox()
    {
        var hb = new GameObject("BossHitbox");
        hb.transform.SetParent(transform, false);
        var cap = hb.AddComponent<CapsuleCollider>();
        cap.isTrigger = true;
        cap.radius = 0.85f;
        cap.height = 2.3f;
        cap.center = new Vector3(0f, 1.1f, 0f);
    }

    void CreateMaterials()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

        laserGuideMat = new Material(shader) { color = new Color(1f, 0.55f, 0.15f, 0.7f) };
        if (laserGuideMat.HasProperty("_EmissionColor"))
        {
            laserGuideMat.EnableKeyword("_EMISSION");
            laserGuideMat.SetColor("_EmissionColor", new Color(1f, 0.45f, 0.1f) * 1.5f);
        }

        laserActiveMat = new Material(shader) { color = new Color(1f, 0.15f, 0.18f, 1f) };
        if (laserActiveMat.HasProperty("_EmissionColor"))
        {
            laserActiveMat.EnableKeyword("_EMISSION");
            laserActiveMat.SetColor("_EmissionColor", new Color(1f, 0.12f, 0.16f) * 2.5f);
        }

        auraMat = new Material(shader) { color = new Color(1f, 0.62f, 0.18f) };
        if (auraMat.HasProperty("_EmissionColor"))
        {
            auraMat.EnableKeyword("_EMISSION");
            auraMat.SetColor("_EmissionColor", new Color(1f, 0.55f, 0.14f) * 1.9f);
        }
    }

    void CreateWorldHealthBar()
    {
        float invScale = 1f / Mathf.Max(0.5f, transform.localScale.y);
        hpBarRoot = new GameObject("BossHealthBar").transform;
        hpBarRoot.SetParent(transform, false);
        hpBarRoot.localPosition = new Vector3(0f, 2.60f, 0f);
        hpBarRoot.localScale = Vector3.one * invScale;

        var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color") ?? Shader.Find("Standard");

        var bg = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bg.name = "HP_Back";
        bg.transform.SetParent(hpBarRoot, false);
        bg.transform.localScale = new Vector3(2.8f, 0.24f, 0.06f);
        Destroy(bg.GetComponent<Collider>());
        bg.GetComponent<MeshRenderer>().sharedMaterial = new Material(shader) { color = new Color(0.08f, 0.10f, 0.14f) };

        var fillHolder = new GameObject("HP_FillPivot");
        fillHolder.transform.SetParent(hpBarRoot, false);
        fillHolder.transform.localPosition = new Vector3(-1.35f, 0f, -0.04f);

        var fill = GameObject.CreatePrimitive(PrimitiveType.Cube);
        fill.name = "HP_Fill";
        fill.transform.SetParent(fillHolder.transform, false);
        fill.transform.localPosition = new Vector3(1.35f, 0f, 0f);
        fill.transform.localScale = new Vector3(2.7f, 0.16f, 0.06f);
        Destroy(fill.GetComponent<Collider>());
        hpBarFillRenderer = fill.GetComponent<MeshRenderer>();
        hpBarFillRenderer.sharedMaterial = new Material(shader) { color = new Color(0.95f, 0.25f, 0.28f) };

        hpBarFill = fillHolder.transform;
    }

    void CreateStunRings()
    {
        float invScale = 1f / Mathf.Max(0.5f, transform.localScale.y);
        stunRingsRoot = new GameObject("StunRings");
        stunRingsRoot.transform.SetParent(transform, false);
        stunRingsRoot.transform.localPosition = new Vector3(0f, 2.25f, 0f);
        stunRingsRoot.transform.localScale = Vector3.one * invScale;

        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var goldMat = new Material(shader) { color = new Color(1f, 0.85f, 0.22f) };
        if (goldMat.HasProperty("_EmissionColor"))
        {
            goldMat.EnableKeyword("_EMISSION");
            goldMat.SetColor("_EmissionColor", new Color(1f, 0.82f, 0.2f) * 2.0f);
        }

        // Dos aros cruzados formados por arcos/cubos estilizados
        for (int r = 0; r < 2; r++)
        {
            var ringPivot = new GameObject($"Ring_{r}");
            ringPivot.transform.SetParent(stunRingsRoot.transform, false);
            ringPivot.transform.localRotation = Quaternion.Euler(r == 0 ? 22f : -22f, 0f, r == 0 ? 18f : -18f);

            const int segs = 12;
            for (int s = 0; s < segs; s++)
            {
                float ang = (s / (float)segs) * Mathf.PI * 2f;
                var seg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                seg.transform.SetParent(ringPivot.transform, false);
                seg.transform.localPosition = new Vector3(Mathf.Cos(ang) * 0.72f, 0f, Mathf.Sin(ang) * 0.72f);
                seg.transform.localRotation = Quaternion.Euler(0f, -ang * Mathf.Rad2Deg, 0f);
                seg.transform.localScale = new Vector3(0.08f, 0.08f, 0.34f);
                Destroy(seg.GetComponent<Collider>());
                seg.GetComponent<MeshRenderer>().sharedMaterial = goldMat;
            }
        }

        stunRingsRoot.SetActive(false);
    }

    void CreateTelegraphObjects()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var warnMat = new Material(shader) { color = new Color(1f, 0.22f, 0.22f) };
        if (warnMat.HasProperty("_EmissionColor"))
        {
            warnMat.EnableKeyword("_EMISSION");
            warnMat.SetColor("_EmissionColor", new Color(1f, 0.18f, 0.18f) * 1.6f);
        }

        telegraphDisc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        telegraphDisc.name = "BossTelegraphDisc";
        telegraphDisc.transform.localScale = new Vector3(4f, 0.03f, 4f);
        Destroy(telegraphDisc.GetComponent<Collider>());
        telegraphDisc.GetComponent<MeshRenderer>().sharedMaterial = warnMat;
        telegraphDisc.SetActive(false);

        telegraphStrip = GameObject.CreatePrimitive(PrimitiveType.Cube);
        telegraphStrip.name = "BossTelegraphStrip";
        Destroy(telegraphStrip.GetComponent<Collider>());
        telegraphStrip.GetComponent<MeshRenderer>().sharedMaterial = warnMat;
        telegraphStrip.SetActive(false);

        laserBeamObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        laserBeamObj.name = "BossSweepLaser";
        Destroy(laserBeamObj.GetComponent<Collider>());
        laserBeamObj.SetActive(false);
    }

    void Update()
    {
        if (state == BossState.Dead) return;

        var mgr = Cap1RunManager.Instance;
        if (mgr != null && (mgr.Session.IsGameOver || mgr.Session.IsChapterCompleted))
            return;

        if (targetPlayer == null)
            targetPlayer = FindAnyObjectByType<Cap1GroundPlayerController>();
        if (targetPlayer == null) return;

        UpdateHealthBarBillboard();
        SpawnAscendingBossParticles();

        if (state == BossState.WaitingEntry)
        {
            PlayClipIfIdle("Reposo", "Alerta");
            if (targetPlayer.transform.position.z >= combatRoomEntryZ)
            {
                state = BossState.Chasing;
                attackCooldown = 1.0f;
                OnBossBanner?.Invoke("JEFE: MÁRTIR DE ÓRBITA · ¡Prepárate!");
            }
            return;
        }

        // Gravedad cuando no está saltando
        if (state != BossState.Leaping)
        {
            if (controller.isGrounded && verticalVelocity < 0f)
                verticalVelocity = -2f;
            verticalVelocity += -22f * Time.deltaTime;
        }

        switch (state)
        {
            case BossState.Chasing:
                UpdateChasing();
                break;
            case BossState.TelegraphCharge:
                UpdateTelegraphCharge();
                break;
            case BossState.Charging:
                UpdateCharging();
                break;
            case BossState.Stunned:
                UpdateStunned();
                break;
            case BossState.TelegraphMelee:
                UpdateTelegraphMelee();
                break;
            case BossState.TelegraphLeap:
                UpdateTelegraphLeap();
                break;
            case BossState.Leaping:
                UpdateLeaping();
                break;
            case BossState.TelegraphLaser:
                UpdateTelegraphLaser();
                break;
            case BossState.FiringLaser:
                UpdateFiringLaser();
                break;
        }
    }

    void UpdateChasing()
    {
        Vector3 toPlayer = targetPlayer.transform.position - transform.position;
        toPlayer.y = 0f;
        float dist = toPlayer.magnitude;
        Vector3 dir = dist > 0.01f ? toPlayer / dist : Vector3.forward;

        FaceDirection(dir, 8f);

        float speed = overloadTriggered ? moveSpeed * 1.18f : moveSpeed;
        Vector3 motion = dir * speed + Vector3.up * verticalVelocity;
        controller.Move(motion * Time.deltaTime);
        PlayClipIfIdle("Marcha", "Carrera", "Alerta");

        attackCooldown -= Time.deltaTime;
        if (attackCooldown > 0f) return;

        bool hasLos = HasLineOfSightTo(targetPlayer.transform.position);
        if (!hasLos)
        {
            BeginTelegraphLeap();
            return;
        }

        if (dist <= 3.8f)
        {
            BeginTelegraphMelee(dir);
            return;
        }

        // Alternar entre Embestida y Rayo Láser Barrido
        attackCycle++;
        if (attackCycle % 2 == 1)
            BeginTelegraphCharge(dir);
        else
            BeginTelegraphLaser(dir);
    }

    void BeginTelegraphCharge(Vector3 dir)
    {
        state = BossState.TelegraphCharge;
        stateTimer = 0.55f;
        attackDir = dir;
        chargeTraveled = 0f;

        // Medir hasta dónde llegaría antes de chocar con muro/pilar
        float maxDist = 16f;
        if (Physics.SphereCast(transform.position + Vector3.up * 1.1f, 0.9f, attackDir, out RaycastHit hit, maxDist, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider != null && hit.collider.GetComponentInParent<Cap1GroundPlayerController>() == null)
                maxDist = Mathf.Max(3.5f, hit.distance);
        }
        chargeDistance = maxDist;

        telegraphStrip.SetActive(true);
        telegraphStrip.transform.position = transform.position + Vector3.up * 0.08f + attackDir * (chargeDistance * 0.5f);
        telegraphStrip.transform.rotation = Quaternion.LookRotation(attackDir, Vector3.up);
        telegraphStrip.transform.localScale = new Vector3(1.8f, 0.04f, chargeDistance);
        PlayClip("Alerta", "Reposo");
    }

    void UpdateTelegraphCharge()
    {
        FaceDirection(attackDir, 12f);
        controller.Move(Vector3.up * verticalVelocity * Time.deltaTime);

        stateTimer -= Time.deltaTime;
        if (stateTimer <= 0f)
        {
            telegraphStrip.SetActive(false);
            state = BossState.Charging;
            PlayClip("Carrera", "Ataque");
        }
    }

    void UpdateCharging()
    {
        float chargeSpeed = overloadTriggered ? 25f : 22f;
        float step = chargeSpeed * Time.deltaTime;
        chargeTraveled += step;

        controller.Move((attackDir * chargeSpeed + Vector3.up * verticalVelocity) * Time.deltaTime);

        // Daño si impacta con Bel durante la embestida
        if (Vector3.Distance(Flatten(transform.position), Flatten(targetPlayer.transform.position)) <= 2.1f)
            targetPlayer.TakeDamage(24f);

        // Comprobar choque con muro o pilar sólido
        bool hitWall = Physics.SphereCast(transform.position + Vector3.up * 1.1f, 0.95f, attackDir, out RaycastHit hit, 1.15f, ~0, QueryTriggerInteraction.Ignore)
            && hit.collider != null
            && hit.collider.GetComponentInParent<Cap1GroundPlayerController>() == null
            && hit.collider.GetComponentInParent<Cap1GroundEnemy>() == null;

        if (hitWall || chargeTraveled >= chargeDistance)
        {
            if (hitWall)
                Cap1FlightVfx.SpawnDebrisBurst(transform.position + attackDir * 1.2f + Vector3.up, new Color(1f, 0.7f, 0.25f), 10, 0.22f);

            BeginStun(2.0f);
        }
    }

    void BeginStun(float seconds)
    {
        state = BossState.Stunned;
        stateTimer = seconds;
        stunRingsRoot.SetActive(true);
        PlayClip("Impacto", "Reposo");
        OnBossBanner?.Invoke("¡Mártir aturdido! Aprovecha para atacar.");
    }

    void UpdateStunned()
    {
        controller.Move(Vector3.up * verticalVelocity * Time.deltaTime);
        stunRingsRoot.transform.Rotate(Vector3.up, 190f * Time.deltaTime, Space.Self);

        stateTimer -= Time.deltaTime;
        if (stateTimer <= 0f)
        {
            stunRingsRoot.SetActive(false);
            state = BossState.Chasing;
            attackCooldown = overloadTriggered ? 0.9f : 1.25f;
        }
    }

    void BeginTelegraphMelee(Vector3 dir)
    {
        state = BossState.TelegraphMelee;
        stateTimer = 0.45f;
        attackDir = dir;

        telegraphDisc.SetActive(true);
        telegraphDisc.transform.position = transform.position + attackDir * 1.8f + Vector3.up * 0.08f;
        telegraphDisc.transform.localScale = new Vector3(5.6f, 0.04f, 5.6f);
        PlayClip("Alerta", "Reposo");
    }

    void UpdateTelegraphMelee()
    {
        FaceDirection(attackDir, 10f);
        controller.Move(Vector3.up * verticalVelocity * Time.deltaTime);

        stateTimer -= Time.deltaTime;
        if (stateTimer <= 0f)
        {
            telegraphDisc.SetActive(false);
            PlayClip("Ataque", "Golpe");

            Vector3 hitCenter = transform.position + attackDir * 1.8f;
            if (Vector3.Distance(Flatten(hitCenter), Flatten(targetPlayer.transform.position)) <= 3.0f)
                targetPlayer.TakeDamage(22f);

            Cap1FlightVfx.SpawnSparkBurst(hitCenter + Vector3.up * 0.6f, new Color(1f, 0.35f, 0.2f), 8);
            state = BossState.Chasing;
            attackCooldown = overloadTriggered ? 0.9f : 1.25f;
        }
    }

    void BeginTelegraphLeap()
    {
        state = BossState.TelegraphLeap;
        stateTimer = 0.75f;
        leapTargetPos = new Vector3(
            Mathf.Clamp(targetPlayer.transform.position.x, -16f, 16f),
            0.15f,
            Mathf.Clamp(targetPlayer.transform.position.z, -10f, 14f));

        telegraphDisc.SetActive(true);
        telegraphDisc.transform.position = leapTargetPos + Vector3.up * 0.08f;
        telegraphDisc.transform.localScale = new Vector3(6.2f, 0.04f, 6.2f);
        PlayClip("Alerta", "Reposo");
    }

    void UpdateTelegraphLeap()
    {
        Vector3 dir = Flatten(leapTargetPos - transform.position).normalized;
        if (dir.sqrMagnitude > 0.01f) FaceDirection(dir, 10f);
        controller.Move(Vector3.up * verticalVelocity * Time.deltaTime);

        // Crecer ligeramente el anillo de advertencia
        float pulse = Mathf.Lerp(4.2f, 6.4f, 1f - Mathf.Clamp01(stateTimer / 0.75f));
        telegraphDisc.transform.localScale = new Vector3(pulse, 0.04f, pulse);

        stateTimer -= Time.deltaTime;
        if (stateTimer <= 0f)
        {
            leapStartPos = transform.position;
            state = BossState.Leaping;
            stateTimer = 0.62f;
            controller.enabled = false;
            PlayClip("Salto", "Ataque");
        }
    }

    void UpdateLeaping()
    {
        stateTimer -= Time.deltaTime;
        float t = 1f - Mathf.Clamp01(stateTimer / 0.62f);

        Vector3 pos = Vector3.Lerp(leapStartPos, leapTargetPos, t);
        pos.y += 4f * 6.5f * t * (1f - t);
        transform.position = pos;

        if (stateTimer <= 0f)
        {
            transform.position = leapTargetPos;
            controller.enabled = true;
            telegraphDisc.SetActive(false);

            Cap1FlightVfx.SpawnDebrisBurst(leapTargetPos + Vector3.up * 0.5f, new Color(0.95f, 0.45f, 0.25f), 14, 0.28f);
            if (Vector3.Distance(Flatten(leapTargetPos), Flatten(targetPlayer.transform.position)) <= 3.3f)
                targetPlayer.TakeDamage(22f);

            state = BossState.Chasing;
            attackCooldown = overloadTriggered ? 1.0f : 1.4f;
        }
    }

    void BeginTelegraphLaser(Vector3 dirToPlayer)
    {
        state = BossState.TelegraphLaser;
        stateTimer = 0.65f;

        float baseAngle = Mathf.Atan2(dirToPlayer.x, dirToPlayer.z) * Mathf.Rad2Deg;
        laserSweepDir = UnityEngine.Random.value < 0.5f ? 1f : -1f;
        // Comienza ~28° a un costado de Bel para darle tiempo a esquivar o cubrirse detrás de un pilar
        laserCurrentAngle = baseAngle - laserSweepDir * 28f;

        laserBeamObj.SetActive(true);
        laserBeamObj.GetComponent<MeshRenderer>().sharedMaterial = laserGuideMat;
        UpdateLaserGeometry(0.08f, false);
        PlayClip("Alerta", "Reposo");
    }

    void UpdateTelegraphLaser()
    {
        controller.Move(Vector3.up * verticalVelocity * Time.deltaTime);
        UpdateLaserGeometry(0.08f, false);

        stateTimer -= Time.deltaTime;
        if (stateTimer <= 0f)
        {
            state = BossState.FiringLaser;
            stateTimer = 2.2f;
            laserBeamObj.GetComponent<MeshRenderer>().sharedMaterial = laserActiveMat;
            PlayClip("Disparo", "Ataque");
        }
    }

    void UpdateFiringLaser()
    {
        controller.Move(Vector3.up * verticalVelocity * Time.deltaTime);

        float sweepSpeed = overloadTriggered ? 34f : 27f;
        laserCurrentAngle += laserSweepDir * sweepSpeed * Time.deltaTime;
        UpdateLaserGeometry(0.42f, true);

        stateTimer -= Time.deltaTime;
        if (stateTimer <= 0f)
        {
            laserBeamObj.SetActive(false);
            state = BossState.Chasing;
            attackCooldown = overloadTriggered ? 1.05f : 1.45f;
        }
    }

    void UpdateLaserGeometry(float beamThickness, bool dealDamage)
    {
        Vector3 dir = Quaternion.Euler(0f, laserCurrentAngle, 0f) * Vector3.forward;
        FaceDirection(dir, 14f);

        Vector3 origin = transform.position + Vector3.up * 1.45f + dir * 0.9f;
        float maxLen = 40f;

        // Raycast contra muros, pilares y Bel (los pilares de cobertura detienen el rayo)
        RaycastHit[] hits = Physics.RaycastAll(origin, dir, maxLen, ~0, QueryTriggerInteraction.Ignore);
        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        float beamLen = maxLen;
        for (int i = 0; i < hits.Length; i++)
        {
            var col = hits[i].collider;
            if (col == null || col.transform.IsChildOf(transform)) continue;
            if (col.GetComponentInParent<Cap1GroundEnemy>() != null) continue;

            var hitPlayer = col.GetComponentInParent<Cap1GroundPlayerController>();
            if (hitPlayer != null)
            {
                if (dealDamage)
                    hitPlayer.TakeDamage(18f);
                continue;
            }

            // Choca con muro o pilar sólido -> se corta aquí!
            beamLen = hits[i].distance;
            if (dealDamage)
            {
                sparkTickTimer -= Time.deltaTime;
                if (sparkTickTimer <= 0f)
                {
                    Cap1FlightVfx.SpawnSparkBurst(hits[i].point, new Color(1f, 0.25f, 0.2f), 4);
                    sparkTickTimer = 0.08f;
                }
            }
            break;
        }

        laserBeamObj.transform.position = origin + dir * (beamLen * 0.5f);
        laserBeamObj.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
        laserBeamObj.transform.localScale = new Vector3(beamThickness, beamThickness, beamLen);
    }

    public void TakeDamage(float amount)
    {
        if (state == BossState.Dead || amount <= 0f) return;

        float mult = state == BossState.Stunned ? 1.35f : 1f;
        hp = Mathf.Max(0f, hp - amount * mult);
        UpdateHealthBarVisual();
        OnBossHealthChanged?.Invoke();

        // Mejora 1: Sobrecarga al 50% de vida (una sola vez)
        if (!overloadTriggered && hp > 0f && hp <= maxHp * 0.5f)
            TriggerOverload();

        if (hp <= 0f)
            Die();
    }

    void TriggerOverload()
    {
        overloadTriggered = true;
        OnBossBanner?.Invoke("¡SOBRECARGA! El Mártir libera energía carmesí e invoca 2 centinelas.");

        Color crimson = new(1f, 0.16f, 0.22f);
        auraMat.color = crimson;
        if (auraMat.HasProperty("_EmissionColor"))
            auraMat.SetColor("_EmissionColor", crimson * 2.4f);

        Cap1FlightVfx.SpawnDebrisBurst(transform.position + Vector3.up * 2f, crimson, 16, 0.34f);

        // Invocar 2 centinelas de apoyo en la sala de combate
        Vector3[] offsets = { new(-11f, 0.15f, -3f), new(11f, 0.15f, 9f) };
        for (int i = 0; i < offsets.Length; i++)
            SpawnSupportSentinel(offsets[i]);
    }

    void SpawnSupportSentinel(Vector3 pos)
    {
        GameObject go;
        if (supportSentinelPrefab != null)
        {
            var staging = new GameObject("BossMinionStaging");
            staging.SetActive(false);
            go = Instantiate(supportSentinelPrefab, pos, Quaternion.identity, staging.transform);
            var behaviours = go.GetComponentsInChildren<MonoBehaviour>(true);
            for (int i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] != null)
                {
                    behaviours[i].enabled = false;
                    DestroyImmediate(behaviours[i]);
                }
            }
            go.transform.SetParent(null, true);
            go.SetActive(true);
            Destroy(staging);
        }
        else
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.transform.position = pos + Vector3.up;
        }

        var cc = go.GetComponent<CharacterController>();
        if (cc == null)
        {
            cc = go.AddComponent<CharacterController>();
            cc.height = 1.9f;
            cc.radius = 0.45f;
            cc.center = new Vector3(0f, 0.95f, 0f);
        }

        var enemy = go.AddComponent<Cap1GroundEnemy>();
        enemy.Configure(50f, 4.5f, 12f, true, 15, enemyProjectileMaterial);
        enemy.SetSpawnDelay(0.8f);
        go.AddComponent<Cap1SpawnMaterializeEffect>().Begin(0.8f);
        supportMinions.Add(enemy);
    }

    void Die()
    {
        state = BossState.Dead;
        controller.enabled = true;
        telegraphDisc.SetActive(false);
        telegraphStrip.SetActive(false);
        laserBeamObj.SetActive(false);
        stunRingsRoot.SetActive(false);
        if (hpBarRoot != null) hpBarRoot.gameObject.SetActive(false);

        Cap1FlightVfx.SpawnDebrisBurst(transform.position + Vector3.up * 2f, new Color(1f, 0.45f, 0.2f), 26, 0.42f);

        // Limpiar centinelas de apoyo restantes al derrotar al jefe
        for (int i = 0; i < supportMinions.Count; i++)
        {
            if (supportMinions[i] != null)
                Destroy(supportMinions[i].gameObject);
        }
        supportMinions.Clear();

        if (treasureGate != null)
            treasureGate.OpenGate();

        OnBossBanner?.Invoke("¡Jefe derrotado! Recoge el Motor Mejorado en la cámara norte.");
        OnBossDefeated?.Invoke();
        Destroy(gameObject, 0.1f);
    }

    void OnDestroy()
    {
        if (telegraphDisc != null) Destroy(telegraphDisc);
        if (telegraphStrip != null) Destroy(telegraphStrip);
        if (laserBeamObj != null) Destroy(laserBeamObj);
    }

    void SpawnAscendingBossParticles()
    {
        auraSpawnTimer -= Time.deltaTime;
        if (auraSpawnTimer > 0f) return;
        auraSpawnTimer = overloadTriggered ? 0.08f : 0.14f;

        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = "Cap1_BossAura";
        float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        float radius = UnityEngine.Random.Range(0.9f, 1.85f);
        cube.transform.position = transform.position + new Vector3(Mathf.Cos(angle) * radius, 0.35f, Mathf.Sin(angle) * radius);
        float s = UnityEngine.Random.Range(0.12f, 0.24f);
        cube.transform.localScale = Vector3.one * s;
        Destroy(cube.GetComponent<Collider>());

        var mr = cube.GetComponent<MeshRenderer>();
        mr.sharedMaterial = auraMat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        var floater = cube.AddComponent<Cap1RisingParticle>();
        floater.Init(UnityEngine.Random.Range(2.4f, 4.2f), UnityEngine.Random.Range(0.9f, 1.4f));
    }

    void UpdateHealthBarBillboard()
    {
        if (hpBarRoot == null || Camera.main == null) return;
        hpBarRoot.rotation = Camera.main.transform.rotation;
    }

    void UpdateHealthBarVisual()
    {
        if (hpBarFill == null) return;
        float ratio = Mathf.Clamp01(hp / Mathf.Max(1f, maxHp));
        hpBarFill.localScale = new Vector3(ratio, 1f, 1f);
    }

    bool HasLineOfSightTo(Vector3 targetPos)
    {
        Vector3 a = transform.position + Vector3.up * 1.2f;
        Vector3 b = targetPos + Vector3.up * 1.0f;
        if (Physics.Linecast(a, b, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider != null &&
                !hit.collider.transform.IsChildOf(transform) &&
                hit.collider.GetComponentInParent<Cap1GroundPlayerController>() == null &&
                hit.collider.GetComponentInParent<Cap1GroundEnemy>() == null)
                return false;
        }
        return true;
    }

    void FaceDirection(Vector3 dir, float speed)
    {
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f) return;
        Quaternion target = Quaternion.LookRotation(dir.normalized, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, target, Time.deltaTime * speed);
    }

    static Vector3 Flatten(Vector3 v) => new(v.x, 0f, v.z);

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

/// <summary>
/// Partícula cúbica ascendente ligera para remarcar el estatus de Jefe.
/// </summary>
public sealed class Cap1RisingParticle : MonoBehaviour
{
    float riseSpeed = 3f;
    float lifetime = 1.1f;
    float elapsed;
    Vector3 startScale;

    public void Init(float speed, float life)
    {
        riseSpeed = speed;
        lifetime = life;
        startScale = transform.localScale;
    }

    void Update()
    {
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, lifetime));
        transform.position += Vector3.up * (riseSpeed * Time.deltaTime);
        transform.Rotate(new Vector3(45f, 90f, 30f) * Time.deltaTime, Space.Self);
        transform.localScale = Vector3.Lerp(startScale, Vector3.zero, t * t);
        if (elapsed >= lifetime)
            Destroy(gameObject);
    }
}
