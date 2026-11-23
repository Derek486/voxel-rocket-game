using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace CoheteVoxelTools
{
    /// <summary>Construye assets editables y coloca el recorrido sin reemplazar la nave ni el escenario previo.</summary>
    public static class RocketRouteSetup
    {
        public const string Folder = "Assets/CoheteVoxel/Route";
        public const string RootName = "Ruta_Voxel_A_B";
        private static Material rock, rockLight, metal, warning, cyan, green, white, fuel;

        [MenuItem("Tools/Cohete Voxel/Crear ruta A-B con colliders")]
        public static void Install()
        {
            if (File.Exists(RocketVerticalRouteSetup.Folder + "/manifest.json")) RocketVerticalRouteSetup.Apply();
            else InstallBase();
        }

        internal static void InstallBase()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Sal de Play Mode antes de crear la ruta.");
            var scene = SceneManager.GetSceneByPath(RocketFlightIntegration.ScenePath);
            if (!scene.IsValid() || !scene.isLoaded)
                scene = EditorSceneManager.OpenScene(RocketFlightIntegration.ScenePath, OpenSceneMode.Additive);
            foreach (var item in scene.GetRootGameObjects())
                if (item.name == RootName)
                {
                    Debug.Log("La ruta ya existe; se conserva sin regenerar ni sobrescribir tus cambios.", item);
                    Selection.activeGameObject = item; return;
                }
            NaveController ship = null;
            GameObject platform = null;
            foreach (var item in scene.GetRootGameObjects())
            {
                var found = item.GetComponentInChildren<NaveController>(true);
                if (found != null) ship = found;
                if (item.name == "Plataforma") platform = item;
            }
            if (ship == null) throw new InvalidOperationException("No se encontro NaveController en SampleScene.");
            EnsureTags();
            EnsureFolder(Folder); EnsureFolder(Folder + "/Materials"); EnsureFolder(Folder + "/Prefabs");
            rock = MakeMaterial("Roca_Gris", new Color(.23f, .29f, .35f));
            rockLight = MakeMaterial("Roca_Clara", new Color(.40f, .48f, .53f));
            metal = MakeMaterial("Metal_Oscuro", new Color(.10f, .16f, .23f));
            warning = MakeMaterial("Peligro_Naranja", new Color(1f, .35f, .08f));
            cyan = MakeMaterial("Baliza_Cian", new Color(.12f, .85f, 1f), true);
            green = MakeMaterial("Meta_Verde", new Color(.25f, 1f, .45f), true);
            white = MakeMaterial("Panel_Marfil", new Color(.88f, .92f, .87f));
            fuel = MakeMaterial("Energia_Lima", new Color(.7f, 1f, .15f), true);
            var templates = BuildPrefabs();

            var root = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(root, scene);
            Undo.RegisterCreatedObjectUndo(root, "Crear recorrido voxel A-B");
            var route = root.AddComponent<RocketRoute>();
            var checkpointsRoot = Group("01_Balizas_Ordenadas", root.transform);
            var pickupsRoot = Group("02_Recargas_Combustible", root.transform);
            var obstaclesRoot = Group("03_Obstaculos_Solidos", root.transform);
            var guideRoot = Group("04_Guia_Visual_Sin_Collider", root.transform);

            Undo.RecordObject(ship.gameObject, "Asignar tag Player"); ship.tag = RocketRouteTags.Player;
            if (platform != null) { Undo.RecordObject(platform, "Asignar tag LaunchPad"); platform.tag = RocketRouteTags.Launch; }
            // Solo la instancia de esta escena: el prefab de vuelo conserva su regeneracion original.
            Undo.RecordObject(ship, "Usar recargas de la ruta");
            var serialized = new SerializedObject(ship);
            serialized.FindProperty("regeneracionPorSegundo").floatValue = 0;
            serialized.ApplyModifiedProperties();
            if (PrefabUtility.IsPartOfPrefabInstance(ship)) PrefabUtility.RecordPrefabInstancePropertyModifications(ship);
            if (PrefabUtility.IsPartOfPrefabInstance(ship.gameObject)) PrefabUtility.RecordPrefabInstancePropertyModifications(ship.gameObject);
            if (platform != null && PrefabUtility.IsPartOfPrefabInstance(platform)) PrefabUtility.RecordPrefabInstancePropertyModifications(platform);

            float z = ship.transform.position.z;
            var positions = new[] { new Vector3(0, 9, z), new Vector3(10, 16, z), new Vector3(23, 21, z), new Vector3(36, 17, z), new Vector3(48, 9, z) };
            var checkpoints = new RocketRouteCheckpoint[positions.Length];
            Vector3 previous = ship.transform.position;
            for (int i = 0; i < positions.Length; i++)
            {
                bool finish = i == positions.Length - 1;
                var instance = Place(templates[finish ? "Meta_B" : "Baliza"], checkpointsRoot, positions[i], finish ? "B_Meta" : "Baliza_" + (i + 1));
                var point = instance.GetComponent<RocketRouteCheckpoint>();
                point.Configure(route, instance.GetComponentsInChildren<Renderer>(), finish ? green : cyan, green);
                PrefabUtility.RecordPrefabInstancePropertyModifications(point);
                checkpoints[i] = point;
                Label(instance.transform, finish ? "B  META" : (i + 1).ToString(), new Vector3(0, 4.7f, -1.3f), finish ? Color.green : Color.cyan);
                Guide(guideRoot, previous, positions[i]); previous = positions[i];
            }
            var pickups = new RocketFuelPickup[3];
            int[] fuelPoints = { 1, 2, 3 };
            for (int i = 0; i < pickups.Length; i++)
            {
                var item = Place(templates["Recarga"], pickupsRoot, positions[fuelPoints[i]], "Recarga_" + (i + 1));
                pickups[i] = item.GetComponent<RocketFuelPickup>();
                pickups[i].Configure(route, item.transform.Find("Visual"));
                PrefabUtility.RecordPrefabInstancePropertyModifications(pickups[i]);
                Label(item.transform, "+ FUEL", new Vector3(0, -2, -1.3f), new Color(.7f, 1, .15f));
            }

            PlaceObstacle(templates["Roca_Escalonada"], obstaclesRoot, route, new Vector3(-6, 5, z), "Roca_Inicio_Izquierda");
            PlaceObstacle(templates["Roca_Escalonada"], obstaclesRoot, route, new Vector3(5, 3, z), "Roca_Inicio_Derecha");
            PlaceObstacle(templates["Columna"], obstaclesRoot, route, new Vector3(10, 4, z), "Columna_01");
            PlaceObstacle(templates["Portico"], obstaclesRoot, route, new Vector3(16, 18.5f, z), "Portico_01");
            PlaceObstacle(templates["Asteroide"], obstaclesRoot, route, new Vector3(15, 28, z), "Asteroide_01");
            PlaceObstacle(templates["Columna"], obstaclesRoot, route, new Vector3(23, 6, z), "Columna_02");
            PlaceObstacle(templates["Roca_Escalonada"], obstaclesRoot, route, new Vector3(30, 10, z), "Roca_Central");
            PlaceObstacle(templates["Asteroide"], obstaclesRoot, route, new Vector3(33, 27, z), "Asteroide_02");
            PlaceObstacle(templates["Portico"], obstaclesRoot, route, new Vector3(42, 13, z), "Portico_02");
            PlaceObstacle(templates["Columna"], obstaclesRoot, route, new Vector3(37, 3, z), "Columna_03");
            PlaceObstacle(templates["Escombros"], obstaclesRoot, route, new Vector3(53, 18, z), "Escombros_Final");
            var destination = Group("Plataforma_B", root.transform);
            destination.position = new Vector3(48, 2, z); destination.tag = RocketRouteTags.Finish;
            Block(destination, "Base_Segura", Vector3.zero, new Vector3(10, 1, 6), metal, true);
            for (int x = -4; x <= 4; x += 2) Block(destination, "Panel_Meta", new Vector3(x, .55f, 0), new Vector3(.8f, .1f, 4), green, false);
            Label(root.transform, "A  DESPEGUE", new Vector3(0, 4.8f, z + 2), Color.cyan);
            route.Configure(ship, checkpoints, pickups, new Bounds(new Vector3(24, 15, z), new Vector3(78, 46, 14)));
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = root;
            Debug.Log("VX_ROUTE_INSTALLED: 5 balizas, 3 recargas, 11 obstaculos voxel. Control manual A -> B.");
        }

        private static Dictionary<string, GameObject> BuildPrefabs()
        {
            var result = new Dictionary<string, GameObject>();
            foreach (var kind in new[] { "Baliza", "Meta_B", "Recarga", "Roca_Escalonada", "Columna", "Portico", "Asteroide", "Escombros" })
            {
                string path = Folder + "/Prefabs/" + kind + ".prefab";
                var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (existing != null) { result.Add(kind, existing); continue; }
                var item = new GameObject(kind);
                try
                {
                    if (kind == "Baliza" || kind == "Meta_B")
                    {
                        bool finish = kind == "Meta_B"; item.tag = finish ? RocketRouteTags.Finish : RocketRouteTags.Checkpoint;
                        var box = item.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = new Vector3(6.5f, 7, 5);
                        for (int side = -1; side <= 1; side += 2)
                        {
                            Block(item.transform, "Marco_Vertical", new Vector3(side * 3.75f, 0, 1.5f), new Vector3(.4f, 8, .4f), finish ? green : cyan, false);
                            Block(item.transform, "Marco_Horizontal", new Vector3(0, side * 4, 1.5f), new Vector3(7.9f, .4f, .4f), finish ? green : cyan, false);
                            for (int y = -1; y <= 1; y += 2)
                                Block(item.transform, "Esquina_Voxel", new Vector3(side * 3.75f, y * 4, 1.5f), Vector3.one * .8f, white, false);
                        }
                        item.AddComponent<RocketRouteCheckpoint>().Configure(null, item.GetComponentsInChildren<Renderer>(), finish ? green : cyan, green);
                    }
                    else if (kind == "Recarga")
                    {
                        item.tag = RocketRouteTags.Fuel;
                        var box = item.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = new Vector3(2.8f, 3, 4);
                        var visual = Group("Visual", item.transform);
                        Block(visual, "Deposito", Vector3.zero, new Vector3(1.2f, 1.6f, 1.2f), metal, false);
                        Block(visual, "Energia", new Vector3(0, 0, -.65f), new Vector3(.8f, 1.2f, .15f), fuel, false);
                        Block(visual, "Tapa", new Vector3(0, 1, 0), new Vector3(.8f, .4f, .8f), white, false);
                        Block(visual, "Banda", new Vector3(0, -.6f, 0), new Vector3(1.4f, .3f, 1.4f), fuel, false);
                        Block(visual, "Mas_H", new Vector3(0, .1f, -.77f), new Vector3(.7f, .2f, .1f), white, false);
                        Block(visual, "Mas_V", new Vector3(0, .1f, -.77f), new Vector3(.2f, .7f, .1f), white, false);
                        item.AddComponent<RocketFuelPickup>().Configure(null, visual);
                    }
                    else
                    {
                        item.tag = RocketRouteTags.Obstacle;
                        if (kind == "Roca_Escalonada")
                        {
                            Hazard(item.transform, "Base", new Vector3(0, -1, 0), new Vector3(5, 2, 4), rock);
                            Hazard(item.transform, "Estrato", new Vector3(-.5f, .5f, 0), new Vector3(4, 1, 3), rockLight);
                            Hazard(item.transform, "Cima", new Vector3(-1, 1.5f, 0), new Vector3(2, 1, 2), rock);
                            Hazard(item.transform, "Saliente", new Vector3(2.5f, -.5f, 0), new Vector3(1, 1, 2), rockLight);
                        }
                        else if (kind == "Columna")
                        {
                            Hazard(item.transform, "Cimiento", new Vector3(0, -3, 0), new Vector3(5, 2, 4), rock);
                            Hazard(item.transform, "Pilar", Vector3.zero, new Vector3(3, 4, 3), rockLight);
                            Hazard(item.transform, "Capitel", new Vector3(0, 2.5f, 0), new Vector3(4, 1, 4), metal);
                            Hazard(item.transform, "Aviso", new Vector3(0, 3.2f, 0), new Vector3(2, .4f, 3), warning);
                        }
                        else if (kind == "Portico")
                        {
                            // Abertura horizontal: el vuelo cruza de izquierda a derecha en XY.
                            Hazard(item.transform, "Pilar_I", new Vector3(0, -8.5f, 0), new Vector3(9, 2, 3), metal);
                            Hazard(item.transform, "Pilar_D", new Vector3(0, 8.5f, 0), new Vector3(9, 2, 3), metal);
                            Hazard(item.transform, "Dintel", new Vector3(0, 0, 4), new Vector3(9, 19, 1), rockLight);
                            for (int side = -1; side <= 1; side += 2)
                                for (int y = -3; y <= 3; y += 2)
                                    Block(item.transform, "Franja_Peligro", new Vector3(y, side * 8.5f, -1.55f), new Vector3(.5f, 2.05f, .1f), warning, false);
                        }
                        else if (kind == "Asteroide")
                        {
                            Hazard(item.transform, "Nucleo", Vector3.zero, new Vector3(4, 3, 3), rock);
                            Hazard(item.transform, "Cresta", new Vector3(-.5f, 2, 0), new Vector3(3, 1, 2), rockLight);
                            Hazard(item.transform, "Fragmento", new Vector3(2.5f, -.5f, 0), new Vector3(1, 2, 2), rockLight);
                            Hazard(item.transform, "Base", new Vector3(0, -2, 0), new Vector3(2, 1, 2), rockLight);
                        }
                        else
                        {
                            for (int i = 0; i < 5; i++)
                                Hazard(item.transform, "Cubo_" + i, new Vector3((i % 3) * 1.5f - 1.5f, (i / 3) * 2 - 1, 0), Vector3.one * (i % 2 == 0 ? 1.5f : 1), i % 2 == 0 ? metal : warning);
                        }
                    }
                    result.Add(kind, PrefabUtility.SaveAsPrefabAsset(item, path));
                }
                finally { Object.DestroyImmediate(item); }
            }
            return result;
        }

        private static Transform Group(string name, Transform parent)
        {
            var item = new GameObject(name).transform; item.SetParent(parent, false); return item;
        }

        private static GameObject Block(Transform parent, string name, Vector3 position, Vector3 size, Material material, bool solid)
        {
            var item = GameObject.CreatePrimitive(PrimitiveType.Cube); item.name = name;
            item.transform.SetParent(parent, false); item.transform.localPosition = position; item.transform.localScale = size;
            item.GetComponent<Renderer>().sharedMaterial = material;
            if (!solid) Object.DestroyImmediate(item.GetComponent<BoxCollider>());
            return item;
        }

        private static void Hazard(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            var item = Block(parent, name, position, size, material, true);
            item.tag = RocketRouteTags.Obstacle; item.AddComponent<RocketRouteObstacle>();
        }

        private static GameObject Place(GameObject prefab, Transform parent, Vector3 position, string name)
        {
            var item = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            item.name = name; item.transform.position = position; return item;
        }

        private static void PlaceObstacle(GameObject prefab, Transform parent, RocketRoute route, Vector3 position, string name)
        {
            var item = Place(prefab, parent, position, name);
            foreach (var hazard in item.GetComponentsInChildren<RocketRouteObstacle>())
            {
                hazard.Configure(route); PrefabUtility.RecordPrefabInstancePropertyModifications(hazard);
            }
        }

        private static void Guide(Transform parent, Vector3 from, Vector3 to)
        {
            float distance = Vector3.Distance(from, to);
            int steps = Mathf.CeilToInt(distance / 1.8f);
            for (int i = 1; i < steps; i++)
            {
                Vector3 p = Vector3.Lerp(from, to, i / (float)steps); p.z += 2.7f;
                Block(parent, "Guia", p, Vector3.one * .22f, cyan, false);
            }
        }

        private static void Label(Transform parent, string text, Vector3 position, Color color)
        {
            var item = Group("Rotulo_" + text, parent); item.localPosition = position;
            var label = item.gameObject.AddComponent<TextMesh>(); label.text = text;
            label.anchor = TextAnchor.MiddleCenter; label.alignment = TextAlignment.Center;
            label.fontSize = 48; label.characterSize = .13f; label.color = color;
        }

        private static Material MakeMaterial(string name, Color color, bool emissive = false)
        {
            string path = Folder + "/Materials/" + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path); if (existing != null) return existing;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var mat = new Material(shader) { name = name, color = color };
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", .08f);
            if (emissive) { mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", color * .7f); }
            AssetDatabase.CreateAsset(mat, path); return mat;
        }

        private static void EnsureTags()
        {
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var tags = settings.FindProperty("tags");
            foreach (string tag in new[] { RocketRouteTags.Checkpoint, RocketRouteTags.Fuel, RocketRouteTags.Obstacle, RocketRouteTags.Launch })
            {
                bool found = false;
                for (int i = 0; i < tags.arraySize; i++) if (tags.GetArrayElementAtIndex(i).stringValue == tag) found = true;
                if (!found) { int index = tags.arraySize; tags.InsertArrayElementAtIndex(index); tags.GetArrayElementAtIndex(index).stringValue = tag; }
            }
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent); AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
