using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[DefaultExecutionOrder(-10)]
[RequireComponent(typeof(NaveController), typeof(ResourceInventory))]
public sealed partial class ShipSystems : MonoBehaviour, IShipDamageTarget
{
    string MissingUpgradeMaterials => Campaign ? "Materiales insuficientes en el baúl." : "Materiales insuficientes en la mochila.";

    [SerializeField] ShipUpgradeCatalog catalog;
    [SerializeField] ShipVisualAssembler visuals;
    [SerializeField] AudioClip impactSound;
    [SerializeField] string shipId = "overborne";
    [SerializeField] bool autoSave = true;
    [SerializeField, Min(0)] float collisionThreshold = 4, collisionDamage = 3;
    [SerializeField, Min(1)] float maxShield = 25;
    [SerializeField, Min(0)] float shieldDelay = 6, shieldRecovery = 5;
    readonly HashSet<string> unlocks = new();
    ShipSaveStore store;
    Func<ChapterProgress, bool> validateChapter;
    Func<ChapterProgress, ChapterProgress> migrateChapter;
    bool chapterActive;
    Backpack backpack;
    CrewSession crewSession;
    GroundActor crewActor;
    GroundWeapon crewWeapon;
    int crewHealth, weaponTier;
    bool applying, dirty, cargoOpen, ready;
    float savedFuel, saveAt, shieldReadyAt;

    public ShipUpgradeCatalog Catalog => catalog;
    public ShipVisualAssembler Visuals => visuals;
    public ShipUpgradeState Levels { get; private set; } = new();
    public ShipStats Stats { get; private set; }
    public float Integrity { get; private set; }
    public float Integrity01 => Integrity / Mathf.Max(1, Stats.MaxIntegrity);
    public float Shield { get; private set; }
    public float Shield01 => Shield / maxShield;
    public NaveController Flight { get; private set; }
    public ShipBoarding Boarding { get; private set; }
    public ResourceInventory Cargo { get; private set; }
    public CargoHatch Hatch { get; private set; }
    internal ChapterProgress Chapter { get; private set; }
    internal bool Campaign => validateChapter != null;
    internal bool HasSave { get; private set; }
    internal bool HasFile => store.Exists;
    public event Action Changed;

    void Awake()
    {
        Flight = GetComponent<NaveController>();
        Cargo = GetComponent<ResourceInventory>();
        Boarding = GetComponentInChildren<ShipBoarding>();
        Shield = maxShield;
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
        crewActor.SetSurvivalTier(1, crewWeapon.Balance.Survival(1));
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
        if (Integrity > 0 && Shield < maxShield && Time.time >= shieldReadyAt && Time.deltaTime > 0)
        {
            Shield = Mathf.MoveTowards(Shield, maxShield, shieldRecovery * Time.deltaTime);
            if (chapterActive) MarkDirty();
        }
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
        float absorbed = Mathf.Min(Shield, raw);
        Shield -= absorbed;
        shieldReadyAt = Time.time + shieldDelay;
        float dealt = Mathf.Min(Integrity, (raw - absorbed) * (1 - Stats.DamageReduction));
        Integrity -= dealt;
        visuals.Impact(point, normal, impactSound);
        MarkDirty();
        Changed?.Invoke();
        return dealt;
    }

    public void ReceiveShipHit(float damage, Vector3 position, Vector3 normal) => Damage(damage, position, normal);

    public void SetCargoOpen(bool open) => cargoOpen = open;

    internal bool TryUseSupply(CrewSession crew, bool repair, out string message, ResourceDefinition fromHatch = null)
    {
        message = "Suministros no disponibles.";
        if (Campaign) { message = "Usa los servicios del puerto con la nave aterrizada."; return false; }
        if (applying || crew == null || crew.InputBlocked) return false;
        bool allowed = fromHatch == null
            ? crew.CurrentShip == Boarding && crew.Mode == CrewSession.TravelMode.Pilot && crew.Actor.Alive &&
              crew.ScreenMode == CrewSession.InventoryScreen.Closed
            : crew.OpenHatch == Hatch && crew.CanAccess(Hatch);
        if (!allowed) return false;

        float fuel = Flight.CombustibleActual, hull = Integrity;
        if (repair ? hull >= Stats.MaxIntegrity : fuel >= Stats.MaxFuel)
        {
            message = repair ? "Integridad al máximo." : "Tanque lleno.";
            return false;
        }
        float Power(ResourceDefinition item) => repair ? item.integrityPerUnit : item.combustiblePorUnidad;
        var supply = fromHatch ?? Array.Find(catalog.Resources, item => Power(item) > 0 && Cargo.Count(item) > 0);
        bool useCargo = supply != null;
        supply ??= Array.Find(catalog.Resources, item => Power(item) > 0 && crew.Inventory.Count(item) > 0);
        if (supply == null || Power(supply) <= 0 || (useCargo && Cargo.Count(supply) <= 0))
        {
            message = repair ? "Sin kits de reparación." : "Sin cápsulas de combustible.";
            return false;
        }

        Dictionary<ResourceDefinition, int> remaining = null;
        Backpack stagedBag = null;
        if (useCargo)
        {
            remaining = new Dictionary<ResourceDefinition, int>(Cargo.Items);
            if (--remaining[supply] == 0) remaining.Remove(supply);
        }
        else
        {
            stagedBag = crew.Inventory.StageTrade(supply, 1, true);
            if (stagedBag == null) return false;
        }
        if (repair) hull = Mathf.Min(Stats.MaxIntegrity, hull + Power(supply));
        else fuel = Mathf.Min(Stats.MaxFuel, fuel + Power(supply));
        if (!CommitTrade(trade, stagedBag, fuel, hull, true, out message, remaining)) return false;
        message = repair ? $"Integridad · {hull:0.#}/{Stats.MaxIntegrity:0.#}"
            : $"Combustible · {fuel:0.#}/{Stats.MaxFuel:0.#}";
        return true;
    }

    // Unlock keys reserved for campaign progression; material-only definitions leave the key empty.
    public void SetUnlocked(string key) => unlocks.Add(key);
    public bool IsUnlocked(ShipUpgradeDefinition definition) => string.IsNullOrEmpty(definition.Unlock) || unlocks.Contains(definition.Unlock);

    string ValidateUpgradeStation(CrewSession crew, Merchant merchant)
    {
        if (applying) return "Operación en curso.";
        if (crew == null || crew != crewSession || merchant == null || !merchant.HasEngineering || !crew.IsTradingWith(merchant))
            return "Instalación de ingeniería no disponible.";
        return merchant.CanService(this) ? null : "Aterriza en el atraque de esta instalación.";
    }

    public string ValidateUpgrade(ShipUpgradeDefinition next, CrewSession crew, Merchant merchant)
    {
        if (next == null) return "Nivel máximo";
        string reason = ValidateUpgradeStation(crew, merchant);
        if (reason != null) return reason;
        if (!Flight.VueloHabilitado || Integrity <= 0) return "La nave debe estar operativa.";
        if (next != catalog.Find(next.Category, next.Tier) || next.Tier != Levels[next.Category] + 1 ||
            next.RequiredTier != Levels[next.Category]) return "El componente instalado no coincide con el requisito.";
        if (!IsUnlocked(next)) return $"Falta desbloqueo: {next.Unlock}";
        return ValidateMaterials(next.Costs);
    }

    bool StageMaterials(ShipUpgradeCost[] costs, out Backpack bag, out Dictionary<ResourceDefinition, int> cargo)
    {
        cargo = null;
        bag = backpack.StagePayment(Campaign ? Array.Empty<ShipUpgradeCost>() : costs);
        if (!Campaign) return bag != null;
        cargo = new(Cargo.Items);
        foreach (var cost in costs)
        {
            if (cost.Amount <= 0 || !cargo.TryGetValue(cost.Resource, out int count) || count < cost.Amount) return false;
            if (count == cost.Amount) cargo.Remove(cost.Resource);
            else cargo[cost.Resource] = count - cost.Amount;
        }
        return true;
    }

    string ValidateMaterials(ShipUpgradeCost[] costs) => StageMaterials(costs, out _, out _) ? null : MissingUpgradeMaterials;

    public bool TryUpgrade(ShipUpgradeDefinition next, CrewSession crew, Merchant merchant, out string message)
    {
        message = ValidateUpgrade(next, crew, merchant);
        if (message != null) return false;
        if (!StageMaterials(next.Costs, out var stagedBag, out var cargo)) { message = MissingUpgradeMaterials; return false; }
        return TryApply(Levels.With(next.Category, next.Tier), Flight.CombustibleActual, Integrity, true,
            out message, stagedBag, cargo);
    }

    public string ValidateWeaponUpgrade(CrewSession crew, Merchant merchant)
    {
        string reason = ValidateUpgradeStation(crew, merchant);
        if (reason != null) return reason;
        var next = crewWeapon.Balance.Weapon(crewWeapon.Tier + 1);
        if (next == null) return "Nivel máximo";
        return ValidateMaterials(next.Costs);
    }

    public bool TryUpgradeWeapon(CrewSession crew, Merchant merchant, out string message)
    {
        message = ValidateWeaponUpgrade(crew, merchant);
        if (message != null) return false;
        int tier = crewWeapon.Tier + 1;
        var next = crewWeapon.Balance.Weapon(tier);
        return CommitCrewUpgrade(next.Costs, out message, () => crewWeapon.SetTier(tier), weaponTier: tier);
    }

    public string ValidateBackpackUpgrade(CrewSession crew, Merchant merchant)
    {
        string reason = ValidateUpgradeStation(crew, merchant);
        if (reason != null) return reason;
        var upgrade = backpack.Catalog.Get(backpack.Tier + 1);
        if (upgrade == null) return "Nivel máximo";
        if (upgrade.Columns < backpack.Layout.Columns || upgrade.Rows < backpack.Layout.Rows)
            return "La mejora no conserva las dimensiones de la mochila.";
        return ValidateMaterials(upgrade.Costs);
    }

    public bool TryUpgradeBackpack(CrewSession crew, Merchant merchant, out string message)
    {
        message = ValidateBackpackUpgrade(crew, merchant);
        if (message != null) return false;
        int tier = backpack.Tier + 1;
        var upgrade = backpack.Catalog.Get(tier);
        return CommitCrewUpgrade(upgrade.Costs, out message, backpackTier: tier);
    }

    internal string ValidateSurvivalUpgrade(CrewSession crew, Merchant merchant)
    {
        string reason = ValidateUpgradeStation(crew, merchant);
        if (reason != null) return reason;
        var next = crewWeapon.Balance.Survival(crewActor.SurvivalTier + 1);
        return next == null ? "Nivel máximo" : ValidateMaterials(next.Costs);
    }

    internal bool TryUpgradeSurvival(CrewSession crew, Merchant merchant, out string message)
    {
        message = ValidateSurvivalUpgrade(crew, merchant);
        if (message != null) return false;
        int tier = crewActor.SurvivalTier + 1;
        var next = crewWeapon.Balance.Survival(tier);
        return CommitCrewUpgrade(next.Costs, out message, () => crewActor.SetSurvivalTier(tier, next), survivalTier: tier);
    }

    bool CommitCrewUpgrade(ShipUpgradeCost[] costs, out string message, Action install = null,
        int? backpackTier = null, int? weaponTier = null, int? survivalTier = null)
    {
        if (!StageMaterials(costs, out var stagedBag, out var cargo)) { message = MissingUpgradeMaterials; return false; }
        if (backpackTier.HasValue) stagedBag.SetTier(backpackTier.Value);
        applying = true;
        try
        {
            try { store.Write(Snapshot(Levels, Flight.CombustibleActual, Integrity, cargo ?? Cargo.Items, stagedBag, weaponTier, survivalTier)); }
            catch (Exception error)
            {
                message = $"No se pudo guardar la mejora: {error.Message}";
                return false;
            }
            backpack.Replace(stagedBag);
            if (cargo != null) Cargo.ReplaceContents(cargo);
            try { install?.Invoke(); }
            catch (Exception error) { Debug.LogException(error, this); }
            try { backpack.NotifyChanged(); if (cargo != null) Cargo.NotifyChanged(); }
            catch (Exception error) { Debug.LogException(error, this); }
            dirty = false;
            savedFuel = Flight.CombustibleActual;
            message = "Mejora instalada";
            return true;
        }
        finally { applying = false; }
    }

    bool TryApply(ShipUpgradeState state, float fuel, float integrity, bool persist, out string message,
        Backpack stagedBag = null, Dictionary<ResourceDefinition, int> cargo = null)
    {
        applying = true;
        try
        {
            Apply(state, fuel, integrity, cargo, persist, stagedBag);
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
        Backpack updatedBackpack = null, TradeSaveData loadedTrade = null)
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
                var part = visuals.Stage(definition, true);
                staged.Add(part);
                if (category == ShipUpgradeCategory.Cargo)
                    hatch = CargoHatch.Attach(this, part.Exterior.CargoDoor);
            }
            if (persist)
            {
                ValidateFit(staged);
                store.Write(Snapshot(state, fuel, integrity, contents ?? Cargo.Items, updatedBackpack));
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
        if (Campaign)
        {
            maxShield = stats.ShieldCapacity;
            shieldRecovery = stats.ShieldRecovery;
            shieldDelay = stats.ShieldDelay;
            Shield = !ready ? maxShield : Mathf.Min(Shield, maxShield);
        }
        Integrity = integrity;
        Flight.ApplyShipStats(stats, fuel, staged.Count != 0);
        Cargo.SetCapacity(stats.CargoCapacity);
        if (contents != null) Cargo.ReplaceContents(contents);
        if (updatedBackpack != null) backpack.Replace(updatedBackpack);
        if (loadedTrade != null) trade = loadedTrade;
        // Notify only after physics, visuals and inventory agree. Subscriber errors cannot roll back a committed transaction.
        try
        {
            if (updatedBackpack != null)
            {
                if (persist) backpack.NotifyChanged();
                else backpack.NotifyRestored();
            }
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
        Backpack stagedBag = null, int? nextWeaponTier = null, int? survivalTier = null)
    {
        var savedBackpack = stagedBag ?? backpack;
        var data = new ShipSaveData
        {
            Version = Chapter == null ? 3 : 6, Chapter = Chapter, Trade = trade,
            Shield = Shield, ShieldWait = Mathf.Max(0, shieldReadyAt - Time.time),
            ShipId = shipId, Levels = state, Fuel = fuel, Integrity = integrity,
            Backpack = savedBackpack?.Snapshot(savedBackpack.Tier),
            CrewCombat = weaponTier > 0 ? new CrewCombatSaveData
            {
                WeaponTier = nextWeaponTier ?? weaponTier, Health = crewHealth, SurvivalTier = survivalTier ?? crewActor.SurvivalTier
            } : null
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
            HasSave = true;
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

    internal string InspectCampaignSave()
    {
        if (!store.Exists)
            return File.Exists(Path.Combine(Application.persistentDataPath, "chapter-one.json"))
                ? "Capítulo I (v4) conservado aparte. Inicia la nueva campaña desde la Tierra." : null;
        try
        {
            store.ReadValid(PrepareLoad, out bool recovered);
            HasSave = true;
            return recovered ? "Partida dañada. Continuar recuperará la última copia válida." : null;
        }
        catch (Exception error)
        {
            HasSave = false;
            return $"Guardado no disponible: {error.Message}";
        }
    }

    public bool Load(out string message)
    {
        if (applying || !store.Exists) { message = "No hay un guardado disponible"; return false; }
        try
        {
            Action apply = Campaign ? store.ReadValid(PrepareLoad, out _) : PrepareLoad(store.Read());
            apply();
            message = "Nave reconstruida desde el guardado";
            return true;
        }
        catch (Exception error)
        {
            message = $"No se pudo cargar: {error.Message}";
            return false;
        }
    }

    Action PrepareLoad(ShipSaveData data)
    {
        if (data == null || data.Version is not (1 or 2 or 3 or 5 or 6) || data.ShipId != shipId || data.Levels == null ||
            !data.Levels.Valid || !float.IsFinite(data.Fuel) || !float.IsFinite(data.Integrity) || data.Cargo == null)
            throw new InvalidDataException("Guardado incompatible.");
        if (Campaign && data.Version == 5) data.Chapter = migrateChapter?.Invoke(data.Chapter);
        if (Campaign != (data.Version >= 5) || Campaign && (!validateChapter(data.Chapter) ||
            data.CrewCombat == null || data.Backpack?.Pickups == null || data.Trade == null ||
            !float.IsFinite(data.Shield) || !float.IsFinite(data.ShieldWait) || data.ShieldWait < 0 ||
            data.Shield < 0 || data.Fuel < 0 || data.Integrity < 0))
            throw new InvalidDataException("Progreso del capítulo incompatible.");
        var contents = new Dictionary<ResourceDefinition, int>();
        foreach (var stack in data.Cargo)
        {
            if (ResourceDefinition.IsRetiredId(stack.Resource)) continue;
            var resource = Array.Find(catalog.Resources, item => item.id == stack.Resource);
            if (resource == null || stack.Amount <= 0 || !contents.TryAdd(resource, stack.Amount))
                throw new InvalidDataException($"Pila desconocida o inválida: {stack.Resource}");
        }
        var loaded = backpack?.Read(data.Version == 1 ? null : data.Backpack, catalog.Resources);
        var combat = data.Version >= 3 ? data.CrewCombat : null;
        var loadedTrade = TradeSaveData.Read(data.Trade);
        // Older saves had no survival level; their combat stats were the base values.
        int survivalTier = combat is { SurvivalTier: not 0 } ? combat.SurvivalTier : 1;
        var survival = crewWeapon?.Balance.Survival(survivalTier);
        if (combat != null && (combat.WeaponTier is < 1 or > CombatBalance.MaxWeaponTier || combat.Health < 0 ||
            survivalTier < 1 || (crewWeapon != null &&
            (crewWeapon.Balance.Weapon(combat.WeaponTier) == null || survivalTier > 1 && survival == null))))
            throw new InvalidDataException("Estadísticas de combate guardadas inválidas.");
        if (Campaign)
        {
            var stats = catalog.Calculate(data.Levels);
            long slots = 0;
            foreach (var pair in contents) slots += (pair.Value + (long)pair.Key.StackLimit - 1) / pair.Key.StackLimit;
            if (slots > stats.CargoCapacity || data.Shield > stats.ShieldCapacity || data.Fuel > stats.MaxFuel ||
                data.Integrity > stats.MaxIntegrity || data.ShieldWait > 6)
                throw new InvalidDataException("Reservas de la nave fuera de límites.");
        }
        return () =>
        {
            applying = true;
            try
            {
                crewSession?.CloseTrade();
                Apply(data.Levels, data.Fuel, data.Integrity, contents, false, loaded, loadedTrade);
                if (Campaign)
                {
                    Shield = data.Shield;
                    shieldReadyAt = Time.time + data.ShieldWait;
                }
                if (crewActor != null && crewWeapon != null)
                {
                    crewWeapon.SetTier(combat?.WeaponTier ?? 1);
                    crewWeapon.ResetWeapon();
                    crewActor.SetSurvivalTier(survivalTier, survival);
                    crewActor.LoadHealth(combat?.Health ?? crewActor.MaxHealth);
                    if (!crewActor.Alive) crewSession.CloseInventory();
                }
            }
            finally { applying = false; }
            Chapter = Campaign ? data.Chapter : null;
            dirty = false;
            savedFuel = Flight.CombustibleActual;
        };
    }

    void MarkDirty() => dirty = true;

    internal void BindChapter(Func<ChapterProgress, bool> validate, string testPath,
        Func<ChapterProgress, ChapterProgress> migrate)
    {
        validateChapter = validate;
        migrateChapter = migrate;
        store = new ShipSaveStore(testPath ?? Path.Combine(Application.persistentDataPath, "overborne-campaign.json"));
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
        return TryApply(state, Flight.CombustibleActual, Integrity, false, out message);
    }

    public void DebugRestore()
    {
        Integrity = Stats.MaxIntegrity;
        Shield = maxShield;
        Flight.RestaurarCombustible(Stats.MaxFuel);
        Changed?.Invoke();
    }
#endif
}
