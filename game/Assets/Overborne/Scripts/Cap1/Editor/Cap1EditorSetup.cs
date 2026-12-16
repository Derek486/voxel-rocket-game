using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

/// <summary>
/// Herramienta de Editor para generar las escenas, el grafo de nodos y los assets base del Capítulo I
/// dentro de las carpetas aisladas Cap1/.
/// </summary>
public static class Cap1EditorSetup
{
    const string ScenesFolder = "Assets/Overborne/Escenas/Cap1";
    const string ContentFolder = "Assets/Overborne/Gameplay/Content/Cap1";
    const string NodesFolder = ContentFolder + "/Nodos";
    const string PrefabsFolder = "Assets/Overborne/Prefabs/Cap1";

    const string HubScenePath = ScenesFolder + "/Overborne_Cap1_Hub.unity";
    const string FlightScenePath = ScenesFolder + "/Overborne_Cap1_Flight.unity";
    const string ScavengeScenePath = ScenesFolder + "/Overborne_Cap1_Scavenge.unity";
    const string WavesScenePath = ScenesFolder + "/Overborne_Cap1_Waves.unity";
    const string MerchantScenePath = ScenesFolder + "/Overborne_Cap1_Merchant.unity";
    const string WorkshopScenePath = ScenesFolder + "/Overborne_Cap1_Workshop.unity";
    const string BossScenePath = ScenesFolder + "/Overborne_Cap1_Boss.unity";
    const string MapGraphPath = ContentFolder + "/Cap1_MapGraph.asset";
    const string WaveSetPath = ContentFolder + "/Cap1_WaveSet_Ruinas.asset";
    const string PanelSettingsPath = ContentFolder + "/Cap1PanelSettings.asset";

    [MenuItem("Overborne/Cap1/Crear Escena y Grafo Fase 1")]
    public static void CreatePhase1SceneAndGraph()
    {
        BuildAllCap1Scenes();
    }

    [MenuItem("Overborne/Cap1/Crear Escenas y Grafo (Todas las Fases)")]
    public static void BuildAllCap1Scenes()
    {
        EnsureFolder("Assets/Overborne/Escenas", "Cap1");
        EnsureFolder("Assets/Overborne/Gameplay/Content", "Cap1");
        EnsureFolder(ContentFolder, "Nodos");
        EnsureFolder("Assets/Overborne/Prefabs", "Cap1");

        var panelSettings = EnsurePanelSettings();
        var createdWaveSet = CreateOrUpdateWaveSet();
        var createdMapGraph = CreateOrUpdateMapGraph();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        AssetDatabase.ImportAsset(MapGraphPath, ImportAssetOptions.ForceSynchronousImport);
        AssetDatabase.ImportAsset(WaveSetPath, ImportAssetOptions.ForceSynchronousImport);
        var mapGraph = AssetDatabase.LoadAssetAtPath<Cap1MapGraph>(MapGraphPath) ?? createdMapGraph;
        var waveSet = AssetDatabase.LoadAssetAtPath<Cap1WaveSetDefinition>(WaveSetPath) ?? createdWaveSet;

        CreateOrUpdateFlightScene(mapGraph, panelSettings);
        CreateOrUpdateScavengeScene(mapGraph, panelSettings);
        CreateOrUpdateWavesScene(mapGraph, waveSet, panelSettings);
        CreateOrUpdateSafeScene(mapGraph, panelSettings, isMerchant: true, MerchantScenePath);
        CreateOrUpdateSafeScene(mapGraph, panelSettings, isMerchant: false, WorkshopScenePath);
        CreateOrUpdateBossScene(mapGraph, panelSettings);
        CreateOrUpdateHubScene(mapGraph, panelSettings);
        EnsureBuildSettingsScenes(
            HubScenePath, FlightScenePath, ScavengeScenePath, WavesScenePath,
            MerchantScenePath, WorkshopScenePath, BossScenePath);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[Cap1] Escenas y grafo actualizados (Fases 1 a 5).");
    }

    static PanelSettings EnsurePanelSettings()
    {
        var ps = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
        if (ps == null)
        {
            ps = ScriptableObject.CreateInstance<PanelSettings>();
            ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            ps.referenceResolution = new Vector2Int(1920, 1080);
            AssetDatabase.CreateAsset(ps, PanelSettingsPath);
        }
        return ps;
    }

    static Cap1MapGraph CreateOrUpdateMapGraph()
    {
        var tallerBel = CreateOrUpdateNode("cap1_taller_bel", "Taller de Bel", Cap1NodeType.StoryStart,
            "Zona segura inicial. Prepara la nave y elige tu primera ruta hacia las órbitas bajas.",
            0, new Vector2(0.50f, 0.00f));

        var chatarreria = CreateOrUpdateNode("cap1_chatarreria", "Chatarrería", Cap1NodeType.GroundScavenge,
            "Sector de restos metálicos. Recolecta chatarra y combustible con enemigos ligeros.",
            1, new Vector2(0.18f, 0.20f), "Overborne_Cap1_Scavenge");
        var ruinas = CreateOrUpdateNode("cap1_ruinas", "Ruinas", Cap1NodeType.GroundCombatWaves,
            "Plataforma en ruinas custodiada por oleadas de Androides Penitenciales.",
            1, new Vector2(0.50f, 0.20f), "Overborne_Cap1_Waves");
        var mercader = CreateOrUpdateNode("cap1_mercader", "Mercader", Cap1NodeType.SafeMerchant,
            "Puesto comercial seguro. Compra y vende recursos, botiquines y combustible con CR.",
            1, new Vector2(0.82f, 0.20f), "Overborne_Cap1_Merchant");

        var restos = CreateOrUpdateNode("cap1_restos", "Restos", Cap1NodeType.GroundScavenge,
            "Campo de escombros orbitales con componentes tecnológicos y reservas de combustible.",
            2, new Vector2(0.30f, 0.40f), "Overborne_Cap1_Scavenge");
        var patrulla = CreateOrUpdateNode("cap1_patrulla", "Patrulla", Cap1NodeType.ShipFlight,
            "Tramo de vuelo A → B atravesando basura espacial y centinelas flotantes.",
            2, new Vector2(0.70f, 0.40f), "Overborne_Cap1_Flight");

        var taller = CreateOrUpdateNode("cap1_taller", "Taller", Cap1NodeType.SafeWorkshop,
            "Estación de mantenimiento segura. Repara la nave, reposta e instala mejoras.",
            3, new Vector2(0.25f, 0.60f), "Overborne_Cap1_Workshop");
        var deposito = CreateOrUpdateNode("cap1_deposito", "Depósito", Cap1NodeType.GroundScavenge,
            "Antiguo depósito de combustible. Ideal para recargar el tanque antes del tramo final.",
            3, new Vector2(0.75f, 0.60f), "Overborne_Cap1_Scavenge");

        var bunker = CreateOrUpdateNode("cap1_bunker", "Búnker", Cap1NodeType.GroundCombatWaves,
            "Fortificación orbital defendida por múltiples oleadas penitenciales.",
            4, new Vector2(0.32f, 0.80f), "Overborne_Cap1_Waves");
        var vigilancia = CreateOrUpdateNode("cap1_vigilancia", "Vigilancia", Cap1NodeType.ShipFlight,
            "Corredor aéreo vigilado de alta exigencia. Vuela de A a B gestionando el combustible.",
            4, new Vector2(0.68f, 0.80f), "Overborne_Cap1_Flight");

        var orbitaLimite = CreateOrUpdateNode("cap1_orbita_limite", "Órbita Límite", Cap1NodeType.FinalBoss,
            "Nodo final del Capítulo I. Derrota al jefe para recuperar el motor mejorado y escapar.",
            5, new Vector2(0.50f, 1.00f), "Overborne_Cap1_Boss");

        // Conexiones de abajo hacia arriba (DAG)
        tallerBel.SetNextNodesForBuilder(chatarreria, ruinas, mercader);
        chatarreria.SetNextNodesForBuilder(restos);
        ruinas.SetNextNodesForBuilder(restos, patrulla);
        mercader.SetNextNodesForBuilder(patrulla);
        restos.SetNextNodesForBuilder(taller, deposito);
        patrulla.SetNextNodesForBuilder(deposito);
        taller.SetNextNodesForBuilder(bunker);
        deposito.SetNextNodesForBuilder(bunker, vigilancia);
        bunker.SetNextNodesForBuilder(orbitaLimite);
        vigilancia.SetNextNodesForBuilder(orbitaLimite);
        orbitaLimite.SetNextNodesForBuilder();

        Cap1NodeDefinition[] allNodes =
        {
            tallerBel, chatarreria, ruinas, mercader,
            restos, patrulla, taller, deposito,
            bunker, vigilancia, orbitaLimite
        };

        for (int i = 0; i < allNodes.Length; i++)
            EditorUtility.SetDirty(allNodes[i]);

        var graph = AssetDatabase.LoadAssetAtPath<Cap1MapGraph>(MapGraphPath);
        if (graph == null)
        {
            graph = ScriptableObject.CreateInstance<Cap1MapGraph>();
            AssetDatabase.CreateAsset(graph, MapGraphPath);
        }

        graph.ConfigureForBuilder(tallerBel, orbitaLimite, allNodes);
        EditorUtility.SetDirty(graph);
        return graph;
    }

    static Cap1NodeDefinition CreateOrUpdateNode(
        string id,
        string displayName,
        Cap1NodeType type,
        string description,
        int tier,
        Vector2 normalizedPos,
        string targetScene = "")
    {
        string assetPath = $"{NodesFolder}/{tier:00}_{id}.asset";
        var node = AssetDatabase.LoadAssetAtPath<Cap1NodeDefinition>(assetPath);
        if (node == null)
        {
            node = ScriptableObject.CreateInstance<Cap1NodeDefinition>();
            AssetDatabase.CreateAsset(node, assetPath);
        }

        node.ConfigureForBuilder(id, displayName, type, description, tier, normalizedPos, targetScene);
        EditorUtility.SetDirty(node);
        return node;
    }

    static void CreateOrUpdateHubScene(Cap1MapGraph mapGraph, PanelSettings panelSettings)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.03f, 0.05f, 0.09f, 1f);

        var runMgrGo = new GameObject("Cap1RunManager");
        var runMgr = runMgrGo.AddComponent<Cap1RunManager>();
        var runMgrSo = new SerializedObject(runMgr);
        runMgrSo.FindProperty("defaultMapGraph").objectReferenceValue = mapGraph;
        runMgrSo.FindProperty("hubSceneName").stringValue = "Overborne_Cap1_Hub";
        runMgrSo.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(runMgr);

        var uiGo = new GameObject("Cap1MapView");
        var uiDoc = uiGo.AddComponent<UIDocument>();
        uiDoc.panelSettings = panelSettings;
        var controller = uiGo.AddComponent<Cap1MapViewController>();
        var ctrlSo = new SerializedObject(controller);
        ctrlSo.FindProperty("mapGraph").objectReferenceValue = mapGraph;
        ctrlSo.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(controller);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, HubScenePath);
    }

    static void CreateOrUpdateFlightScene(Cap1MapGraph mapGraph, PanelSettings panelSettings)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Iluminación espacial
        var lightGo = new GameObject("Directional Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.35f;
        light.color = new Color(0.95f, 0.97f, 1f);
        lightGo.transform.rotation = Quaternion.Euler(35f, -30f, 0f);

        // Cámara 2.5D
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.position = new Vector3(6f, 0f, -28f);
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.015f, 0.025f, 0.055f, 1f);

        // Materiales simples para proyectiles y estrellas
        var playerProjMat = EnsureLaserMaterial("Cap1_PlayerLaser.mat", new Color(0.24f, 0.85f, 1f));
        var enemyProjMat = EnsureLaserMaterial("Cap1_EnemyBolt.mat", new Color(1f, 0.35f, 0.25f));
        var starWhiteMat = EnsureLaserMaterial("Cap1_StarWhite.mat", new Color(0.92f, 0.95f, 1f));
        var starCyanMat = EnsureLaserMaterial("Cap1_StarCyan.mat", new Color(0.55f, 0.85f, 1f));
        var starAmberMat = EnsureLaserMaterial("Cap1_StarAmber.mat", new Color(1f, 0.82f, 0.55f));

        // Nave del jugador (Punto A en X=0)
        const float goalX = 200f;
        var shipGo = new GameObject("Cap1_PlayerShip");
        shipGo.transform.position = Vector3.zero;
        var shipRb = shipGo.AddComponent<Rigidbody>();
        shipRb.useGravity = false;
        shipRb.isKinematic = true;
        var shipCol = shipGo.AddComponent<BoxCollider>();
        shipCol.size = new Vector3(2.8f, 1.4f, 1.4f);

        var shipCtrl = shipGo.AddComponent<Cap1ShipFlightController>();
        shipCtrl.ConfigureVisuals(playerProjMat);
        shipCtrl.SetWorldXBounds(-4f, goalX + 4f);

        var rocketPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Overborne/Gameplay/Content/Nave/Exterior.prefab");
        if (rocketPrefab == null)
            rocketPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Overborne/Gameplay/Content/Nave/Ship_Root.prefab");

        if (rocketPrefab != null)
        {
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(rocketPrefab);
            visual.name = "CargueroModularVisual";
            visual.transform.SetParent(shipGo.transform, false);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one * 0.38f;
            StripVisualOnly(visual);
        }
        else
        {
            var fallback = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fallback.transform.SetParent(shipGo.transform, false);
            fallback.transform.localScale = new Vector3(1.8f, 0.7f, 0.7f);
            Object.DestroyImmediate(fallback.GetComponent<Collider>());
        }

        // Fondo de estrellas en profundidad
        CreateStarfield(new System.Random(777), starWhiteMat, starCyanMat, starAmberMat);

        // Obstáculos de ruta (reutilizando Ambiente/Obstaculos/Prefabs/, más pequeños y con giro aleatorio)
        var obstaclesRoot = new GameObject("RouteObstacles");
        string[] obstaclePrefabs =
        {
            "Assets/Overborne/Ambiente/Obstaculos/Prefabs/Asteroide_Mineral.prefab",
            "Assets/Overborne/Ambiente/Obstaculos/Prefabs/Satelite_Chatarra.prefab",
            "Assets/Overborne/Ambiente/Obstaculos/Prefabs/Roca_Estratificada.prefab",
            "Assets/Overborne/Ambiente/Obstaculos/Prefabs/Columna_Fragmentada.prefab",
            "Assets/Overborne/Ambiente/Obstaculos/Prefabs/Cristales_Voxel.prefab"
        };

        var loadedPrefabs = new List<GameObject>();
        for (int i = 0; i < obstaclePrefabs.Length; i++)
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(obstaclePrefabs[i]);
            if (p != null) loadedPrefabs.Add(p);
        }

        var rng = new System.Random(1042);
        for (int i = 0; i < 24; i++)
        {
            float x = 22f + i * 7.0f + (float)(rng.NextDouble() * 2.2 - 1.1);
            float y = (float)(rng.NextDouble() * 14.0 - 7.0);
            GameObject ob;
            if (loadedPrefabs.Count > 0)
            {
                var src = loadedPrefabs[i % loadedPrefabs.Count];
                ob = (GameObject)PrefabUtility.InstantiatePrefab(src);
            }
            else
            {
                ob = GameObject.CreatePrimitive(PrimitiveType.Cube);
            }

            ob.transform.SetParent(obstaclesRoot.transform, false);
            ob.transform.position = new Vector3(x, y, 0f);
            ob.transform.rotation = Quaternion.Euler(
                (float)(rng.NextDouble() * 360.0),
                (float)(rng.NextDouble() * 360.0),
                (float)(rng.NextDouble() * 360.0));
            float scale = 0.25f + (float)rng.NextDouble() * 0.55f;
            ob.transform.localScale = Vector3.one * scale;

            Vector3 randomSpin = new(
                (float)(rng.NextDouble() * 24.0 - 12.0),
                (float)(rng.NextDouble() * 24.0 - 12.0),
                (float)(rng.NextDouble() * 24.0 - 12.0));

            double angleRad = rng.NextDouble() * System.Math.PI * 2.0;
            // Mientras más grande el obstáculo, más lento se desplaza
            float driftSpeed = 1.15f / Mathf.Max(0.25f, scale);
            Vector2 driftVel = new(
                (float)System.Math.Cos(angleRad) * driftSpeed,
                (float)System.Math.Sin(angleRad) * driftSpeed);

            var comp = ob.AddComponent<Cap1FlightObstacle>();
            comp.Configure(35f, 25f, 5, randomSpin, driftVel, new Vector2(14f, -8.5f), new Vector2(190f, 8.5f));
        }

        // Amenazas aéreas: Floating_Sentinel adaptado a vuelo
        var sentinelsRoot = new GameObject("RouteSentinels");
        var sentinelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Overborne/Gameplay/Content/Floating_Sentinel.prefab");
        float[] sentinelXs = { 52f, 88f, 124f, 156f, 180f };
        float[] sentinelYs = { 3.2f, -3.2f, 4.0f, -2.5f, 0f };
        for (int i = 0; i < sentinelXs.Length; i++)
        {
            GameObject sGo = sentinelPrefab != null
                ? (GameObject)PrefabUtility.InstantiatePrefab(sentinelPrefab)
                : GameObject.CreatePrimitive(PrimitiveType.Sphere);

            sGo.name = $"Cap1_FlightSentinel_{i + 1}";
            sGo.transform.SetParent(sentinelsRoot.transform, false);
            sGo.transform.position = new Vector3(sentinelXs[i], sentinelYs[i], 0f);
            sGo.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
            sGo.transform.localScale = Vector3.one * 0.85f;

            // Retirar componentes de combate terrestre si vienen del prefab original
            StripGroundComponents(sGo);

            var sComp = sGo.AddComponent<Cap1FlightSentinel>();
            sComp.Configure(enemyProjMat);
        }

        // Punto B (Llegada en X=200)
        var goalGo = new GameObject("Cap1_GoalBeacon_B");
        goalGo.transform.position = new Vector3(goalX, 0f, 0f);
        var goalCol = goalGo.AddComponent<BoxCollider>();
        goalCol.isTrigger = true;
        goalCol.size = new Vector3(5f, 22f, 6f);
        var goalBeacon = goalGo.AddComponent<Cap1FlightGoalBeacon>();

        var portalPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Overborne/Ambiente/Obstaculos/Prefabs/Portal_Ascenso.prefab");
        if (portalPrefab != null)
        {
            var portalVisual = (GameObject)PrefabUtility.InstantiatePrefab(portalPrefab);
            portalVisual.transform.SetParent(goalGo.transform, false);
            portalVisual.transform.localPosition = Vector3.zero;
            portalVisual.transform.localScale = Vector3.one * 1.35f;
        }

        // HUD y controlador del nivel
        var hudGo = new GameObject("Cap1FlightHUD");
        var uiDoc = hudGo.AddComponent<UIDocument>();
        uiDoc.panelSettings = panelSettings;
        var levelCtrl = hudGo.AddComponent<Cap1FlightLevelController>();
        var levelSo = new SerializedObject(levelCtrl);
        levelSo.FindProperty("fallbackMapGraph").objectReferenceValue = mapGraph;
        levelSo.FindProperty("ship").objectReferenceValue = shipCtrl;
        levelSo.FindProperty("goalBeacon").objectReferenceValue = goalBeacon;
        levelSo.FindProperty("cameraTransform").objectReferenceValue = camGo.transform;
        levelSo.FindProperty("startX").floatValue = 0f;
        levelSo.FindProperty("goalX").floatValue = goalX;
        levelSo.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, FlightScenePath);
    }

    static void StripVisualOnly(GameObject root)
    {
        var behaviours = root.GetComponentsInChildren<MonoBehaviour>(true);
        for (int i = 0; i < behaviours.Length; i++)
            if (behaviours[i] != null) Object.DestroyImmediate(behaviours[i]);

        var colliders = root.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++)
            if (colliders[i] != null) Object.DestroyImmediate(colliders[i]);

        var rbs = root.GetComponentsInChildren<Rigidbody>(true);
        for (int i = 0; i < rbs.Length; i++)
            if (rbs[i] != null) Object.DestroyImmediate(rbs[i]);

        var audios = root.GetComponentsInChildren<AudioSource>(true);
        for (int i = 0; i < audios.Length; i++)
            if (audios[i] != null) Object.DestroyImmediate(audios[i]);

        var cams = root.GetComponentsInChildren<Camera>(true);
        for (int i = 0; i < cams.Length; i++)
            if (cams[i] != null) Object.DestroyImmediate(cams[i]);
    }

    static void StripGroundComponents(GameObject root)
    {
        var behaviours = root.GetComponentsInChildren<MonoBehaviour>(true);
        for (int i = 0; i < behaviours.Length; i++)
        {
            if (behaviours[i] != null)
                Object.DestroyImmediate(behaviours[i]);
        }
    }

    static Material EnsureLaserMaterial(string fileName, Color color)
    {
        string path = $"{ContentFolder}/{fileName}";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader);
            mat.color = color;
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * 1.8f);
            }
            AssetDatabase.CreateAsset(mat, path);
        }
        return mat;
    }

    static Cap1WaveSetDefinition CreateOrUpdateWaveSet()
    {
        var flagellant = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Overborne/Gameplay/Content/Penitent_Flagellant.prefab");
        var watcher = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Overborne/Gameplay/Content/Penitent_Watcher.prefab");
        var censer = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Overborne/Gameplay/Content/Penitent_Censer.prefab");
        var sentinel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Overborne/Gameplay/Content/Floating_Sentinel.prefab");
        var archon = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Overborne/Gameplay/Content/Penitent_Archon.prefab");
        var martyr = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Overborne/Gameplay/Content/Mechanical_Martyr.prefab");
        var techRes = AssetDatabase.LoadAssetAtPath<ResourceDefinition>("Assets/Overborne/Gameplay/Content/Componente tecnológico.asset");

        var waves = new List<Cap1WaveSetDefinition.WaveEntry>
        {
            new()
            {
                waveTitle = "Oleada 1 · Patrulla Avanzada",
                delayBeforeWave = 1.2f,
                enemies = new List<Cap1WaveSetDefinition.EnemySpawnEntry>
                {
                    new() { enemyPrefab = flagellant, count = 2, isRanged = false, hp = 55f, speed = 4.7f, damage = 12f, creditReward = 12 },
                    new() { enemyPrefab = watcher, count = 2, isRanged = true, hp = 50f, speed = 3.6f, damage = 13f, creditReward = 16 }
                }
            },
            new()
            {
                waveTitle = "Oleada 2 · Cerco Penitencial",
                delayBeforeWave = 2.0f,
                enemies = new List<Cap1WaveSetDefinition.EnemySpawnEntry>
                {
                    new() { enemyPrefab = censer, count = 2, isRanged = false, hp = 90f, speed = 3.8f, damage = 18f, creditReward = 22 },
                    new() { enemyPrefab = sentinel, count = 2, isRanged = true, hp = 60f, speed = 4.6f, damage = 14f, creditReward = 18 },
                    new() { enemyPrefab = watcher, count = 1, isRanged = true, hp = 55f, speed = 3.6f, damage = 14f, creditReward = 16 }
                }
            },
            new()
            {
                waveTitle = "Oleada 3 · Escuadra Élite",
                delayBeforeWave = 2.4f,
                enemies = new List<Cap1WaveSetDefinition.EnemySpawnEntry>
                {
                    new() { enemyPrefab = martyr, count = 1, isRanged = false, hp = 125f, speed = 3.3f, damage = 22f, creditReward = 35 },
                    new() { enemyPrefab = archon, count = 1, isRanged = true, hp = 100f, speed = 3.5f, damage = 19f, creditReward = 30 },
                    new() { enemyPrefab = flagellant, count = 2, isRanged = false, hp = 60f, speed = 4.8f, damage = 14f, creditReward = 14 },
                    new() { enemyPrefab = censer, count = 1, isRanged = false, hp = 85f, speed = 3.9f, damage = 18f, creditReward = 22 },
                    new() { enemyPrefab = sentinel, count = 1, isRanged = true, hp = 65f, speed = 4.6f, damage = 15f, creditReward = 20 }
                }
            }
        };

        var waveSet = AssetDatabase.LoadAssetAtPath<Cap1WaveSetDefinition>(WaveSetPath);
        if (waveSet == null)
        {
            waveSet = ScriptableObject.CreateInstance<Cap1WaveSetDefinition>();
            AssetDatabase.CreateAsset(waveSet, WaveSetPath);
        }

        waveSet.ConfigureForBuilder(waves, 90, techRes, 2);
        EditorUtility.SetDirty(waveSet);
        return waveSet;
    }

    static void CreateOrUpdateScavengeScene(Cap1MapGraph mapGraph, PanelSettings panelSettings)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CreateGroundArenaBase(
            new Color(0.035f, 0.055f, 0.085f, 1f),
            extractionUnlocked: true,
            shipBasePos: new Vector3(-22f, 0.3f, -22f),
            playerStartPos: new Vector3(-15f, 0.15f, -17f),
            useThreeRoomWavesLayout: false,
            out var player,
            out var extraction,
            out var camTransform,
            out var enemyProjMat,
            out _,
            out _);

        var fuelDef = AssetDatabase.LoadAssetAtPath<ResourceDefinition>("Assets/Overborne/Gameplay/Content/Combustible refinado.asset");
        var scrapDef = AssetDatabase.LoadAssetAtPath<ResourceDefinition>("Assets/Overborne/Gameplay/Content/Chatarra.asset");
        var techDef = AssetDatabase.LoadAssetAtPath<ResourceDefinition>("Assets/Overborne/Gameplay/Content/Componente tecnológico.asset");
        var crystalDef = AssetDatabase.LoadAssetAtPath<ResourceDefinition>("Assets/Overborne/Gameplay/Content/Cristal alienígena.asset");
        var medkitDef = AssetDatabase.LoadAssetAtPath<ResourceDefinition>("Assets/Overborne/Gameplay/Content/Botiquín de campo.asset");

        // Pickups distribuidos a lo largo del circuito circular (Salas 2, 3, 4 y 5)
        var pickupsRoot = new GameObject("Pickups");
        // Sala 2 (Sureste)
        SpawnPickup(pickupsRoot.transform, new Vector3(22f, 0.95f, -22f), fuelDef, isFuel: true, 25f, 1, new Color(0.98f, 0.65f, 0.18f));
        SpawnPickup(pickupsRoot.transform, new Vector3(15f, 0.95f, -15f), scrapDef, false, 0f, 2, new Color(0.65f, 0.72f, 0.78f));
        // Sala 3 (Noreste)
        SpawnPickup(pickupsRoot.transform, new Vector3(23f, 0.95f, 22f), fuelDef, isFuel: true, 25f, 1, new Color(0.98f, 0.65f, 0.18f));
        SpawnPickup(pickupsRoot.transform, new Vector3(14f, 0.95f, 24f), techDef, false, 0f, 1, new Color(0.25f, 0.80f, 0.98f));
        SpawnPickup(pickupsRoot.transform, new Vector3(24f, 0.95f, 14f), medkitDef, false, 0f, 1, new Color(0.28f, 0.90f, 0.55f));
        // Sala 4 (Norte)
        SpawnPickup(pickupsRoot.transform, new Vector3(0f, 0.95f, 23.5f), crystalDef, false, 0f, 1, new Color(0.75f, 0.35f, 0.98f));
        SpawnPickup(pickupsRoot.transform, new Vector3(-3f, 0.95f, 14.5f), scrapDef, false, 0f, 2, new Color(0.65f, 0.72f, 0.78f));
        // Sala 5 (Noroeste)
        SpawnPickup(pickupsRoot.transform, new Vector3(-23f, 0.95f, 22f), fuelDef, isFuel: true, 25f, 1, new Color(0.98f, 0.65f, 0.18f));
        SpawnPickup(pickupsRoot.transform, new Vector3(-14f, 0.95f, 24f), medkitDef, false, 0f, 1, new Color(0.28f, 0.90f, 0.55f));

        // Las 6 variedades de enemigos repartidas por el circuito
        var enemiesRoot = new GameObject("SectorEnemies");
        var flagellant = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Overborne/Gameplay/Content/Penitent_Flagellant.prefab");
        var watcher = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Overborne/Gameplay/Content/Penitent_Watcher.prefab");
        var censer = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Overborne/Gameplay/Content/Penitent_Censer.prefab");
        var sentinel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Overborne/Gameplay/Content/Floating_Sentinel.prefab");
        var archon = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Overborne/Gameplay/Content/Penitent_Archon.prefab");
        var martyr = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Overborne/Gameplay/Content/Mechanical_Martyr.prefab");

        // Sala 2
        SpawnStaticGroundEnemy(enemiesRoot.transform, flagellant, new Vector3(16f, 0.15f, -21f), 50f, 4.4f, 12f, false, 12, enemyProjMat);
        SpawnStaticGroundEnemy(enemiesRoot.transform, watcher, new Vector3(23f, 0.15f, -15f), 45f, 3.5f, 12f, true, 15, enemyProjMat);
        // Sala 3
        SpawnStaticGroundEnemy(enemiesRoot.transform, censer, new Vector3(16f, 0.15f, 16f), 85f, 3.7f, 17f, false, 20, enemyProjMat);
        SpawnStaticGroundEnemy(enemiesRoot.transform, sentinel, new Vector3(22f, 0.15f, 23f), 55f, 4.5f, 13f, true, 18, enemyProjMat);
        // Sala 4
        SpawnStaticGroundEnemy(enemiesRoot.transform, archon, new Vector3(0f, 0.15f, 21f), 95f, 3.4f, 18f, true, 26, enemyProjMat);
        // Sala 5
        SpawnStaticGroundEnemy(enemiesRoot.transform, martyr, new Vector3(-21f, 0.15f, 21f), 115f, 3.2f, 20f, false, 30, enemyProjMat);
        SpawnStaticGroundEnemy(enemiesRoot.transform, watcher, new Vector3(-15f, 0.15f, 14f), 48f, 3.5f, 12f, true, 15, enemyProjMat);

        AttachGroundHud(mapGraph, panelSettings, player, extraction, null, camTransform);
        EditorSceneManager.SaveScene(scene, ScavengeScenePath);
    }

    static void CreateOrUpdateWavesScene(Cap1MapGraph mapGraph, Cap1WaveSetDefinition waveSet, PanelSettings panelSettings)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CreateGroundArenaBase(
            new Color(0.045f, 0.04f, 0.075f, 1f),
            extractionUnlocked: false,
            shipBasePos: new Vector3(-4.5f, 0.3f, -29.0f),
            playerStartPos: new Vector3(0f, 0.15f, -22.5f),
            useThreeRoomWavesLayout: true,
            out var player,
            out var extraction,
            out var camTransform,
            out var enemyProjMat,
            out var teleporterPads,
            out var treasureGate);

        var fuelDef = AssetDatabase.LoadAssetAtPath<ResourceDefinition>("Assets/Overborne/Gameplay/Content/Combustible refinado.asset");
        var techDef = AssetDatabase.LoadAssetAtPath<ResourceDefinition>("Assets/Overborne/Gameplay/Content/Componente tecnológico.asset");
        var crystalDef = AssetDatabase.LoadAssetAtPath<ResourceDefinition>("Assets/Overborne/Gameplay/Content/Cristal alienígena.asset");
        var medkitDef = AssetDatabase.LoadAssetAtPath<ResourceDefinition>("Assets/Overborne/Gameplay/Content/Botiquín de campo.asset");

        // Suministros tácticos en Sala 2 (Combate)
        var combatPickupsRoot = new GameObject("CombatRoomPickups");
        SpawnPickup(combatPickupsRoot.transform, new Vector3(-14f, 0.95f, -8f), medkitDef, false, 0f, 1, new Color(0.28f, 0.90f, 0.55f));
        SpawnPickup(combatPickupsRoot.transform, new Vector3(14f, 0.95f, 12f), medkitDef, false, 0f, 1, new Color(0.28f, 0.90f, 0.55f));

        // Tesoros en Sala 3 (desbloqueados tras abrir los barrotes)
        var treasureRoot = new GameObject("TreasureRoomLoot");
        SpawnPickup(treasureRoot.transform, new Vector3(-4.5f, 0.95f, 29f), crystalDef, false, 0f, 1, new Color(0.75f, 0.35f, 0.98f));
        SpawnPickup(treasureRoot.transform, new Vector3(4.5f, 0.95f, 29f), crystalDef, false, 0f, 1, new Color(0.75f, 0.35f, 0.98f));
        SpawnPickup(treasureRoot.transform, new Vector3(-3.0f, 0.95f, 32f), techDef, false, 0f, 2, new Color(0.25f, 0.80f, 0.98f));
        SpawnPickup(treasureRoot.transform, new Vector3(3.0f, 0.95f, 32f), fuelDef, isFuel: true, 30f, 1, new Color(0.98f, 0.65f, 0.18f));
        SpawnCreditsPickup(treasureRoot.transform, new Vector3(0f, 0.95f, 30.5f), 50, new Color(1f, 0.85f, 0.25f));
        SpawnCreditsPickup(treasureRoot.transform, new Vector3(0f, 0.95f, 26.5f), 50, new Color(1f, 0.85f, 0.25f));

        // WaveSpawner conectado a los 6 teletransportadores de Sala 2 y a la puerta de Sala 3
        var spawnerGo = new GameObject("Cap1WaveSpawner");
        var spawner = spawnerGo.AddComponent<Cap1WaveSpawner>();
        var spSo = new SerializedObject(spawner);
        spSo.FindProperty("waveSet").objectReferenceValue = waveSet;
        var spProp = spSo.FindProperty("spawnPoints");
        spProp.arraySize = teleporterPads.Length;
        for (int i = 0; i < teleporterPads.Length; i++)
            spProp.GetArrayElementAtIndex(i).objectReferenceValue = teleporterPads[i];
        spSo.FindProperty("enemyProjectileMaterial").objectReferenceValue = enemyProjMat;
        spSo.FindProperty("extractionPoint").objectReferenceValue = extraction;
        spSo.FindProperty("treasureGate").objectReferenceValue = treasureGate;
        spSo.FindProperty("combatRoomEntryZ").floatValue = -13.0f;
        spSo.FindProperty("waitForCombatRoomEntry").boolValue = true;
        spSo.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(spawner);

        AttachGroundHud(mapGraph, panelSettings, player, extraction, spawner, camTransform);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, WavesScenePath);
    }

    static void CreateGroundArenaBase(
        Color bgColor,
        bool extractionUnlocked,
        Vector3 shipBasePos,
        Vector3 playerStartPos,
        bool useThreeRoomWavesLayout,
        out Cap1GroundPlayerController player,
        out Cap1GroundExtractionPoint extraction,
        out Transform camTransform,
        out Material enemyProjMat,
        out Transform[] teleporterPads,
        out Cap1TreasureGate treasureGate)
    {
        var lightGo = new GameObject("Directional Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.3f;
        light.color = new Color(0.94f, 0.96f, 1f);
        lightGo.transform.rotation = Quaternion.Euler(50f, -35f, 0f);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.position = playerStartPos + new Vector3(0f, 15.5f, -11.5f);
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = bgColor;
        camTransform = camGo.transform;

        var playerProjMat = EnsureLaserMaterial("Cap1_PlayerLaser.mat", new Color(0.24f, 0.85f, 1f));
        enemyProjMat = EnsureLaserMaterial("Cap1_EnemyBolt.mat", new Color(1f, 0.35f, 0.25f));
        var floorRoomMat = EnsureSolidMaterial("Cap1_FloorRoom.mat", new Color(0.10f, 0.13f, 0.18f));
        var floorCorridorMat = EnsureSolidMaterial("Cap1_FloorCorridor.mat", new Color(0.14f, 0.18f, 0.24f));
        var wallMat = EnsureSolidMaterial("Cap1_Wall.mat", new Color(0.17f, 0.21f, 0.28f));
        var trimMat = EnsureSolidMaterial("Cap1_WallTrim.mat", new Color(0.22f, 0.42f, 0.56f));
        var pipeMat = EnsureSolidMaterial("Cap1_WallPipe.mat", new Color(0.32f, 0.36f, 0.42f));
        var crateMat = EnsureSolidMaterial("Cap1_Crate.mat", new Color(0.45f, 0.34f, 0.22f));

        if (useThreeRoomWavesLayout)
        {
            var teleporterMat = EnsureLaserMaterial("Cap1_TeleporterPad.mat", new Color(0.24f, 0.85f, 1f));
            var gateLaserMat = EnsureLaserMaterial("Cap1_GateLaser.mat", new Color(1f, 0.18f, 0.22f));
            var gateStatusMat = EnsureLaserMaterial("Cap1_GateStatus.mat", new Color(0.95f, 0.22f, 0.24f));
            Cap1GroundArenaBuilder.BuildThreeRoomWavesArena(
                floorRoomMat, floorCorridorMat, wallMat, trimMat, pipeMat, crateMat,
                teleporterMat, gateLaserMat, gateStatusMat,
                out teleporterPads, out treasureGate);
        }
        else
        {
            Cap1GroundArenaBuilder.BuildCircularComplex(floorRoomMat, floorCorridorMat, wallMat, trimMat, pipeMat, crateMat);
            teleporterPads = System.Array.Empty<Transform>();
            treasureGate = null;
        }

        // Nave aterrizada + Punto de Extracción en Sala 1
        var shipPark = new GameObject("ParkedShip_Extraction");
        shipPark.transform.position = shipBasePos;
        var shipVisualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Overborne/Gameplay/Content/Nave/Exterior.prefab");
        if (shipVisualPrefab != null)
        {
            var shipVis = (GameObject)PrefabUtility.InstantiatePrefab(shipVisualPrefab);
            shipVis.transform.SetParent(shipPark.transform, false);
            shipVis.transform.localPosition = new Vector3(0f, 1.15f, 0f);
            shipVis.transform.localRotation = Quaternion.Euler(0f, 40f, 0f);
            shipVis.transform.localScale = Vector3.one * 0.50f;
            StripVisualOnly(shipVis);
        }

        var beaconRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        beaconRing.name = "ExtractionBeaconPad";
        beaconRing.transform.SetParent(shipPark.transform, false);
        beaconRing.transform.localPosition = new Vector3(4.2f, -0.14f, 3.2f);
        beaconRing.transform.localScale = new Vector3(3.6f, 0.08f, 3.6f);
        Object.DestroyImmediate(beaconRing.GetComponent<Collider>());
        var padMat = EnsureLaserMaterial("Cap1_ExtractionPad.mat", new Color(0.24f, 0.90f, 0.58f));
        var padRenderer = beaconRing.GetComponent<MeshRenderer>();
        padRenderer.sharedMaterial = padMat;

        var extractGo = new GameObject("Cap1_ExtractionTrigger");
        extractGo.transform.SetParent(shipPark.transform, false);
        extractGo.transform.localPosition = new Vector3(4.2f, 1.1f, 3.2f);
        var exCol = extractGo.AddComponent<BoxCollider>();
        exCol.isTrigger = true;
        exCol.size = new Vector3(4.2f, 3f, 4.2f);
        extraction = extractGo.AddComponent<Cap1GroundExtractionPoint>();
        var exSo = new SerializedObject(extraction);
        exSo.FindProperty("unlocked").boolValue = extractionUnlocked;
        exSo.FindProperty("indicatorRenderer").objectReferenceValue = padRenderer;
        exSo.ApplyModifiedPropertiesWithoutUndo();

        // Jugador (Bel / Exploradora.prefab) en Sala 1
        var belPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Overborne/Gameplay/Content/Exploradora.prefab");
        GameObject belGo = belPrefab != null
            ? (GameObject)PrefabUtility.InstantiatePrefab(belPrefab)
            : GameObject.CreatePrimitive(PrimitiveType.Capsule);
        belGo.name = "Cap1_Bel";
        belGo.transform.position = playerStartPos;
        StripGroundComponents(belGo);

        var cc = belGo.GetComponent<CharacterController>();
        if (cc == null)
        {
            cc = belGo.AddComponent<CharacterController>();
            cc.height = 1.85f;
            cc.radius = 0.42f;
            cc.center = new Vector3(0f, 0.92f, 0f);
        }

        player = belGo.AddComponent<Cap1GroundPlayerController>();
        player.ConfigureVisuals(playerProjMat);
    }

    static void CreateOrUpdateSafeScene(Cap1MapGraph mapGraph, PanelSettings panelSettings, bool isMerchant, string scenePath)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var lightGo = new GameObject("Directional Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.3f;
        light.color = new Color(0.96f, 0.96f, 1f);
        lightGo.transform.rotation = Quaternion.Euler(50f, -35f, 0f);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.position = new Vector3(-2f, 13.5f, -15.5f);
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = isMerchant ? new Color(0.05f, 0.055f, 0.08f, 1f) : new Color(0.035f, 0.055f, 0.085f, 1f);

        var playerProjMat = EnsureLaserMaterial("Cap1_PlayerLaser.mat", new Color(0.24f, 0.85f, 1f));
        var floorRoomMat = EnsureSolidMaterial("Cap1_FloorRoom.mat", new Color(0.10f, 0.13f, 0.18f));
        var wallMat = EnsureSolidMaterial("Cap1_Wall.mat", new Color(0.17f, 0.21f, 0.28f));
        var trimMat = EnsureSolidMaterial("Cap1_WallTrim.mat", new Color(0.22f, 0.42f, 0.56f));
        var pipeMat = EnsureSolidMaterial("Cap1_WallPipe.mat", new Color(0.32f, 0.36f, 0.42f));
        var crateMat = EnsureSolidMaterial("Cap1_Crate.mat", new Color(0.45f, 0.34f, 0.22f));
        var accentMat = EnsureLaserMaterial(
            isMerchant ? "Cap1_MerchantAccent.mat" : "Cap1_WorkshopAccent.mat",
            isMerchant ? new Color(0.98f, 0.72f, 0.25f) : new Color(0.24f, 0.85f, 1f));

        Cap1GroundArenaBuilder.BuildSafeZoneRoom(isMerchant, floorRoomMat, wallMat, trimMat, pipeMat, crateMat, accentMat);

        // Nave aterrizada + Extracción [E]
        var shipPark = new GameObject("ParkedShip_Extraction");
        shipPark.transform.position = new Vector3(-7.5f, 0.3f, -6.5f);
        var shipVisualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Overborne/Gameplay/Content/Nave/Exterior.prefab");
        if (shipVisualPrefab != null)
        {
            var shipVis = (GameObject)PrefabUtility.InstantiatePrefab(shipVisualPrefab);
            shipVis.transform.SetParent(shipPark.transform, false);
            shipVis.transform.localPosition = new Vector3(0f, 1.15f, 0f);
            shipVis.transform.localRotation = Quaternion.Euler(0f, 40f, 0f);
            shipVis.transform.localScale = Vector3.one * 0.50f;
            StripVisualOnly(shipVis);
        }

        var beaconRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        beaconRing.name = "ExtractionBeaconPad";
        beaconRing.transform.SetParent(shipPark.transform, false);
        beaconRing.transform.localPosition = new Vector3(4.0f, -0.14f, 2.5f);
        beaconRing.transform.localScale = new Vector3(3.4f, 0.08f, 3.4f);
        Object.DestroyImmediate(beaconRing.GetComponent<Collider>());
        var padMat = EnsureLaserMaterial("Cap1_ExtractionPad.mat", new Color(0.24f, 0.90f, 0.58f));
        var padRenderer = beaconRing.GetComponent<MeshRenderer>();
        padRenderer.sharedMaterial = padMat;

        var extractGo = new GameObject("Cap1_ExtractionTrigger");
        extractGo.transform.SetParent(shipPark.transform, false);
        extractGo.transform.localPosition = new Vector3(4.0f, 1.1f, 2.5f);
        var exCol = extractGo.AddComponent<BoxCollider>();
        exCol.isTrigger = true;
        exCol.size = new Vector3(4.0f, 3f, 4.0f);
        var extraction = extractGo.AddComponent<Cap1GroundExtractionPoint>();
        var exSo = new SerializedObject(extraction);
        exSo.FindProperty("unlocked").boolValue = true;
        exSo.FindProperty("indicatorRenderer").objectReferenceValue = padRenderer;
        exSo.ApplyModifiedPropertiesWithoutUndo();

        // Bel
        var belPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Overborne/Gameplay/Content/Exploradora.prefab");
        GameObject belGo = belPrefab != null
            ? (GameObject)PrefabUtility.InstantiatePrefab(belPrefab)
            : GameObject.CreatePrimitive(PrimitiveType.Capsule);
        belGo.name = "Cap1_Bel";
        belGo.transform.position = new Vector3(-2.0f, 0.15f, -4.5f);
        StripGroundComponents(belGo);

        var cc = belGo.GetComponent<CharacterController>();
        if (cc == null)
        {
            cc = belGo.AddComponent<CharacterController>();
            cc.height = 1.85f;
            cc.radius = 0.42f;
            cc.center = new Vector3(0f, 0.92f, 0f);
        }
        var player = belGo.AddComponent<Cap1GroundPlayerController>();
        player.ConfigureVisuals(playerProjMat);
        player.SetWeaponsEnabled(false);

        // NPC Comerciante o Técnico de Taller
        string npcAssetPath = isMerchant
            ? "Assets/Overborne/Gameplay/Content/Penitent_Watcher.prefab"
            : "Assets/Overborne/Gameplay/Content/Penitent_Archon.prefab";
        var npcPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(npcAssetPath);
        GameObject npcGo = npcPrefab != null
            ? (GameObject)PrefabUtility.InstantiatePrefab(npcPrefab)
            : GameObject.CreatePrimitive(PrimitiveType.Capsule);
        npcGo.name = isMerchant ? "NPC_Vigilante_Comerciante" : "Station_Taller_Bel";
        npcGo.transform.position = isMerchant ? new Vector3(5.5f, 0.15f, 5.2f) : new Vector3(5.5f, 0.15f, 3.5f);
        npcGo.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        StripGroundComponents(npcGo);

        var npcCol = npcGo.AddComponent<SphereCollider>();
        npcCol.isTrigger = true;
        npcCol.radius = 3.2f;

        var station = npcGo.AddComponent<Cap1SafeStationInteractable>();
        station.Configure(
            isMerchant ? Cap1StationKind.MerchantNpc : Cap1StationKind.WorkshopTerminal,
            isMerchant ? "[Vigilante] Comerciante" : "[Arconte] Técnico de Taller",
            2.65f,
            true);
        EditorUtility.SetDirty(station);

        // Controlador UI de Zona Segura
        var hudGo = new GameObject("Cap1SafeZoneHUD");
        var uiDoc = hudGo.AddComponent<UIDocument>();
        uiDoc.panelSettings = panelSettings;
        var ctrl = hudGo.AddComponent<Cap1SafeZoneController>();
        var so = new SerializedObject(ctrl);
        so.FindProperty("fallbackMapGraph").objectReferenceValue = mapGraph;
        so.FindProperty("player").objectReferenceValue = player;
        so.FindProperty("extractionPoint").objectReferenceValue = extraction;
        so.FindProperty("station").objectReferenceValue = station;
        so.FindProperty("cameraTransform").objectReferenceValue = camGo.transform;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(ctrl);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, scenePath);
    }

    static void CreateOrUpdateBossScene(Cap1MapGraph mapGraph, PanelSettings panelSettings)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var lightGo = new GameObject("Directional Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.35f;
        light.color = new Color(0.96f, 0.92f, 0.94f);
        lightGo.transform.rotation = Quaternion.Euler(50f, -35f, 0f);

        Vector3 playerStart = new(0f, 0.15f, -22.5f);
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.position = playerStart + new Vector3(0f, 15.5f, -11.5f);
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.055f, 0.03f, 0.055f, 1f);

        var playerProjMat = EnsureLaserMaterial("Cap1_PlayerLaser.mat", new Color(0.24f, 0.85f, 1f));
        var enemyProjMat = EnsureLaserMaterial("Cap1_EnemyBolt.mat", new Color(1f, 0.35f, 0.25f));
        var floorRoomMat = EnsureSolidMaterial("Cap1_FloorRoom.mat", new Color(0.10f, 0.13f, 0.18f));
        var floorCorridorMat = EnsureSolidMaterial("Cap1_FloorCorridor.mat", new Color(0.14f, 0.18f, 0.24f));
        var wallMat = EnsureSolidMaterial("Cap1_Wall.mat", new Color(0.17f, 0.21f, 0.28f));
        var trimMat = EnsureSolidMaterial("Cap1_WallTrim.mat", new Color(0.22f, 0.42f, 0.56f));
        var pipeMat = EnsureSolidMaterial("Cap1_WallPipe.mat", new Color(0.32f, 0.36f, 0.42f));
        var crateMat = EnsureSolidMaterial("Cap1_Crate.mat", new Color(0.45f, 0.34f, 0.22f));
        var gateLaserMat = EnsureLaserMaterial("Cap1_GateLaser.mat", new Color(1f, 0.18f, 0.22f));
        var gateStatusMat = EnsureLaserMaterial("Cap1_GateStatus.mat", new Color(0.95f, 0.22f, 0.24f));
        var pedestalGlowMat = EnsureLaserMaterial("Cap1_EnginePedestalGlow.mat", new Color(0.24f, 0.90f, 1f));

        Cap1GroundArenaBuilder.BuildBossArena(
            floorRoomMat, floorCorridorMat, wallMat, trimMat, pipeMat, crateMat,
            gateLaserMat, gateStatusMat, pedestalGlowMat, out var treasureGate);

        // Nave aterrizada + Extracción [E] (bloqueada hasta obtener el Motor Mejorado)
        var shipPark = new GameObject("ParkedShip_Extraction");
        shipPark.transform.position = new Vector3(-4.5f, 0.3f, -29.0f);
        var shipVisualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Overborne/Gameplay/Content/Nave/Exterior.prefab");
        if (shipVisualPrefab != null)
        {
            var shipVis = (GameObject)PrefabUtility.InstantiatePrefab(shipVisualPrefab);
            shipVis.transform.SetParent(shipPark.transform, false);
            shipVis.transform.localPosition = new Vector3(0f, 1.15f, 0f);
            shipVis.transform.localRotation = Quaternion.Euler(0f, 40f, 0f);
            shipVis.transform.localScale = Vector3.one * 0.50f;
            StripVisualOnly(shipVis);
        }

        var beaconRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        beaconRing.name = "ExtractionBeaconPad";
        beaconRing.transform.SetParent(shipPark.transform, false);
        beaconRing.transform.localPosition = new Vector3(4.2f, -0.14f, 3.2f);
        beaconRing.transform.localScale = new Vector3(3.6f, 0.08f, 3.6f);
        Object.DestroyImmediate(beaconRing.GetComponent<Collider>());
        var padMat = EnsureLaserMaterial("Cap1_ExtractionPad.mat", new Color(0.24f, 0.90f, 0.58f));
        var padRenderer = beaconRing.GetComponent<MeshRenderer>();
        padRenderer.sharedMaterial = padMat;

        var extractGo = new GameObject("Cap1_ExtractionTrigger");
        extractGo.transform.SetParent(shipPark.transform, false);
        extractGo.transform.localPosition = new Vector3(4.2f, 1.1f, 3.2f);
        var exCol = extractGo.AddComponent<BoxCollider>();
        exCol.isTrigger = true;
        exCol.size = new Vector3(4.2f, 3f, 4.2f);
        var extraction = extractGo.AddComponent<Cap1GroundExtractionPoint>();
        var exSo = new SerializedObject(extraction);
        exSo.FindProperty("unlocked").boolValue = false;
        exSo.FindProperty("indicatorRenderer").objectReferenceValue = padRenderer;
        exSo.ApplyModifiedPropertiesWithoutUndo();

        // Bel
        var belPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Overborne/Gameplay/Content/Exploradora.prefab");
        GameObject belGo = belPrefab != null
            ? (GameObject)PrefabUtility.InstantiatePrefab(belPrefab)
            : GameObject.CreatePrimitive(PrimitiveType.Capsule);
        belGo.name = "Cap1_Bel";
        belGo.transform.position = playerStart;
        StripGroundComponents(belGo);

        var cc = belGo.GetComponent<CharacterController>();
        if (cc == null)
        {
            cc = belGo.AddComponent<CharacterController>();
            cc.height = 1.85f;
            cc.radius = 0.42f;
            cc.center = new Vector3(0f, 0.92f, 0f);
        }
        var player = belGo.AddComponent<Cap1GroundPlayerController>();
        player.ConfigureVisuals(playerProjMat);

        // Botiquines de emergencia en Sala 2
        var medkitDef = AssetDatabase.LoadAssetAtPath<ResourceDefinition>("Assets/Overborne/Gameplay/Content/Botiquín de campo.asset");
        var pickupsRoot = new GameObject("BossArenaPickups");
        SpawnPickup(pickupsRoot.transform, new Vector3(-15.5f, 0.95f, 3.0f), medkitDef, false, 0f, 1, new Color(0.28f, 0.90f, 0.55f));
        SpawnPickup(pickupsRoot.transform, new Vector3(15.5f, 0.95f, 3.0f), medkitDef, false, 0f, 1, new Color(0.28f, 0.90f, 0.55f));

        // Jefe Final (Mechanical_Martyr escalado 1.8x)
        var martyrPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Overborne/Gameplay/Content/Mechanical_Martyr.prefab");
        var sentinelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Overborne/Gameplay/Content/Floating_Sentinel.prefab");
        GameObject bossGo = martyrPrefab != null
            ? (GameObject)PrefabUtility.InstantiatePrefab(martyrPrefab)
            : GameObject.CreatePrimitive(PrimitiveType.Capsule);
        bossGo.name = "Cap1_Boss_Martyr";
        bossGo.transform.position = new Vector3(0f, 0.15f, 6.0f);
        bossGo.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        bossGo.transform.localScale = Vector3.one * 1.8f;
        StripGroundComponents(bossGo);

        var bossCc = bossGo.GetComponent<CharacterController>();
        if (bossCc == null)
            bossCc = bossGo.AddComponent<CharacterController>();
        bossCc.height = 2.1f;
        bossCc.radius = 0.65f;
        bossCc.center = new Vector3(0f, 1.05f, 0f);

        var bossCtrl = bossGo.AddComponent<Cap1BossController>();
        bossCtrl.Configure(treasureGate, sentinelPrefab, enemyProjMat);
        EditorUtility.SetDirty(bossCtrl);

        // Motor Mejorado en Sala 3 (Propulsion/T5.prefab)
        var engineGo = new GameObject("UpgradedEngine_Pickup");
        engineGo.transform.position = new Vector3(0f, 1.85f, 31f);
        var enginePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Overborne/Gameplay/Content/Nave/Propulsion/T5.prefab");
        if (enginePrefab != null)
        {
            var engVis = (GameObject)PrefabUtility.InstantiatePrefab(enginePrefab);
            engVis.transform.SetParent(engineGo.transform, false);
            engVis.transform.localPosition = Vector3.zero;
            engVis.transform.localScale = Vector3.one * 0.72f;
            StripVisualOnly(engVis);
        }
        else
        {
            var fallback = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fallback.transform.SetParent(engineGo.transform, false);
            Object.DestroyImmediate(fallback.GetComponent<Collider>());
            fallback.GetComponent<MeshRenderer>().sharedMaterial = pedestalGlowMat;
        }
        var engCol = engineGo.AddComponent<SphereCollider>();
        engCol.isTrigger = true;
        engCol.radius = 1.6f;
        var enginePickup = engineGo.AddComponent<Cap1UpgradedEnginePickup>();
        enginePickup.Configure(extraction);
        EditorUtility.SetDirty(enginePickup);

        // HUD
        AttachGroundHud(mapGraph, panelSettings, player, extraction, null, camGo.transform, bossCtrl, enginePickup);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, BossScenePath);
    }

    static Material EnsureSolidMaterial(string fileName, Color color)
    {
        string path = $"{ContentFolder}/{fileName}";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader) { color = color };
            AssetDatabase.CreateAsset(mat, path);
        }
        return mat;
    }

    static void AttachGroundHud(
        Cap1MapGraph mapGraph,
        PanelSettings panelSettings,
        Cap1GroundPlayerController player,
        Cap1GroundExtractionPoint extraction,
        Cap1WaveSpawner spawner,
        Transform camTransform,
        Cap1BossController boss = null,
        Cap1UpgradedEnginePickup enginePickup = null)
    {
        var hudGo = new GameObject("Cap1GroundHUD");
        var uiDoc = hudGo.AddComponent<UIDocument>();
        uiDoc.panelSettings = panelSettings;
        var ctrl = hudGo.AddComponent<Cap1GroundLevelController>();
        var so = new SerializedObject(ctrl);
        so.FindProperty("fallbackMapGraph").objectReferenceValue = mapGraph;
        so.FindProperty("player").objectReferenceValue = player;
        so.FindProperty("extractionPoint").objectReferenceValue = extraction;
        so.FindProperty("waveSpawner").objectReferenceValue = spawner;
        so.FindProperty("bossController").objectReferenceValue = boss;
        so.FindProperty("enginePickup").objectReferenceValue = enginePickup;
        so.FindProperty("cameraTransform").objectReferenceValue = camTransform;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(ctrl);
    }

    static void SpawnPickup(Transform parent, Vector3 pos, ResourceDefinition def, bool isFuel, float fuelAmt, int qty, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = isFuel ? "Pickup_Combustible" : (def != null ? $"Pickup_{def.name}" : "Pickup_Resource");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * 0.65f;

        Object.DestroyImmediate(go.GetComponent<Collider>());
        var col = go.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 1.4f;

        var mat = EnsureLaserMaterial($"Cap1_Pickup_{ColorUtility.ToHtmlStringRGB(color)}.mat", color);
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;

        var pickup = go.AddComponent<Cap1GroundPickup>();
        if (isFuel) pickup.ConfigureFuel(def, fuelAmt);
        else pickup.ConfigureResource(def, qty);
    }

    static void SpawnCreditsPickup(Transform parent, Vector3 pos, int credits, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = $"Pickup_Credits_{credits}";
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * 0.65f;

        Object.DestroyImmediate(go.GetComponent<Collider>());
        var col = go.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 1.4f;

        var mat = EnsureLaserMaterial($"Cap1_Pickup_{ColorUtility.ToHtmlStringRGB(color)}.mat", color);
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;

        var pickup = go.AddComponent<Cap1GroundPickup>();
        pickup.ConfigureCredits(credits);
    }

    static void SpawnStaticGroundEnemy(Transform parent, GameObject prefab, Vector3 pos, float hp, float speed, float dmg, bool ranged, int credits, Material projMat)
    {
        GameObject go = prefab != null ? (GameObject)PrefabUtility.InstantiatePrefab(prefab) : GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        StripGroundComponents(go);

        var cc = go.GetComponent<CharacterController>();
        if (cc == null)
        {
            cc = go.AddComponent<CharacterController>();
            cc.height = 1.9f;
            cc.radius = 0.45f;
            cc.center = new Vector3(0f, 0.95f, 0f);
        }

        var enemy = go.AddComponent<Cap1GroundEnemy>();
        enemy.Configure(hp, speed, dmg, ranged, credits, projMat);
    }

    static void CreateStarfield(System.Random rng, params Material[] starMats)
    {
        var root = new GameObject("Starfield");
        for (int i = 0; i < 320; i++)
        {
            var star = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            star.name = $"Star_{i:000}";
            star.transform.SetParent(root.transform, false);
            Object.DestroyImmediate(star.GetComponent<Collider>());

            float x = (float)(rng.NextDouble() * 270.0 - 25.0);
            float y = (float)(rng.NextDouble() * 48.0 - 24.0);
            float z = (float)(14.0 + rng.NextDouble() * 38.0);
            star.transform.position = new Vector3(x, y, z);

            float size = 0.06f + (float)rng.NextDouble() * 0.16f;
            star.transform.localScale = Vector3.one * size;

            var mr = star.GetComponent<MeshRenderer>();
            if (mr != null && starMats != null && starMats.Length > 0)
            {
                mr.sharedMaterial = starMats[i % starMats.Length];
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
        }
    }

    static void EnsureBuildSettingsScenes(params string[] requiredPaths)
    {
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        for (int i = 0; i < requiredPaths.Length; i++)
        {
            string path = requiredPaths[i];
            bool exists = false;
            for (int j = 0; j < list.Count; j++)
            {
                if (list[j].path == path)
                {
                    list[j].enabled = true;
                    exists = true;
                    break;
                }
            }
            if (!exists)
                list.Add(new EditorBuildSettingsScene(path, true));
        }
        EditorBuildSettings.scenes = list.ToArray();
    }

    static void EnsureFolder(string parent, string folderName)
    {
        string combined = Path.Combine(parent, folderName).Replace("\\", "/");
        if (!AssetDatabase.IsValidFolder(combined))
            AssetDatabase.CreateFolder(parent, folderName);
    }
}
