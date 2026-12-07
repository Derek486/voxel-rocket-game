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
    const string ArtPath = Root + "/Chapter/Art";
    const float Walkway = -4f;
    static readonly Color[] Skies =
    {
        new(.20f,.43f,.69f), new(.23f,.48f,.62f), new(.49f,.35f,.63f), new(.62f,.29f,.25f),
        new(.55f,.35f,.26f), new(.26f,.63f,.59f), new(.38f,.26f,.58f)
    };
    Material deck, trim, steel, ivory, rust, amber, cyan, emerald, violet, basalt, ash;
    Dictionary<string, ResourceDefinition> resources;
    ChapterSession session;

    [MenuItem("Overborne/Capítulo I/Regenerar escena de campaña")]
    public static void Build()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        new ChapterBuilder().BuildScene();
    }

    [MenuItem("Overborne/Capítulo I/Abrir")]
    static void Open()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
    }

    void BuildScene()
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
        session = Group(null, "Capítulo I · Estado y navegación", Vector3.zero).gameObject.AddComponent<ChapterSession>();
        var locations = new[]
        {
            Location(0, "orbita", "Órbita terrestre", new(.48f,.84f), new(-12,8,0),
                "PILOTO · Ya no nos siguen. Tengo que encontrar un puerto.",
                "Las balizas de la vieja red aún devuelven el eco de la Tierra."),
            Location(1, "vesper", "Estación Vesper", new(.25f,.65f), new(-4,8,0),
                "VESPER · Puerto automático. Turno de atraque: 9.104 días de demora.",
                "Cruza la galería de carga. El transmisor sigue encendido al otro lado."),
            Location(2, "kael", "Cinturón de Kael", new(.71f,.64f), new(-13,8,0),
                "PILOTO · Un dique minero entre los fragmentos. Aún hay mineral en las vetas.",
                "Revisa el dique inferior y el refugio de prospección al otro lado del corte."),
            Location(3, "neral", "Neral", new(.18f,.37f), new(-4,8,0),
                "PILOTO · Las luces se mueven con el viento… No, caminan.",
                "Asciende hasta el observatorio a través de las terrazas. Silencia la patrulla."),
            Location(4, "k17", "Sector K-17", new(.48f,.42f), new(-4,8,0),
                "SISTEMA · K-17. Evacuación registrada. Cuadrilla de cierre: sin confirmar.",
                "Sigue los conductos de emergencia hasta la sala de registros."),
            Location(5, "eryon", "Eryon", new(.79f,.36f), new(-4,8,0),
                "PILOTO · Esas estructuras son más antiguas que cualquier señal humana.",
                "Cruza los emisores entre pulsos y alcanza el archivo al otro lado del santuario."),
            Location(6, "nox", "Umbral de Nox", new(.46f,.19f), new(-4,8,0),
                "OUTCAST · Transmisión aceptada. Algo se está preparando para recibirnos.",
                "Cruza el puente roto. Abre el Umbral cuando ya no queden centinelas.")
        };
        Orbit(locations[0]);
        Vesper(locations[1]);
        Kael(locations[2]);
        Neral(locations[3]);
        K17(locations[4]);
        Eryon(locations[5]);
        Nox(locations[6]);
        foreach (var location in locations) location.gameObject.SetActive(false);

        var shipBuilder = new ShipBuilder(factory, catalog.Resources);
        var boarding = shipBuilder.PlaceShip(null, new Vector3(2290, 0, 0), false);
        // CrewSession sets the target on the same rig for exterior, cockpit and cabin.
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
        var cabin = Group(null, "Camarote · corte de cubierta", new Vector3(2210, 0, 0));
        shipBuilder.BuildCabin(cabin, boarding);
        BuildSky(cabin, "camarote", new Color(.21f,.31f,.45f), false);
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
        Set(session, "backdrop", Diorama(rig, catalog));
        session.ConfigureGraph(locations, new[]
        {
            Route(0,1,14), Route(0,2,18), Route(1,3,16), Route(1,4,23), Route(2,4,17),
            Route(2,5,24), Route(3,6,21), Route(4,6,25), Route(5,6,26)
        });
        ChapterRoute Route(int from, int to, float fuel) => new() { From = locations[from], To = locations[to], Fuel = fuel };

        EditorUtility.SetDirty(session);
        if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException(ScenePath);
        var chapter = new EditorBuildSettingsScene(ScenePath, true);
        EditorBuildSettings.scenes = new[] { chapter }.Concat(EditorBuildSettings.scenes.Where(entry =>
            entry.path != ScenePath && entry.path != Root + "/Escenas/Overborne.unity" &&
            entry.path != PlaygroundBuilder.ScenePath)).ToArray();
        AssetDatabase.SaveAssets();
    }

    ChapterLocation Location(int index, string id, string title, Vector2 chart, Vector3 entry, string arrival, string objective)
    {
        var root = Group(null, title, Vector3.right * index * 300);
        var zone = root.gameObject.AddComponent<ChapterLocation>();
        zone.id = id;
        zone.title = title;
        zone.arrival = arrival;
        zone.objective = objective;
        zone.chartPosition = chart;
        zone.chartBody = BodyIcon(id, index);
        zone.entry = Group(root, "Punto de llegada en vuelo", entry);
        zone.entry.localRotation = Quaternion.Euler(0, 0, -90);
        zone.safeFoot = Group(root, "Punto seguro exterior", new Vector3(index == 2 ? -13 : -4, .09f, Walkway));
        zone.parallaxLayers = BuildSky(root, id, Skies[index], index is 0 or 3 or 5);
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
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name, color = color };
        material.SetFloat("_Smoothness", .14f);
        if (glow > 0)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * glow);
        }
        return Save(material, $"{ArtPath}/{name}.mat");
    }

    static GroundEnemy Enemy(ChapterLocation zone, string id, string prefab, float x, float y, EnemyRank rank, float z = Walkway)
    {
        var brain = Instance(Load<GameObject>($"Gameplay/Content/{prefab}.prefab"), zone.transform, id,
            new Vector3(x, y + .04f, z)).GetComponent<GroundEnemy>();
        var serialized = new SerializedObject(brain);
        serialized.FindProperty("initialRank").intValue = (int)rank;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        zone.encounters = zone.encounters.Append(new ChapterLocation.Encounter { Id = $"{zone.id}-{id}", Enemy = brain }).ToArray();
        return brain;
    }

    void Relay(ChapterLocation zone, float x, float y, string text, bool signal = false, bool final = false)
    {
        zone.signal = signal;
        zone.final = final;
        var terminal = Group(zone.transform, "Transmisor", new Vector3(x, y + .86f, Walkway));
        Trigger(terminal, new Vector3(1.65f, 1.65f, 1.25f));
        Cube(terminal, "Monolito de datos", new Vector3(0, -.16f, .33f), new Vector3(.72f, 1.40f, .50f), trim);
        Cube(terminal, "Cristal de interfaz", new Vector3(0, .08f, .05f), new Vector3(.61f, .25f, .07f), final ? violet : cyan);
        LightAt(terminal, new Vector3(0, .4f, -.55f), final ? new Color(.65f,.38f,1) : Color.cyan, 3, 4);
        var relay = terminal.gameObject.AddComponent<ChapterRelay>();
        Set(relay, "chapter", session);
        Set(relay, "location", zone);
        Set(relay, "transmission", text);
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
