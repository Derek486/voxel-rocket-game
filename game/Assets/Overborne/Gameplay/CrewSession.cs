using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

[RequireComponent(typeof(GroundActor), typeof(GroundWeapon))]
[DefaultExecutionOrder(10)]
public sealed class CrewSession : MonoBehaviour
{
    internal const string BackpackMountName = "Anclaje de mochila";
    public enum TravelMode { Foot, Pilot }
    public enum InventoryScreen { Closed, Personal, Cargo, Trade }

    [SerializeField] Transform spawn;
    [SerializeField] CameraController cameraRig;
    [SerializeField] GroundWeapon weapon;
    [SerializeField] ShipBoarding initialShip;
    [SerializeField] Collider landingDeck;
    [SerializeField] bool beginSeated;
    [SerializeField] GameplayPanels panels;
    [SerializeField] AudioClip inventoryFeedback;
    readonly Collider[] interactions = new Collider[32];
    GroundActor actor;
    GroundInventoryView inventoryView;
    TradeView tradeView;
    CrewHud hud;
    Camera aimCamera;
    RocketInputActions inputs;
    InputAction moveAction, attackAction, aimAction, healAction, refuelAction, repairAction, interactAction;
    GroundAimLocomotion aimLocomotion;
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
    Vector3 moveDirection;
    Vector2 reticlePosition;
    bool applicationFocused, combatInput, reticleVisible, reticleOnEnemy, ownsCursor, savedCursorVisibility;
    string status;
    float statusUntil;
    ResourcePickup scanned;
    float scanUntil;
    string chapterNotice;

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
    internal bool InputBlocked => DebugInputBlocked || ChapterInputBlocked;
    internal string InteractionPrompt => focused != null && ScreenMode == InventoryScreen.Closed &&
        Mode != TravelMode.Pilot && actor.Alive ? focused.Prompt(this) : null;
    internal string Notice => Time.unscaledTime < statusUntil ? status : null;
    public bool CanExplore => Mode == TravelMode.Foot && actor.Alive;
    public bool CanSetCheckpoint => CanExplore;
    internal string HealKey => healAction.GetBindingDisplayString(0);
    internal ResourceDefinition Medkit { get; private set; }
    internal int MedkitCount => Inventory.Stacks.Where(stack => stack.Item.action == ResourceDefinition.GroundAction.Heal)
        .Sum(stack => stack.Amount);

    void Awake()
    {
        actor = GetComponent<GroundActor>();
        if (weapon == null) weapon = GetComponent<GroundWeapon>();
        aimCamera = cameraRig.GetComponent<Camera>();
        var home = HomeShip;
        Medkit = Array.Find(home.Catalog.Resources, item => item.action == ResourceDefinition.GroundAction.Heal);
        inputs = new RocketInputActions(cameraRig.ActionAsset);
        var actions = inputs.Asset.FindActionMap("Crew", true);
        moveAction = actions.FindAction("Move", true);
        attackAction = actions.FindAction("PrimaryAttack", true);
        aimAction = actions.FindAction("Aim", true);
        healAction = actions.FindAction("Heal", true);
        refuelAction = actions.FindAction("Refuel", true);
        repairAction = actions.FindAction("Repair", true);
        interactAction = actions.FindAction("Interact", true);
        string healPath = PlayerPrefs.GetString("overborne.healBinding", "");
        if (!string.IsNullOrEmpty(healPath)) healAction.ApplyBindingOverride(0, healPath);
        actions.Enable();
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
        tradeView = new TradeView(this);
        hud = new CrewHud(this);
        var rig = actor.VisualRig;
        aimLocomotion = new GroundAimLocomotion(transform, rig);
        var bones = rig.GetComponentsInChildren<Transform>(true);
        var spine = Array.Find(bones, bone => bone.name == "spine");
        var pack = Array.Find(bones, bone => bone.name == "Mochila");
        if (spine != null && pack != null && pack.TryGetComponent<Renderer>(out var renderer))
        {
            backpackMount = new GameObject(BackpackMountName).transform;
            backpackMount.SetPositionAndRotation(renderer.bounds.center, transform.rotation);
            backpackMount.SetParent(spine, true);
        }
        Inventory.Changed += RefreshBackpackVisual;
        RefreshBackpackVisual();
        RestorePickups();
        if (initialShip != null) initialShip.Ship.HabilitarEntradaPiloto(false);
        if (landingDeck != null) initialShip.Ship.SetDockingDeck(landingDeck);
        ReturnToFoot(spawn.position, spawn.rotation);
        if (actor.Alive && beginSeated && initialShip != null)
        {
            boarded = initialShip;
            TakeControls(initialShip);
        }
    }

    void OnEnable() => applicationFocused = Application.isFocused;

    void OnApplicationFocus(bool focused) => applicationFocused = focused;

    void Update()
    {
        aimLocomotion?.Restore();
        weapon.RestorePistolPose();
        moveDirection = Vector3.zero;
        combatInput = false;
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
            if (ScreenMode == InventoryScreen.Trade)
            {
                if (!IsTradingWith(merchant)) CloseInventory();
                else tradeView.ReadInput();
            }
            else inventoryView.ReadInput();
            return;
        }
        if (healAction.WasPressedThisFrame()) QuickHeal();
        if (Mode == TravelMode.Pilot)
        {
            var flight = boarded.Ship;
            if (refuelAction.WasPressedThisFrame() || repairAction.WasPressedThisFrame())
            {
                boarded.Systems.TryUseSupply(this, repairAction.WasPressedThisFrame(), out string message);
                Notify(message);
            }
            if (flight.Docking) return;
            if (interactAction.WasPressedThisFrame())
            {
                if (boarded.Parked) Disembark();
                else if (!flight.TryDock()) Notify("Acércate al atraque y reduce la velocidad.");
            }
            else if (!actor.Healing && (key?.gKey.isPressed == true || attackAction.IsPressed()))
                flight.GetComponent<ShipWeaponMount>()?.TryFire(out _);
            return;
        }
        if (actor.Healing) { KeepFeetOnGround(); return; }
        if (key?.tabKey.wasPressedThisFrame == true) { OpenPersonal(); return; }

        Vector2 movement = moveAction.ReadValue<Vector2>();
        moveDirection = new Vector3(movement.x, 0, movement.y);
        var mouse = Mouse.current;
        var tool = Inventory.Equipped?.Item;
        combatInput = mouse != null && applicationFocused && Time.timeScale > 0;
        if (combatInput)
        {
            reticlePosition = mouse.position.ReadValue();
            combatInput = aimCamera.pixelRect.Contains(reticlePosition) && !panels.Covers(reticlePosition);
        }
        if (combatInput && aimAction.IsPressed()) actor.EndGesture("Golpe");
        actor.Move(moveDirection, key?.shiftKey.isPressed == true, key?.spaceKey.wasPressedThisFrame == true,
            Vector3.zero, Time.deltaTime);
        focused = FindInteraction();
        if (focused != null && interactAction.WasPressedThisFrame())
        {
            combatInput = false;
            focused.Use(this);
        }
        else if (combatInput && !attackAction.WasPressedThisFrame() && !aimAction.IsPressed() &&
            mouse.middleButton.wasPressedThisFrame && tool?.action == ResourceDefinition.GroundAction.Tool)
            Scan(tool.actionPower);
    }

    internal bool TryBindHeal(KeyControl control)
    {
        // Keep movement, menu, flight, and emergency actions reachable even after rebinding.
        if (control.keyCode is Key.W or Key.A or Key.S or Key.D or Key.E or Key.F or Key.G or Key.M or
            Key.R or Key.T or Key.C or Key.J or Key.Space or Key.Tab or Key.Enter or Key.NumpadEnter or
            Key.LeftArrow or Key.RightArrow or Key.UpArrow or Key.DownArrow or Key.LeftShift or Key.RightShift or
            Key.LeftAlt or Key.RightAlt or Key.LeftCtrl or Key.RightCtrl or Key.LeftMeta or Key.RightMeta or
            Key.PrintScreen or Key.F1 or Key.F2 or Key.Escape) return false;
        string path = $"<Keyboard>/{control.name}";
        healAction.ApplyBindingOverride(0, path);
        PlayerPrefs.SetString("overborne.healBinding", path);
        PlayerPrefs.Save();
        return true;
    }

    internal bool QuickHeal()
    {
        if (InputBlocked || !actor.Alive || actor.Healing || ScreenMode != InventoryScreen.Closed) return false;
        if (actor.Health >= actor.MaxHealth) { Notify("Vida al máximo."); return false; }
        var stack = Inventory.Stacks.FirstOrDefault(entry =>
            entry.Item.action == ResourceDefinition.GroundAction.Heal && entry.Item.actionPower > 0);
        if (stack == null) { Notify("Sin botiquines en la mochila."); return false; }
        if (!Inventory.Remove(stack, 1)) return false;
        actor.UseMedkit(stack.Item.actionPower);
        Notify(Mode == TravelMode.Pilot ? "Botiquín usado" : $"Botiquín · {actor.Health}/{actor.MaxHealth} de vida");
        return true;
    }

    void KeepFeetOnGround()
    {
        if (Mode != TravelMode.Pilot) actor.Move(Vector3.zero, false, false, Vector3.zero, Time.deltaTime);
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
        Notify($"Mandos · {HealKey} curar · F repostar · T reparar");
    }

    public void TakeControls(ShipBoarding ship)
    {
        if (boarded != ship || !actor.Alive) return;
        Mode = TravelMode.Pilot;
        actor.SetOnFoot(false);
        cameraRig.SetTarget(ship.Ship.transform, sideView: true);
        CloseInventory();
    }

    public bool Disembark()
    {
        if (actor.Healing) return false;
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

    internal void OpenUpgrades(bool bel = false)
    {
        if (IsTradingWith(merchant) && merchant.HasEngineering && merchant.CanService(HomeShip))
            tradeView.OpenEngineering(bel);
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
        if (cameraRig != null) cameraRig.BlockManualInput = ChapterInputBlocked || value != InventoryScreen.Closed;
        inventoryView?.SetScreen();
        RefreshPilotInput();
    }

    public bool TryUse(Backpack.Stack stack)
    {
        if (!CanExplore || InputBlocked || stack == null || Inventory.Find(stack.Id) != stack) return false;
        var item = stack.Item;
        switch (item.action)
        {
            case ResourceDefinition.GroundAction.Tool:
                Inventory.Equip(stack);
                Notify(Inventory.Equipped == stack ? $"Equipado · {item.nombre}" : $"Guardado · {item.nombre}");
                return true;
            case ResourceDefinition.GroundAction.Scan:
                if (!Scan(item.actionPower)) return false;
                break;
            default:
                return false;
        }
        Inventory.Remove(stack, 1);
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
    }

    internal void BlockChapterInput(bool blocked)
    {
        ChapterInputBlocked = blocked;
        if (blocked) chapterNotice = null;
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

#endif

    void Place(Vector3 position, Quaternion rotation)
    {
        focused = null;
        scanned = null;
        actor.Place(position, rotation);
        aimLocomotion?.Reset();
        weapon.ResetPistolPose();
        cameraRig.SetTarget(transform);
    }

    public void Notify(string message)
    {
        status = message;
        statusUntil = Time.unscaledTime + 3;
        inventoryView?.ShowMessage(message);
    }

    internal void SetChapterNotice(string message) => chapterNotice = message;

    void LateUpdate()
    {
        hud?.Update(!InputBlocked && ScreenMode == InventoryScreen.Closed, chapterNotice);
        bool canAttack = combatInput && CanExplore && !actor.Healing &&
            !InputBlocked && ScreenMode == InventoryScreen.Closed && Time.timeScale > 0;
        bool aiming = canAttack && aimAction.IsPressed();
        bool attack = canAttack && attackAction.WasPressedThisFrame();
        reticleVisible = canAttack && (aiming || Time.unscaledTime < weapon.HitMarkerUntil);
        SetReticleCursor(reticleVisible);
        reticleOnEnemy = false;
        Vector3? aimPoint = aiming ? ResolveAim(reticlePosition, out reticleOnEnemy) : null;
        if (CanExplore && !InputBlocked && ScreenMode == InventoryScreen.Closed)
            actor.Face(aimPoint.HasValue ? aimPoint.Value - transform.position : moveDirection, Time.deltaTime * 900);
        if (attack && !aiming) weapon.Melee(transform.forward);

        aimLocomotion?.Apply(aiming && !actor.Gesturing && actor.Grounded, actor.Velocity, Time.deltaTime);
        weapon.AimPistol(aimPoint, Time.deltaTime);
        if (attack && aimPoint is Vector3 point) weapon.FirePistol(point);
    }

    Vector3 ResolveAim(Vector2 cursor, out bool enemy)
    {
        Ray ray = aimCamera.ScreenPointToRay(cursor);
        enemy = false;
        if (weapon.Trace(ray.origin, ray.direction, 0, aimCamera.farClipPlane, out var hit))
        {
            var target = hit.collider.GetComponentInParent<GroundActor>();
            enemy = target != null && target.Alive && target.Faction != actor.Faction;
            return hit.point;
        }

        var fallback = new Plane(aimCamera.transform.forward, weapon.Origin);
        return fallback.Raycast(ray, out float distance) ? ray.GetPoint(distance) : weapon.Origin + ray.direction;
    }

    void SetReticleCursor(bool show)
    {
        if (show == ownsCursor) return;
        if (show) { savedCursorVisibility = Cursor.visible; Cursor.visible = false; }
        else Cursor.visible = savedCursorVisibility;
        ownsCursor = show;
    }

    void OnGUI()
    {
        if (reticleVisible && Event.current.type == EventType.Repaint) DrawReticle();
        if (InputBlocked || ScreenMode != InventoryScreen.Closed || !CanExplore || scanned == null ||
            !scanned.isActiveAndEnabled || Time.unscaledTime >= scanUntil) return;
        var previous = GUI.matrix;
        float scale = Mathf.Clamp(Screen.width / 1200f, .65f, 1.45f);
        GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);
        float height = Screen.height / scale;
        var point = cameraRig.GetComponent<Camera>().WorldToScreenPoint(scanned.transform.position + Vector3.up * .5f);
        if (point.z > 0) GUI.Box(new Rect(point.x / scale - 90, height - point.y / scale - 20, 180, 23), scanned.Item.nombre);
        GUI.matrix = previous;
    }

    void DrawReticle()
    {
        var previous = GUI.color;
        bool confirmed = Time.unscaledTime < weapon.HitMarkerUntil;
        Color color = confirmed ? Color.white : reticleOnEnemy ? new Color(1, .56f, .2f) : GameplayPanels.Accent;
        float pixel = Screen.height >= 950 ? 2 : 1;
        float x = Mathf.Round(reticlePosition.x), y = Mathf.Round(Screen.height - reticlePosition.y);
        float gap = confirmed ? 4 : 3;
        for (int side = -1; side <= 1; side += 2)
        {
            Pixel(x + side * gap * pixel, y, 2 * pixel, pixel);
            Pixel(x, y + side * gap * pixel, pixel, 2 * pixel);
            if (!confirmed) continue;
            Pixel(x + side * 5 * pixel, y - 5 * pixel, pixel, pixel);
            Pixel(x + side * 5 * pixel, y + 5 * pixel, pixel, pixel);
        }
        GUI.color = previous;

        void Pixel(float px, float py, float width, float height)
        {
            var rect = new Rect(px - width * .5f, py - height * .5f, width, height);
            GUI.color = new Color(.04f, .08f, .12f, .9f);
            GUI.DrawTexture(new Rect(rect.x - 1, rect.y - 1, rect.width + 2, rect.height + 2), Texture2D.whiteTexture);
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
        }
    }

    void OnDisable()
    {
        CloseTrade();
        reticleVisible = false;
        SetReticleCursor(false);
        aimLocomotion?.Reset();
        weapon?.ResetPistolPose();
    }

    void OnDestroy()
    {
        if (Inventory != null)
        {
            Inventory.Changed -= RefreshBackpackVisual;
            Inventory.Restored -= RestorePickups;
        }
        inventoryView?.Dispose();
        tradeView?.Dispose();
        hud?.Dispose();
        inputs?.Dispose();
    }
}
