using UnityEngine;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Linq;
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
    [SerializeField] PlaygroundStation hangar, shipStation;
    [SerializeField] Transform inventoryStation;
    bool open, showColliders, showHitboxes, showFlightVectors, ai = true;
    bool refillEnemyAfterImpact;
    GroundEnemy impactTestEnemy;
    float burstUntil, nextTestImpact;
    int resourceIndex;
    float frameTime;
    VisualElement panel, tools, enemyTools;
    Label title, summary, vectors, navigation, location, resourceLabel;
    Label shipReadout;
    Label combatReadout;
    readonly Dictionary<PlaygroundEnemySlot, Label> enemyReadouts = new();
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
        Display(panel, false);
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
        Display(panel, open || showFlightVectors && crew.Mode == CrewSession.TravelMode.Pilot);

        UpdateImpactTest();
        var station = NearestStation();
        UpdateTelemetry(station);
        if (open && station != shownStation) ShowEnemies(station);
    }

    void OnDisable()
    {
        impactTestEnemy = null;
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
        crew.ReturnToFoot(station.Arrival.position, station.Arrival.rotation);
        crew.Notify(station.Title);
    }

    public void ResetStation(PlaygroundStation station)
    {
        impactTestEnemy = null;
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
        impactTestEnemy = null;
        ai = true;
        showColliders = showHitboxes = showFlightVectors = false;
        crew.Inventory.Clear(resetTier: true);
        boarding.Cargo.Clear();
        ResetShip();
        systems?.DebugConfigure(new ShipUpgradeState(), out _);
        systems?.DebugSetCredits(0, resetStock: true);
        crew.DebugWeaponTier(1);
        crew.Actor.SetSurvivalTier(1, crew.Weapon.Balance.Survival(1));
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
            : !crew.Actor.Alive ? "Fuera de combate" : $"A pie · {crew.Actor.Pose}";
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
        if (open) UpdateCombatTelemetry();
        if (open && systems != null && shipReadout != null)
        {
            var definitions = ShipUpgradeCatalog.Categories;
            int tier = systems.Levels.GeneralTier;
            string text = $"T{tier} {ShipUpgradeCatalog.TierNames[tier - 1]} · {ship.Estado}\n";
            foreach (var category in definitions) text += $"{ShipUpgradeCatalog.CategoryNames[(int)category]} T{systems.Levels[category]} · {systems.Visuals.ActiveName(category)}\n";
            text += $"Escudo {systems.Shield:F1} · Combustible {ship.CombustibleActual:F1}/{systems.Stats.MaxFuel}  ·  Integridad {systems.Integrity:F1}/{systems.Stats.MaxIntegrity}\n" +
                $"Bodega {systems.Cargo.UsedSlots}/{systems.Cargo.Capacity}  ·  Acel. medida {measuredAcceleration:F1} m/s²\n" +
                $"Velocidad {ship.Body.linearVelocity.magnitude:F1} m/s  ·  Proa {ship.AnguloActual:F1}°";
            foreach (var (name, value, unit) in systems.Stats.Readout(shipCategory)) text += $"\n{name}: {value:0.##} {unit}";
            if (target != null) text += $"\nBlanco: {target.Integrity:F0}/{PlaygroundShipTarget.MaxIntegrity} · {target.Hits} impactos · último {target.LastDamage:F0}";
            shipReadout.text = text;
        }
    }

    void UpdateCombatTelemetry()
    {
        var stats = crew.Actor.Stats;
        var weapon = crew.Weapon;
        combatReadout.text = $"Vida {stats.CurrentHealth}/{stats.MaxHealth} · Reducción {stats.DamageReduction:P0} · Marcha {stats.MovementSpeed:0.##} m/s\n" +
            $"Pistola T{weapon.Tier} · {weapon.Stats}\n" +
            $"Botiquines: {crew.MedkitCount} · [{crew.HealKey}] Curar";
        foreach (var (slot, readout) in enemyReadouts)
        {
            var enemy = slot.Enemy;
            if (enemy == null || !enemy.gameObject.activeSelf) { readout.text = "Sin desplegar"; continue; }
            var effective = enemy.Stats;
            readout.text = $"R{(int)enemy.Rank} · Vida {enemy.Actor.Health}/{effective.MaxHealth} · Daño {enemy.EffectiveDamage:0.##}" +
                (enemy.UnderCommand ? " (+15% mando)" : "") +
                $"\nMarcha {effective.MovementSpeed:0.##} m/s · Detección {effective.DetectionRange:0.##} m · Alcance {effective.AttackRange:0.##} m" +
                $"\nEspera {effective.AttackCooldown:0.##} s · Preparación {enemy.AttackWindup:0.##} s" +
                (effective.ProjectileSpeed > 0 ? $" · Pulso {effective.ProjectileSpeed:0.##} m/s" : "") +
                (enemy.UsesProjectiles ? $"\nAdelanto {enemy.AimProfile.Lead:P0} · Dispersión {enemy.AimProfile.SpreadDegrees:0.##}°" : "") +
                $"\n{PoiseReadout(enemy)}";
        }
    }

    static string PoiseReadout(GroundEnemy enemy)
    {
        string state = !enemy.Actor.Alive ? "Derrotado"
            : enemy.Stunned ? $"Aturdido {enemy.DebugStunRemaining:0.00} s"
            : enemy.DebugImmunityRemaining > 0 ? $"Inmune {enemy.DebugImmunityRemaining:0.00} s"
            : enemy.DebugPoise <= 0 ? "Disponible"
            : enemy.DebugRecoveryDelay > 0 ? $"Recupera en {enemy.DebugRecoveryDelay:0.00} s" : "Recuperando";
        string attack = enemy.DebugPreparing
            ? $"{(enemy.Stunned ? "Pausado" : enemy.DebugResumeCue ? "Aviso de reanudación" : enemy.DebugOverload ? "Sobrecarga" : "Preparando")} {enemy.DebugWindupProgress:P0}"
            : $"Recobro {enemy.DebugAttackRecovery:0.00} s";
        return $"Poise {enemy.DebugPoise:0.0}/{enemy.Poise.PoiseThreshold:0.##} · {state} · {enemy.Poise.PoiseRecoveryRate:0.##}/s\n" +
            $"{attack} · Cooldown {enemy.DebugCooldown:0.00} s\n" +
            $"Ataques: {enemy.DebugAttacks} · Aturdimientos: {enemy.DebugStaggers}";
    }

    void StartImpactTest(GroundEnemy enemy, bool burst)
    {
        impactTestEnemy = null;
        if (enemy == null || !enemy.isActiveAndEnabled || !enemy.Actor.Alive) return;
        if (refillEnemyAfterImpact) enemy.Actor.RestoreHealth(enemy.Actor.MaxHealth);
        ApplyTestImpact(enemy);
        if (!burst || !enemy.Actor.Alive) return;
        impactTestEnemy = enemy;
        burstUntil = Time.time + 4;
        nextTestImpact = Time.time + crew.Weapon.Stats.ShotInterval;
    }

    void UpdateImpactTest()
    {
        if (impactTestEnemy == null) return;
        if (Time.time >= burstUntil || !impactTestEnemy.isActiveAndEnabled || !impactTestEnemy.Actor.Alive)
        {
            impactTestEnemy = null;
            return;
        }
        if (Time.timeScale <= 0 || Time.time < nextTestImpact) return;
        ApplyTestImpact(impactTestEnemy);
        nextTestImpact = Time.time + crew.Weapon.Stats.ShotInterval;
    }

    void ApplyTestImpact(GroundEnemy enemy)
    {
        crew.Weapon.DebugImpact(enemy.Actor);
        if (refillEnemyAfterImpact) enemy.Actor.RestoreHealth(enemy.Actor.MaxHealth);
    }

    void StopImpactTest(GroundEnemy enemy)
    {
        if (impactTestEnemy == enemy) impactTestEnemy = null;
    }

#if UNITY_EDITOR
    internal static AsyncOperation LaunchScenario(int number)
    {
        UnityEditor.SessionState.SetInt(ChapterSession.PlaygroundKey, number);
        return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(0);
    }
#endif

    void CreateTools()
    {
#if UNITY_EDITOR
        int scenario = 1;
        Label(tools, "CAMPAÑA · PARTIDA DE PRUEBA AISLADA", true);
        var chapter = Row(tools);
        var level = Label(chapter, "01 / 12");
        void Select(int step)
        {
            scenario = (scenario - 1 + step + 12) % 12 + 1;
            level.text = $"{scenario:00} / 12";
        }
        Button(chapter, "‹", () => Select(-1), false);
        Button(chapter, "›", () => Select(1), false);
        Button(chapter, "Probar nivel", () => LaunchScenario(scenario));
#endif
        Label(tools, "TELETRANSPORTE", true);
        Button(tools, "Puesto de inventario", () =>
        {
            if (!boarding.Parked) ResetShip();
            crew.Actor.Heal();
            crew.ReturnToFoot(inventoryStation.position, inventoryStation.rotation);
            ToggleTools(false);
            crew.Notify($"E recoger o abrir baúl · Tab mochila · {crew.HealKey} curar");
        }).SetEnabled(inventoryStation != null);
        var merchant = hangar.GetComponentInChildren<Merchant>();
        Button(tools, "Puesto comercial", () =>
        {
            crew.Actor.Heal();
            crew.ReturnToFoot(merchant.transform.position + new Vector3(0, -.78f, -1.35f), merchant.transform.rotation);
            ToggleTools(false);
        }).SetEnabled(merchant != null);
        for (int i = 0; i < stations.Length; i += 2)
        {
            var row = Row(tools);
            var first = stations[i];
            Button(row, first.Title, () => Teleport(first));
            if (i + 1 >= stations.Length) continue;
            var second = stations[i + 1];
            Button(row, second.Title, () => Teleport(second));
        }
        EngineeringTools(merchant);
        ShipTools();
        Label(tools, "COMERCIO", true);
        var creditTests = Row(tools);
        Button(creditTests, "0 CR", () => systems.DebugSetCredits(0));
        Button(creditTests, "250 CR", () => systems.DebugSetCredits(250));
        Button(creditTests, "Reiniciar stock", () => systems.DebugSetCredits(250, resetStock: true));
        var tradeTests = Row(tools);
        Button(tradeTests, "Llenar mochila", () => crew.Inventory.AddUpTo(resources[6], int.MaxValue));
        Button(tradeTests, "Preparar nave", () =>
        {
            ResetShip();
            boarding.Ship.SetFuel(systems.Stats.MaxFuel * .5f);
            systems.Damage(50, boarding.Ship.Body.position + Vector3.back, Vector3.back);
        });
        Label(tools, "MOCHILA Y BAÚL EXTERIOR", true);
        var restore = Row(tools);
        Button(restore, "Restaurar vida", crew.Actor.Heal);
        Button(restore, "Daño 35", () => crew.Actor.TakeDamage(35));
        Button(restore, "Restaurar combustible", () => boarding.Ship.RestaurarCombustible(boarding.Ship.CombustibleMaximo));
        var selection = Row(tools);
        Button(selection, "‹", () => SelectResource(-1), false);
        resourceLabel = Label(selection, resources[resourceIndex].nombre);
        resourceLabel.style.flexGrow = 1;
        Button(selection, "›", () => SelectResource(1), false);
        var add = Row(tools);
        Button(add, "+5 a mochila", () => crew.Inventory.AddUpTo(resources[resourceIndex], 5));
        Button(add, "+5 a nave", () => boarding.Cargo.Add(resources[resourceIndex], 5));
        var empty = Row(tools);
        Button(empty, "Vaciar mochila", () => crew.Inventory.Clear());
        Button(empty, "Vaciar nave", boarding.Cargo.Clear);
        Button(tools, "Reiniciar inventarios y muestras", () =>
        {
            crew.Inventory.Clear(resetTier: true);
            systems.Cargo.Clear();
            foreach (var pickup in hangar.GetComponentsInChildren<ResourcePickup>(true)) pickup.ResetPickup();
        });
        CombatTools();
        Label(tools, "ENEMIGOS · selección por estación", true);
        Toggle(tools, "Reponer vida tras impactos de prueba", refillEnemyAfterImpact, value => refillEnemyAfterImpact = value);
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

    void CombatTools()
    {
        Label(tools, "COMBATE · PISTOLA PERMANENTE", true);
        var tiers = Row(tools);
        for (int n = 1; n <= CombatBalance.MaxWeaponTier; n++)
        {
            int tier = n;
            Button(tiers, $"T{n}", () => crew.DebugWeaponTier(tier));
        }
        combatReadout = Label(tools);
        var tests = Row(tools);
        Button(tests, "Pista 3D · blancos quietos", SetupAimRange);
        Button(tests, "Demo · Vigía / Flotante / Flagelante", () =>
        {
            var arena = Array.Find(stations, station => station.Title == "Combate");
            if (arena == null) return;
            foreach (var slot in arena.Enemies) slot.SelectRank(EnemyRank.Unit);
            ResetStation(arena);
            foreach (var slot in arena.Enemies)
                if (slot.SpawnOnStart) slot.Enemy.SetAI(true);
            ToggleTools(false);
        });
        tests = Row(tools);
        Button(tests, "Pulso lento / rápido", () => DeployCombatTest(false));
        Button(tests, "Escuadra con comandante", () => DeployCombatTest(true));
    }

    void SetupAimRange()
    {
        var arena = Array.Find(stations, station => station.Title == "Combate");
        if (arena == null) return;
        ResetStation(arena);
        foreach (var slot in arena.Enemies)
        {
            slot.SelectRank(EnemyRank.Unit);
            slot.Spawn(crew, false);
        }
        crew.Notify("Blancos quietos · prueba desde la plataforma, en salto o tras cobertura.");
        ToggleTools(false);
    }

    void DeployCombatTest(bool coordination)
    {
        var arena = Array.Find(stations, station => station.Title == "Combate");
        if (arena == null) return;
        var officer = arena.Enemies.FirstOrDefault(slot => slot.AvailableRanks.Contains(EnemyRank.Commander));
        if (officer == null) { crew.Notify("La estación no tiene un comandante disponible."); return; }
        ResetStation(arena);
        foreach (var slot in arena.Enemies)
        {
            bool deploy = slot == officer || (coordination ? slot.SpawnOnStart : slot.Archetype == EnemyArchetype.Sentinel);
            if (!deploy) { slot.Remove(); continue; }
            slot.SelectRank(slot == officer && coordination ? EnemyRank.Commander : EnemyRank.Unit);
            slot.Spawn(crew, true);
        }
        crew.ReturnToFoot(arena.Arrival.position + arena.Arrival.forward * 3.5f, arena.Arrival.rotation);
        ShowEnemies(arena);
        crew.Notify(coordination ? "Derrota al comandante y compara el daño de los aliados." : "Compara los pulsos del Arconte y el Flotante.");
    }

    void EngineeringTools(Merchant merchant)
    {
        if (merchant == null || !merchant.HasEngineering) return;
        Label(tools, "INGENIERÍA · previsualización y compra", true);
        var tabs = Row(tools);
        Button(tabs, "Abrir Nave", () => VisitEngineering(false));
        Button(tabs, "Abrir Bel", () => VisitEngineering(true));
        var materials = Row(tools);
        Button(materials, "Arma", () => StockUpgrade(crew.Weapon.Balance.Weapon(crew.Weapon.Tier + 1)?.Costs));
        Button(materials, "Supervivencia", () => StockUpgrade(crew.Weapon.Balance.Survival(crew.Actor.SurvivalTier + 1)?.Costs));
        Button(materials, "Mochila", () => StockUpgrade(crew.Inventory.Catalog.Get(crew.Inventory.Tier + 1)?.Costs));

        void VisitEngineering(bool bel)
        {
            if (!merchant.CanService(systems)) ResetShip();
            if (!crew.Actor.Alive) crew.Actor.Heal();
            crew.ReturnToFoot(merchant.transform.position + new Vector3(0, -.78f, -1.35f), merchant.transform.rotation);
            ToggleTools(false);
            Physics.SyncTransforms();
            merchant.Use(crew);
            crew.OpenUpgrades(bel);
        }
    }

    void StockUpgrade(ShipUpgradeCost[] costs)
    {
        if (costs == null) { crew.Notify("Nivel máximo"); return; }
        foreach (var cost in costs)
        {
            int missing = cost.Amount - crew.Inventory.Count(cost.Resource);
            if (missing > 0 && crew.Inventory.AddUpTo(cost.Resource, missing) != missing)
            {
                crew.Notify("No hay espacio para todos los materiales en la mochila");
                return;
            }
        }
        crew.Notify("Materiales añadidos a la mochila");
    }

    void ShipTools()
    {
        if (systems == null) return;
        Label(tools, "NAVE MODULAR · configuración de prueba", true);
        var go = Row(tools);
        Button(go, "Galería", () => Teleport(shipStation));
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
        Button(tools, "Preparar mantenimiento en vuelo", () =>
        {
            if (!boarding.Parked) boarding.Ship.Reiniciar();
            Teleport(hangar);
            systems.DebugRestore();
            boarding.Ship.SetFuel(systems.Stats.MaxFuel * .16f);
            systems.Damage(systems.Shield + systems.Stats.MaxIntegrity * .8f / (1 - systems.Stats.DamageReduction),
                boarding.Ship.Body.position + Vector3.back, Vector3.back);
            foreach (var supply in resources.Where(item => item.combustiblePorUnidad > 0 || item.integrityPerUnit > 0))
                systems.Cargo.Add(supply, 1);
            crew.Inventory.AddUpTo(crew.Medkit, 1);
            if (crew.Actor.Alive) crew.Actor.TakeDamage(Mathf.Min(35, crew.Actor.Health - 1));
            crew.Board(boarding);
            ToggleTools(false);
        });
        var supplies = Row(tools);
        Button(supplies, "Materiales siguiente nivel", () =>
            StockUpgrade(systems.Catalog.Find(shipCategory, systems.Levels[shipCategory] + 1)?.Costs));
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
        enemyReadouts.Clear();
        if (station.Enemies.Length == 0) Label(enemyTools, "Ve a Enemigos, Combate o Hangar.");
        foreach (var slot in station.Enemies)
        {
            Label(enemyTools, slot.Variant, true);
            var row = Row(enemyTools);
            var enemy = slot.Enemy;
            bool active = enemy != null && enemy.gameObject.activeSelf;
            Button(row, active ? "Respawn" : "Generar", () =>
            {
                StopImpactTest(enemy);
                slot.Spawn(crew, ai);
                ShowEnemies(station);
            });
            Button(row, "Eliminar", () =>
            {
                StopImpactTest(enemy);
                slot.Remove();
                ShowEnemies(station);
            }).SetEnabled(active);
            Button(row, "Derrotar", slot.Defeat).SetEnabled(active && enemy.Actor.Alive);
            Toggle(row, "IA", active && enemy.AIEnabled, value => enemy.SetAI(value)).SetEnabled(active);
            EnemyRank selected = slot.SelectedRank != 0 ? slot.SelectedRank : slot.AvailableRanks[0];
            var ranks = new PopupField<EnemyRank>("Rango", slot.AvailableRanks.ToList(), selected, RankLabel, RankLabel);
            ranks.RegisterValueChangedCallback(evt =>
            {
                StopImpactTest(enemy);
                slot.SelectRank(evt.newValue);
            });
            enemyTools.Add(ranks);
            var hits = Row(enemyTools);
            Button(hits, "Impacto de prueba", () => StartImpactTest(enemy, false)).SetEnabled(active);
            Button(hits, "Ráfaga de 4 s", () => StartImpactTest(enemy, true)).SetEnabled(active);
            enemyReadouts.Add(slot, Label(enemyTools));
        }
        UpdateCombatTelemetry();
    }

    string RankLabel(EnemyRank rank) => $"R{(int)rank} · {crew.Weapon.Balance.Rank(rank).Name}";
#endif
}
