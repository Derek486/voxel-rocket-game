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
    internal const string ScenePathIV = Root + "/Escenas/Overborne_ChapterIV.unity";

    [MenuItem("Overborne/Capítulo IV/Regenerar escena de campaña")]
    public static void BuildIV()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        new ChapterBuilder().BuildSceneIV();
    }

    [MenuItem("Overborne/Capítulo IV/Abrir")]
    static void OpenIV()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePathIV);
    }

    void BuildSceneIV()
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
        session = Group(null, "Capítulo IV · Estado y navegación", Vector3.zero).gameObject.AddComponent<ChapterSession>();

        var locations = new[]
        {
            LocationIV(0, "alpha", "Estación Alfa", new(.30f,.70f), new(-12,8,0),
                "PILOTO · Estación Alfa: 3 plataformas defensivas. Compra tus potenciadores aquí antes de zarpar.",
                "Supera las 3 fases de combate, adquiere los potenciadores y despeja el perímetro hacia Beta."),
            LocationIV(1, "beta", "Estación Beta", new(.70f,.50f), new(-4,8,0),
                "PILOTO · Estación Beta: Órbitas hostiles de combate espacial. Despeja el enjambre para obtener el pase al Núcleo.",
                "Aniquila la horda espacial y activa la baliza central para abrir la ruta al Núcleo."),
            LocationIV(2, "core", "El Núcleo", new(.50f,.30f), new(-4,8,0),
                "OUTCAST · El Núcleo Final: Base alienígena masiva. Sobrevive a las hordas supremas, rescata a Ren y efectúa el sacrificio.",
                "Derrota la horda suprema definitiva, libera a Ren y abre el Umbral de escape.", true)
        };

        StationAlfaIV(locations[0]);
        StationBetaIV(locations[1]);
        StationCoreIV(locations[2]);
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
        Set(crew, "panels", PanelsIV());
        Set(crew, "inventoryFeedback", Load<AudioClip>("Gameplay/Content/Servo.wav"));

        Set(session, "ship", boarding.Systems);
        Set(session, "crew", crew);
        Set(session, "backdrop", Diorama(rig, catalog));
        session.ConfigureGraph(locations, new[]
        {
            Route(0,1,15), Route(1,2,25)
        });
        ChapterRoute Route(int from, int to, float fuel) => new() { From = locations[from], To = locations[to], Fuel = fuel };

        EditorUtility.SetDirty(session);
        if (!EditorSceneManager.SaveScene(scene, ScenePathIV)) throw new IOException(ScenePathIV);
        var chapter = new EditorBuildSettingsScene(ScenePathIV, true);
        EditorBuildSettings.scenes = new[] { chapter }.Concat(EditorBuildSettings.scenes.Where(entry =>
            entry.path != ScenePathIV)).ToArray();
        AssetDatabase.SaveAssets();
    }

    ChapterLocation LocationIV(int index, string id, string title, Vector2 chart, Vector3 entry, string arrival, string objective, bool final = false)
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
        zone.safeFoot = Group(root, "Punto seguro exterior", new Vector3(-4, .09f, Walkway));
        zone.parallaxLayers = BuildSky(root, id, Skies[index], index == 0);
        zone.final = final;
        return zone;
    }

    void StationAlfaIV(ChapterLocation zone)
    {
        var t = zone.transform;
        Dock(zone, -4, 0);

        Deck(t, 5, 28, 0);
        TradingStations.Vesper(t, steel, trim, cyan, amber);
        Sign(t, "ESTACIÓN ALFA   /   TIENDA DE POTENCIADORES Y PLATAFORMA 1", 8, 3.3f, 2.68f, cyan);
        Supply(zone, "botiquín-1", "medkit", 3, 10, 0);
        Supply(zone, "combustible-1", "fuel", 3, 16, 0);
        Supply(zone, "reparación-1", "repair", 2, 22, 0);
        for (int i = 0; i < 4; i++) EnemyIV(zone, $"fase1-vigia-{i}", "Penitent_Watcher", 14 + i * 3.5f, 0, EnemyRank.Unit);
        for (int i = 0; i < 2; i++) EnemyIV(zone, $"fase1-flagelante-{i}", "Penitent_Flagellant", 20 + i * 4f, 0, EnemyRank.Veteran);

        Deck(t, 31, 56, 0.8f);
        Bulkheads(t, 30, 55, 7.4f, 5.2f, rust, amber);
        Sign(t, "SECTOR DE DEFENSA 2", 34, 3.8f, 2.68f, amber);
        Supply(zone, "circuitos-2", "electronics", 8, 38, 0.8f);
        Supply(zone, "mineral-2", "ore", 10, 46, 0.8f);
        for (int i = 0; i < 3; i++) EnemyIV(zone, $"fase2-incensario-{i}", "Penitent_Censer", 33 + i * 5f, 0.8f, EnemyRank.Veteran);
        for (int i = 0; i < 4; i++) EnemyIV(zone, $"fase2-flotante-{i}", "Floating_Sentinel", 40 + i * 3.5f, 0.8f, EnemyRank.Commander);

        Deck(t, 59, 88, 1.6f);
        Bulkheads(t, 58, 87, 7.4f, 5.2f, steel, cyan);
        Sign(t, "PLATAFORMA DE SALIDA   /   ZONA DE ZARPE", 62, 4.1f, 2.68f, cyan);
        for (int i = 0; i < 2; i++) EnemyIV(zone, $"fase3-arconte-{i}", "Penitent_Archon", 64 + i * 6f, 1.6f, EnemyRank.Commander);
        for (int i = 0; i < 3; i++) EnemyIV(zone, $"fase3-martir-{i}", "Mechanical_Martyr", 70 + i * 4f, 1.6f, EnemyRank.Elite);

        Cube(t, "Plataforma de salida y baliza de zarpe", new Vector3(84, 1.8f, -4), new Vector3(4.5f, .35f, 2.5f), cyan);
        RelayIV(zone, 85, 1.6f, "ESTACIÓN ALFA · Perímetro despejado. Enlace listo hacia Beta.", signal: true);
    }

    void StationBetaIV(ChapterLocation zone)
    {
        var t = zone.transform;
        Dock(zone, 0, 0);
        Deck(t, -8, 8, 0);
        TradingStations.Vesper(t, steel, trim, cyan, amber);
        Sign(t, "ESTACIÓN BETA   /   MERCADO CENTRAL Y ÓRBITA", 0, 3.5f, 2.68f, violet);

        RelayIV(zone, 5, 0, "ESTACIÓN BETA · Órbita hostil. Elimina a todo enemigo en el espacio exterior para activar la baliza de salto hacia El Núcleo.", signal: true);

        for (int i = 0; i < 22; i++)
        {
            float x = -90 + i * 8.5f;
            if (Mathf.Abs(x) < 14) continue;
            Model(t, "Escombro alienígena orbital", "Satelite_Chatarra", new Vector3(x, 2 + i % 4 * 3f, 5f), 4.2f);
            Hazard(t, "Campo de energía enemiga", new Vector3(x, 4.5f, 0), new Vector3(3f, 1.8f, 2.5f), violet, false, 15);
        }

        for (int i = 0; i < 16; i++)
        {
            float x = -80 + i * 10f;
            if (Mathf.Abs(x) < 16) continue;
            EnemyIV(zone, $"beta-swarm-{i}", "Floating_Sentinel", x, 2f + (i % 3) * 2f, i % 2 == 0 ? EnemyRank.Commander : EnemyRank.Elite);
        }
    }

    void StationCoreIV(ChapterLocation zone)
    {
        var t = zone.transform;
        Dock(zone, -4, 0);

        // --- MEGAPLATAFORMA MASIVA AMPLIADA A 200M ---
        Deck(t, 5, 200, 2.0f);
        Bulkheads(t, 4, 198, 9.2f, 7.0f, rust, amber);

        TradingStations.Vesper(t, steel, trim, amber, violet);
        Sign(t, "EL NÚCLEO   /   BASE SUPREMA - HORDAS Y JEFES FINALES", 8, 4.2f, 2.68f, amber);

        Supply(zone, "core-medkit-1", "medkit", 8, 35, 2.0f);
        Supply(zone, "core-repair-1", "repair", 6, 70, 2.0f);
        Supply(zone, "core-medkit-2", "medkit", 8, 120, 2.0f);
        Supply(zone, "core-repair-2", "repair", 6, 160, 2.0f);

        // Hordas supremas masivas a lo largo de los 200 metros
        for (int i = 0; i < 6; i++) EnemyIV(zone, $"core-watcher-{i}", "Penitent_Watcher", 25 + i * 10f, 2.0f, EnemyRank.Commander);
        for (int i = 0; i < 6; i++) EnemyIV(zone, $"core-censer-{i}", "Penitent_Censer", 50 + i * 11f, 2.0f, EnemyRank.Elite);
        for (int i = 0; i < 6; i++) EnemyIV(zone, $"core-flagellant-{i}", "Penitent_Flagellant", 80 + i * 10f, 2.0f, EnemyRank.Elite);
        for (int i = 0; i < 6; i++) EnemyIV(zone, $"core-arconte-{i}", "Penitent_Archon", 110 + i * 10f, 2.0f, EnemyRank.Elite);
        for (int i = 0; i < 6; i++) EnemyIV(zone, $"core-martir-{i}", "Mechanical_Martyr", 140 + i * 8f, 2.0f, EnemyRank.Elite);

        var containmentCell = Group(t, "Celda de contención de Ren", new Vector3(185, 2.5f, Walkway));
        Cube(containmentCell, "Estructura de la celda", Vector3.zero, new Vector3(2.5f, 3.2f, 2f), violet, true);
        LightAt(containmentCell, new Vector3(0, 1.5f, -1f), Color.cyan, 6, 6);

        Cube(t, "Plataforma de Escape y Cápsula de Emergencia", new Vector3(194, 2.25f, -4), new Vector3(6.5f, .45f, 3.2f), amber);
        RelayIV(zone, 195, 2.0f, "EL NÚCLEO · Ren ha sido liberado de la celda alienígena. La nave está lista pero muy dañada... Solo hay una cápsula de escape para uno. Bel se sacrifica para que Ren escape de regreso a la Tierra. Toma el control de Ren y activa el Umbral para huir.", signal: true, final: true);
    }

    static GameplayPanels PanelsIV()
    {
        var root = Group(null, "Interfaz · campaña IV", Vector3.zero);
        var document = root.gameObject.AddComponent<UIDocument>();
        document.panelSettings = Load<PanelSettings>("DeveloperPlayground/Assets/Gameplay Panels.asset");
        return root.gameObject.AddComponent<GameplayPanels>();
    }

    GroundEnemy EnemyIV(ChapterLocation zone, string id, string prefab, float x, float y, EnemyRank rank, float z = Walkway)
    {
        var brain = Instance(Load<GameObject>($"Gameplay/Content/{prefab}.prefab"), zone.transform, id,
            new Vector3(x, y + .04f, z)).GetComponent<GroundEnemy>();
        var serialized = new SerializedObject(brain);
        serialized.FindProperty("initialRank").intValue = (int)rank;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        zone.encounters = zone.encounters.Append(new ChapterLocation.Encounter { Id = $"{zone.id}-{id}", Enemy = brain }).ToArray();
        return brain;
    }

    void RelayIV(ChapterLocation zone, float x, float y, string text, bool signal = false, bool final = false)
    {
        zone.signal = signal;
        zone.final = final;
        var terminal = Group(zone.transform, "Transmisor", new Vector3(x, y + .86f, Walkway));
        Trigger(terminal, new Vector3(1.65f, 1.65f, 1.25f));
        Cube(terminal, "Monolito de datos", new Vector3(0, -.16f, .33f), new Vector3(.72f, 1.40f, .50f), trim);
        Cube(terminal, "Cristal de interfaz", new Vector3(0, .08f, .05f), new Vector3(.61f, .25f, .07f), final ? violet : cyan);
        var relay = terminal.gameObject.AddComponent<ChapterRelay>();
        Set(relay, "chapter", session);
        Set(relay, "location", zone);
        Set(relay, "transmission", text);
    }
}
