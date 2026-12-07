using System;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(GroundActor), typeof(GroundWeapon))]
public sealed class CrewSession : MonoBehaviour
{
    public enum TravelMode { Foot, Pilot, Cabin }
    public enum InventoryScreen { Closed, Personal, Cargo, Engineering, Trade }

    [SerializeField] Transform spawn;
    [SerializeField] CameraController cameraRig;
    [SerializeField] GroundWeapon weapon;
    [SerializeField] ShipBoarding initialShip;
    [SerializeField] bool beginSeated;
    [SerializeField] GameplayPanels panels;
    [SerializeField] AudioClip inventoryFeedback;
    readonly Collider[] interactions = new Collider[32];
    GroundActor actor;
    GroundInventoryView inventoryView;
    ShipUpgradeView engineering;
    TradeView tradeView;
    Merchant merchant;
    ShipBoarding boarded;
    ShipSystems openStorage;
    ResourcePickup[] pickups;
    CreditPickup[] creditPickups;
    Transform backpackMount;
    GameObject backpackVisual;
    int visualTier;
    Transform checkpoint;
    WorldInteraction focused;
    Vector3 look;
    string status;
    float statusUntil;
    ResourcePickup scanned;
    float scanUntil;

    public GroundActor Actor => actor;
    public GroundWeapon Weapon => weapon;
    public GameplayPanels Panels => panels;
    public Backpack Inventory { get; private set; }
    public ShipBoarding CurrentShip => boarded;
    internal ShipSystems HomeShip => initialShip.Systems;
    public CargoHatch OpenHatch { get; private set; }
    public TravelMode Mode { get; private set; }
    public InventoryScreen ScreenMode { get; private set; }
    public bool DebugInputBlocked { get; set; }
    internal bool ChapterInputBlocked { get; private set; }
    internal bool ChapterHud { get; set; }
    internal bool InputBlocked => DebugInputBlocked || ChapterInputBlocked;
    internal string InteractionPrompt => focused != null && ScreenMode == InventoryScreen.Closed &&
        Mode != TravelMode.Pilot && actor.Alive ? focused.Prompt(this) : null;
    internal string Notice => Time.unscaledTime < statusUntil ? status : null;
    public bool CanExplore => Mode == TravelMode.Foot && actor.Alive;
    public bool CanSetCheckpoint => CanExplore;
    public bool IsInside(ShipBoarding ship) => Mode == TravelMode.Cabin && boarded == ship && actor.Alive;

    void Awake()
    {
        actor = GetComponent<GroundActor>();
        if (weapon == null) weapon = GetComponent<GroundWeapon>();
        var home = HomeShip;
        Inventory = new Backpack(home.Catalog.Backpacks);
        home.BindBackpack(Inventory);
        home.BindCrew(this);
        pickups = FindObjectsByType<ResourcePickup>(FindObjectsInactive.Include);
        creditPickups = FindObjectsByType<CreditPickup>(FindObjectsInactive.Include);
        Inventory.Restored += RestorePickups;
        actor.Died += CloseInventory;
    }

    void Start()
    {
        inventoryView = new GroundInventoryView(this, inventoryFeedback);
        engineering = new ShipUpgradeView(this);
        tradeView = new TradeView(this);
        var rig = actor.VisualRig;
        var bones = rig.GetComponentsInChildren<Transform>(true);
        var spine = Array.Find(bones, bone => bone.name == "spine");
        var pack = Array.Find(bones, bone => bone.name == "Mochila");
        if (spine != null && pack != null && pack.TryGetComponent<Renderer>(out var renderer))
        {
            backpackMount = new GameObject("Anclaje de mochila").transform;
            backpackMount.SetPositionAndRotation(renderer.bounds.center, transform.rotation);
            backpackMount.SetParent(spine, true);
        }
        Inventory.Changed += RefreshBackpackVisual;
        RefreshBackpackVisual();
        RestorePickups();
        if (initialShip != null) initialShip.Ship.HabilitarEntradaPiloto(false);
        ReturnToFoot(spawn.position, spawn.rotation);
        if (actor.Alive && beginSeated && initialShip != null)
        {
            boarded = initialShip;
            TakeControls(initialShip);
        }
    }

    void Update()
    {
        if (ChapterInputBlocked) return;
        if ((!actor.Alive && Keyboard.current?.rKey.wasPressedThisFrame == true) ||
            (Mode != TravelMode.Pilot && transform.position.y < -7)) Respawn();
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
            if (ScreenMode == InventoryScreen.Cargo && !CanAccess(OpenHatch)) { CloseInventory(); return; }
            if (ScreenMode == InventoryScreen.Engineering)
            {
                if (key != null && (key.escapeKey.wasPressedThisFrame || key.tabKey.wasPressedThisFrame)) CloseInventory();
            }
            else if (ScreenMode == InventoryScreen.Trade)
            {
                if (!IsTradingWith(merchant)) CloseInventory();
                else tradeView.ReadInput();
            }
            else inventoryView.ReadInput();
            return;
        }
        if (CanExplore && key != null)
        {
            if (key.tabKey.wasPressedThisFrame) { OpenPersonal(); return; }
            if (key.digit1Key.wasPressedThisFrame) UseShortcut(0);
            if (key.digit2Key.wasPressedThisFrame) UseShortcut(1);
            if (key.digit3Key.wasPressedThisFrame) UseShortcut(2);
            if (key.digit4Key.wasPressedThisFrame) UseShortcut(3);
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
        var tool = Inventory.Equipped?.Item;
        bool useMouse = CanExplore && mouse != null && !panels.Covers(mouse.position.ReadValue());
        bool melee = useMouse && mouse.leftButton.wasPressedThisFrame;
        bool fire = useMouse && mouse.rightButton.isPressed;
        bool scan = useMouse && mouse.middleButton.wasPressedThisFrame && tool?.action == ResourceDefinition.GroundAction.Tool;
        if (melee || fire)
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
        else if (melee) weapon.Melee(look);
        else if (fire) weapon.FirePistol(look);
        else if (scan) Scan(tool.actionPower);
        if (CanExplore && ScreenMode == InventoryScreen.Closed && key?.rKey.wasPressedThisFrame == true) weapon.Reload();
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
            float distance = (candidate.transform.position - eye).sqrMagnitude;
            if (distance >= best || !WithinReach(candidate)) continue;
            best = distance;
            closest = candidate;
        }
        return closest;
    }

    bool WithinReach(WorldInteraction interaction)
    {
        var eye = transform.position + Vector3.up * .85f;
        var delta = interaction.transform.position - eye;
        return delta.sqrMagnitude <= 3.3f &&
            (!Physics.Raycast(eye, delta.normalized, out var hit, delta.magnitude, ~0, QueryTriggerInteraction.Ignore) ||
             hit.collider.GetComponentInParent<WorldInteraction>() == interaction);
    }

    public void Board(ShipBoarding ship)
    {
        if (Mode != TravelMode.Foot || !actor.Alive || !ship.Parked) return;
        boarded = ship;
        TakeControls(ship);
        ship.AnimateBoarding();
        Notify("Mandos activos · F camarote · E salir");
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
        Notify("Camarote · E en Ingeniería, Mandos o Esclusa");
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

    public bool CanAccess(CargoHatch hatch) => CanExplore && hatch != null && hatch.isActiveAndEnabled &&
        hatch.Systems.Hatch == hatch && hatch.Systems.Boarding.Parked && WithinReach(hatch);

    public void OpenPersonal()
    {
        if (CanExplore && !InputBlocked && ScreenMode == InventoryScreen.Closed) SetScreen(InventoryScreen.Personal);
    }

    public void OpenCargo(CargoHatch hatch)
    {
        if (InputBlocked || ScreenMode != InventoryScreen.Closed || !CanAccess(hatch)) return;
        OpenHatch = hatch;
        openStorage = hatch.Systems;
        openStorage.SetCargoOpen(true);
        SetScreen(InventoryScreen.Cargo);
    }

    public void OpenEngineering(ShipBoarding ship)
    {
        if (!IsInside(ship) || ship.Systems == null) return;
        SetScreen(InventoryScreen.Engineering);
        engineering.Open(ship.Systems);
    }

    internal void OpenTrade(Merchant target)
    {
        if (ScreenMode != InventoryScreen.Closed || !CanReachMerchant(target)) return;
        merchant = target;
        SetScreen(InventoryScreen.Trade);
        tradeView.Open(target);
    }

    bool CanReachMerchant(Merchant target) => target != null && target.isActiveAndEnabled &&
        target.Prompt(this) != null && WithinReach(target);

    internal bool IsTradingWith(Merchant target) => ScreenMode == InventoryScreen.Trade &&
        target == merchant && CanReachMerchant(target);

    internal void CloseTrade()
    {
        if (ScreenMode == InventoryScreen.Trade) CloseInventory();
    }

    public void CloseInventory() => SetScreen(InventoryScreen.Closed);

    void SetScreen(InventoryScreen value)
    {
        ScreenMode = value;
        if (value != InventoryScreen.Engineering) engineering?.Close();
        if (value != InventoryScreen.Trade)
        {
            merchant = null;
            tradeView?.Close();
        }
        if (value != InventoryScreen.Cargo)
        {
            if (openStorage != null) openStorage.SetCargoOpen(false);
            openStorage = null;
            OpenHatch = null;
        }
        cameraRig.BlockManualInput = ChapterInputBlocked || value != InventoryScreen.Closed;
        inventoryView?.SetScreen();
        RefreshPilotInput();
    }

    public bool UseShortcut(int slot) => ScreenMode == InventoryScreen.Closed &&
        slot >= 0 && slot < Backpack.ShortcutCount && TryUse(Inventory.Shortcut(slot), false);

    public bool TryUse(Backpack.Stack stack, bool toggleEquipment = true)
    {
        if (!CanExplore || InputBlocked || stack == null || Inventory.Find(stack.Id) != stack) return false;
        var item = stack.Item;
        switch (item.action)
        {
            case ResourceDefinition.GroundAction.Tool:
                if (Inventory.Equipped != stack || toggleEquipment) Inventory.Equip(stack);
                Notify(Inventory.Equipped == stack ? $"Equipado · {item.nombre}" : $"Guardado · {item.nombre}");
                return true;
            case ResourceDefinition.GroundAction.Heal:
                if (actor.Health >= actor.MaxHealth) { Notify("Vida al máximo"); return false; }
                actor.RestoreHealth(item.actionPower);
                break;
            case ResourceDefinition.GroundAction.Scan:
                if (!Scan(item.actionPower)) return false;
                break;
            default:
                return false;
        }
        Inventory.Remove(stack, 1);
        if (item.action != ResourceDefinition.GroundAction.Scan) Notify($"Usado · {item.nombre}");
        return true;
    }

    bool Scan(float range)
    {
        scanned = null;
        float best = range * range;
        foreach (var pickup in pickups)
        {
            if (pickup == null || !pickup.isActiveAndEnabled) continue;
            float distance = (pickup.transform.position - transform.position).sqrMagnitude;
            if (distance >= best) continue;
            scanned = pickup;
            best = distance;
        }
        if (scanned == null) { Notify("Sin suministros en el alcance"); return false; }
        scanUntil = Time.unscaledTime + 6;
        Notify($"Detectado · {scanned.Item.nombre} a {Mathf.CeilToInt(Mathf.Sqrt(best))} m");
        return true;
    }

    void RestorePickups()
    {
        foreach (var pickup in pickups)
            if (pickup != null) pickup.Restore(Inventory);
        foreach (var pickup in creditPickups)
            if (pickup != null) pickup.Restore(HomeShip);
    }

    void RefreshBackpackVisual()
    {
        if (backpackMount == null || visualTier == Inventory.Tier) return;
        visualTier = Inventory.Tier;
        if (backpackVisual != null) { backpackVisual.SetActive(false); Destroy(backpackVisual); }
        if (Inventory.Layout.Visual != null) backpackVisual = Instantiate(Inventory.Layout.Visual, backpackMount, false);
    }

    public void RefreshPilotInput()
    {
        if (InputBlocked && ScreenMode == InventoryScreen.Trade)
        {
            CloseTrade();
            return;
        }
        if (boarded != null)
            boarded.Ship.HabilitarEntradaPiloto(Mode == TravelMode.Pilot && !InputBlocked && ScreenMode == InventoryScreen.Closed);
        inventoryView?.UpdateVisibility();
        engineering?.UpdateVisibility();
    }

    internal void BlockChapterInput(bool blocked)
    {
        ChapterInputBlocked = blocked;
        cameraRig.BlockManualInput = blocked || ScreenMode != InventoryScreen.Closed;
        RefreshPilotInput();
    }

    internal void ArriveAt(Transform exteriorSpawn, ShipBoarding ship)
    {
        spawn = exteriorSpawn;
        ClearCheckpoint();
        scanned = null;
        if (!actor.Alive) Respawn();
        boarded = ship;
        TakeControls(ship);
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
    public void DebugWeaponTier(int tier)
    {
        weapon.SetTier(tier);
        weapon.ResetWeapon();
    }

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
        scanned = null;
        look = rotation * Vector3.forward;
        actor.Place(position, rotation);
        cameraRig.SetTarget(transform);
    }

    public void Notify(string message)
    {
        status = message;
        statusUntil = Time.unscaledTime + 3;
        inventoryView?.ShowMessage(message);
    }

    void OnGUI()
    {
        if (ChapterInputBlocked || ScreenMode is InventoryScreen.Personal or InventoryScreen.Cargo or InventoryScreen.Trade) return;
        var previous = GUI.matrix;
        float scale = Mathf.Clamp(Screen.width / 1200f, .65f, 1.45f);
        GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);
        float height = Screen.height / scale;
        if (!ChapterHud)
        {
            GUI.Box(new Rect(12, height - 126, 510, 113), "");
            string location = Mode == TravelMode.Cabin ? "CAMAROTE" : "A PIE";
            if (Mode == TravelMode.Pilot)
            {
                location = $"NAVE  {Mathf.CeilToInt(boarded.Ship.Fuel01 * 100)}% combustible";
                if (boarded.Systems is ShipSystems systems) location += $" · {systems.Integrity01:P0} casco";
            }
            GUI.Label(new Rect(24, height - 120, 490, 23), $"VIDA  {actor.Health}/{actor.MaxHealth}    |    {location}");
            string hint = Mode switch
            {
                TravelMode.Pilot => "WASD vuelo · Shift boost · Espacio freno · G pulso · F camarote · E salir",
                TravelMode.Cabin => "WASD mover · E usar",
                _ => "WASD · Clic izq. golpe · Clic der. disparo · R recarga · E usar · Tab mochila"
            };
            GUI.Label(new Rect(24, height - 95, 490, 23), !actor.Alive ? "Fuera de combate · R reaparecer" : hint);
            if (InteractionPrompt is string prompt) GUI.Label(new Rect(24, height - 71, 490, 22), $"[E] {prompt}");
            if (CanExplore)
            {
                string energy = weapon.Reloading ? $"Recarga {weapon.ReloadRemaining:0.0} s" :
                    $"{weapon.Charges}/{weapon.Stats.MagazineCapacity} cargas";
                GUI.Label(new Rect(330, height - 71, 175, 22), $"Pistola T{weapon.Tier} · {energy}");
            }
            if (Notice is string notice) GUI.Label(new Rect(24, height - 49, 490, 23), notice);
        }
        if (CanExplore && scanned != null && scanned.isActiveAndEnabled && Time.unscaledTime < scanUntil)
        {
            var point = cameraRig.GetComponent<Camera>().WorldToScreenPoint(scanned.transform.position + Vector3.up * .5f);
            if (point.z > 0) GUI.Box(new Rect(point.x / scale - 90, height - point.y / scale - 20, 180, 23), scanned.Item.nombre);
        }
        GUI.matrix = previous;
    }

    void OnDestroy()
    {
        if (Inventory != null)
        {
            Inventory.Changed -= RefreshBackpackVisual;
            Inventory.Restored -= RestorePickups;
        }
        inventoryView?.Dispose();
        engineering?.Dispose();
        tradeView?.Dispose();
    }
}
