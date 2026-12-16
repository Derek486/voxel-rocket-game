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
    readonly GroundCrosshair crosshair = new();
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
    ShipWeaponMount shipWeapon;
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
    GroundWeapon.AimFeedback aimFeedback;
    bool applicationFocused, combatInput, shipFireRequested, reticleVisible, savedCursorVisibility;
    string status;
    float statusUntil;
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
    internal bool EscapePod { get; set; }
    internal bool CapsuleReleaseReady { get; set; }
    internal event System.Action CapsuleReleased;
    internal bool InputBlocked => DebugInputBlocked || ChapterInputBlocked;
    internal string InteractionPrompt => focused != null && ScreenMode == InventoryScreen.Closed &&
        Mode != TravelMode.Pilot && actor.Alive ? focused.Prompt(this) : null;
    internal string Notice => Time.unscaledTime < statusUntil ? status : null;
    public bool CanExplore => Mode == TravelMode.Foot && actor.Alive;
    internal bool Passenger { get; set; }
    internal bool BoardingLocked { get; set; }
    internal bool FlightOnly { get; set; }
    internal event Action<Transform> BeaconReached;
    internal event Action<TravelMode> ModeChanged;
    internal event Action Retried;
    public bool CanSetCheckpoint => CanExplore;
    string healBinding, healKey;
    internal string HealKey
    {
        get
        {
            var path = healAction.bindings[0].effectivePath;
            if (healKey == null || healBinding != path)
            {
                healBinding = path;
                healKey = healAction.GetBindingDisplayString(0);
            }
            return healKey;
        }
    }
    internal ResourceDefinition Medkit { get; private set; }
    internal int MedkitCount
    {
        get
        {
            int count = 0;
            var stacks = Inventory.Stacks;
            for (int i = 0; i < stacks.Count; i++)
                if (stacks[i].Item.healingPerUnit > 0) count += stacks[i].Amount;
            return count;
        }
    }

    void Awake()
    {
        actor = GetComponent<GroundActor>();
        if (weapon == null) weapon = GetComponent<GroundWeapon>();
        aimCamera = cameraRig.GetComponent<Camera>();
        var home = HomeShip;
        Medkit = Array.Find(home.Catalog.Resources, item => item.healingPerUnit > 0);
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
        weapon.PistolImpactConfirmed += ConfirmPistolImpact;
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

    void OnApplicationFocus(bool focused)
    {
        applicationFocused = focused;
        if (!focused) SetCrosshairVisible(false);
    }

    void Update()
    {
        aimLocomotion?.Restore();
        weapon.RestorePistolPose();
        moveDirection = Vector3.zero;
        combatInput = shipFireRequested = false;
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
        if (!Passenger && !EscapePod && healAction.WasPressedThisFrame()) QuickHeal();
        if (Mode == TravelMode.Pilot)
        {
            var flight = boarded.Ship;
            if (CapsuleReleaseReady && interactAction.WasPressedThisFrame())
            {
                CapsuleReleased?.Invoke();
                return;
            }
            bool repair = repairAction.WasPressedThisFrame();
            if (!EscapePod && (refuelAction.WasPressedThisFrame() || repair))
            {
                boarded.Systems.TryUseSupply(this, repair, out string message);
                Notify(message);
            }
            if (flight.Docking) return;
            if (!FlightOnly && interactAction.WasPressedThisFrame())
            {
                if (boarded.Parked) Disembark();
                else if (!flight.TryDock()) Notify("Acércate al atraque y reduce la velocidad.");
            }
            else shipFireRequested = !EscapePod && (key?.gKey.isPressed == true || attackAction.IsPressed());
            return;
        }
        if (actor.Healing) { KeepFeetOnGround(); return; }
        if (!Passenger && (key?.tabKey.wasPressedThisFrame == true ||
            HomeShip.Campaign && key?.iKey.wasPressedThisFrame == true)) { OpenPersonal(); return; }

        Vector2 movement = moveAction.ReadValue<Vector2>();
        moveDirection = new Vector3(movement.x, 0, movement.y);
        combatInput = !Passenger && !panels.HasOpenWindow && ReadAimCursor(Mouse.current);
        if (combatInput && aimAction.IsPressed()) actor.EndGesture("Golpe");
        actor.Move(moveDirection, key?.shiftKey.isPressed == true, key?.spaceKey.wasPressedThisFrame == true,
            Vector3.zero, Time.deltaTime);
        focused = FindInteraction();
        if (focused != null && interactAction.WasPressedThisFrame())
        {
            combatInput = false;
            focused.Use(this);
        }
    }

    bool ReadAimCursor(Mouse mouse)
    {
        if (mouse == null || !applicationFocused || Time.timeScale <= 0) return false;
        reticlePosition = mouse.position.ReadValue();
        return aimCamera.pixelRect.Contains(reticlePosition) && !panels.Covers(reticlePosition);
    }

    internal bool TryBindHeal(KeyControl control)
    {
        // Keep movement, menu, flight, and emergency actions reachable even after rebinding.
        if (control.keyCode is Key.W or Key.A or Key.S or Key.D or Key.E or Key.F or Key.G or Key.M or Key.I or Key.Q or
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
        if (Passenger || EscapePod || InputBlocked || !actor.Alive || actor.Healing || ScreenMode != InventoryScreen.Closed) return false;
        if (actor.Health >= actor.MaxHealth) { Notify("Vida al máximo."); return false; }
        var stack = Inventory.Stacks.FirstOrDefault(entry => entry.Item.healingPerUnit > 0);
        if (stack == null) { Notify("Sin botiquines en la mochila."); return false; }
        if (!Inventory.Remove(stack, 1)) return false;
        actor.UseMedkit(stack.Item.healingPerUnit);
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
        // La consulta también puede tocar la cápsula de Bel tras cambiar de zona.
        // Trace descarta al propio actor y busca el primer obstáculo real.
        return delta.sqrMagnitude <= 3.3f &&
            (!weapon.Trace(eye, delta.normalized, 0, delta.magnitude, out var hit) ||
             hit.collider.GetComponentInParent<WorldInteraction>() == interaction);
    }

    public void Board(ShipBoarding ship)
    {
        if (BoardingLocked || Passenger || InputBlocked || Mode != TravelMode.Foot || !actor.Alive || !ship.Parked) return;
        boarded = ship;
        TakeControls(ship);
        ship.AnimateBoarding();
        Notify("Mandos · WASD maniobrar · G o clic izquierdo disparar");
    }

    public void TakeControls(ShipBoarding ship)
    {
        if (boarded != ship || !actor.Alive) return;
        Mode = TravelMode.Pilot;
        SetCrosshairVisible(false);
        shipWeapon = ship.Ship.GetComponent<ShipWeaponMount>();
        actor.SetOnFoot(false);
        cameraRig.SetTarget(ship.Ship.transform, sideView: true);
        CloseInventory();
        ModeChanged?.Invoke(Mode);
    }

    public bool Disembark()
    {
        if (FlightOnly || actor.Healing) return false;
        if (boarded == null || !boarded.TryExit(actor, out Vector3 position))
        {
            Notify("La nave debe estar estable y el punto de salida libre");
            return false;
        }
        boarded.AnimateExit();
        ReturnToFoot(position, Quaternion.identity);
        if (!Passenger) Notify("A pie · nave disponible para abordar");
        return true;
    }

    public bool CanAccess(CargoHatch hatch) => !Passenger && CanExplore && hatch != null && hatch.isActiveAndEnabled &&
        hatch.Systems.Hatch == hatch && hatch.Systems.Boarding.Parked && WithinReach(hatch);

    public void OpenPersonal()
    {
        if (!Passenger && CanExplore && !InputBlocked && ScreenMode == InventoryScreen.Closed) SetScreen(InventoryScreen.Personal);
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
        if (value != InventoryScreen.Closed) SetCrosshairVisible(false);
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
        if (InputBlocked) SetCrosshairVisible(false);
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
        if (blocked)
        {
            chapterNotice = null;
            recoveryAvailable = false;
            SetCrosshairVisible(false);
        }
        cameraRig.BlockManualInput = blocked || ScreenMode != InventoryScreen.Closed;
        RefreshPilotInput();
    }

    internal void ArriveAt(Transform exteriorSpawn, ShipBoarding ship)
    {
        statusUntil = 0;
        spawn = exteriorSpawn;
        ClearCheckpoint();
        if (!actor.Alive) Respawn();
        boarded = ship;
        TakeControls(ship);
    }

    public void SetCheckpoint(Transform point)
    {
        if (checkpoint == point) return;
        checkpoint = point;
        BeaconReached?.Invoke(point);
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
        Retried?.Invoke();
    }

    public void ReturnToFoot(Vector3 position, Quaternion rotation)
    {
        if (shipWeapon != null) shipWeapon.Aim(null, 0);
        shipWeapon = null;
        Mode = TravelMode.Foot;
        CloseInventory();
        boarded = null;
        actor.SetOnFoot(true);
        Place(position, rotation);
        ModeChanged?.Invoke(Mode);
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
        SetCrosshairVisible(false);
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

    bool recoveryAvailable;
    internal void SetChapterNotice(string message, bool canRecover = false)
    {
        chapterNotice = message;
        recoveryAvailable = canRecover;
    }

    void LateUpdate()
    {
        hud?.Update(!InputBlocked && ScreenMode == InventoryScreen.Closed, chapterNotice, recoveryAvailable);
        if (Mode == TravelMode.Pilot)
        {
            SetCrosshairVisible(false);
            if (shipWeapon != null)
            {
                bool canAim = !EscapePod && actor.Alive && !actor.Healing && !InputBlocked &&
                    ScreenMode == InventoryScreen.Closed && ReadAimCursor(Mouse.current);
                shipWeapon.Aim(canAim ? aimCamera.ScreenPointToRay(reticlePosition) : null, Time.deltaTime);
                if (canAim && shipFireRequested) shipWeapon.TryFire(out _);
            }
            return;
        }

        bool canAttack = combatInput && CanExplore && !actor.Healing &&
            !InputBlocked && !panels.HasOpenWindow && ScreenMode == InventoryScreen.Closed && Time.timeScale > 0;
        bool aiming = canAttack && aimAction.IsPressed();
        SetCrosshairVisible(aiming);
        Collider aimedCollider = null;
        Vector3? aimPoint = aiming ? ResolveAim(reticlePosition, out aimedCollider) : null;
        if (CanExplore && !InputBlocked && ScreenMode == InventoryScreen.Closed)
            actor.Face(aimPoint.HasValue ? aimPoint.Value - transform.position : moveDirection, Time.deltaTime * 900);
        if (canAttack && !aiming && attackAction.WasPressedThisFrame()) weapon.Melee(transform.forward);

        aimLocomotion?.Apply(aiming && !actor.Gesturing && actor.Grounded, actor.Velocity, Time.deltaTime);
        weapon.AimPistol(aimPoint, Time.deltaTime);
        if (aimPoint is not Vector3 point) return;
        aimFeedback = weapon.AssessPistolAim(point, aimedCollider);
        if ((attackAction.IsPressed() || attackAction.WasPressedThisFrame()) && weapon.FirePistol(point))
            crosshair.Fire();
    }

    Vector3 ResolveAim(Vector2 cursor, out Collider aimedCollider)
    {
        Ray ray = aimCamera.ScreenPointToRay(cursor);
        if (weapon.Trace(ray.origin, ray.direction, 0, aimCamera.farClipPlane, out var hit))
        {
            aimedCollider = hit.collider;
            return hit.point;
        }

        aimedCollider = null;
        var fallback = new Plane(aimCamera.transform.forward, weapon.Origin);
        return fallback.Raycast(ray, out float distance) ? ray.GetPoint(distance) : weapon.Origin + ray.direction;
    }

    void SetCrosshairVisible(bool show)
    {
        if (show == reticleVisible) return;
        if (show) { savedCursorVisibility = Cursor.visible; Cursor.visible = false; }
        else
        {
            Cursor.visible = savedCursorVisibility;
            crosshair.Reset();
        }
        reticleVisible = show;
    }

    void ConfirmPistolImpact(bool stunned)
    {
        if (reticleVisible) crosshair.ConfirmImpact(stunned);
    }

    void OnGUI()
    {
        if (reticleVisible && Event.current.type == EventType.Repaint)
            crosshair.Draw(reticlePosition, aimFeedback);
    }

    void OnDisable()
    {
        CloseTrade();
        SetCrosshairVisible(false);
        if (shipWeapon != null) shipWeapon.Aim(null, 0);
        aimLocomotion?.Reset();
        weapon?.ResetPistolPose();
    }

    void OnDestroy()
    {
        if (actor != null) actor.Died -= CloseInventory;
        if (weapon != null) weapon.PistolImpactConfirmed -= ConfirmPistolImpact;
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
