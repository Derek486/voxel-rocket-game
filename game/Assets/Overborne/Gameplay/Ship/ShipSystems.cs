using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[DefaultExecutionOrder(-10)]
[RequireComponent(typeof(NaveController), typeof(ResourceInventory))]
public sealed class ShipSystems : MonoBehaviour, IShipDamageTarget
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

    void LateUpdate()
    {
        bool grounded = Flight.Estado is NaveController.NavigationState.Grounded or NaveController.NavigationState.Landing;
        visuals.Animate(Time.deltaTime, grounded, cargoOpen, Flight.Fuel01, Integrity01,
            Flight.EngineVisual, Flight.CorrectionVisual, Flight.Boost01, Flight.Estado == NaveController.NavigationState.Braking);
        if (!autoSave || Time.unscaledTime < saveAt) return;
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
        return TryPay(next, out _) ? null : "Materiales insuficientes en la bodega.";
    }

    bool TryPay(ShipUpgradeDefinition next, out Dictionary<ResourceDefinition, int> contents)
    {
        contents = new Dictionary<ResourceDefinition, int>(Cargo.Items);
        foreach (var cost in next.Costs)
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
        if (message != null || !TryPay(next, out var remaining)) return false;
        return TryApply(Levels.With(next.Category, next.Tier), Flight.CombustibleActual, Integrity, remaining, true, out message);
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

    void Apply(ShipUpgradeState state, float fuel, float integrity, Dictionary<ResourceDefinition, int> contents, bool persist)
    {
        var stats = catalog.Calculate(state);
        fuel = Mathf.Clamp(fuel, 0, stats.MaxFuel);
        integrity = Mathf.Clamp(integrity, 0, stats.MaxIntegrity);
        var staged = new List<ShipVisualAssembler.Installed>();
        try
        {
            foreach (var category in ShipUpgradeCatalog.Categories)
            {
                var definition = catalog.Find(category, state[category]);
                if (visuals.ActiveName(category) != definition.Id)
                    staged.Add(visuals.Stage(definition, cabin != null ? cabin.Socket(category) : null, true));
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
        Levels = state;
        Stats = stats;
        Integrity = integrity;
        Flight.ApplyShipStats(stats, fuel, staged.Count != 0);
        Cargo.SetCapacity(stats.CargoCapacity);
        if (contents != null) Cargo.ReplaceContents(contents);
        // Notify only after physics, visuals and inventory agree. Subscriber errors cannot roll back a committed transaction.
        try { Cargo.NotifyChanged(); Changed?.Invoke(); }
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

    ShipSaveData Snapshot(ShipUpgradeState state, float fuel, float integrity, IReadOnlyDictionary<ResourceDefinition, int> contents)
    {
        var data = new ShipSaveData { ShipId = shipId, Levels = state, Fuel = fuel, Integrity = integrity };
        foreach (var stack in contents)
        {
            if (string.IsNullOrEmpty(stack.Key.id)) throw new InvalidDataException($"Recurso sin identificador: {stack.Key.name}");
            data.Cargo.Add(new ShipSaveData.Stack { Resource = stack.Key.id, Amount = stack.Value });
        }
        return data;
    }

    public bool Save(out string message)
    {
        try
        {
            store.Write(Snapshot(Levels, Flight.CombustibleActual, Integrity, Cargo.Items));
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
            if (data == null || data.Version != 1 || data.ShipId != shipId || data.Levels == null ||
                !data.Levels.Valid || !float.IsFinite(data.Fuel) || !float.IsFinite(data.Integrity) || data.Cargo == null)
                throw new InvalidDataException("Guardado incompatible.");
            var contents = new Dictionary<ResourceDefinition, int>();
            foreach (var stack in data.Cargo)
            {
                var resource = Array.Find(catalog.Resources, item => item.id == stack.Resource);
                if (resource == null || stack.Amount <= 0 || !contents.TryAdd(resource, stack.Amount))
                    throw new InvalidDataException($"Pila desconocida o inválida: {stack.Resource}");
            }
            if (!TryApply(data.Levels, data.Fuel, data.Integrity, contents, false, out message)) return false;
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

    void SaveIfDirty()
    {
        if ((dirty || !Mathf.Approximately(savedFuel, Flight.CombustibleActual)) && !Save(out string error))
            Debug.LogWarning(error, this);
    }

    void OnApplicationPause(bool paused) { if (paused && autoSave && ready) SaveIfDirty(); }
    void OnApplicationQuit() { if (autoSave && ready) SaveIfDirty(); }
    void OnDestroy() { if (Cargo != null) Cargo.Changed -= MarkDirty; }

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
