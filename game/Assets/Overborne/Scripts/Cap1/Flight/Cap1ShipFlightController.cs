using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Controlador de vuelo libre 2.5D para el Capítulo I:
/// movimiento en cualquier dirección (WASD/Flechas), apuntado 360° con ratón y disparo en cualquier dirección.
/// Los límites verticales se calculan dinámicamente según los bordes de la pantalla.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public sealed class Cap1ShipFlightController : MonoBehaviour
{
    [Header("Movimiento Libre")]
    [SerializeField] float moveSpeed = 13f;
    [SerializeField] float boostMultiplier = 1.65f;
    [SerializeField] float acceleration = 10f;
    [SerializeField] float damping = 6f;
    [SerializeField] float rotationSpeed = 16f;
    [SerializeField] float screenEdgeMargin = 1.35f;
    [SerializeField] float minWorldX = -4f;
    [SerializeField] float maxWorldX = 210f;

    [Header("Combustible")]
    [SerializeField] float idleFuelBurnPerSecond = 0.45f;
    [SerializeField] float thrustFuelBurnPerSecond = 1.9f;
    [SerializeField] float boostFuelBurnMultiplier = 1.85f;

    [Header("Armamento 360°")]
    [SerializeField] float fireCooldown = 0.38f;
    [SerializeField] float projectileSpeed = 76f;
    [SerializeField] float baseProjectileDamage = 25f;
    [SerializeField] float muzzleForwardOffset = 2.15f;
    [SerializeField] Material projectileMaterial;

    [Header("Supervivencia")]
    [SerializeField] float collisionInvulnerabilitySeconds = 0.65f;

    Rigidbody rb;
    Vector2 velocity;
    Vector2 aimDirection = Vector2.right;
    float fireTimer;
    float invulnTimer;
    bool flightActive = true;

    public bool IsFlightActive => flightActive;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.isKinematic = true;
    }

    public void SetFlightActive(bool active)
    {
        flightActive = active;
        if (!active)
            velocity = Vector2.zero;
    }

    public void ConfigureVisuals(Material projMat)
    {
        if (projMat != null)
            projectileMaterial = projMat;
    }

    public void SetWorldXBounds(float minX, float maxX)
    {
        minWorldX = minX;
        maxWorldX = maxX;
    }

    void Update()
    {
        if (!flightActive) return;

        var mgr = Cap1RunManager.Instance;
        if (mgr == null) return;
        var session = mgr.Session;
        if (session.IsGameOver || session.IsChapterCompleted)
        {
            flightActive = false;
            return;
        }

        if (invulnTimer > 0f)
            invulnTimer -= Time.deltaTime;
        if (fireTimer > 0f)
            fireTimer -= Time.deltaTime;

        ReadInput(out Vector2 moveInput, out bool boosting, out bool firing);

        // Movimiento libre en cualquier dirección con inercia suave
        bool isThrusting = moveInput.sqrMagnitude > 0.01f;
        float targetSpeed = moveSpeed * (boosting ? boostMultiplier : 1f);
        Vector2 targetVel = isThrusting ? moveInput.normalized * targetSpeed : Vector2.zero;
        float rate = isThrusting ? acceleration : damping;
        velocity = Vector2.Lerp(velocity, targetVel, Time.deltaTime * rate);

        Vector3 pos = transform.position;
        pos.x += velocity.x * Time.deltaTime;
        pos.y += velocity.y * Time.deltaTime;
        pos.z = 0f;

        // Limitar dentro de los bordes visibles de la pantalla
        ClampToScreenBounds(ref pos);
        transform.position = pos;

        // Apuntado 360° hacia el cursor del ratón (o dirección de movimiento si no hay ratón)
        UpdateAimDirection(moveInput);
        float targetAngle = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;
        Quaternion targetRot = Quaternion.Euler(0f, 0f, targetAngle);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * rotationSpeed);

        // Consumo de combustible
        float efficiency = session.Upgrades.FuelConsumptionMultiplier;
        float burn = isThrusting
            ? thrustFuelBurnPerSecond * (boosting ? boostFuelBurnMultiplier : 1f)
            : idleFuelBurnPerSecond;
        session.ConsumeFuel(burn * efficiency * Time.deltaTime, triggerGameOverOnEmpty: true);

        if (session.IsGameOver)
        {
            flightActive = false;
            return;
        }

        // Disparo en la dirección actual de apuntado
        if (firing && fireTimer <= 0f)
        {
            FireProjectile(session.Upgrades.WeaponDamageMultiplier);
            fireTimer = fireCooldown;
        }
    }

    void ClampToScreenBounds(ref Vector3 pos)
    {
        var cam = Camera.main;
        if (cam == null)
        {
            pos.x = Mathf.Clamp(pos.x, minWorldX, maxWorldX);
            pos.y = Mathf.Clamp(pos.y, -9f, 9f);
            return;
        }

        float dist = Mathf.Abs(cam.transform.position.z - pos.z);
        Vector3 bottomLeft = cam.ViewportToWorldPoint(new Vector3(0f, 0f, dist));
        Vector3 topRight = cam.ViewportToWorldPoint(new Vector3(1f, 1f, dist));

        float minX = Mathf.Max(minWorldX, bottomLeft.x + screenEdgeMargin);
        float maxX = Mathf.Min(maxWorldX, topRight.x - screenEdgeMargin);
        float minY = bottomLeft.y + screenEdgeMargin;
        float maxY = topRight.y - screenEdgeMargin;

        pos.x = Mathf.Clamp(pos.x, minX, Mathf.Max(minX, maxX));
        pos.y = Mathf.Clamp(pos.y, minY, Mathf.Max(minY, maxY));
    }

    void UpdateAimDirection(Vector2 moveInput)
    {
        var cam = Camera.main;
        var mouse = Mouse.current;
        if (cam != null && mouse != null)
        {
            Vector2 screenPos = mouse.position.ReadValue();
            Ray ray = cam.ScreenPointToRay(screenPos);
            var plane = new Plane(Vector3.forward, Vector3.zero);
            if (plane.Raycast(ray, out float enter))
            {
                Vector3 worldMouse = ray.GetPoint(enter);
                Vector2 delta = new(worldMouse.x - transform.position.x, worldMouse.y - transform.position.y);
                if (delta.sqrMagnitude > 0.04f)
                {
                    aimDirection = delta.normalized;
                    return;
                }
            }
        }

        if (moveInput.sqrMagnitude > 0.01f)
            aimDirection = moveInput.normalized;
    }

    static void ReadInput(out Vector2 move, out bool boost, out bool fire)
    {
        move = Vector2.zero;
        boost = false;
        fire = false;

        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;

            boost = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            fire = kb.spaceKey.isPressed;
        }

        var mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.isPressed)
            fire = true;
    }

    void FireProjectile(float damageMultiplier)
    {
        Vector3 dir = new Vector3(aimDirection.x, aimDirection.y, 0f).normalized;
        if (dir.sqrMagnitude < 0.01f)
            dir = Vector3.right;

        var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = "Cap1_ShipLaser";
        go.transform.position = transform.position + dir * muzzleForwardOffset;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        go.transform.rotation = Quaternion.Euler(0f, 0f, angle - 90f);
        go.transform.localScale = new Vector3(0.18f, 0.50f, 0.18f);

        var renderer = go.GetComponent<MeshRenderer>();
        if (renderer != null && projectileMaterial != null)
            renderer.sharedMaterial = projectileMaterial;

        var capsuleCol = go.GetComponent<Collider>();
        if (capsuleCol != null)
            Destroy(capsuleCol);

        var proj = go.AddComponent<Cap1ShipProjectile>();
        proj.Launch(dir, projectileSpeed, baseProjectileDamage * damageMultiplier, 2.2f, true);
    }

    public void ApplyHazardDamage(float damage)
    {
        if (!flightActive || invulnTimer > 0f || damage <= 0f)
            return;

        invulnTimer = collisionInvulnerabilitySeconds;
        var mgr = Cap1RunManager.Instance;
        if (mgr != null)
        {
            mgr.Session.DamageShip(damage);
            if (mgr.Session.IsGameOver)
                flightActive = false;
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (!flightActive || other == null) return;

        var obstacle = other.GetComponentInParent<Cap1FlightObstacle>();
        if (obstacle != null)
        {
            ApplyHazardDamage(obstacle.CollisionDamage);
            obstacle.TakeDamage(999f);
            return;
        }

        var sentinel = other.GetComponentInParent<Cap1FlightSentinel>();
        if (sentinel != null)
        {
            ApplyHazardDamage(sentinel.CollisionDamage);
            sentinel.TakeDamage(999f);
        }
    }
}
