using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(GroundActor), typeof(ResourceInventory))]
public sealed class CrewSession : MonoBehaviour
{
    public enum TravelMode { Foot, Pilot, Cabin }
    public enum InventoryScreen { Closed, Personal, Manifest, Cargo, Engineering }

    [SerializeField] Transform spawn;
    [SerializeField] CameraController cameraRig;
    [SerializeField] GroundWeapon weapon;
    [SerializeField] ShipBoarding initialShip;
    [SerializeField] bool beginSeated;
    [SerializeField] GameplayPanels panels;
    readonly Collider[] interactions = new Collider[32];
    GroundActor actor;
    GroundInventoryView inventoryView;
    ShipUpgradeView engineering;
    ShipBoarding boarded;
    Transform checkpoint;
    WorldInteraction focused;
    Vector3 look;
    string status;
    float statusUntil;

    public GroundActor Actor => actor;
    public GameplayPanels Panels => panels;
    public ResourceInventory Inventory { get; private set; }
    public ShipBoarding CurrentShip => boarded;
    public TravelMode Mode { get; private set; }
    public InventoryScreen ScreenMode { get; private set; }
    public bool DebugInputBlocked { get; set; }
    public bool CanSetCheckpoint => Mode == TravelMode.Foot && actor.Alive;
    public bool IsInside(ShipBoarding ship) => Mode == TravelMode.Cabin && boarded == ship && actor.Alive;

    void Awake()
    {
        actor = GetComponent<GroundActor>();
        Inventory = GetComponent<ResourceInventory>();
        actor.Died += CloseInventory;
    }

    void Start()
    {
        inventoryView = new GroundInventoryView(this);
        engineering = new ShipUpgradeView(this);
        if (initialShip != null) initialShip.Ship.HabilitarEntradaPiloto(false);
        Respawn();
        if (beginSeated && initialShip != null)
        {
            boarded = initialShip;
            TakeControls(initialShip);
        }
    }

    void Update()
    {
        if (Mode != TravelMode.Pilot && (transform.position.y < -7 ||
            (!actor.Alive && Keyboard.current?.rKey.wasPressedThisFrame == true))) Respawn();
        if (!actor.Alive) return;
        var key = Keyboard.current;
        if (DebugInputBlocked)
        {
            KeepFeetOnGround();
            return;
        }
        if (ScreenMode != InventoryScreen.Closed)
        {
            KeepFeetOnGround();
            if (key != null && (key.escapeKey.wasPressedThisFrame || key.iKey.wasPressedThisFrame)) CloseInventory();
            return;
        }
        if (key?.iKey.wasPressedThisFrame == true)
        {
            SetScreen(Mode == TravelMode.Pilot ? InventoryScreen.Manifest : InventoryScreen.Personal);
            return;
        }
        if (Mode == TravelMode.Pilot)
        {
            if (key?.fKey.wasPressedThisFrame == true) EnterCabin();
            else if (key?.eKey.wasPressedThisFrame == true) Disembark();
            else if (key?.gKey.isPressed == true || Mouse.current?.leftButton.isPressed == true)
                boarded.Ship.GetComponent<ShipWeaponMount>()?.TryFire(out _);
            return;
        }

        Vector3 direction = key == null ? Vector3.zero : new Vector3(
            Pressed(key.dKey) - Pressed(key.aKey), 0, Pressed(key.wKey) - Pressed(key.sKey));
        if (direction.sqrMagnitude > 0) look = direction.normalized;
        var mouse = Mouse.current;
        bool melee = mouse?.leftButton.wasPressedThisFrame == true;
        bool ranged = mouse?.rightButton.wasPressedThisFrame == true;
        bool attack = Mode == TravelMode.Foot && (melee || ranged) && !panels.Covers(mouse.position.ReadValue());
        if (attack)
        {
            var ray = cameraRig.GetComponent<Camera>().ScreenPointToRay(mouse.position.ReadValue());
            if (new Plane(Vector3.up, transform.position + Vector3.up * .75f).Raycast(ray, out float distance))
            {
                var aim = Vector3.ProjectOnPlane(ray.GetPoint(distance) - transform.position, Vector3.up);
                if (aim.sqrMagnitude > .04f) look = aim.normalized;
            }
        }
        actor.Move(direction, key?.shiftKey.isPressed == true, key?.spaceKey.wasPressedThisFrame == true, look, Time.deltaTime);
        focused = FindInteraction();
        if (focused != null && key?.eKey.wasPressedThisFrame == true) focused.Use(this);
        else if (attack && weapon != null) weapon.Attack(look, ranged);
    }

    static int Pressed(UnityEngine.InputSystem.Controls.ButtonControl button) => button.isPressed ? 1 : 0;

    void KeepFeetOnGround()
    {
        if (Mode != TravelMode.Pilot) actor.Move(Vector3.zero, false, false, look, Time.deltaTime);
    }

    WorldInteraction FindInteraction()
    {
        Vector3 eye = transform.position + Vector3.up * .85f;
        int count = Physics.OverlapSphereNonAlloc(eye, 1.7f, interactions, ~0, QueryTriggerInteraction.Collide);
        WorldInteraction closest = null;
        float best = float.PositiveInfinity;
        for (int i = 0; i < count; i++)
        {
            var candidate = interactions[i].GetComponentInParent<WorldInteraction>();
            if (candidate == null || !candidate.isActiveAndEnabled || candidate.Prompt(this) == null) continue;
            Vector3 delta = candidate.transform.position - eye;
            float distance = delta.sqrMagnitude;
            if (distance >= best || distance > 3.3f) continue;
            if (Physics.Raycast(eye, delta.normalized, out var hit, delta.magnitude, ~0, QueryTriggerInteraction.Ignore) &&
                hit.collider.GetComponentInParent<WorldInteraction>() != candidate) continue;
            best = distance;
            closest = candidate;
        }
        return closest;
    }

    public void Board(ShipBoarding ship)
    {
        if (Mode != TravelMode.Foot || !actor.Alive || !ship.Parked) return;
        boarded = ship;
        TakeControls(ship);
        ship.AnimateBoarding();
        Notify("Mandos activos · F camarote · I manifiesto · E salir");
    }

    public void TakeControls(ShipBoarding ship)
    {
        if (boarded != ship || !actor.Alive) return;
        Mode = TravelMode.Pilot;
        actor.SetOnFoot(false);
        cameraRig.SetTarget(ship.Ship.transform);
        CloseInventory();
    }

    public bool EnterCabin()
    {
        if (Mode != TravelMode.Pilot || !boarded.Parked)
        {
            Notify("Aterriza y estabiliza la nave para dejar los mandos");
            return false;
        }
        Mode = TravelMode.Cabin;
        actor.SetOnFoot(true);
        Place(boarded.CabinArrival.position, boarded.CabinArrival.rotation);
        CloseInventory();
        Notify("Camarote · E en Bodega o Ingeniería");
        return true;
    }

    public bool Disembark()
    {
        if (boarded == null || !boarded.TryExit(actor, out Vector3 position))
        {
            Notify("La nave debe estar estable y el punto de salida libre");
            return false;
        }
        boarded.AnimateExit();
        ReturnToFoot(position, Quaternion.identity);
        Notify("A pie · nave disponible para abordar");
        return true;
    }

    public void OpenCargo(ShipBoarding ship)
    {
        if (IsInside(ship)) SetScreen(InventoryScreen.Cargo);
    }

    public void OpenEngineering(ShipBoarding ship)
    {
        if (!IsInside(ship) || ship.Systems == null) return;
        SetScreen(InventoryScreen.Engineering);
        engineering.Open(ship.Systems);
    }

    public void CloseInventory() => SetScreen(InventoryScreen.Closed);

    void SetScreen(InventoryScreen value)
    {
        ScreenMode = value;
        if (value != InventoryScreen.Engineering) engineering?.Close();
        if (boarded != null) boarded.Systems?.SetCargoOpen(value == InventoryScreen.Cargo);
        inventoryView?.Refresh();
        RefreshPilotInput();
    }

    public void RefreshPilotInput()
    {
        if (boarded != null)
            boarded.Ship.HabilitarEntradaPiloto(Mode == TravelMode.Pilot && !DebugInputBlocked && ScreenMode == InventoryScreen.Closed);
        inventoryView?.UpdateVisibility();
        engineering?.UpdateVisibility();
    }

    public void SetCheckpoint(Transform point)
    {
        checkpoint = point;
        Notify("Punto de retorno registrado");
    }

    public void ClearCheckpoint() => checkpoint = null;

    public void ClearCheckpointUnder(Transform root)
    {
        if (checkpoint != null && checkpoint.IsChildOf(root)) ClearCheckpoint();
    }

    public void Respawn()
    {
        var point = checkpoint != null ? checkpoint : spawn;
        actor.Heal();
        if (weapon != null) weapon.ResetWeapon();
        ReturnToFoot(point.position, point.rotation);
    }

    public void ReturnToFoot(Vector3 position, Quaternion rotation)
    {
        Mode = TravelMode.Foot;
        CloseInventory();
        boarded = null;
        actor.SetOnFoot(true);
        Place(position, rotation);
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public void DebugEnterCabin(ShipBoarding ship)
    {
        boarded = ship;
        Mode = TravelMode.Cabin;
        actor.SetOnFoot(true);
        Place(ship.CabinArrival.position, ship.CabinArrival.rotation);
        CloseInventory();
    }
#endif

    void Place(Vector3 position, Quaternion rotation)
    {
        focused = null;
        look = rotation * Vector3.forward;
        actor.Place(position, rotation);
        cameraRig.SetTarget(transform);
    }

    public void Notify(string message)
    {
        status = message;
        statusUntil = Time.unscaledTime + 3;
    }

    void OnGUI()
    {
        var previous = GUI.matrix;
        float scale = Mathf.Clamp(Screen.width / 1200f, .65f, 1.45f);
        GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);
        float height = Screen.height / scale;
        GUI.Box(new Rect(12, height - 126, 510, 113), "");
        string location = Mode == TravelMode.Cabin ? "CAMAROTE" : "A PIE";
        if (Mode == TravelMode.Pilot)
        {
            location = $"NAVE  {Mathf.CeilToInt(boarded.Ship.Fuel01 * 100)}% combustible";
            if (boarded.Systems is ShipSystems systems) location += $" · {systems.Integrity01:P0} casco";
        }
        GUI.Label(new Rect(24, height - 120, 490, 23), $"VIDA  {actor.Health}/{actor.MaxHealth}    |    {location}");
        string hint = Mode == TravelMode.Pilot ? "WASD vuelo · Shift boost · Espacio freno · G pulso · F camarote · E salir · I manifiesto"
            : "WASD mover · Shift correr · Espacio salto · E usar · I mochila";
        GUI.Label(new Rect(24, height - 95, 490, 23), !actor.Alive ? "Fuera de combate · R reaparecer" : hint);
        string prompt = focused != null && Mode != TravelMode.Pilot && actor.Alive ? focused.Prompt(this) : null;
        if (prompt != null) GUI.Label(new Rect(24, height - 71, 490, 22), $"[E] {prompt}");
        if (Time.unscaledTime < statusUntil) GUI.Label(new Rect(24, height - 49, 490, 23), status);
        GUI.matrix = previous;
    }

    void OnDestroy()
    {
        inventoryView?.Dispose();
        engineering?.Dispose();
    }
}
