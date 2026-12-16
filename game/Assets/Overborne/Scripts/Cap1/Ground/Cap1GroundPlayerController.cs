using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Controlador de Bel a pie para los niveles de Recolección y Combate por Oleadas del Capítulo I.
/// Usa CharacterController y la componente Animation de Exploradora.prefab.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public sealed class Cap1GroundPlayerController : MonoBehaviour
{
    [Header("Movimiento")]
    [SerializeField] float walkSpeed = 7.2f;
    [SerializeField] float sprintSpeed = 10.2f;
    [SerializeField] float gravity = -22f;
    [SerializeField] float turnSpeed = 16f;

    [Header("Combate")]
    [SerializeField] float fireCooldown = 0.28f;
    [SerializeField] float projectileSpeed = 32f;
    [SerializeField] float baseRangedDamage = 24f;
    [SerializeField] float meleeCooldown = 0.55f;
    [SerializeField] float meleeRange = 2.4f;
    [SerializeField] float baseMeleeDamage = 35f;
    [SerializeField] Material projectileMaterial;

    [Header("Supervivencia")]
    [SerializeField] float invulnDuration = 0.45f;
    [SerializeField] float medkitHealAmount = 35f;

    [SerializeField] bool weaponsEnabled = true;

    CharacterController controller;
    Animation legacyAnim;
    float verticalVelocity;
    float fireTimer;
    float meleeTimer;
    float invulnTimer;
    float actionAnimTimer;
    bool controlsEnabled = true;

    public event Action<string> OnToastMessage;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        legacyAnim = GetComponentInChildren<Animation>();
    }

    public void ConfigureVisuals(Material projMat)
    {
        if (projMat != null)
            projectileMaterial = projMat;
    }

    public void SetControlsEnabled(bool enabled)
    {
        controlsEnabled = enabled;
    }

    public void SetWeaponsEnabled(bool enabled)
    {
        weaponsEnabled = enabled;
    }

    void Update()
    {
        var mgr = Cap1RunManager.Instance;
        if (mgr == null) return;
        var session = mgr.Session;

        if (!controlsEnabled || session.IsGameOver || session.IsChapterCompleted)
            return;

        if (fireTimer > 0f) fireTimer -= Time.deltaTime;
        if (meleeTimer > 0f) meleeTimer -= Time.deltaTime;
        if (invulnTimer > 0f) invulnTimer -= Time.deltaTime;
        if (actionAnimTimer > 0f) actionAnimTimer -= Time.deltaTime;

        ReadInput(out Vector2 moveInput, out bool sprint, out bool fire, out bool melee, out bool healPressed);

        // Movimiento XZ
        Vector3 moveDir = new(moveInput.x, 0f, moveInput.y);
        if (moveDir.sqrMagnitude > 1f) moveDir.Normalize();

        float speed = sprint ? sprintSpeed : walkSpeed;
        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;

        Vector3 motion = moveDir * speed + Vector3.up * verticalVelocity;
        controller.Move(motion * Time.deltaTime);

        // Apuntado 3D hacia el cursor del ratón
        UpdateAimRotation(moveDir);

        // Animación de locomoción si no está en medio de un disparo/golpe
        if (actionAnimTimer <= 0f)
        {
            if (moveDir.sqrMagnitude > 0.04f)
                PlayClip(sprint ? "Carrera" : "Marcha");
            else
                PlayClip("Reposo");
        }

        // Disparo
        if (weaponsEnabled && fire && fireTimer <= 0f)
        {
            FirePistol(session.Upgrades.WeaponDamageMultiplier);
            fireTimer = fireCooldown;
        }

        // Golpe melee
        if (weaponsEnabled && melee && meleeTimer <= 0f)
        {
            PerformMelee(session.Upgrades.WeaponDamageMultiplier);
            meleeTimer = meleeCooldown;
        }

        // Curación rápida con Botiquín de campo (tecla H)
        if (healPressed)
            TryUseMedkit(session);
    }

    void UpdateAimRotation(Vector3 moveDir)
    {
        var cam = Camera.main;
        var mouse = Mouse.current;
        Vector3 lookDir = Vector3.zero;

        if (cam != null && mouse != null)
        {
            Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());
            var plane = new Plane(Vector3.up, transform.position + Vector3.up * 0.9f);
            if (plane.Raycast(ray, out float enter))
            {
                Vector3 hitPoint = ray.GetPoint(enter);
                Vector3 delta = hitPoint - transform.position;
                delta.y = 0f;
                if (delta.sqrMagnitude > 0.04f)
                    lookDir = delta.normalized;
            }
        }

        if (lookDir.sqrMagnitude < 0.01f && moveDir.sqrMagnitude > 0.01f)
            lookDir = moveDir.normalized;

        if (lookDir.sqrMagnitude > 0.01f)
        {
            Quaternion target = Quaternion.LookRotation(lookDir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, Time.deltaTime * turnSpeed);
        }
    }

    void FirePistol(float damageMultiplier)
    {
        PlayClip("Disparo", 0.22f);

        Vector3 dir = transform.forward;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
        dir.Normalize();

        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Cap1_BelShot";
        go.transform.position = transform.position + Vector3.up * 1.0f + dir * 0.85f;
        go.transform.localScale = Vector3.one * 0.28f;

        var mr = go.GetComponent<MeshRenderer>();
        if (mr != null && projectileMaterial != null)
            mr.sharedMaterial = projectileMaterial;

        var col = go.GetComponent<Collider>();
        if (col != null)
            Destroy(col);

        // SphereCollider con radio amplio en espacio local para compensar la escala 0.28 (~0.45m real)
        var trigger = go.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 1.6f;

        var proj = go.AddComponent<Cap1GroundProjectile>();
        proj.Launch(dir, projectileSpeed, baseRangedDamage * damageMultiplier, 1.8f, true);
    }

    void PerformMelee(float damageMultiplier)
    {
        PlayClip("Golpe", 0.30f);

        Vector3 origin = transform.position + Vector3.up * 0.9f + transform.forward * 0.9f;
        Collider[] hits = Physics.OverlapSphere(origin, meleeRange);
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i] == null) continue;
            var enemy = hits[i].GetComponentInParent<Cap1GroundEnemy>();
            if (enemy != null)
            {
                Vector3 push = (enemy.transform.position - transform.position);
                push.y = 0f;
                enemy.TakeDamage(baseMeleeDamage * damageMultiplier, push.normalized * 6f);
                continue;
            }

            var boss = hits[i].GetComponentInParent<Cap1BossController>();
            if (boss != null)
                boss.TakeDamage(baseMeleeDamage * damageMultiplier);
        }
    }

    void TryUseMedkit(Cap1SessionState session)
    {
        if (session.BelHealth >= session.MaxBelHealth)
        {
            OnToastMessage?.Invoke("Salud de Bel ya está al máximo.");
            return;
        }

        if (session.TryConsumeResource("medkit", 1) || session.TryConsumeResource("Botiquín de campo", 1))
        {
            session.HealBel(medkitHealAmount);
            OnToastMessage?.Invoke($"Botiquín usado (+{medkitHealAmount:0} Salud Bel)");
        }
        else
        {
            OnToastMessage?.Invoke("No tienes botiquines en la mochila.");
        }
    }

    public void TakeDamage(float amount)
    {
        if (!controlsEnabled || invulnTimer > 0f || amount <= 0f)
            return;

        invulnTimer = invulnDuration;
        PlayClip("Impacto", 0.25f);

        var mgr = Cap1RunManager.Instance;
        if (mgr != null)
        {
            mgr.Session.DamageBel(amount);
            if (mgr.Session.IsGameOver)
            {
                controlsEnabled = false;
                PlayClip("Caida final", 1.5f);
            }
        }
    }

    void PlayClip(string clipName, float lockSeconds = 0f)
    {
        if (legacyAnim == null || string.IsNullOrEmpty(clipName)) return;
        if (legacyAnim.GetClip(clipName) == null) return;

        if (lockSeconds > 0f)
        {
            actionAnimTimer = lockSeconds;
            legacyAnim.CrossFade(clipName, 0.08f);
        }
        else if (!legacyAnim.IsPlaying(clipName))
        {
            legacyAnim.CrossFade(clipName, 0.12f);
        }
    }

    static void ReadInput(out Vector2 move, out bool sprint, out bool fire, out bool melee, out bool heal)
    {
        move = Vector2.zero;
        sprint = false;
        fire = false;
        melee = false;
        heal = false;

        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;

            sprint = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            if (kb.spaceKey.isPressed) fire = true;
            if (kb.fKey.wasPressedThisFrame || kb.vKey.wasPressedThisFrame) melee = true;
            if (kb.hKey.wasPressedThisFrame) heal = true;
        }

        var mouse = Mouse.current;
        if (mouse != null)
        {
            if (mouse.leftButton.isPressed) fire = true;
            if (mouse.rightButton.wasPressedThisFrame) melee = true;
        }
    }
}
