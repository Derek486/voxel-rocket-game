using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

public static class ShipValidation
{
    const string Pending = "Overborne.ShipValidation";
    const string Campaign = "Assets/Overborne/Escenas/Overborne.unity";
    static ShipSystems ship;
    static int phase;
    static float started, speedT1, speedT5;
    static double timeout;
    static readonly MethodInfo FlightDirection = typeof(NaveController).GetMethod("LeerDireccion",
        BindingFlags.Instance | BindingFlags.NonPublic);

    [MenuItem("Overborne/Validar nave modular")]
    public static void Run()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(Campaign);
        var campaign = Object.FindAnyObjectByType<ShipSystems>();
        Check(campaign != null && campaign.Cabin != null && campaign.GetComponent<ShipWeaponMount>() != null,
            "Campaña cableada al carguero modular");
        Check(Object.FindAnyObjectByType<RocketRoute>().Nave == campaign.GetComponent<NaveController>(),
            "La ruta usa el carguero modular");
        Check(Object.FindObjectsByType<ResourcePickup>().Length >= 14, "Suministros reales en ambos extremos de la ruta");
        EditorSceneManager.OpenScene(PlaygroundBuilder.ScenePath);
        Check(Object.FindObjectsByType<PlaygroundStation>().Any(s => s.Title == "Nave modular"), "Estación modular incluida");
        SessionState.SetBool(Pending, true);
        EditorApplication.isPlaying = true;
    }

    public static void RenderTiers()
    {
        EditorSceneManager.OpenScene(PlaygroundBuilder.ScenePath);
        var ship = Object.FindAnyObjectByType<ShipSystems>();
        var catalog = new SerializedObject(ship).FindProperty("catalog").objectReferenceValue as ShipUpgradeCatalog;
        using var preview = new ShipPreview(catalog);
        preview.Orbit(25, 25);
        var camera = Object.FindObjectsByType<Camera>().Single(value => value.targetTexture == preview.Texture);
        var destination = Environment.GetEnvironmentVariable("OVERBORNE_RENDER_DIR") ?? Path.GetTempPath();
        Directory.CreateDirectory(destination);
        for (int tier = 1; tier <= 5; tier++)
        {
            var state = new ShipUpgradeState();
            foreach (var category in ShipUpgradeCatalog.Categories) state = state.With(category, tier);
            preview.Show(state);
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = preview.Texture };
            RenderPipeline.SubmitRenderRequest(camera, request);
            if (tier == 1) RenderPipeline.SubmitRenderRequest(camera, request);
            var previous = RenderTexture.active;
            RenderTexture.active = preview.Texture;
            var capture = new Texture2D(preview.Texture.width, preview.Texture.height, TextureFormat.RGB24, false);
            capture.ReadPixels(new Rect(0, 0, capture.width, capture.height), 0, 0);
            File.WriteAllBytes(Path.Combine(destination, $"Overborne-T{tier}.png"), capture.EncodeToPNG());
            RenderTexture.active = previous;
            Object.DestroyImmediate(capture);
        }
    }

    [InitializeOnLoadMethod]
    static void Resume()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (!SessionState.GetBool(Pending, false) || state != PlayModeStateChange.EnteredPlayMode) return;
            phase = 0;
            timeout = EditorApplication.timeSinceStartup + 60;
            EditorApplication.update += Step;
        };
    }

    static void Step()
    {
        try
        {
            Check(EditorApplication.timeSinceStartup < timeout, $"Tiempo agotado en la fase {phase}");
            if (Time.time < .35f) return;
            if (phase == 0)
            {
                ship = Object.FindAnyObjectByType<ShipSystems>();
                Check(ship != null && ship.Boarding.Parked, "Despliegue sobre el tren de aterrizaje");
                Transactions();
                Object.FindAnyObjectByType<CrewSession>().Board(ship.Boarding);
                BeginFlight();
                phase = 1;
            }
            else if (phase == 1 && Time.time - started > 1.45f)
            {
                speedT1 = ship.Flight.Body.linearVelocity.magnitude;
                Check(speedT1 > 5, $"Aceleración T1: {speedT1:F2} m/s · {ship.Flight.Estado} · entrada {ship.Flight.DireccionSolicitada}");
                SetDirection(Vector2.zero);
                started = Time.time;
                phase = 2;
            }
            else if (phase == 2 && Time.time - started > 2.1f)
            {
                Check(ship.Flight.Estado == NaveController.NavigationState.Hovering, "La nave vuelve a flotación estable");
                Check(ship.Flight.Body.linearVelocity.sqrMagnitude < .001f && Mathf.Abs(ship.Flight.VelocidadAngular) < .01f &&
                    Mathf.Abs(Mathf.DeltaAngle(ship.Flight.AnguloActual, ship.Flight.AnguloReposo)) < .3f,
                    "La flotación no deriva ni gira");
                ship.Flight.Reiniciar();
                Check(ship.DebugConfigure(ship.Levels.With(ShipUpgradeCategory.Propulsion, 5), out string message), message);
                BeginFlight();
                phase = 3;
            }
            else if (phase == 3 && Time.time - started > 1.45f)
            {
                speedT5 = ship.Flight.Body.linearVelocity.magnitude;
                Check(speedT5 > speedT1 * 1.35f, $"La propulsión T5 supera T1 ({speedT5:F2} / {speedT1:F2} m/s)");
                EditorSceneManager.LoadSceneInPlayMode(Campaign, new LoadSceneParameters(LoadSceneMode.Single));
                started = Time.time;
                phase = 4;
            }
            else if (phase == 4 && Time.time - started > .35f)
            {
                ship = Object.FindAnyObjectByType<ShipSystems>();
                PrivateField("autoSave", typeof(ShipSystems)).SetValue(ship, false);
                var crew = Object.FindAnyObjectByType<CrewSession>();
                Check(ship.Boarding.Parked && crew.Mode == CrewSession.TravelMode.Pilot && crew.CurrentShip == ship.Boarding,
                    "Campaña empieza a bordo en la plataforma A");
                Check(crew.EnterCabin() && crew.IsInside(ship.Boarding) && crew.Disembark(), "Camarote y salida en campaña");
                Check(RocketRouteTags.FindShip(ship.GetComponentInChildren<BoxCollider>()) == ship.Flight,
                    "Los colliders modulares se reconocen en las balizas y recargas");
                End(null);
            }
        }
        catch (Exception error) { End(error); }
    }

    static void BeginFlight()
    {
        ship.DebugRestore();
        // Feed the same normalized request as the action map without requiring a focused Game view in batch.
        ship.Flight.HabilitarEntradaPiloto(false);
        ship.Flight.SendMessage("OnApplicationFocus", true);
        started = Time.time;
        SetDirection(Vector2.up);
    }

    static void SetDirection(Vector2 direction) => FlightDirection.Invoke(ship.Flight, new object[] { direction });

    static void Transactions()
    {
        var crew = Object.FindAnyObjectByType<CrewSession>();
        var catalog = ship.Catalog;
        var cargo = ship.Cargo;
        var propulsion = ShipUpgradeCategory.Propulsion;
        var reactor = ShipUpgradeCategory.Reactor;
        var hull = ShipUpgradeCategory.Hull;
        var cargoCategory = ShipUpgradeCategory.Cargo;
        var weapons = ShipUpgradeCategory.Weaponry;
        var baseline = ship.Levels;
        Check(catalog.Definitions.Length == 25 && catalog.Definitions.Select(d => d.Id).Distinct().Count() == 25, "25 definiciones únicas");
        foreach (var definition in catalog.Definitions)
            Check(definition.Exterior != null && definition.Stats.Readout(definition.Category).Any() &&
                definition.Costs.All(cost => !string.IsNullOrEmpty(cost.Resource.id) && cost.Amount > 0), definition.Id);
        var mixed = baseline.With(propulsion, 4).With(reactor, 2).With(hull, 3).With(cargoCategory, 5);
        var stats = catalog.Calculate(mixed);
        Check(mixed.GeneralTier == 3 && stats.MaxSpeed == 30 && stats.MaxFuel == 130 &&
            stats.MaxIntegrity == 190 && stats.CargoCapacity == 160 && stats.BaseDamage == 10, "Cálculo independiente; no acumula niveles");
        Check(Mathf.Abs(stats.FuelConsumption(11, .8f, 1) - 17.6f) < .001f, "Eficiencia base y ahorro de boost se aplican una vez");
        Check(!baseline.With(propulsion, 6).Valid, "Límite T5");
        Check(cargo.Capacity == 40, "Bodega T1");
        var ore = catalog.Resources.Single(r => r.id == "ore");
        Check(cargo.Add(ore, 400) && !cargo.Add(ore, 1) && cargo.UsedSlots == 40, "Capacidad en pilas de diez");
        Check(crew.Inventory.Add(ore, 1) && !crew.Inventory.TransferTo(cargo, ore, 1) && crew.Inventory.Count(ore) == 1,
            "Transferencia a bodega llena no pierde recursos");
        cargo.Clear();
        var next = catalog.Find(propulsion, 2);
        Check(!ship.TryUpgrade(next, crew, out _), "Confirmación fuera del camarote rechazada");
        crew.Board(ship.Boarding);
        Check(crew.Mode == CrewSession.TravelMode.Pilot && crew.EnterCabin(), "Embarque y entrada real al camarote");
        Check(ship.Cabin != null && crew.IsInside(ship.Boarding), "Cabina asociada");
        crew.OpenEngineering(ship.Boarding);
        var terminal = crew.Panels.GetComponent<UIDocument>().rootVisualElement.Q<VisualElement>("Ingeniería");
        Check(crew.ScreenMode == CrewSession.InventoryScreen.Engineering && terminal.Q<Image>("vista-modular")?.image is RenderTexture &&
            ship.Levels == baseline && cargo.Items.Count == 0, "La vista previa aísla el modelo y no cambia la nave");
        crew.CloseInventory();
        Check(!ship.TryUpgrade(next, crew, out _), "Material insuficiente");
        Check(!ship.TryUpgrade(catalog.Find(propulsion, 3), crew, out _), "No se saltan niveles");

        var storeField = PrivateField("store", typeof(ShipSystems));
        var saveDirectory = Path.Combine(Path.GetTempPath(), "overborne-ship-check-" + Guid.NewGuid());
        Directory.CreateDirectory(saveDirectory);
        var path = Path.Combine(saveDirectory, "ship.json");
        try
        {
            foreach (var cost in next.Costs) Check(cargo.Add(cost.Resource, cost.Amount), "Material cargado");
            storeField.SetValue(ship, new ShipSaveStore(saveDirectory));
            Check(!ship.TryUpgrade(next, crew, out _), "Fallo de guardado durante la instalación");
            Check(ship.Levels[propulsion] == 1 && ship.Visuals.ActiveName(propulsion) == "Propulsion_T1" &&
                next.Costs.All(cost => cargo.Count(cost.Resource) == cost.Amount), "Fallo sin consumo ni montaje parcial");
            storeField.SetValue(ship, new ShipSaveStore(path));

            var otherModule = ship.Visuals.GetComponentsInChildren<ShipModuleVisual>().Single(m => m.name == "Reactor_T1");
            ship.Flight.ApplyShipStats(ship.Stats, 53, false);
            ship.Damage(20, ship.transform.position, Vector3.back);
            Check(ship.TryUpgrade(next, crew, out string message), message);
            Check(cargo.Items.Count == 0 && ship.Visuals.ActiveName(propulsion) == "Propulsion_T2" &&
                otherModule.gameObject.activeInHierarchy && ship.Stats.MaxSpeed == 22, "Compra, recálculo y reemplazo localizado");
            Check(!ship.TryUpgrade(next, crew, out _), "Rechaza confirmación repetida");
            Upgrade(reactor);
            Upgrade(hull);
            Check(Mathf.Approximately(ship.Flight.CombustibleActual, 53) && Mathf.Approximately(ship.Integrity, 80) &&
                ship.Stats.MaxFuel == 130 && ship.Stats.MaxIntegrity == 140, "Conserva valores actuales al ampliar máximos");
            Check(Mathf.Abs(ship.Damage(10, ship.transform.position, Vector3.back) - 9.5f) < .001f, "Mitigación efectiva");
            Upgrade(cargoCategory);
            Check(cargo.Add(ore, 430) && cargo.Capacity == 60 && cargo.UsedSlots == 43, "Bodega ampliada sin recrear inventario");
            Check(ship.Save(out message), message);
            Check(ship.DebugConfigure(baseline, out message), message);
            Check(cargo.Count(ore) == 430 && !cargo.Add(ore, 1), "Downgrade de desarrollo conserva exceso");
            Check(ship.Load(out message), message);
            Check(ship.Levels.GeneralTier == 1 && ship.Levels[cargoCategory] == 2 && ship.Stats.CargoCapacity == 60 &&
                ship.Visuals.ActiveName(hull) == "Hull_T2" && cargo.Count(ore) == 430 &&
                Mathf.Approximately(ship.Integrity, 70.5f) && Mathf.Approximately(ship.Flight.CombustibleActual, 53),
                "Reconstrucción de componentes, contenidos e integridad");
            File.WriteAllText(path, "{bad JSON");
            Check(!ship.Load(out _) && ship.Levels[cargoCategory] == 2 && cargo.Count(ore) == 430, "Guardado roto deja el estado intacto");

            Check(ship.DebugConfigure(mixed.With(weapons, 5), out message), message);
            var mount = ship.GetComponent<ShipWeaponMount>();
            Check(Mathf.Approximately(mount.Range, 25.6f) && ship.Stats.FireRate == 2 && ship.Stats.BaseDamage == 45, "Armamento reconfigurado");
            var cannon = ship.Visuals.GetComponentsInChildren<ShipModuleVisual>().Single(module => module.name == "Weaponry_T5");
            var muzzle = cannon.Muzzles[0].position;
            var drone = GameObject.CreatePrimitive(PrimitiveType.Cube);
            drone.transform.position = new Vector3(muzzle.x, muzzle.y, ship.Flight.Body.position.z) + Vector3.right * 1.55f;
            var target = drone.AddComponent<PlaygroundShipTarget>();
            Physics.SyncTransforms();
            Check(mount.TryFire(out float damage) && damage == 45 && target.Hits == 1 &&
                !mount.TryFire(out _), "Daño real contra blanco y cadencia respetada");
            Object.Destroy(drone);
            Check(ship.DebugConfigure(baseline, out message), message);
            Check(crew.Disembark() && crew.Mode == CrewSession.TravelMode.Foot, "Salida segura desde la esclusa");
        }
        finally { Directory.Delete(saveDirectory, true); }

        void Upgrade(ShipUpgradeCategory category)
        {
            var definition = catalog.Find(category, 2);
            foreach (var cost in definition.Costs) Check(cargo.Add(cost.Resource, cost.Amount), "Material cargado");
            Check(ship.TryUpgrade(definition, crew, out string result), result);
        }
    }

    static FieldInfo PrivateField(string name, Type type) => type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);

    static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    static void End(Exception error)
    {
        EditorApplication.update -= Step;
        SessionState.SetBool(Pending, false);
        if (error == null) Debug.Log($"ShipValidation: OK · T1 {speedT1:F1} m/s · T5 {speedT5:F1} m/s");
        else Debug.LogException(error);
        if (Application.isBatchMode) EditorApplication.Exit(error == null ? 0 : 1);
        else EditorApplication.isPlaying = false;
    }
}
