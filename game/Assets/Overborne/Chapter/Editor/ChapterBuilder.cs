using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using static PlaygroundFactory;
using Object = UnityEngine.Object;

internal sealed partial class ChapterBuilder
{
    internal const string ScenePath = Root + "/Escenas/Overborne_ChapterI.unity";
    internal const string SceneryDirectory = Root + "/Escenas/Expedicion";
    const string ArtPath = Root + "/Chapter/Art";
    const float Walkway = -4f;
    static readonly Color[] Skies =
    {
        new(.20f,.43f,.69f), new(.23f,.48f,.62f), new(.49f,.35f,.63f), new(.62f,.29f,.25f),
        new(.55f,.35f,.26f), new(.26f,.63f,.59f), new(.38f,.26f,.58f),
        new(.85f,.47f,.27f), new(.64f,.23f,.18f), new(.48f,.19f,.65f),
        new(.14f,.37f,.66f), new(.26f,.55f,.63f)
    };
    Material deck, trim, steel, ivory, rust, amber, cyan, emerald, violet, basalt, ash;
    Dictionary<string, ResourceDefinition> resources;
    ChapterSession session;

    [MenuItem("Overborne/Campaña/Regenerar escena")]
    public static void Build()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        new ChapterBuilder().BuildScene();
    }

    [MenuItem("Overborne/Campaña/Abrir")]
    static void Open()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
    }

    internal static void VesperSlice() => new ChapterBuilder().BuildScene(true);

    partial void Populate(ref ChapterLocation[] nodes);

    void BuildScene(bool slice = false)
    {
        Directory.CreateDirectory(ArtPath);
        AssetDatabase.Refresh();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.47f, .58f, .69f);
        RenderSettings.ambientEquatorColor = new Color(.24f, .3f, .42f);
        RenderSettings.ambientGroundColor = new Color(.16f, .16f, .25f);
        var sun = Group(null, "Luz de estrella", Vector3.zero).gameObject.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(.74f, .85f, 1);
        sun.intensity = 1.65f;
        sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(39, -25, -15);

        deck = Paint("Cubierta petróleo", new(.12f,.19f,.25f));
        trim = Paint("Acero desaturado", new(.27f,.42f,.47f));
        steel = Paint("Hierro azul", new(.065f,.093f,.15f));
        ivory = Paint("Marfil gastado", new(.54f,.57f,.55f));
        rust = Paint("Metal rojizo", new(.47f,.22f,.17f));
        amber = Paint("Ámbar de baliza", new(.93f,.49f,.16f), .9f);
        cyan = Paint("Cian de atraque", new(.22f,.82f,.92f), 1.2f);
        emerald = Paint("Mineral ionizado", new(.22f,.86f,.65f), .95f);
        violet = Paint("Campo penitente", new(.63f,.32f,.89f), 1.15f);
        basalt = Paint("Roca azul oscura", new(.15f,.18f,.25f));
        ash = Paint("Estrato oxidado", new(.33f,.24f,.27f));

        var factory = new PlaygroundFactory { Deck = deck, Steel = steel, Orange = rust, Trim = trim,
            Cyan = cyan, Lime = emerald, Font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") };
        var catalog = Load<ShipUpgradeCatalog>("Gameplay/Content/Nave/Catalogo.asset");
        resources = catalog.Resources.ToDictionary(resource => resource.id);
        session = Group(null, "Overborne · Estado y navegación", Vector3.zero).gameObject.AddComponent<ChapterSession>();
        var vesper = Location(1, "vesper", "Vesper", new(.49f,.79f), slice ? new(-4,4,0) : new(-36,13,0));
        Vesper(vesper);
        var kael = Location(2, "kael", "Restos de Kael", new(.74f,.75f), new(-13,8,0));
        Kael(kael);
        var locations = new[] { vesper, kael };
        if (!slice) Populate(ref locations);
        else Transit(vesper, new Vector3(35,13,0));
        foreach (var location in locations) location.gameObject.SetActive(false);

        var shipBuilder = new ShipBuilder(factory, catalog.Resources);
        var boarding = shipBuilder.PlaceShip(null, new Vector3(2290, 0, 0), false);
        var camera = Group(null, "Cámara ortográfica · 2.5D", Vector3.zero).gameObject.AddComponent<Camera>();
        camera.tag = "MainCamera";
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.orthographic = true;
        camera.orthographicSize = 8;
        camera.nearClipPlane = .1f;
        camera.farClipPlane = 180;
        camera.gameObject.AddComponent<AudioListener>();
        var rig = camera.gameObject.AddComponent<CameraController>();
        Set(rig, "objetivo", boarding.Ship.transform);
        Set(rig, "offset", new Vector3(0, 5.2f, -14.6f));
        Set(rig, "acciones", Load<InputActionAsset>("Configuracion/CoheteFlight.inputactions"));
        var initial = Group(null, "Embarque inicial", new Vector3(2290, 0, -4));
        var player = Instance(Load<GameObject>("Gameplay/Content/Exploradora.prefab"), null, "Piloto Rebelde", initial.position);
        var crew = player.AddComponent<CrewSession>();
        Set(crew, "spawn", initial);
        Set(crew, "initialShip", boarding);
        Set(crew, "beginSeated", true);
        Set(crew, "cameraRig", rig);
        Set(crew, "panels", Panels());
        Set(crew, "inventoryFeedback", Load<AudioClip>("Gameplay/Content/Servo.wav"));

        Set(session, "ship", boarding.Systems);
        Set(session, "crew", crew);
        Set(session, "interfaceSound", Load<AudioClip>("Gameplay/Content/Servo.wav"));
        Set(session, "alarm", Load<AudioClip>("Gameplay/Content/Impacto.wav"));
        Set(session, "backdrop", Diorama(rig, catalog));
        session.ConfigureGraph(locations, locations.Skip(1).Select((to, i) =>
            new ChapterRoute { From = locations[i], To = to }).ToArray());

        EditorUtility.SetDirty(session);
        session.ValidateGraph();
        if (slice) return;
        if (locations.Length != 12) throw new InvalidOperationException("Se requieren doce niveles para generar la campaña.");
        if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException(ScenePath);
        var scenery = SaveScenery(scene, locations);
        if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException(ScenePath);
        var chapter = new EditorBuildSettingsScene(ScenePath, true);
        EditorBuildSettings.scenes = new[] { chapter }.Concat(scenery).ToArray();
        AssetDatabase.SaveAssets();
    }

    static EditorBuildSettingsScene[] SaveScenery(Scene main, ChapterLocation[] locations)
    {
        Directory.CreateDirectory(SceneryDirectory);
        return locations.Select(zone =>
        {
            var scenery = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            var layers = Group(null, "Capas de paralaje", zone.transform.position);
            if (layers.gameObject.scene != scenery) SceneManager.MoveGameObjectToScene(layers.gameObject, scenery);
            foreach (var child in zone.parallaxLayers)
            {
                child.SetParent(null, true);
                SceneManager.MoveGameObjectToScene(child.gameObject, scenery);
                child.SetParent(layers, true);
            }
            zone.parallaxLayers = Array.Empty<Transform>();
            var architecture = zone.transform.Find("Arquitectura y entorno voxel");
            if (architecture != null)
            {
                architecture.SetParent(null, true);
                SceneManager.MoveGameObjectToScene(architecture.gameObject, scenery);
            }
            var path = $"{SceneryDirectory}/{zone.id}.unity";
            if (!EditorSceneManager.SaveScene(scenery, path)) throw new IOException(path);
            SceneManager.SetActiveScene(main);
            EditorSceneManager.CloseScene(scenery, true);
            zone.sceneryScene = path;
            EditorUtility.SetDirty(zone);
            return new EditorBuildSettingsScene(path, true);
        }).ToArray();
    }

    ChapterLocation Location(int index, string id, string title, Vector2 chart, Vector3 entry)
    {
        var root = Group(null, title, Vector3.right * index * 300);
        var zone = root.gameObject.AddComponent<ChapterLocation>();
        zone.id = id;
        zone.title = title;
        zone.chartPosition = chart;
        zone.entry = Group(root, "Punto de llegada en vuelo", entry);
        zone.entry.localRotation = Quaternion.Euler(0, 0, -90);
        zone.safeFoot = Group(root, "Punto seguro exterior", new Vector3(index == 2 ? -13 : -4, .09f, Walkway));
        zone.parallaxLayers = BuildSky(root, id, Skies[index], index is 0 or 3 or 5 or 7 or 10 or 11);
        return zone;
    }

    static GameplayPanels Panels()
    {
        var root = Group(null, "Interfaz · campaña", Vector3.zero);
        var document = root.gameObject.AddComponent<UIDocument>();
        document.panelSettings = Load<PanelSettings>("DeveloperPlayground/Assets/Gameplay Panels.asset");
        return root.gameObject.AddComponent<GameplayPanels>();
    }

    Material Paint(string name, Color color, float glow = 0)
    {
        var existing = AssetDatabase.LoadAssetAtPath<Material>($"{ArtPath}/{name}.mat");
        if (existing && existing.color == color && existing.GetColor("_EmissionColor") == (glow > 0 ? color * glow : Color.black))
            return existing;
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name, color = color };
        material.SetFloat("_Smoothness", .14f);
        if (glow > 0)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * glow);
        }
        return Save(material, $"{ArtPath}/{name}.mat");
    }

    GroundEnemy Enemy(ChapterLocation zone, string id, string prefab, float x, float y, EnemyRank rank,
        float z = Walkway, string beat = null, float delay = 0)
    {
        var brain = Instance(Load<GameObject>($"Gameplay/Content/{prefab}.prefab"), zone.transform, id,
            new Vector3(x, y + .04f, z)).GetComponent<GroundEnemy>();
        var serialized = new SerializedObject(brain);
        serialized.FindProperty("initialRank").intValue = (int)rank;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        var loot = Group(zone.transform, $"Salvamento · {id}", Vector3.zero);
        string material = prefab switch
        {
            "Penitent_Archon" => "crystal", "Mechanical_Martyr" => "basalt",
            "Penitent_Censer" or "Floating_Sentinel" => "electronics", _ => "scrap"
        };
        Supply(zone, "salvamento-" + id, material, (int)rank + 1, x, y, z, loot);
        loot.gameObject.SetActive(false);
        zone.encounters = zone.encounters.Append(new ChapterLocation.Encounter
        {
            Id = $"{zone.id}-{id}", Enemy = brain, Beat = beat ?? zone.id + ".combate", Delay = delay, Salvage = loot.gameObject
        }).ToArray();
        return brain;
    }

    static ChapterBeat Beat(ChapterLocation zone, string id, ChapterAction action, string objective, params string[] lines)
    {
        var beat = new ChapterBeat { id = zone.id + "." + id, action = action, objective = objective, lines = lines };
        zone.beats = zone.beats.Append(beat).ToArray();
        return beat;
    }

    ChapterBeat Relay(ChapterLocation zone, float x, float y, string id, string caption, params string[] lines)
    {
        var parent = id == "auxilio" ? zone.distress.transform : zone.transform;
        var terminal = Group(parent, caption, new Vector3(x, y + .86f, Walkway));
        Trigger(terminal, new Vector3(1.65f, 1.65f, 1.25f));
        Cube(terminal, "Monolito de datos", new Vector3(0, -.16f, .33f), new Vector3(.72f, 1.40f, .50f), trim);
        Cube(terminal, "Cristal de interfaz", new Vector3(0, .08f, .05f), new Vector3(.61f, .25f, .07f), cyan);
        LightAt(terminal, new Vector3(0, .4f, -.55f), Color.cyan, 3, 4);
        var relay = terminal.gameObject.AddComponent<ChapterRelay>();
        Set(relay, "chapter", session);
        Set(relay, "location", zone);
        Set(relay, "beatId", zone.id + "." + id);
        Set(relay, "caption", caption.TrimEnd(' ', '→', '←'));
        if (id == "auxilio") return null;
        var beat = Beat(zone, id, ChapterAction.Interact, caption, lines);
        beat.target = terminal;
        return beat;
    }

    static Light LightAt(Transform parent, Vector3 p, Color color, float power, float range)
    {
        var light = Group(parent, "Luz de ambiente", p).gameObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = power;
        light.range = range;
        return light;
    }
}
