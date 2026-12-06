using UnityEngine;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using static GameplayPanels;
#endif

[DefaultExecutionOrder(-20)]
public sealed class PlaygroundDebug : MonoBehaviour
{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    [SerializeField] CrewSession crew;
    [SerializeField] ShipBoarding boarding;
    [SerializeField] Camera view;
    [SerializeField] RocketRoute flightRoute;
    [SerializeField] PlaygroundStation[] stations;
    [SerializeField] ResourceDefinition[] resources;
    [SerializeField] PlaygroundStation hangar, cabin, shipStation;
    bool open, showColliders, showHitboxes, showFlightVectors, ai = true;
    int resourceIndex;
    float frameTime;
    VisualElement panel, tools, enemyTools;
    Label title, summary, vectors, navigation, location, resourceLabel;
    Label shipReadout;
    PlaygroundShipTarget target;
    ShipSystems systems;
    ShipUpgradeCategory shipCategory;
    Vector3 lastShipVelocity;
    float measuredAcceleration;
    PlaygroundStation shownStation;

    void Start()
    {
        systems = boarding.Systems;
        target = hangar.GetComponentInChildren<PlaygroundShipTarget>();
        foreach (var station in stations) station.ResetStation(crew, ai);
        panel = crew.Panels.Panel("Herramientas de desarrollo", 415, true);
        title = Label(panel, heading: true);
        summary = Label(panel);
        vectors = Label(panel);
        navigation = Label(panel);
        location = Label(panel);
        var scroll = new ScrollView();
        scroll.style.maxHeight = Length.Percent(85);
        panel.Add(scroll);
        tools = scroll;
        CreateTools();
        Display(tools, false);
    }

    void FixedUpdate()
    {
        var velocity = boarding.Ship.Body.linearVelocity;
        measuredAcceleration = (velocity - lastShipVelocity).magnitude / Time.fixedDeltaTime;
        lastShipVelocity = velocity;
    }

    void Update()
    {
        frameTime = Mathf.Lerp(frameTime, Time.unscaledDeltaTime, .10f);
        if (Keyboard.current?.f1Key.wasPressedThisFrame == true)
        {
            open = !open;
            crew.DebugInputBlocked = open;
            crew.RefreshPilotInput();
            Display(tools, open);
        }
        if (Keyboard.current?.f2Key.wasPressedThisFrame == true)
            showFlightVectors = !showFlightVectors;

        var station = NearestStation();
        UpdateTelemetry(station);
        if (open && station != shownStation) ShowEnemies(station);
    }

    void OnDisable()
    {
        if (crew == null) return;
        open = false;
        if (panel != null) Display(tools, false);
        crew.DebugInputBlocked = false;
        crew.RefreshPilotInput();
    }

    PlaygroundStation NearestStation()
    {
        if (crew.Mode == CrewSession.TravelMode.Pilot) return hangar;
        Vector3 p = crew.transform.position;
        PlaygroundStation nearest = stations[0];
        foreach (var station in stations)
            if ((p - station.Arrival.position).sqrMagnitude < (p - nearest.Arrival.position).sqrMagnitude)
                nearest = station;
        return nearest;
    }

    public void Teleport(PlaygroundStation station)
    {
        if (!crew.Actor.Alive) crew.Actor.Heal();
        if (station.Cabin)
        {
            if (!boarding.Parked) boarding.Ship.Reiniciar();
            crew.DebugEnterCabin(boarding);
        }
        else crew.ReturnToFoot(station.Arrival.position, station.Arrival.rotation);
        crew.Notify(station.Title);
    }

    public void ResetStation(PlaygroundStation station)
    {
        var weapon = crew.GetComponent<GroundWeapon>();
        if (weapon != null) weapon.ResetWeapon();
        if (station.Flight) ResetShip();
        Teleport(station);
        station.ResetStation(crew, ai);
        crew.Actor.Heal();
    }

    public void ResetShip()
    {
        if (crew.CurrentShip == boarding) Teleport(hangar);
        boarding.Ship.Reiniciar();
        boarding.ResetHatch();
        systems?.DebugRestore();
        target?.ResetTarget();
    }

    public void ResetAll()
    {
        ai = true;
        showColliders = showHitboxes = showFlightVectors = false;
        crew.Inventory.Clear();
        boarding.Cargo.Clear();
        ResetShip();
        systems?.DebugConfigure(new ShipUpgradeState(), out _);
        crew.ClearCheckpoint();
        crew.Respawn();
        foreach (var station in stations) station.ResetStation(crew, ai);
    }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        if (showColliders || showHitboxes)
            PlaygroundGeometryOverlay.Draw(view, showColliders, showHitboxes);
        if (showFlightVectors && crew.Mode == CrewSession.TravelMode.Pilot)
            PlaygroundGeometryOverlay.DrawFlight(view, boarding.Ship);
    }

    void UpdateTelemetry(PlaygroundStation station)
    {
        bool pilot = crew.Mode == CrewSession.TravelMode.Pilot;
        var ship = boarding.Ship;
        Vector3 position = pilot ? ship.Body.position : crew.transform.position;
        Vector3 velocity = pilot ? ship.Body.linearVelocity : crew.Actor.Velocity;
        string state = pilot ? ship.Estado.ToString()
            : !crew.Actor.Alive ? "Fuera de combate" : $"{(crew.Mode == CrewSession.TravelMode.Cabin ? "Camarote" : "A pie")} · {crew.Actor.Pose}";
        title.text = $"OVERBORNE / DESARROLLO     ·     {(open ? "[F1] Cerrar" : "[F1] Herramientas")}";
        summary.text = $"{Mathf.RoundToInt(1 / Mathf.Max(frameTime, .001f))} FPS  |  {state}  |  {velocity.magnitude:F1} m/s";
        vectors.text = $"XYZ {position.x:F1}, {position.y:F1}, {position.z:F1}  |  V {velocity.x:F1}, {velocity.y:F1}, {velocity.z:F1}";
        Display(navigation, pilot);
        if (pilot)
        {
            Vector2 request = ship.DireccionSolicitada;
            navigation.text = $"Entrada ({request.x:F2}, {request.y:F2})  |  Giro {ship.VelocidadAngular:F1}°/s\n" +
                $"Proa {ship.AnguloActual:F1}°  |  Meta {ship.AnguloObjetivo:F1}°  |  Reposo {ship.AnguloReposo:F0}°\n" +
                $"Estabilización: lineal {ship.EstabilizacionLineal:P0}  |  angular {ship.EstabilizacionAngular:P0}\n" +
                $"Último contacto: {ship.UltimoImpacto ?? "—"}\n" +
                "[F2] Vectores: velocidad cian · entrada blanca\nProa verde · objetivo naranja · reposo violeta";
        }
        location.text = $"{station.Title}  |  Balizas {flightRoute.SiguienteIndice}/{flightRoute.TotalPuntos}  ·  Recargas {flightRoute.RecargasRecogidas}";
        if (open && systems != null && shipReadout != null)
        {
            var definitions = ShipUpgradeCatalog.Categories;
            int tier = systems.Levels.GeneralTier;
            string text = $"T{tier} {ShipUpgradeCatalog.TierNames[tier - 1]} · {ship.Estado}\n";
            foreach (var category in definitions) text += $"{ShipUpgradeCatalog.CategoryNames[(int)category]} T{systems.Levels[category]} · {systems.Visuals.ActiveName(category)}\n";
            text += $"Combustible {ship.CombustibleActual:F1}/{systems.Stats.MaxFuel}  ·  Integridad {systems.Integrity:F1}/{systems.Stats.MaxIntegrity}\n" +
                $"Bodega {systems.Cargo.UsedSlots}/{systems.Cargo.Capacity}  ·  Acel. medida {measuredAcceleration:F1} m/s²\n" +
                $"Velocidad {ship.Body.linearVelocity.magnitude:F1} m/s  ·  Proa {ship.AnguloActual:F1}°";
            foreach (var (name, value, unit) in systems.Stats.Readout(shipCategory)) text += $"\n{name}: {value:0.##} {unit}";
            if (target != null) text += $"\nBlanco: {target.Integrity:F0}/{PlaygroundShipTarget.MaxIntegrity} · {target.Hits} impactos · último {target.LastDamage:F0}";
            shipReadout.text = text;
        }
    }

    void CreateTools()
    {
        Label(tools, "TELETRANSPORTE", true);
        for (int i = 0; i < stations.Length; i += 2)
        {
            var row = Row(tools);
            var first = stations[i];
            Button(row, first.Title, () => Teleport(first));
            if (i + 1 >= stations.Length) continue;
            var second = stations[i + 1];
            Button(row, second.Title, () => Teleport(second));
        }
        ShipTools();
        Label(tools, "TRIPULACIÓN Y BODEGA", true);
        var restore = Row(tools);
        Button(restore, "Restaurar vida", crew.Actor.Heal);
        Button(restore, "Restaurar combustible", () => boarding.Ship.RestaurarCombustible(boarding.Ship.CombustibleMaximo));
        var selection = Row(tools);
        Button(selection, "‹", () => SelectResource(-1), false);
        resourceLabel = Label(selection, resources[resourceIndex].nombre);
        resourceLabel.style.flexGrow = 1;
        Button(selection, "›", () => SelectResource(1), false);
        var add = Row(tools);
        Button(add, "+5 a mochila", () => crew.Inventory.Add(resources[resourceIndex], 5));
        Button(add, "+5 a nave", () => boarding.Cargo.Add(resources[resourceIndex], 5));
        var empty = Row(tools);
        Button(empty, "Vaciar mochila", crew.Inventory.Clear);
        Button(empty, "Vaciar nave", boarding.Cargo.Clear);
        Label(tools, "ENEMIGOS · selección por estación", true);
        Toggle(tools, "IA global", ai, value =>
        {
            ai = value;
            foreach (var zone in stations)
                foreach (var slot in zone.Enemies)
                    if (slot.Enemy != null) slot.Enemy.SetAI(ai);
            ShowEnemies(NearestStation());
        });
        enemyTools = new VisualElement();
        tools.Add(enemyTools);
        Label(tools, "GEOMETRÍA Y REINICIOS", true);
        Label(tools, "En vuelo, pulsa F2 para superponer los vectores sin bloquear los mandos.");
        var overlays = Row(tools);
        Toggle(overlays, "Colliders · cian", false, value => showColliders = value);
        Toggle(overlays, "Hitboxes · naranja", false, value => showHitboxes = value);
        var resets = Row(tools);
        Button(resets, "Personaje", crew.Respawn);
        Button(resets, "Nave", ResetShip);
        var environment = Row(tools);
        Button(environment, "Estación actual", () =>
        {
            var station = NearestStation();
            ResetStation(station);
            ShowEnemies(station);
        });
        Button(environment, "Escenario completo", () =>
        {
            ResetAll();
            tools.Clear();
            CreateTools();
            ShowEnemies(NearestStation());
        });
    }

    void ShipTools()
    {
        if (systems == null) return;
        Label(tools, "NAVE MODULAR · configuración de prueba", true);
        var go = Row(tools);
        Button(go, "Galería", () => Teleport(shipStation));
        Button(go, "Ingeniería", () => { Teleport(cabin); crew.OpenEngineering(boarding); ToggleTools(false); });
        Button(go, "Pilotar", () =>
        {
            if (!boarding.Parked) boarding.Ship.Reiniciar();
            Teleport(hangar);
            crew.Board(boarding);
            ToggleTools(false);
        });
        var presets = Row(tools);
        for (int n = 1; n <= 5; n++)
        {
            int tier = n;
            Button(presets, $"T{tier}", () =>
            {
                var state = new ShipUpgradeState();
                foreach (var category in ShipUpgradeCatalog.Categories) state = state.With(category, tier);
                Configure(state);
            });
        }
        foreach (var category in ShipUpgradeCatalog.Categories)
        {
            var row = Row(tools);
            Button(row, ShipUpgradeCatalog.CategoryNames[(int)category], () => shipCategory = category);
            Button(row, "−", () => Step(category, -1), false);
            Button(row, "+", () => Step(category, 1), false);
        }
        shipReadout = Label(tools);
        var tests = Row(tools);
        Button(tests, "Impacto 25", () => systems.Damage(25, systems.Flight.Body.position + Vector3.back, Vector3.back));
        Button(tests, "Restaurar", systems.DebugRestore);
        Button(tests, "Rearmar blanco", () => target?.ResetTarget());
        var supplies = Row(tools);
        Button(supplies, "Materiales siguiente nivel", () =>
        {
            var definition = systems.Catalog.Find(shipCategory, systems.Levels[shipCategory] + 1);
            if (definition == null) { crew.Notify("Nivel máximo"); return; }
            foreach (var cost in definition.Costs)
            {
                int missing = cost.Amount - systems.Cargo.Count(cost.Resource);
                if (missing > 0 && !systems.Cargo.Add(cost.Resource, missing)) crew.Notify("Bodega llena");
            }
        });
        Button(supplies, "Recuperar T1", () =>
        {
            if (!boarding.Parked) ResetShip();
            Configure(new ShipUpgradeState());
            systems.DebugRestore();
        });
        var save = Row(tools);
        Button(save, "Guardar nave", () => { systems.Save(out string message); crew.Notify(message); });
        Button(save, "Cargar nave", () =>
        {
            if (!boarding.Parked) { crew.Notify("Aterriza antes de cargar"); return; }
            systems.Load(out string message);
            crew.Notify(message);
        });
    }

    void Step(ShipUpgradeCategory category, int offset)
    {
        shipCategory = category;
        Configure(systems.Levels.With(category, Mathf.Clamp(systems.Levels[category] + offset, 1, 5)));
    }

    void Configure(ShipUpgradeState state)
    {
        systems.DebugConfigure(state, out string message);
        crew.Notify(message);
    }

    void ToggleTools(bool visible)
    {
        open = visible;
        crew.DebugInputBlocked = visible;
        crew.RefreshPilotInput();
        Display(tools, visible);
    }

    void SelectResource(int offset)
    {
        resourceIndex = (resourceIndex + offset + resources.Length) % resources.Length;
        resourceLabel.text = resources[resourceIndex].nombre;
    }

    void ShowEnemies(PlaygroundStation station)
    {
        shownStation = station;
        enemyTools.Clear();
        if (station.Enemies.Length == 0) Label(enemyTools, "Ve a Enemigos, Combate o Hangar.");
        foreach (var slot in station.Enemies)
        {
            var row = Row(enemyTools);
            var enemy = slot.Enemy;
            bool active = enemy != null && enemy.gameObject.activeSelf;
            Label(row, slot.Variant).style.width = 91;
            Button(row, active ? "Respawn" : "Generar", () =>
            {
                slot.Spawn(crew, ai);
                ShowEnemies(station);
            });
            Button(row, "Eliminar", () =>
            {
                slot.Remove();
                ShowEnemies(station);
            }).SetEnabled(active);
            Toggle(row, "IA", active && enemy.AIEnabled, value => enemy.SetAI(value)).SetEnabled(active);
        }
    }
#endif
}
