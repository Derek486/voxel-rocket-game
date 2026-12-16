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
    const string MapGraphPath = ContentFolder + "/Cap1_MapGraph.asset";
    const string PanelSettingsPath = ContentFolder + "/Cap1PanelSettings.asset";

    [MenuItem("Overborne/Cap1/Crear Escena y Grafo Fase 1")]
    public static void CreatePhase1SceneAndGraph()
    {
        BuildAllCap1Scenes();
    }

    [MenuItem("Overborne/Cap1/Crear Escenas y Grafo (Fase 1 y 2)")]
    public static void BuildAllCap1Scenes()
    {
        EnsureFolder("Assets/Overborne/Escenas", "Cap1");
        EnsureFolder("Assets/Overborne/Gameplay/Content", "Cap1");
        EnsureFolder(ContentFolder, "Nodos");
        EnsureFolder("Assets/Overborne/Prefabs", "Cap1");

        var panelSettings = EnsurePanelSettings();
        var mapGraph = CreateOrUpdateMapGraph();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        mapGraph = AssetDatabase.LoadAssetAtPath<Cap1MapGraph>(MapGraphPath);

        CreateOrUpdateFlightScene(mapGraph, panelSettings);
        CreateOrUpdateHubScene(mapGraph, panelSettings);
        EnsureBuildSettingsScenes(HubScenePath, FlightScenePath);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[Cap1] Escenas y grafo actualizados: " + HubScenePath + " y " + FlightScenePath);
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
            1, new Vector2(0.18f, 0.20f));
        var ruinas = CreateOrUpdateNode("cap1_ruinas", "Ruinas", Cap1NodeType.GroundCombatWaves,
            "Plataforma en ruinas custodiada por oleadas de Androides Penitenciales.",
            1, new Vector2(0.50f, 0.20f));
        var mercader = CreateOrUpdateNode("cap1_mercader", "Mercader", Cap1NodeType.SafeMerchant,
            "Puesto comercial seguro. Compra y vende recursos, botiquines y combustible con CR.",
            1, new Vector2(0.82f, 0.20f));

        var restos = CreateOrUpdateNode("cap1_restos", "Restos", Cap1NodeType.GroundScavenge,
            "Campo de escombros orbitales con componentes tecnológicos y reservas de combustible.",
            2, new Vector2(0.30f, 0.40f));
        var patrulla = CreateOrUpdateNode("cap1_patrulla", "Patrulla", Cap1NodeType.ShipFlight,
            "Tramo de vuelo A → B atravesando basura espacial y centinelas flotantes.",
            2, new Vector2(0.70f, 0.40f), "Overborne_Cap1_Flight");

        var taller = CreateOrUpdateNode("cap1_taller", "Taller", Cap1NodeType.SafeWorkshop,
            "Estación de mantenimiento segura. Repara la nave, reposta e instala mejoras.",
            3, new Vector2(0.25f, 0.60f));
        var deposito = CreateOrUpdateNode("cap1_deposito", "Depósito", Cap1NodeType.GroundScavenge,
            "Antiguo depósito de combustible. Ideal para recargar el tanque antes del tramo final.",
            3, new Vector2(0.75f, 0.60f));

        var bunker = CreateOrUpdateNode("cap1_bunker", "Búnker", Cap1NodeType.GroundCombatWaves,
            "Fortificación orbital defendida por múltiples oleadas penitenciales.",
            4, new Vector2(0.32f, 0.80f));
        var vigilancia = CreateOrUpdateNode("cap1_vigilancia", "Vigilancia", Cap1NodeType.ShipFlight,
            "Corredor aéreo vigilado de alta exigencia. Vuela de A a B gestionando el combustible.",
            4, new Vector2(0.68f, 0.80f), "Overborne_Cap1_Flight");

        var orbitaLimite = CreateOrUpdateNode("cap1_orbita_limite", "Órbita Límite", Cap1NodeType.FinalBoss,
            "Nodo final del Capítulo I. Derrota al jefe para recuperar el motor mejorado y escapar.",
            5, new Vector2(0.50f, 1.00f));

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

        var agents = root.GetComponentsInChildren<UnityEngine.AI.NavMeshAgent>(true);
        for (int i = 0; i < agents.Length; i++)
        {
            if (agents[i] != null)
                Object.DestroyImmediate(agents[i]);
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
