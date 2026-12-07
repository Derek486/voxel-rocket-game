using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[DefaultExecutionOrder(-10)]
[RequireComponent(typeof(NaveController), typeof(ResourceInventory))]
public sealed partial class ShipSystems : MonoBehaviour, IShipDamageTarget
{
    [SerializeField] ShipUpgradeCatalog catalog;
    [SerializeField] ShipVisualAssembler visuals;
    [SerializeField] ShipCabin cabin;
    [SerializeField] AudioClip impactSound;
    [SerializeField] string shipId = "overborne";
    [SerializeField] bool autoSave = true;
    [SerializeField, Min(0)] float collisionThreshold = 4, collisionDamage = 3;
    readonly HashSet<string> unlocks = new();
    ShipSaveStore store;
    Func<ChapterProgress, bool> validateChapter;
    bool chapterActive;
    Backpack backpack;
    CrewSession crewSession;
    GroundActor crewActor;
    GroundWeapon crewWeapon;
    int crewHealth, weaponTier;
    bool applying, dirty, cargoOpen, ready;
    float savedFuel, saveAt;

    public ShipUpgradeCatalog Catalog => catalog;
    public ShipVisualAssembler Visuals => visuals;
    public ShipUpgradeState Levels { get; private set; } = new();
    public ShipStats Stats { get; private set; }
    public float Integrity { get; private set; }
    public float Integrity01 => Integrity / Mathf.Max(1, Stats.MaxIntegrity);
    public NaveController Flight { get; private set; }
    public ShipBoarding Boarding { get; private set; }
    public ResourceInventory Cargo { get; private set; }
    public ShipCabin Cabin => cabin;
    public CargoHatch Hatch { get; private set; }
    internal ChapterProgress Chapter { get; private set; }
    internal bool HasSave => store.Exists;
    public event Action Changed;

    void Awake()
    {
        Flight = GetComponent<NaveController>();
        Cargo = GetComponent<ResourceInventory>();
        Boarding = GetComponentInChildren<ShipBoarding>();
        var directory = Application.persistentDataPath;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (!autoSave) directory = Path.Combine(directory, "Playground");
#endif
        store = new ShipSaveStore(Path.Combine(directory, shipId + ".json"));
    }

    void Start()
    {
        var baseStats = catalog.Calculate(Levels);
        Apply(Levels, baseStats.MaxFuel, baseStats.MaxIntegrity, null, false);
        if (autoSave && store.Exists && !Load(out string reason)) Debug.LogWarning(reason, this);
        Cargo.Changed += MarkDirty;
        savedFuel = Flight.CombustibleActual;
        ready = true;
    }

    internal void BindBackpack(Backpack inventory)
    {
        backpack = inventory;
        backpack.Changed += MarkDirty;
    }

    internal void BindCrew(CrewSession crew)
    {
        crewSession = crew;
        crewActor = crew.Actor;
        crewWeapon = crew.Weapon;
        CaptureCombat();
        crewActor.HealthChanged += CaptureCombat;
        crewWeapon.TierChanged += CaptureCombat;
    }

    void CaptureCombat()
    {
        crewHealth = crewActor.Health;
        weaponTier = crewWeapon.Tier;
        MarkDirty();
    }

    void LateUpdate()
    {
        bool grounded = Flight.Estado is NaveController.NavigationState.Grounded or NaveController.NavigationState.Landing;
        visuals.Animate(Time.deltaTime, grounded, cargoOpen, Flight.Fuel01, Integrity01,
            Flight.EngineVisual, Flight.CorrectionVisual, Flight.Boost01, Flight.Estado == NaveController.NavigationState.Braking);
        if ((!autoSave && !chapterActive) || Time.unscaledTime < saveAt) return;
        saveAt = Time.unscaledTime + 8;
        SaveIfDirty();
    }

    void OnCollisionEnter(Collision collision)
    {
        if (collision.contactCount == 0) return;
        var contact = collision.GetContact(0);
        float speed = Mathf.Abs(Vector3.Dot(collision.relativeVelocity, contact.normal));
        if (speed > collisionThreshold)
            Damage((speed - collisionThreshold) * collisionDamage, contact.point, contact.normal);
    }

    public float Damage(float raw, Vector3 point, Vector3 normal)
    {
        if (!(raw > 0) || !float.IsFinite(raw) || Integrity <= 0) return 0;
        float dealt = Mathf.Min(Integrity, raw * (1 - Stats.DamageReduction));
        Integrity -= dealt;
        visuals.Impact(point, normal, impactSound);
        MarkDirty();
        Changed?.Invoke();
        return dealt;
    }

    public void ReceiveShipHit(float damage, Vector3 position, Vector3 normal) => Damage(damage, position, normal);

    public void SetCargoOpen(bool open) => cargoOpen = open;

    public bool Repair(ResourceDefinition kit)
    {
        if (!Boarding.Parked || kit == null || kit.integrityPerUnit <= 0 ||
            Integrity >= Stats.MaxIntegrity || !Cargo.Remove(kit, 1)) return false;
        Integrity = Mathf.Min(Stats.MaxIntegrity, Integrity + kit.integrityPerUnit);
        MarkDirty();
        Changed?.Invoke();
        return true;
    }

    // Unlock keys reserved for campaign progression; material-only definitions leave the key empty.
    public void SetUnlocked(string key) => unlocks.Add(key);
    public bool IsUnlocked(ShipUpgradeDefinition definition) => string.IsNullOrEmpty(definition.Unlock) || unlocks.Contains(definition.Unlock);

    public string ValidateUpgrade(ShipUpgradeDefinition next, CrewSession crew)
    {
        if (next == null) return "Nivel máximo";
        if (applying) return "Operación en curso";
        if (crew == null || !crew.IsInside(Boarding) || !Boarding.Parked || !Flight.VueloHabilitado || Integrity <= 0)
            return "La piloto debe estar dentro y la nave aterrizada, estable y operativa.";
        if (next != catalog.Find(next.Category, next.Tier) || next.Tier != Levels[next.Category] + 1 ||
            next.RequiredTier != Levels[next.Category]) return "El componente instalado no coincide con el requisito.";
        if (!IsUnlocked(next)) return $"Falta desbloqueo: {next.Unlock}";
        return TryPay(next.Costs, out _) ? null : "Materiales insuficientes en la bodega.";
    }

    bool TryPay(ShipUpgradeCost[] costs, out Dictionary<ResourceDefinition, int> contents)
    {
        contents = new Dictionary<ResourceDefinition, int>(Cargo.Items);
        foreach (var cost in costs)
        {
            if (cost.Resource == null || cost.Amount <= 0 || !contents.TryGetValue(cost.Resource, out int available) ||
                available < cost.Amount) return false;
            if (available == cost.Amount) contents.Remove(cost.Resource);
            else contents[cost.Resource] -= cost.Amount;
        }
        return true;
    }

    public bool TryUpgrade(ShipUpgradeDefinition next, CrewSession crew, out string message)
    {
        message = ValidateUpgrade(next, crew);
        if (message != null || !TryPay(next.Costs, out var remaining)) return false;
        return TryApply(Levels.With(next.Category, next.Tier), Flight.CombustibleActual, Integrity, remaining, true, out message);
    }

    public string ValidateWeaponUpgrade(CrewSession crew)
    {
        if (applying) return "Operación en curso";
        if (crew == null || crew != crewSession || !crew.IsInside(Boarding) || !Boarding.Parked)
            return "La piloto debe estar en el camarote de la nave aterrizada.";
        var next = crewWeapon.Balance.Weapon(crewWeapon.Tier + 1);
        if (next == null) return "Nivel máximo";
        return TryPay(next.Costs, out _) ? null : "Materiales insuficientes en el baúl.";
    }

    public bool TryUpgradeWeapon(CrewSession crew, out string message)
    {
        message = ValidateWeaponUpgrade(crew);
        if (message != null) return false;
        int tier = crewWeapon.Tier + 1;
        var next = crewWeapon.Balance.Weapon(tier);
        if (!TryPay(next.Costs, out var remaining)) return false;
        applying = true;
        try
        {
            try { store.Write(Snapshot(Levels, Flight.CombustibleActual, Integrity, remaining, nextWeaponTier: tier)); }
            catch (Exception error)
            {
                message = $"No se pudo guardar la mejora: {error.Message}";
                return false;
            }

            Cargo.ReplaceContents(remaining);
            crewWeapon.SetTier(tier);
            try { Cargo.NotifyChanged(); }
            catch (Exception error) { Debug.LogException(error, this); }
            dirty = false;
            savedFuel = Flight.CombustibleActual;
            message = $"Instalada · Pistola T{tier} · {next.Name}";
            return true;
        }
        finally { applying = false; }
    }

    public bool TryUpgradeBackpack(CrewSession crew, out string message)
    {
        if (applying || backpack == null || crew == null || crew.DebugInputBlocked || crew.Inventory != backpack ||
            crew.OpenHatch != Hatch || !crew.CanAccess(Hatch))
        {
            message = "Acércate al baúl de la nave aterrizada.";
            return false;
        }
        int tier = backpack.Tier + 1;
        var upgrade = backpack.Catalog.Get(tier);
        if (upgrade == null) { message = "Nivel máximo"; return false; }
        if (upgrade.Columns < backpack.Layout.Columns || upgrade.Rows < backpack.Layout.Rows)
        {
            message = "La mejora no conserva las dimensiones de la mochila.";
            return false;
        }
        if (!TryPay(upgrade.Costs, out var remaining))
        {
            message = "Materiales insuficientes en el baúl.";
            return false;
        }
        applying = true;
        try
        {
            store.Write(Snapshot(Levels, Flight.CombustibleActual, Integrity, remaining, tier));
        }
        catch (Exception error)
        {
            message = $"No se pudo guardar la mejora: {error.Message}";
            return false;
        }
        finally { applying = false; }

        backpack.SetTier(tier);
        Cargo.ReplaceContents(remaining);
        try { Cargo.NotifyChanged(); backpack.NotifyChanged(); }
        catch (Exception error) { Debug.LogException(error, this); }
        dirty = false;
        savedFuel = Flight.CombustibleActual;
        message = $"Instalada · {upgrade.Name}";
        return true;
    }

    bool TryApply(ShipUpgradeState state, float fuel, float integrity, Dictionary<ResourceDefinition, int> contents,
        bool persist, out string message)
    {
        applying = true;
        try
        {
            Apply(state, fuel, integrity, contents, persist);
            message = "Configuración aplicada";
            return true;
        }
        catch (Exception error)
        {
            message = $"No se pudo aplicar la configuración: {error.Message}";
            return false;
        }
        finally { applying = false; }
    }

    void Apply(ShipUpgradeState state, float fuel, float integrity, Dictionary<ResourceDefinition, int> contents, bool persist,
        Backpack loaded = null, TradeSaveData loadedTrade = null)
    {
        var stats = catalog.Calculate(state);
        fuel = Mathf.Clamp(fuel, 0, stats.MaxFuel);
        integrity = Mathf.Clamp(integrity, 0, stats.MaxIntegrity);
        var staged = new List<ShipVisualAssembler.Installed>();
        var hatch = Hatch;
        try
        {
            foreach (var category in ShipUpgradeCatalog.Categories)
            {
                var definition = catalog.Find(category, state[category]);
                if (visuals.ActiveName(category) == definition.Id) continue;
                var part = visuals.Stage(definition, cabin != null ? cabin.Socket(category) : null, true);
                staged.Add(part);
                if (category == ShipUpgradeCategory.Cargo)
                    hatch = CargoHatch.Attach(this, part.Exterior.CargoDoor);
            }
            if (persist)
            {
                ValidateFit(staged);
                store.Write(Snapshot(state, fuel, integrity, contents));
            }
        }
        catch
        {
            foreach (var part in staged) ShipVisualAssembler.Release(part);
            throw;
        }
        foreach (var part in staged) visuals.Install(part);
        Hatch = hatch;
        Levels = state;
        Stats = stats;
        Integrity = integrity;
        Flight.ApplyShipStats(stats, fuel, staged.Count != 0);
        Cargo.SetCapacity(stats.CargoCapacity);
        if (contents != null) Cargo.ReplaceContents(contents);
        if (loaded != null) backpack.Replace(loaded);
        if (loadedTrade != null) trade = loadedTrade;
        // Notify only after physics, visuals and inventory agree. Subscriber errors cannot roll back a committed transaction.
        try
        {
            if (loaded != null) backpack.NotifyRestored();
            Cargo.NotifyChanged();
            Changed?.Invoke();
        }
        catch (Exception error) { Debug.LogException(error, this); }
        if (persist) { dirty = false; savedFuel = fuel; }
    }

    void ValidateFit(List<ShipVisualAssembler.Installed> staged)
    {
        foreach (var part in staged)
        {
            if (part.Collision == null) continue;
            foreach (var box in part.Collision.GetComponents<BoxCollider>())
            {
                var volume = box.transform;
                var extents = Vector3.Scale(box.size * .5f, volume.lossyScale) - Vector3.one * .025f;
                foreach (var obstruction in Physics.OverlapBox(volume.TransformPoint(box.center), extents, volume.rotation,
                             ~0, QueryTriggerInteraction.Ignore))
                    if (obstruction.attachedRigidbody != Flight.Body)
                        throw new InvalidOperationException($"Espacio insuficiente para {part.Definition.Name}: {obstruction.name}.");
            }
        }
    }

    ShipSaveData Snapshot(ShipUpgradeState state, float fuel, float integrity, IReadOnlyDictionary<ResourceDefinition, int> contents,
        int? backpackTier = null, int? nextWeaponTier = null)
    {
        var data = new ShipSaveData
        {
            Version = Chapter == null ? 3 : 4, Chapter = Chapter, Trade = trade,
            ShipId = shipId, Levels = state, Fuel = fuel, Integrity = integrity,
            Backpack = backpack?.Snapshot(backpackTier ?? backpack.Tier),
            CrewCombat = weaponTier > 0 ? new CrewCombatSaveData { WeaponTier = nextWeaponTier ?? weaponTier, Health = crewHealth } : null
        };
        foreach (var stack in contents)
        {
            if (string.IsNullOrEmpty(stack.Key.id)) throw new InvalidDataException($"Recurso sin identificador: {stack.Key.name}");
            data.Cargo.Add(new ShipSaveData.Stack { Resource = stack.Key.id, Amount = stack.Value });
        }
        return data;
    }

    public bool Save(out string message) => SaveAtFuel(Flight.CombustibleActual, out message);

    internal bool SaveAtFuel(float fuel, out string message)
    {
        try
        {
            store.Write(Snapshot(Levels, fuel, Integrity, Cargo.Items));
            Flight.SetFuel(fuel);
            dirty = false;
            savedFuel = Flight.CombustibleActual;
            message = "Nave guardada";
            return true;
        }
        catch (Exception error)
        {
            message = $"No se pudo guardar: {error.Message}";
            return false;
        }
    }

    public bool Load(out string message)
    {
        if (applying || !store.Exists) { message = "No hay un guardado disponible"; return false; }
        try
        {
            var data = store.Read();
            if (data == null || data.Version is not (1 or 2 or 3 or 4) || data.ShipId != shipId || data.Levels == null ||
                !data.Levels.Valid || !float.IsFinite(data.Fuel) || !float.IsFinite(data.Integrity) || data.Cargo == null)
                throw new InvalidDataException("Guardado incompatible.");
            if (validateChapter == null ? data.Version == 4 : data.Version != 4 || !validateChapter(data.Chapter))
                throw new InvalidDataException("Progreso del capítulo incompatible.");
            var contents = new Dictionary<ResourceDefinition, int>();
            foreach (var stack in data.Cargo)
            {
                if (ResourceDefinition.IsRetiredWeaponId(stack.Resource)) continue;
                var resource = Array.Find(catalog.Resources, item => item.id == stack.Resource);
                if (resource == null || stack.Amount <= 0 || !contents.TryAdd(resource, stack.Amount))
                    throw new InvalidDataException($"Pila desconocida o inválida: {stack.Resource}");
            }
            var loaded = backpack?.Read(data.Version == 1 ? null : data.Backpack, catalog.Resources);
            var combat = data.Version >= 3 ? data.CrewCombat : null;
            var loadedTrade = TradeSaveData.Read(data.Trade);
            if (combat != null && (combat.WeaponTier is < 1 or > CombatBalance.MaxWeaponTier || combat.Health < 0 ||
                (crewWeapon != null && crewWeapon.Balance.Weapon(combat.WeaponTier) == null)))
                throw new InvalidDataException("Estadísticas de combate guardadas inválidas.");
            applying = true;
            try
            {
                crewSession?.CloseTrade();
                Apply(data.Levels, data.Fuel, data.Integrity, contents, false, loaded, loadedTrade);
                if (crewActor != null && crewWeapon != null)
                {
                    crewWeapon.SetTier(combat?.WeaponTier ?? 1);
                    crewWeapon.ResetWeapon();
                    crewActor.LoadHealth(combat?.Health ?? crewActor.MaxHealth);
                    if (!crewActor.Alive) crewSession.CloseInventory();
                }
            }
            finally { applying = false; }
            Chapter = data.Version == 4 ? data.Chapter : null;
            dirty = false;
            savedFuel = Flight.CombustibleActual;
            message = "Nave reconstruida desde el guardado";
            return true;
        }
        catch (Exception error)
        {
            message = $"No se pudo cargar: {error.Message}";
            return false;
        }
    }

    void MarkDirty() => dirty = true;

    internal void BindChapter(Func<ChapterProgress, bool> validate)
    {
        validateChapter = validate;
        store = new ShipSaveStore(Path.Combine(Application.persistentDataPath, "chapter-one.json"));
    }

    internal void SetChapter(ChapterProgress progress)
    {
        Chapter = progress;
        MarkDirty();
    }

    internal void SetChapterAutosave(bool active) => chapterActive = active;

    internal void SetChapterStartingHull(float integrity) => Integrity = Mathf.Clamp(integrity, 0, Stats.MaxIntegrity);

    internal void RecoverForChapter(float fuel, float integrity)
    {
        Flight.RestaurarCombustible(Mathf.Max(0, fuel - Flight.CombustibleActual));
        Integrity = Mathf.Clamp(Mathf.Max(Integrity, integrity), 0, Stats.MaxIntegrity);
        MarkDirty();
        Changed?.Invoke();
    }

    void SaveIfDirty()
    {
        if ((dirty || !Mathf.Approximately(savedFuel, Flight.CombustibleActual)) && !Save(out string error))
            Debug.LogWarning(error, this);
    }

    void OnApplicationPause(bool paused) { if (paused && (autoSave || chapterActive) && ready) SaveIfDirty(); }
    void OnApplicationQuit() { if ((autoSave || chapterActive) && ready) SaveIfDirty(); }
    void OnDisable() { if (autoSave && ready && Flight != null && Cargo != null) SaveIfDirty(); }
    void OnDestroy()
    {
        if (Cargo != null) Cargo.Changed -= MarkDirty;
        if (backpack != null) backpack.Changed -= MarkDirty;
        if (crewActor != null) crewActor.HealthChanged -= CaptureCombat;
        if (crewWeapon != null) crewWeapon.TierChanged -= CaptureCombat;
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public bool DebugConfigure(ShipUpgradeState state, out string message)
    {
        if (!state.Valid || applying || !Boarding.Parked) { message = "Aterriza para cambiar módulos"; return false; }
        return TryApply(state, Flight.CombustibleActual, Integrity, null, false, out message);
    }

    public void DebugRestore()
    {
        Integrity = Stats.MaxIntegrity;
        Flight.RestaurarCombustible(Stats.MaxFuel);
        Changed?.Invoke();
    }
#endif
}
