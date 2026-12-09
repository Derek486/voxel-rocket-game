using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
using static PlaygroundFactory;

public sealed partial class PlaygroundBuilder
{
    public const string ScenePath = Root + "/Escenas/Overborne_DeveloperPlayground.unity";
    readonly PlaygroundFactory f = new();
    readonly List<PlaygroundStation> stations = new();
    readonly Color labelColor = new(.70f, .93f, 1);
    readonly Color warningColor = new(1, .71f, .25f);
    GameObject explorer;
    GameObject[] penitents;
    static readonly string[] PenitentLabels = { "Watcher", "Censer", "Flagellant", "Archon", "Sentinel", "Martyr" };
    ResourceDefinition[] resources;
    ShipBoarding boarding;
    RocketRoute flightRoute;
    PlaygroundStation hub, hangar, shipStation;
    ShipBuilder modular;

    [MenuItem("Overborne/Abrir Developer Playground")]
    static void Open()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
    }

    [MenuItem("Overborne/Regenerar Developer Playground")]
    static void GenerateFromMenu()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() &&
            EditorUtility.DisplayDialog("Regenerar playground", "Reemplaza el trazado y los assets generados del laboratorio.",
                "Regenerar", "Cancelar")) Generate();
    }

    public static void Generate() => new PlaygroundBuilder().Build();

    public static void GenerateShipScenes()
    {
        var builder = new PlaygroundBuilder();
        builder.Build();
        builder.BuildCampaign();
    }

    public static void MigrateCampaign()
    {
        new PlaygroundBuilder().BuildCampaign();
    }

    void Build()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        f.Prepare();
        BuildResourceDefinitions();
        CombatContent.Ensure(resources);
        modular = new ShipBuilder(f, resources);
        var shipPrefab = Load<GameObject>("DeveloperPlayground/Assets/CoheteJugador.prefab");
        Lighting();
        var complex = Group(null, "OVERBORNE   /   Campo de validación", Vector3.zero);
        explorer = f.MakePlayer();
        penitents = new[]
        {
            f.MakeEnemy("Penitent Watcher", "Penitent_Watcher", new EnemySpec
            {
                Height = 1.60f, Radius = .39f, ContactFrame = 13, Patrol = 1.1f
            }),
            f.MakeEnemy("Penitent Censer", "Penitent_Censer", new EnemySpec
            {
                Height = 1.85f, Radius = .50f, ContactFrame = 31
            }),
            f.MakeEnemy("Penitent Flagellant", "Penitent_Flagellant", new EnemySpec
            {
                Height = 1.90f, Radius = .37f, ContactFrame = 12
            }),
            f.MakeEnemy("Penitent Archon", "Penitent_Archon", new EnemySpec
            {
                Height = 2.25f, Radius = .52f, Origin = 1.15f, ContactFrame = 31
            }),
            f.MakeEnemy("Floating Sentinel", "Floating_Sentinel", new EnemySpec
            {
                Height = 1.45f, Radius = .38f, ColliderLift = .475f, Origin = 1.10f, ContactFrame = 22
            }),
            f.MakeEnemy("Mechanical Martyr", "Mechanical_Martyr", new EnemySpec
            {
                Height = 2.22f, Radius = .82f, ContactFrame = 36
            })
        };
        hub = Station(complex, "00", "Base", Vector3.zero, new Vector3(0, .09f, .5f));
        var movement = Station(complex, "01", "Movimiento", new Vector3(-17, 0, 0), new Vector3(0, .09f, -5));
        hangar = Station(complex, "02", "Hangar", new Vector3(0, 0, 17), new Vector3(0, .09f, -8.05f), flight: true);
        var collection = Station(complex, "04", "Recursos", new Vector3(17, 0, 0), new Vector3(0, .09f, -4));
        var enemies = Station(complex, "05", "Enemigos", new Vector3(-17, 0, 17), new Vector3(0, .09f, -6));
        var combat = Station(complex, "06", "Combate", new Vector3(17, 0, 17), new Vector3(0, .09f, -6));
        var animation = Station(complex, "07", "Animaciones", new Vector3(-17, 0, -17), new Vector3(0, .09f, -5));
        var materials = Station(complex, "08", "Materiales", new Vector3(0, 0, -17), new Vector3(0, .09f, -5));
        var systems = Station(complex, "09", "Sistemas", new Vector3(17, 0, -17), new Vector3(0, .09f, -6));
        shipStation = Station(complex, "10", "Nave modular", new Vector3(0, 0, 37), new Vector3(0, .09f, -6));
        DressPerimeter(complex);
        BuildHub(hub.transform);
        BuildMovement(movement.transform);
        BuildHangar(hangar.transform);
        BuildShipGallery(shipStation.transform);
        BuildResources(collection.transform);
        BuildArena(enemies, false);
        BuildArena(combat, true);
        BuildReview(animation.transform, shipPrefab);
        BuildGallery(materials.transform);
        BuildSystems(systems.transform);

        var crewObject = Instance(explorer, null, "Exploradora", hub.Arrival.position);
        var crew = crewObject.AddComponent<CrewSession>();
        var camera = BuildCamera(hub.Arrival);
        Set(crew, "spawn", hub.Arrival);
        Set(crew, "cameraRig", camera);
        Set(crew, "weapon", crewObject.GetComponent<GroundWeapon>());
        Set(crew, "initialShip", boarding);
        Set(crew, "landingDeck", hangar.transform.Find("Losa estructural").GetComponent<Collider>());
        Set(crew, "panels", BuildUI());
        Set(crew, "inventoryFeedback", f.Servo);
        var debug = Group(null, "F1 · Herramientas de desarrollo", Vector3.zero).gameObject.AddComponent<PlaygroundDebug>();
        Set(debug, "crew", crew);
        Set(debug, "boarding", boarding);
        Set(debug, "view", camera.GetComponent<Camera>());
        Set(debug, "flightRoute", flightRoute);
        Set(debug, "stations", stations.ToArray());
        Set(debug, "resources", resources);
        Set(debug, "hangar", hangar);
        Set(debug, "shipStation", shipStation);
        Set(debug, "inventoryStation", hangar.transform.Find("Puesto de inventario"));
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log($"Developer Playground: {stations.Count} estaciones → {ScenePath}");
    }

    void BuildResourceDefinitions()
    {
        resources = new[]
        {
            Resource("ore", "Mineral energético", "Fragmento crudo con vetas cobre; carga de prospección.", new Color(1, .65f, .38f)),
            Resource("scrap", "Chatarra", "Aleación recuperada de estructuras orbitales.", new Color(.8f, .85f, .89f)),
            Resource("crystal", "Cristal alienígena", "Facetas violetas; almacenable como recurso energético.", new Color(.85f, .66f, 1)),
            Resource("fuel", "Combustible refinado", "Aporta 30 unidades al tanque. Usa F desde los mandos.", new Color(1, .80f, .35f), fuel: 30, height: 2, stack: 5),
            Resource("electronics", "Componente tecnológico", "Núcleo de circuito de señal cian.", new Color(.49f, .95f, 1)),
            Resource("repair", "Kit de reparación", "Restaura 45 puntos de integridad. Usa T desde los mandos.", new Color(.65f, 1, .61f), repair: 45),
            Resource("basalt", "Fragmento basáltico", "Muestra oscura de terreno estratificado.", new Color(.73f, .73f, .80f)),
            Resource("medkit", "Botiquín de campo", "Restaura 35 puntos de vida.", new Color(.52f, 1, .70f),
                stack: 3, action: ResourceDefinition.GroundAction.Heal, power: 35),
            Resource("scanner", "Escáner de prospección", "Equípalo para localizar suministros a 12 m con clic central.", new Color(1, .76f, .38f),
                height: 2, stack: 1, action: ResourceDefinition.GroundAction.Tool, power: 12),
            Resource("beacon", "Baliza de rastreo", "Emite un pulso de prospección de 24 m y se consume si detecta un suministro.", new Color(.75f, .64f, 1),
                stack: 4, action: ResourceDefinition.GroundAction.Scan, power: 24)
        };
        EnsureInventoryCatalog();
        for (int i = 7; i < resources.Length; i++) EnsureEquipmentModel(i);
    }

    void BuildCampaign()
    {
        var scene = EditorSceneManager.OpenScene(Root + "/Escenas/Overborne.unity", OpenSceneMode.Single);
        var old = Object.FindAnyObjectByType<NaveController>();
        if (old == null) return;
        f.Prepare();
        BuildResourceDefinitions();
        CombatContent.Ensure(resources);
        if (old.TryGetComponent<ShipSystems>(out _))
        {
            modular = new ShipBuilder(f, resources);
            BuildFinishDepot(scene);
            InstallCampaignSupplies(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return;
        }
        modular = new ShipBuilder(f, resources);
        var route = Object.FindAnyObjectByType<RocketRoute>();
        var camera = Object.FindAnyObjectByType<CameraController>();
        var start = old.transform.position;
        Physics.SyncTransforms();
        float floor = Physics.Raycast(start + Vector3.back * 2f, Vector3.down, out var hit, 12f) ? hit.point.y : 0;
        start.y = floor;
        boarding = modular.PlaceShip(null, start, true);
        Set(route, "nave", boarding.Ship);
        Set(route, "mostrarAyuda", false);
        Set(route, "detenerNaveAlCompletar", false);
        Set(camera, "objetivo", boarding.Ship.transform);
        Set(camera, "offset", new Vector3(0, 4.6f, -12.6f));
        Object.DestroyImmediate(old.gameObject);

        var landing = Group(null, "Logística de ruta · A", start);
        var spawn = Group(landing, "Llegada exploradora", new Vector3(0, .09f, -3.7f));
        Cube(landing, "Extensión de plataforma", new Vector3(0, -.21f, -4.8f), new Vector3(13, .42f, 7),
            f.Deck, true);
        AddSupplies(landing, -5.4f, new[] { 45, 70, 12, 7, 32, 5, 35 });
        BuildFinishDepot(scene);
        InstallCampaignSupplies(scene);

        var actor = Instance(f.MakePlayer(), null, "Piloto Rebelde", spawn.position);
        var crew = actor.AddComponent<CrewSession>();
        Set(crew, "spawn", spawn);
        Set(crew, "initialShip", boarding);
        Set(crew, "beginSeated", true);
        Set(crew, "cameraRig", camera);
        Set(crew, "weapon", actor.GetComponent<GroundWeapon>());
        Set(crew, "panels", BuildUI());
        Set(crew, "inventoryFeedback", f.Servo);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

    }

    bool BuildFinishDepot(Scene scene)
    {
        var roots = scene.GetRootGameObjects();
        if (roots.Any(root => root.name == "Logística de ruta · B")) return false;
        var destination = roots.SelectMany(root => root.GetComponentsInChildren<Transform>())
            .FirstOrDefault(child => child.name == "Plataforma_B");
        if (destination == null) return false;
        var platform = destination.Find("Base_Segura");
        if (platform == null || !platform.TryGetComponent<Collider>(out var deck)) return false;
        Physics.SyncTransforms();
        var floor = deck.bounds.max.y;
        var depot = Group(null, "Logística de ruta · B", new Vector3(destination.position.x, floor, destination.position.z));
        Cube(depot, "Cubierta de carga orbital", new Vector3(0, -.225f, -4.8f), new Vector3(13, .45f, 7), f.Deck, true);
        AddSupplies(depot, -5.4f, new[] { 85, 95, 25, 6, 60, 3, 55 });
        return true;
    }

    void AddSupplies(Transform parent, float z, int[] quantities)
    {
        for (int i = 0; i < quantities.Length; i++)
            Pickup(parent, resources[i], new Vector3((i % 4 - 1.5f) * 2.5f, 0, z - (i / 4) * 1.7f), quantities[i], i);
    }

    static Bounds ModelBounds(Transform visual, params string[] parts)
    {
        var renderers = visual.GetComponentsInChildren<Renderer>().Where(renderer => parts.Length == 0 ||
            parts.Any(part => renderer.name.StartsWith(part, StringComparison.Ordinal)));
        return renderers.Select(renderer => renderer.bounds).Aggregate((bounds, part) =>
        {
            bounds.Encapsulate(part);
            return bounds;
        });
    }

    ResourceDefinition Resource(string id, string name, string description, Color color, float fuel = 0, float repair = 0,
        int width = 1, int height = 1, int stack = 10, ResourceDefinition.GroundAction action = ResourceDefinition.GroundAction.None,
        int power = 0)
    {
        string path = $"{Content}/{name}.asset";
        var existing = AssetDatabase.LoadAssetAtPath<ResourceDefinition>(path);
        if (existing != null) return existing;
        var resource = ScriptableObject.CreateInstance<ResourceDefinition>();
        resource.name = name;
        resource.id = id;
        resource.nombre = name;
        resource.descripcion = description;
        resource.color = color;
        resource.combustiblePorUnidad = fuel;
        resource.integrityPerUnit = repair;
        resource.width = width;
        resource.height = height;
        resource.stackLimit = stack;
        resource.material = action == ResourceDefinition.GroundAction.None && fuel == 0 && repair == 0;
        resource.action = action;
        resource.actionPower = power;
        return Save(resource, path);
    }

    PlaygroundStation Station(Transform complex, string code, string title, Vector3 center, Vector3 spawn, bool flight = false)
    {
        var t = Group(complex, $"{code}  {title}", center);
        var station = t.gameObject.AddComponent<PlaygroundStation>();
        var arrival = Group(t, "Llegada", spawn);
        Set(station, "title", title);
        Set(station, "arrival", arrival);
        Set(station, "flight", flight);
        Set(station, "enemies", Array.Empty<PlaygroundEnemySlot>());
        stations.Add(station);
        const float side = 17;
        Cube(t, "Losa estructural", new Vector3(0, -.35f, 0), new Vector3(side, .70f, side), f.Deck, true);
        foreach (int sign in new[] { -1, 1 })
        {
            Cube(t, "Canal lateral", new Vector3(sign * (side * .5f - .37f), .013f, 0), new Vector3(.10f, .025f, side - .3f), f.Trim);
            Cube(t, "Canal transversal", new Vector3(0, .015f, sign * (side * .5f - .38f)), new Vector3(side - .8f, .025f, .1f), f.Trim);
            for (int line = 1; line <= 3; line++)
                Cube(t, "Testigo de módulo", new Vector3(sign * (side * .5f - .48f), .032f, -line * .65f), new Vector3(.16f, .035f, .34f), f.Cyan);
        }
        if (code != "00") Sign(t, $"{code} / {title.ToUpperInvariant()}", new Vector3(0, 2.35f, side * .5f - .8f), 4.5f);
        return station;
    }

    void Lighting()
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.59f, .66f, .77f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(.081f, .124f, .19f);
        RenderSettings.fogDensity = .012f;
        var t = Group(null, "Luz de operación", Vector3.zero);
        t.rotation = Quaternion.Euler(53, -36, 0);
        var key = t.gameObject.AddComponent<Light>();
        key.type = LightType.Directional;
        key.color = new Color(1, .92f, .81f);
        key.intensity = 1.65f;
        key.shadows = LightShadows.Soft;
        t = Group(null, "Relleno orbital", Vector3.zero);
        t.rotation = Quaternion.Euler(31, 144, 0);
        var fill = t.gameObject.AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.color = new Color(.45f, .72f, 1);
        fill.intensity = .64f;
    }

    static CameraController BuildCamera(Transform focus)
    {
        var root = Group(null, "Cámara de gameplay", focus.position + new Vector3(0, 8.6f, -9.7f));
        root.gameObject.tag = "MainCamera";
        root.LookAt(focus.position + Up * .45f);
        var camera = root.gameObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.081f, .124f, .19f);
        camera.nearClipPlane = .08f;
        camera.farClipPlane = 155;
        root.gameObject.AddComponent<AudioListener>();
        var rig = root.gameObject.AddComponent<CameraController>();
        Set(rig, "offset", new Vector3(0, 8.6f, -9.7f));
        Set(rig, "acciones", Load<UnityEngine.InputSystem.InputActionAsset>("Configuracion/CoheteFlight.inputactions"));
        return rig;
    }

    static GameplayPanels BuildUI()
    {
        var settings = ScriptableObject.CreateInstance<PanelSettings>();
        settings.name = "Gameplay Panels";
        settings.themeStyleSheet = Load<ThemeStyleSheet>("DeveloperPlayground/Assets/PlaygroundTheme.tss");
        settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
        settings.referenceResolution = new Vector2Int(1200, 690);
        settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
        settings.match = .5f;
        var root = Group(null, "Interfaz de gameplay", Vector3.zero);
        var document = root.gameObject.AddComponent<UIDocument>();
        document.panelSettings = Save(settings, Lab + "/Assets/Gameplay Panels.asset");
        return root.gameObject.AddComponent<GameplayPanels>();
    }

    void Sign(Transform parent, string title, Vector3 center, float width)
    {
        Cube(parent, "Placa de señalización", center, new Vector3(width, .62f, .18f), f.Steel);
        Cube(parent, "Filo de señalización", center + new Vector3(0, .31f, 0), new Vector3(width, .063f, .23f), f.Cyan);
        f.Text(parent, title, center + new Vector3(0, 0, -.106f), .36f, labelColor);
    }

    void DressPerimeter(Transform parent)
    {
        var perimeter = Group(parent, "Cinturón de roca y balizas", Vector3.zero);
        for (int side = -1; side <= 1; side += 2)
            for (int i = -3; i <= 3; i++)
            {
                Cube(perimeter, "Diente de contención", new Vector3(i * 7, .14f, side * 25.28f),
                    new Vector3(5.9f, .28f, .4f), f.Trim, true);
                Cube(perimeter, "Diente de contención", new Vector3(side * 25.28f, .14f, i * 7),
                    new Vector3(.4f, .28f, 5.9f), f.Trim, true);
                if (i % 2 != 0)
                    Model(perimeter, "Roca de perímetro", "Roca_Estratificada", new Vector3(i * 8, -1, side * 28.5f), 5.1f);
            }
    }

    void BuildHub(Transform t)
    {
        var tint = new Color(.54f, .84f, .91f);
        Sign(t, "00 / OVERBORNE  //  LABORATORIO", new Vector3(-4.7f, 2.62f, 4.6f), 6.0f);
        Cube(t, "Directorio", new Vector3(-4.7f, 1.64f, 4.63f), new Vector3(6, 1.32f, .18f), f.Steel);
        f.Text(t, "NORTE  Enemigos / Hangar / Combate\nOESTE  Movimiento     ESTE  Recursos\nSUR  Animaciones / Materiales / Sistemas",
            new Vector3(-4.7f, 1.65f, 4.519f), .28f, tint);
        f.Text(t, "F1  /  SALTO ENTRE ESTACIONES\nE  /  INTERACCIÓN", new Vector3(0, .083f, 2.0f), .43f, tint, 80);
        Cube(t, "Corredor de embarque", new Vector3(0, .006f, 5.28f), new Vector3(3.0f, .012f, 6.20f), f.Steel);
        for (int side = -1; side <= 1; side += 2)
        {
            Cube(t, "Señal de corredor", new Vector3(side * 1.48f, .016f, 5.28f), new Vector3(.09f, .024f, 6.2f), f.Trim);
            for (int i = 0; i < 3; i++)
                Cube(t, "Marca de cubierta", new Vector3(side * (3.85f + .67f * i), .014f, -2.15f),
                    new Vector3(.45f, .025f, .094f), f.Cyan);
        }
        for (int i = 0; i < 5; i++)
            Cube(t, "Guía al hangar", new Vector3(0, .025f, 3.4f + i), new Vector3(.14f, .035f, .57f), f.Cyan);
        foreach (var option in new[] { (-6f, "01 / MOVIMIENTO"), (6f, "04 / RECURSOS") })
            f.Text(t, option.Item2, new Vector3(option.Item1, .04f, -.5f), .34f, labelColor, 78);
        f.Text(t, "07 · 08 · 09 / GALERÍAS Y SISTEMAS", new Vector3(0, .08f, -6f), .4f, tint, 80);
        Pickup(t, resources[0], new Vector3(2.6f, 0, 4.5f), 3, 0);
    }

    void BuildMovement(Transform t)
    {
        f.Text(t, "DESNIVELES  /  SALTO  /  INERCIA", new Vector3(0, .055f, -3.5f), .38f, labelColor, 78);
        for (int i = 0; i < 5; i++)
        {
            float top = .26f + i * .26f;
            Cube(t, "Peldaño", new Vector3(-3.1f, top * .5f, i * .86f - 2.4f), new Vector3(2.4f, top, .85f), f.Trim, true);
            Cube(t, "Nariz del peldaño", new Vector3(-3.1f, top + .012f, i * .86f - 2.77f), new Vector3(2.4f, .025f, .10f), f.Cyan);
        }
        var ramp = Cube(t, "Rampa modular", new Vector3(1.9f, .65f, -.43f), new Vector3(2.5f, .22f, 3.9f), f.Trim, true);
        ramp.transform.localRotation = Quaternion.Euler(-20, 0, 0);
        Cube(t, "Plataforma de salto", new Vector3(1.9f, .66f, 2.13f), new Vector3(2.5f, 1.32f, 1.55f), f.Steel, true);
        Cube(t, "Plataforma separada", new Vector3(1.9f, .82f, 4.58f), new Vector3(2.5f, 1.64f, 1.55f), f.Trim, true);
        Cube(t, "Borde de caída", new Vector3(1.9f, 1.66f, 5.31f), new Vector3(2.5f, .04f, .10f), f.Orange);
        Cube(t, "Obstáculo bajo", new Vector3(-.3f, .29f, -2.4f), new Vector3(1.05f, .58f, .65f), f.Rust, true);
        var hall = Group(t, "Paso estrecho", new Vector3(5.93f, 0, 2.2f));
        foreach (int side in new[] { -1, 1 })
            Cube(hall, "Pared", new Vector3(side * 1.05f, .85f, 0), new Vector3(.3f, 1.7f, 4.8f), f.Steel, true);
        Cube(hall, "Dintel", new Vector3(0, 1.83f, .78f), new Vector3(2.4f, .25f, 1.25f), f.Trim, true);
        Pickup(t, resources[4], new Vector3(5.93f, 0, 4.4f), 1, 4);
    }

    void BuildHangar(Transform t)
    {
        boarding = modular.PlaceShip(t, new Vector3(0, 0, -3.9f), false);
        var ship = boarding.Ship.gameObject;
        var controller = boarding.Ship;
        f.Text(t, "E / EMBARQUE", new Vector3(0, .08f, -8.0f), .35f, warningColor, 78);
        for (int i = -3; i <= 3; i++)
        {
            Cube(t, "Banda de aproximación", new Vector3(i * .69f, .012f, -3.7f), new Vector3(.45f, .022f, .11f), f.Orange);
            Cube(t, "Banda de aproximación", new Vector3(i * .69f, .012f, -8.45f), new Vector3(.45f, .022f, .11f), f.Orange);
        }
        f.Text(t, "WASD VUELO · ESPACIO FRENO · E ESTACIONAR / DESEMBARCAR\nF REPOSTAR · T REPARAR · H CURAR",
            new Vector3(0, .06f, -1.5f), .3f, labelColor, 75);
        foreach (int side in new[] { -1, 1 })
        {
            Cube(t, "Guía de seguridad", new Vector3(side * 3.9f, .07f, -3.9f), new Vector3(.15f, .14f, 4.3f), f.Cyan);
            Cube(t, "Pilar de impacto", new Vector3(side * 6.4f, 2.05f, -3.9f), new Vector3(.85f, 4.1f, 1.8f), f.Rust, true);
            Cube(t, "Remate de pilar", new Vector3(side * 6.4f, 4.14f, -3.9f), new Vector3(.94f, .13f, 1.85f), f.Orange);
        }
        Cube(t, "Barrera de estabilización", new Vector3(7.3f, 9.5f, -3.9f), new Vector3(.5f, 4.5f, 1.8f), f.Cyan, true);
        var target = Cube(t, "Blanco orbital", new Vector3(-9.5f, 6.9f, -3.9f), new Vector3(1.2f, 1.75f, 1.75f), f.Orange, true);
        target.AddComponent<PlaygroundShipTarget>();
        var routeRoot = Group(t, "Circuito de vuelo y recarga", Vector3.zero);
        flightRoute = routeRoot.gameObject.AddComponent<RocketRoute>();
        var checkpoints = new List<RocketRouteCheckpoint>();
        for (int i = 0; i < 2; i++)
        {
            var checkpoint = Instance(Load<GameObject>("Ruta/Prefabs/Baliza.prefab"), routeRoot, $"Baliza {i + 1}",
                new Vector3(i * 1.2f, 5.4f + 7.1f * i, -3.9f));
            checkpoint.transform.localScale = new Vector3(.73f, .65f, 1);
            var component = checkpoint.GetComponent<RocketRouteCheckpoint>();
            component.Configure(flightRoute, checkpoint.GetComponentsInChildren<Renderer>(), f.Cyan, f.Lime);
            checkpoints.Add(component);
        }
        var refill = Instance(Load<GameObject>("Ruta/Prefabs/Recarga.prefab"), routeRoot, "Recarga de vuelo",
            new Vector3(0, 8.9f, -3.9f));
        refill.transform.localScale = Vector3.one * .67f;
        var pickup = refill.GetComponent<RocketFuelPickup>();
        pickup.Configure(flightRoute, refill.transform.Find("Visual"), 35);
        flightRoute.Configure(controller, checkpoints.ToArray(), new[] { pickup },
            new Bounds(new Vector3(0, 13, ship.transform.position.z), new Vector3(44, 29, 8)));
        Set(flightRoute, "mostrarAyuda", false);
        Set(flightRoute, "detenerNaveAlCompletar", false);
        foreach (Transform part in t)
            if (part.name == "Pilar de impacto") part.gameObject.AddComponent<RocketRouteObstacle>().Configure(flightRoute);
        var station = t.GetComponent<PlaygroundStation>();
        Set(station, "enemies", new[] { Slot(t, penitents[0], new Vector3(5.4f, .09f, -3.15f), false) });
        AddInventoryStation(t);
        TradingStations.Playground(t, f.Steel, f.Trim, f.Cyan, f.Orange);
    }

    void BuildShipGallery(Transform t)
    {
        f.Text(t, "CARGUERO MODULAR / T1 → T5\nF1: CONFIGURAR, PROBAR Y GUARDAR", new Vector3(0, .05f, -5.5f),
            .40f, labelColor, 75);
        for (int tier = 1; tier <= 5; tier++)
        {
            var p = new Vector3((tier - 1) % 3 * 5.45f - 5.45f, .47f, tier <= 3 ? -.6f : 5.02f);
            var podium = Group(t, ShipUpgradeCatalog.TierNames[tier - 1], p);
            Cube(podium, "Plinto", -Up * .27f, new Vector3(5.16f, .4f, 3.6f), f.Trim, true);
            var ship = Instance(modular.Catalog.PreviewPrefab.gameObject, podium, $"T{tier}", Up * .28f);
            ship.transform.localScale = Vector3.one * .58f;
            ship.transform.localRotation = Quaternion.Euler(0, -21, 0);
            var display = ship.AddComponent<PlaygroundShipDisplay>();
            Set(display, "catalog", modular.Catalog);
            Set(display, "tier", tier);
            f.Text(t, $"T{tier} / {ShipUpgradeCatalog.TierNames[tier - 1]}", p + new Vector3(0, -.01f, -1.94f),
                .31f, labelColor, 70);
        }
    }

    Animation Hatch(Transform parent)
    {
        var fuselage = ModelBounds(parent.Find("Visual_Cohete_Voxel"), "01_");
        var anchor = parent.InverseTransformPoint(new Vector3(fuselage.center.x, fuselage.center.y, fuselage.min.z - .04f));
        var root = Group(parent, "Escotilla exterior", anchor);
        var leaf = Group(root, "Hoja", Vector3.zero);
        Cube(leaf, "Panel de escotilla", Vector3.zero, new Vector3(.42f, .49f, .12f), f.Steel);
        Cube(leaf, "Identificación", new Vector3(0, .075f, -.07f), new Vector3(.26f, .083f, .05f), f.Cyan);
        var clips = new[]
        {
            SaveHatch("Abrir", 0, 0, .12f, .05f, .54f, .48f),
            SaveHatch("Embarque", 0, 0, .28f, .48f, .49f, .48f, .88f, 0)
        };
        return f.AddAnimation(root, clips);
    }

    static AnimationClip SaveHatch(string name, params float[] timeline)
    {
        var clip = new AnimationClip { name = name, legacy = true, wrapMode = WrapMode.ClampForever };
        Curve(clip, "Hoja", "m_LocalPosition.y", timeline);
        return Save(clip, $"{Lab}/Assets/Escotilla/{name}.anim");
    }

    Transform Console(Transform parent, string name, Vector3 position, Material accent)
    {
        var t = Group(parent, name, position + Up * .85f);
        Cube(t, "Base del terminal", new Vector3(0, -.44f, 0), new Vector3(.68f, .82f, .53f), f.Steel, true);
        Cube(t, "Consola", new Vector3(0, .17f, 0), new Vector3(1.08f, .40f, .72f), f.Trim, true);
        Cube(t, "Pantalla", new Vector3(0, .22f, -.37f), new Vector3(.84f, .16f, .04f), accent);
        Trigger(t, new Vector3(1.35f, 1.1f, 1.25f));
        f.Text(t, name, new Vector3(0, .58f, -.12f), .30f, labelColor);
        return t;
    }

    void Crate(Transform t, Vector3 position, Material accent)
    {
        Cube(t, "Contenedor modular", position + Up * .42f, new Vector3(.94f, .84f, .88f), f.Steel, true);
        Cube(t, "Tapa con banda", position + Up * .84f, new Vector3(1, .095f, .94f), f.Trim);
        Cube(t, "Retén codificado", position + new Vector3(0, .57f, -.45f), new Vector3(.29f, .15f, .045f), accent);
    }

    void BuildResources(Transform parent)
    {
        for (int i = 0; i < 7; i++)
        {
            var p = new Vector3((i % 4 - 1.5f) * 3.6f, 0, i < 4 ? -.8f : 3.5f);
            Cube(parent, "Bandeja de extracción", p + Up * .09f, new Vector3(2.15f, .18f, 1.45f), f.Trim, true);
            Pickup(parent, resources[i], p + Up * .19f, i % 3 + 1, i);
            f.Text(parent, resources[i].nombre, p + new Vector3(0, .11f, -1.14f), .28f, resources[i].color, 75);
        }
    }

    void Pickup(Transform parent, ResourceDefinition definition, Vector3 position, int amount, int model)
    {
        var t = Group(parent, definition.nombre, position + Up * .57f);
        Trigger(t, new Vector3(1.23f, 1.2f, 1.23f));
        var pickup = t.gameObject.AddComponent<ResourcePickup>();
        Set(pickup, "resource", definition);
        Set(pickup, "amount", amount);
        var visual = Group(t, "Muestra recolectable", Up * -.56f);
        PickupVisual(visual, model);
    }

    void PickupVisual(Transform visual, int model)
    {
        if (model >= 7)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(EquipmentPath(model));
            Instance(prefab, visual, resources[model].nombre, Vector3.zero);
            return;
        }
        switch (model)
        {
            case 0: Model(visual, "Mineral cortado", "Asteroide_Mineral", Vector3.zero, 1.0f); break;
            case 1: Model(visual, "Recorte orbital", "Satelite_Chatarra", Vector3.zero, 1.06f); break;
            case 2: Model(visual, "Grupo cristalino", "Cristales_Voxel", Vector3.zero, 1.0f); break;
            case 3: Capsule(visual, Vector3.zero); break;
            case 4:
                Cube(visual, "Zócalo de circuito", new Vector3(0, .23f, 0), new Vector3(.61f, .36f, .61f), f.Steel);
                Cube(visual, "Chip óptico", new Vector3(0, .45f, 0), new Vector3(.28f, .14f, .28f), f.Cyan);
                for (int i = -1; i <= 1; i++)
                    Cube(visual, "Contacto", new Vector3(i * .17f, .30f, -.32f), new Vector3(.085f, .09f, .12f), f.Ivory);
                break;
            case 5:
                Cube(visual, "Cuerpo de mantenimiento", Up * .26f, new Vector3(.72f, .47f, .49f), f.Ivory);
                Cube(visual, "Marca horizontal", new Vector3(0, .28f, -.26f), new Vector3(.30f, .075f, .038f), f.Lime);
                Cube(visual, "Marca vertical", new Vector3(0, .28f, -.27f), new Vector3(.075f, .28f, .038f), f.Lime);
                break;
            case 6: Model(visual, "Núcleo estratificado", "Roca_Estratificada", Vector3.zero, .84f); break;
        }
    }

    void BuildEquipmentVisual(Transform visual, int model)
    {
        switch (model)
        {
            case 7:
                Cube(visual, "Estuche médico", Up * .26f, new Vector3(.52f, .49f, .38f), f.Ivory);
                Cube(visual, "Banda de sellado", Up * .48f, new Vector3(.55f, .12f, .40f), f.Steel);
                Cube(visual, "Cruz horizontal", new Vector3(0, .27f, -.20f), new Vector3(.32f, .10f, .045f), f.Lime);
                Cube(visual, "Cruz vertical", new Vector3(0, .27f, -.20f), new Vector3(.10f, .32f, .045f), f.Lime);
                break;
            case 8:
                Cube(visual, "Carcasa del escáner", Up * .29f, new Vector3(.35f, .54f, .24f), f.Orange);
                Cube(visual, "Panel de señal", new Vector3(0, .37f, -.13f), new Vector3(.25f, .20f, .04f), f.Steel);
                Cube(visual, "Lectura cian", new Vector3(0, .39f, -.158f), new Vector3(.17f, .095f, .03f), f.Cyan);
                Cube(visual, "Antena", new Vector3(.11f, .64f, .05f), new Vector3(.07f, .24f, .07f), f.Steel);
                break;
            case 9:
                Cube(visual, "Base de baliza", Up * .12f, new Vector3(.48f, .20f, .48f), f.Steel);
                Cube(visual, "Emisor", Up * .32f, new Vector3(.31f, .27f, .31f), f.Crystal);
                Cube(visual, "Tope del emisor", Up * .47f, new Vector3(.22f, .11f, .22f), f.Trim);
                Cube(visual, "Testigo", new Vector3(0, .12f, -.25f), new Vector3(.23f, .07f, .03f), f.Cyan);
                break;
        }
    }

    void Capsule(Transform t, Vector3 p)
    {
        Cube(t, "Cámara sellada", p + Up * .42f, new Vector3(.44f, .61f, .41f), f.Fuel);
        foreach (float height in new[] { .12f, .73f })
            Cube(t, "Tapa de cápsula", p + Up * height, new Vector3(.55f, .16f, .52f), f.Steel);
        Cube(t, "Testigo de nivel", p + new Vector3(0, .4f, -.218f), new Vector3(.12f, .36f, .04f), f.Ivory);
    }

    void Model(Transform parent, string title, string model, Vector3 position, float size)
    {
        var pivot = Group(parent, title, position);
        var go = Instance(Load<GameObject>($"Ambiente/Obstaculos/Prefabs/{model}.prefab"), pivot, model, Vector3.zero);
        foreach (var c in go.GetComponentsInChildren<Collider>()) c.enabled = false;
        var visible = go.GetComponentsInChildren<Renderer>();
        Bounds bounds = visible[0].bounds;
        foreach (var r in visible.Skip(1)) bounds.Encapsulate(r.bounds);
        float scale = size / Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
        pivot.localScale = Vector3.one * scale;
        go.transform.localPosition = (pivot.position - bounds.center) + Up * bounds.extents.y;
    }

    PlaygroundEnemySlot Slot(Transform parent, GameObject variant, Vector3 position, bool initial = true)
    {
        var slot = Group(parent, $"Punto · {variant.name}", position);
        slot.localRotation = Quaternion.Euler(0, 180, 0);
        var component = slot.gameObject.AddComponent<PlaygroundEnemySlot>();
        Set(component, "prefab", variant.GetComponent<GroundEnemy>());
        Set(component, "spawnOnStart", initial);
        Cube(slot, "Marca de despliegue", new Vector3(0, -.064f, 0), new Vector3(.95f, .04f, .95f), f.Orange);
        return component;
    }

    void BuildArena(PlaygroundStation station, bool combat)
    {
        var t = station.transform;
        foreach (int side in new[] { -1, 1 })
        {
            Cube(t, "Barricada", new Vector3(side * 6.8f, .64f, 1.1f), new Vector3(.44f, 1.28f, 9.9f), f.Steel, true);
            Cube(t, "Señal de barricada", new Vector3(side * 6.8f, 1.29f, 1.1f), new Vector3(.51f, .07f, 9.9f), f.Orange);
        }
        Cube(t, "Protección de fondo", new Vector3(0, .62f, 6.45f), new Vector3(13.6f, 1.24f, .42f), f.Steel, true);
        if (combat)
        {
            Crate(t, new Vector3(-3.6f, 0, -1.2f), f.Cyan);
            Crate(t, new Vector3(3.6f, 0, 1.65f), f.Orange);
        }
        f.Text(t, combat ? CombatContent.CombatSign
            : "ANDROIDES PENITENCIALES\nF1 · DESPLIEGUE Y CONTROL DE IA", new Vector3(0, .055f, -4.5f), .34f, warningColor, 77);
        var slots = new PlaygroundEnemySlot[penitents.Length];
        for (int i = 0; i < penitents.Length; i++)
        {
            Vector3 line = new Vector3((i % 3 - 1) * 4.35f, .09f, i < 3 ? .3f : 4.2f);
            slots[i] = Slot(t, penitents[i], line);
            if (!combat) f.Text(t, PenitentLabels[i], line + new Vector3(0, 0, -1.35f), .31f, labelColor, 72);
        }
        Set(station, "enemies", slots);
        if (combat) ConfigureCombatRange(station);
    }

    internal static void ConfigureCombatRange(PlaygroundStation station)
    {
        var positions = new[]
        {
            new Vector3(-2.9f, .09f, .95f), new Vector3(-4.65f, .09f, 3.7f),
            new Vector3(4.6f, .09f, -.95f), new Vector3(-.6f, .09f, 4.5f),
            new Vector3(2.9f, 1.55f, 3.15f), new Vector3(4.9f, .09f, 5.1f)
        };
        for (int i = 0; i < positions.Length; i++)
        {
            var slot = station.Enemies[i];
            slot.transform.localPosition = positions[i];
            Set(slot, "spawnOnStart", i is 0 or 2 or 4);
        }
        foreach (var sign in station.GetComponentsInChildren<TextMesh>())
            if (sign.text.StartsWith("CLIC IZQ.", StringComparison.Ordinal)) sign.text = CombatContent.CombatSign;

        if (station.transform.Find("Pista 3D") != null) return;
        var range = Group(station.transform, "Pista 3D", Vector3.zero);
        var steel = Load<Material>("Ruta/Materiales/Metal_Oscuro.mat");
        var cyan = Load<Material>("Ruta/Materiales/Baliza_Cian.mat");
        Cube(range, "Escalón bajo", new Vector3(-2.95f, .23f, -3.2f), new Vector3(1.15f, .46f, 1.65f), steel, true);
        Cube(range, "Escalón medio", new Vector3(-4.10f, .47f, -3.2f), new Vector3(1.15f, .94f, 1.65f), steel, true);
        Cube(range, "Plataforma de tiro", new Vector3(-5.52f, .73f, -3.2f), new Vector3(1.69f, 1.46f, 1.65f), steel, true);
        Cube(range, "Borde de la plataforma", new Vector3(-5.52f, 1.47f, -2.42f), new Vector3(1.69f, .02f, .09f), cyan);
        Cube(range, "Cobertura de tiro", new Vector3(.85f, .67f, -.1f), new Vector3(1.48f, 1.34f, .42f), steel, true);
        Cube(range, "Borde de cobertura", new Vector3(.85f, 1.35f, -.1f), new Vector3(1.48f, .02f, .42f), cyan);
    }

    void BuildReview(Transform t, GameObject shipPrefab)
    {
        var panel = Console(t, "VISOR DE CLIPS", new Vector3(0, 0, -3.1f), f.Crystal);
        var review = panel.gameObject.AddComponent<AnimationReview>();
        var tracks = new List<AnimationReview.Track>();
        PreviewActor("Piloto_Rebelde", "Piloto", 0);
        for (int i = 0; i < penitents.Length; i++)
            PreviewActor(Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(penitents[i])), PenitentLabels[i], i + 1);
        var shipPosition = new Vector3(5.7f, 0, 4.25f);
        var shipBay = Group(t, "Nave Expedición", shipPosition + Up * .31f);
        var shipVisual = Object.Instantiate(shipPrefab.transform.Find("Visual_Cohete_Voxel"), shipBay, false);
        shipVisual.name = "Visual_Cohete_Voxel";
        shipVisual.localPosition += Up * (shipBay.position.y - ModelBounds(shipVisual).min.y);
        var hatch = Hatch(shipBay);
        Pedestal(t, shipPosition, "Nave Expedición");
        tracks.Add(Track(hatch, "Nave", AnimationUtility.GetAnimationClips(hatch.gameObject)));
        var door = Door(t, new Vector3(6.2f, .31f, -2.7f), false);
        var motion = door.GetComponentInChildren<Animation>();
        Pedestal(t, new Vector3(6.2f, 0, -2.7f), "Compuerta");
        tracks.Add(Track(motion, "Compuerta", f.DoorClips));
        var data = new SerializedObject(review);
        var array = data.FindProperty("tracks");
        array.arraySize = tracks.Count;
        for (int i = 0; i < tracks.Count; i++)
        {
            var entry = array.GetArrayElementAtIndex(i);
            entry.FindPropertyRelative("label").stringValue = tracks[i].label;
            entry.FindPropertyRelative("target").objectReferenceValue = tracks[i].target;
            var clips = entry.FindPropertyRelative("clips");
            clips.arraySize = tracks[i].clips.Length;
            for (int j = 0; j < clips.arraySize; j++) clips.GetArrayElementAtIndex(j).objectReferenceValue = tracks[i].clips[j];
        }
        data.ApplyModifiedPropertiesWithoutUndo();

        void PreviewActor(string model, string title, int index)
        {
            var p = new Vector3(-5.7f + index % 4 * 3.8f, 0, index < 4 ? .8f : 4.25f);
            Pedestal(t, p, title);
            var pose = Group(t, title, p + Up * .31f);
            pose.localRotation = Quaternion.Euler(0, 164, 0);
            var rig = f.InstantiateModel(model, pose, "Rig voxel").GetComponent<Animation>();
            rig.playAutomatically = false;
            var clips = AnimationUtility.GetAnimationClips(rig.gameObject)
                .Where(clip => !clip.name.StartsWith("__preview__", StringComparison.Ordinal))
                .OrderBy(clip => clip.name == "Idle" ? 0 : 1).ThenBy(clip => clip.name).ToArray();
            tracks.Add(Track(rig, title, clips));
        }
    }

    static AnimationReview.Track Track(Animation target, string label, AnimationClip[] clips) =>
        new() { target = target, label = label, clips = clips };

    void Pedestal(Transform t, Vector3 p, string label)
    {
        Cube(t, "Banco de exposición", p + Up * .145f, new Vector3(2.23f, .29f, 1.6f), f.Trim, true);
        Cube(t, "Tira de banco", p + new Vector3(0, .16f, -.81f), new Vector3(1.65f, .09f, .045f), f.Cyan);
        f.Text(t, label, p + new Vector3(0, .06f, -1.13f), .28f, labelColor, 72);
    }

    void BuildGallery(Transform t)
    {
        var samples = new (string title, string detail, Material material, string model)[]
        {
            ("METAL DE NAVE", "Casco espacial\nPlacas oscuras · atlas pixelado", Load<Material>("Cohete/Materiales/VX_Metal.mat"), null),
            ("ACERO DESGASTADO", "Hangares y ruinas\nRemaches claros · óxido mate", f.Rust, null),
            ("ROCA ALIENÍGENA", "Bioma exterior\nBordes quebrados · estratos", f.Stone, "Roca_Estratificada"),
            ("SUELO CONTAMINADO", "Superficie hostil\nOliva · manchas de basalto", f.Soil, null),
            ("CRISTAL ENERGÉTICO", "Extracción alienígena\nFacetas violetas · brillo local", f.Crystal, "Cristales_Voxel"),
            ("PANEL LUMINOSO", "Guías e interfaces\nCian emisivo · legible en sombra", f.Cyan, null),
            ("COMBUSTIBLE REFINADO", "Almacenamiento presurizado\nÁmbar · bandas oscuras", f.Fuel, null),
            ("MINERAL CRUDO", "Prospección\nVetas cálidas en matriz oscura", f.Ore, "Asteroide_Mineral")
        };
        for (int i = 0; i < samples.Length; i++)
        {
            var sample = samples[i];
            var p = new Vector3((i % 4 - 1.5f) * 3.72f, 0, i < 4 ? -1.8f : 3.9f);
            var swatch = Group(t, sample.title, p);
            Cube(swatch, "Peana", new Vector3(0, .17f, 0), new Vector3(2.6f, .34f, 1.85f), f.Trim, true);
            Cube(swatch, "Panel de ficha", new Vector3(0, 1.32f, .91f), new Vector3(2.95f, .92f, .14f), f.Steel);
            f.Text(swatch, sample.title, new Vector3(0, 1.57f, .827f), .238f, labelColor);
            f.Text(swatch, sample.detail, new Vector3(0, 1.20f, .825f), .19f, new Color(.85f, .89f, .95f));
            if (sample.model != null) Model(swatch, "Muestra in situ", sample.model, new Vector3(0, .35f, -.37f), 1.45f);
            else if (i == 6) Capsule(swatch, new Vector3(0, .35f, -.27f));
            else
            {
                Cube(swatch, "Material base", new Vector3(0, .57f, -.34f), new Vector3(1.56f, .44f, .81f), sample.material);
                for (int j = -2; j <= 2; j++)
                    Cube(swatch, "Detalle voxel", new Vector3(j * .28f, .82f, -.31f + (j % 2) * .16f),
                        new Vector3(.18f, .10f + (j + 2) * .025f, .26f), i == 3 ? f.Stone : f.Steel);
            }
        }
        f.Text(t, "MUESTRAS  /  PALETA DE PRODUCCIÓN", new Vector3(0, .075f, -4.2f), .39f, labelColor, 77);
    }

    void BuildSystems(Transform t)
    {
        var door = Door(t, new Vector3(0, 0, 1.2f), true);
        var panel = Console(t, "ESTADO DE SISTEMAS", new Vector3(-2.7f, 0, -1.9f), f.Lime);
        var terminal = panel.gameObject.AddComponent<StatusTerminal>();
        Set(terminal, "door", door.GetComponent<SlidingDoor>());
        Set(terminal, "ship", boarding.Ship);
        var checkpoint = Group(t, "Registro de retorno", new Vector3(0, 0, 4.6f));
        var trigger = Trigger(checkpoint, new Vector3(2.85f, 1.9f, 2.0f), Up);
        trigger.gameObject.AddComponent<Rigidbody>().isKinematic = true;
        var feature = checkpoint.gameObject.AddComponent<GroundCheckpoint>();
        Set(feature, "arrival", Group(checkpoint, "Reaparición segura", new Vector3(0, .09f, 1.3f)));
        Set(feature, "indicator", Cube(checkpoint, "Indicador de captura", Up * .055f, new Vector3(2.68f, .11f, 1.85f),
            f.Cyan).GetComponent<Renderer>());
        Set(feature, "idle", f.Cyan);
        Set(feature, "reached", f.Lime);
        f.Text(t, "CRUZA PARA GUARDAR EL PUNTO DE RETORNO", new Vector3(0, .09f, 3.1f), .26f, labelColor, 77);
        foreach (int side in new[] { -1, 1 })
            Cube(t, "Tabique de interbloqueo", new Vector3(side * 3.67f, .96f, 1.2f), new Vector3(4.9f, 1.92f, .37f), f.Trim, true);
        Pickup(t, resources[5], new Vector3(3.9f, 0, 3.55f), 1, 5);
    }

    Transform Door(Transform t, Vector3 p, bool interactive)
    {
        var root = Group(t, "Compuerta de interbloqueo", p + Up * 1.05f);
        foreach (int side in new[] { -1, 1 })
            Cube(root, "Marco", new Vector3(side * 1.09f, .20f, 0), new Vector3(.21f, 2.50f, .52f), f.Steel, interactive);
        Cube(root, "Carril superior", new Vector3(0, 1.31f, 0), new Vector3(2.42f, .31f, .48f), f.Trim, interactive);
        var leaf = Group(root, "Hoja", Vector3.zero);
        Cube(leaf, "Hoja blindada", Vector3.zero, new Vector3(2.03f, 2.1f, .28f), f.Steel, interactive);
        Cube(leaf, "Estado luminoso", new Vector3(0, .34f, -.158f), new Vector3(1.72f, .10f, .044f), f.Cyan);
        Cube(leaf, "Estado posterior", new Vector3(0, .34f, .158f), new Vector3(1.72f, .10f, .044f), f.Cyan);
        var motion = f.AddAnimation(root, f.DoorClips);
        if (interactive)
        {
            var door = root.gameObject.AddComponent<SlidingDoor>();
            Set(door, "motion", motion);
            Set(door, "closedVolume", Trigger(root, new Vector3(2.03f, 2.1f, .39f)));
            Set(door, "sound", f.Speaker(root, f.Servo));
        }
        return root;
    }
}

internal sealed class PlaygroundBuildGuard : IProcessSceneWithReport
{
    public int callbackOrder => 0;

    public void OnProcessScene(Scene scene, BuildReport report)
    {
        if (scene.path == PlaygroundBuilder.ScenePath && report != null &&
            (report.summary.options & BuildOptions.Development) == 0)
            throw new BuildFailedException("Overborne_DeveloperPlayground requiere una Development Build.");
    }
}
