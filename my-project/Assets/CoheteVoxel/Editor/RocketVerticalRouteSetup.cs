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
    public class RocketObstacleModelImporter : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(RocketVerticalRouteSetup.Folder + "/Models/") || !assetPath.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)) return;
            var model = (ModelImporter)assetImporter;
            model.importCameras = false; model.importLights = false; model.importAnimation = false;
            model.globalScale = 1; model.useFileScale = true;
            model.importNormals = ModelImporterNormals.Import;
            model.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            model.addCollider = false;
        }
    }

    /// <summary>Importa mallas reales de Blender y migra solo los elementos de la ruta.</summary>
    [InitializeOnLoad]
    public static class RocketVerticalRouteSetup
    {
        public const string Folder = RocketRouteSetup.Folder + "/BlenderObstacles";
        public const string Revision = "blender-vertical-v1";
        private const string Request = Folder + "/install_requested.txt";
        private const string Applied = Folder + "/vertical_applied.txt";
        private const string Status = Folder + "/installation_status.json";
        private static double nextCheck;

        [Serializable] public class BoxData { public Vector3 center, size; }
        [Serializable] public class ModelData
        {
            public string id, assetPath;
            public int voxelCount, vertices, triangles;
            public Vector3 boundsCenter, boundsSize;
            public BoxData[] boxes;
        }
        [Serializable] public class PaletteData { public string name; public float[] rgba; }
        [Serializable] public class Manifest { public string revision; public float cellSize; public PaletteData[] palette; public ModelData[] models; }
        [Serializable] private class Result { public string status, revision = Revision, backup, error; public int models, instances, colliders; }

        static RocketVerticalRouteSetup() { EditorApplication.update += CheckRequest; }

        private static void CheckRequest()
        {
            if (EditorApplication.timeSinceStartup < nextCheck) return;
            nextCheck = EditorApplication.timeSinceStartup + 2;
            if (!File.Exists(Request) || File.Exists(Applied) && File.ReadAllText(Applied).Trim() == Revision) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            var scene = SceneManager.GetSceneByPath(RocketFlightIntegration.ScenePath);
            if (scene.IsValid() && scene.isDirty)
            {
                WriteStatus(new Result { status = "WAITING_FOR_SAVE", error = "Guarda SampleScene para aplicar sin perder cambios del Editor." });
                return;
            }
            try
            {
                Apply();
                if (File.ReadAllText(Request).Contains("validate")) EditorApplication.delayCall += RocketRouteValidation.Run;
            }
            catch (Exception exception)
            {
                WriteStatus(new Result { status = "FAIL", error = exception.ToString() });
                Debug.LogException(exception);
                // Evita repetir una operacion fallida automaticamente. El menu permite reintentar.
                nextCheck = double.PositiveInfinity;
            }
        }

        [MenuItem("Tools/Cohete Voxel/Importar obstaculos Blender y aplicar ruta vertical")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Sal de Play Mode antes de aplicar.");
            string manifestPath = Folder + "/manifest.json";
            if (!File.Exists(manifestPath)) throw new FileNotFoundException("Genera primero ../ObstaculosVoxel/scripts/generate_obstacles.py", manifestPath);
            var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(manifestPath));
            if (manifest.revision != Revision || manifest.models == null || manifest.models.Length != 6)
                throw new InvalidOperationException("Manifest de modelos incompleto o de otra revision.");
            var scene = SceneManager.GetSceneByPath(RocketFlightIntegration.ScenePath);
            if (!scene.IsValid() || !scene.isLoaded) scene = EditorSceneManager.OpenScene(RocketFlightIntegration.ScenePath, OpenSceneMode.Additive);
            if (scene.isDirty) throw new InvalidOperationException("Guarda SampleScene antes de modificar la ruta. No se descartaron cambios.");
            GameObject root = null;
            foreach (var candidate in scene.GetRootGameObjects()) if (candidate.name == RocketRouteSetup.RootName) root = candidate;
            if (root == null)
            {
                RocketRouteSetup.InstallBase();
                foreach (var candidate in scene.GetRootGameObjects()) if (candidate.name == RocketRouteSetup.RootName) root = candidate;
            }
            if (root == null) throw new InvalidOperationException("No existe la raiz de la ruta.");
            var route = root.GetComponent<RocketRoute>();
            var points = root.GetComponentsInChildren<RocketRouteCheckpoint>(true);
            var pickups = root.GetComponentsInChildren<RocketFuelPickup>(true);
            if (route == null || route.Nave == null || points.Length != 5 || pickups.Length != 3)
                throw new InvalidOperationException("La migracion espera la ruta base de cinco balizas y tres recargas.");
            if (File.Exists(Applied) && File.ReadAllText(Applied).Trim() == Revision)
            {
                Debug.Log("La ruta vertical ya fue aplicada. Se conservan las ediciones posteriores.", root); return;
            }

            var result = new Result { status = "RUNNING", models = manifest.models.Length };
            string backupFolder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../ObstaculosVoxel/UnityBackup"));
            Directory.CreateDirectory(backupFolder);
            result.backup = Path.Combine(backupFolder, "SampleScene_before_vertical_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".unity");
            File.Copy(scene.path, result.backup, false);
            var prefabs = BuildPrefabs(manifest);
            Undo.IncrementCurrentGroup();
            int undo = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Ruta vertical con modelos Blender");
            Undo.RegisterFullObjectHierarchyUndo(root, "Migrar ruta vertical");
            try
            {
                float z = route.Nave.transform.position.z;
                var positions = new[] { new Vector3(0, 12, z), new Vector3(3, 30, z), new Vector3(-2, 50, z), new Vector3(3, 72, z), new Vector3(0, 96, z) };
                for (int i = 0; i < points.Length; i++)
                {
                    points[i].transform.position = positions[i];
                    var trigger = points[i].GetComponent<BoxCollider>(); trigger.size = new Vector3(14, 7, 7);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(trigger);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(points[i].transform);
                    foreach (var mesh in points[i].GetComponentsInChildren<MeshFilter>())
                    {
                        var source = PrefabUtility.GetCorrespondingObjectFromSource(mesh.transform);
                        if (source == null) continue;
                        Vector3 local = source.localPosition; local.x *= 1.8f; mesh.transform.localPosition = local;
                        Vector3 scale = source.localScale; if (mesh.name == "Marco_Horizontal") scale.x *= 1.8f;
                        mesh.transform.localScale = scale;
                        PrefabUtility.RecordPrefabInstancePropertyModifications(mesh.transform);
                    }
                }
                for (int i = 0; i < pickups.Length; i++)
                {
                    pickups[i].transform.position = positions[i + 1];
                    var trigger = pickups[i].GetComponent<BoxCollider>(); trigger.size = new Vector3(10, 4, 6);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(trigger);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(pickups[i].transform);
                }
                var obstacleRoot = root.transform.Find("03_Obstaculos_Solidos");
                var replaced = new HashSet<string> { "Roca_Inicio_Izquierda", "Roca_Inicio_Derecha", "Columna_01", "Portico_01", "Asteroide_01", "Columna_02", "Roca_Central", "Asteroide_02", "Portico_02", "Columna_03", "Escombros_Final" };
                var remove = new List<GameObject>();
                foreach (Transform child in obstacleRoot)
                    if (replaced.Contains(child.name)) remove.Add(child.gameObject);
                foreach (var item in remove) Undo.DestroyObjectImmediate(item);
                Place(prefabs["Roca_Estratificada"], obstacleRoot, route, new Vector3(-15, 10, z), "Roca_Inicio_Izquierda");
                Place(prefabs["Roca_Estratificada"], obstacleRoot, route, new Vector3(15, 19, z), "Roca_Inicio_Derecha");
                Place(prefabs["Columna_Fragmentada"], obstacleRoot, route, new Vector3(-16, 30, z), "Columna_01");
                Place(prefabs["Asteroide_Mineral"], obstacleRoot, route, new Vector3(16, 39, z), "Asteroide_01");
                Place(prefabs["Portal_Ascenso"], obstacleRoot, route, new Vector3(0, 43, z), "Portal_Ascenso_01");
                Place(prefabs["Cristales_Voxel"], obstacleRoot, route, new Vector3(-16, 52, z), "Cristales_01");
                Place(prefabs["Satelite_Chatarra"], obstacleRoot, route, new Vector3(17, 61, z), "Chatarra_01");
                Place(prefabs["Roca_Estratificada"], obstacleRoot, route, new Vector3(-16, 69, z), "Roca_Central");
                Place(prefabs["Portal_Ascenso"], obstacleRoot, route, new Vector3(0, 79, z), "Portal_Ascenso_02");
                Place(prefabs["Asteroide_Mineral"], obstacleRoot, route, new Vector3(17, 86, z), "Asteroide_02");
                Place(prefabs["Cristales_Voxel"], obstacleRoot, route, new Vector3(-15, 93, z), "Cristales_02");
                Place(prefabs["Satelite_Chatarra"], obstacleRoot, route, new Vector3(18, 102, z), "Chatarra_Final");
                result.instances = 12;
                result.colliders = obstacleRoot.GetComponentsInChildren<RocketRouteObstacle>().Length;

                var guide = root.transform.Find("04_Guia_Visual_Sin_Collider");
                var oldGuide = new List<GameObject>();
                foreach (Transform child in guide) if (child.name == "Guia") oldGuide.Add(child.gameObject);
                foreach (var item in oldGuide) Undo.DestroyObjectImmediate(item);
                var cyan = AssetDatabase.LoadAssetAtPath<Material>(RocketRouteSetup.Folder + "/Materials/Baliza_Cian.mat");
                Vector3 previous = route.Nave.transform.position;
                foreach (var position in positions) { BuildGuide(guide, previous, position, cyan); previous = position; }
                var platform = root.transform.Find("Plataforma_B");
                if (platform != null) platform.position = new Vector3(16, 91, z); // Muelle lateral, nunca debajo del ascenso.
                route.Configure(route.Nave, points, pickups, new Bounds(new Vector3(0, 54, z), new Vector3(64, 132, 16)));
                EditorUtility.SetDirty(route);
                EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
                AssetDatabase.SaveAssets();
                Undo.CollapseUndoOperations(undo);
                File.WriteAllText(Applied, Revision);
                result.status = "PASS"; WriteStatus(result);
                Selection.activeGameObject = root;
                Debug.Log("VX_VERTICAL_ROUTE_PASS: 6 modelos Blender, 12 obstaculos, " + result.colliders + " colliders. Ascenso hasta Y=96 m, balizas de 14 m de ancho.", root);
            }
            catch (Exception exception)
            {
                result.status = "FAIL"; result.error = exception.ToString(); WriteStatus(result);
                // Restaurar solo nuestras operaciones de esta migracion, nunca cambios previos del usuario.
                Undo.RevertAllDownToGroup(undo);
                throw;
            }
        }

        private static Dictionary<string, GameObject> BuildPrefabs(Manifest manifest)
        {
            EnsureFolder(Folder + "/Materials"); EnsureFolder(Folder + "/Prefabs");
            var palette = new Dictionary<string, Material>();
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidOperationException("Falta shader URP/Lit.");
            foreach (var data in manifest.palette)
            {
                string path = Folder + "/Materials/" + data.name + ".mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    material = new Material(shader) { name = data.name };
                    var color = new Color(data.rgba[0], data.rgba[1], data.rgba[2], data.rgba[3]);
                    material.SetColor("_BaseColor", color); material.SetFloat("_Smoothness", .12f);
                    if (data.name == "VX_Ob_Ore" || data.name == "VX_Ob_Crystal")
                    { material.EnableKeyword("_EMISSION"); material.SetColor("_EmissionColor", color * .25f); }
                    AssetDatabase.CreateAsset(material, path);
                }
                palette.Add(data.name, material);
            }
            var result = new Dictionary<string, GameObject>();
            foreach (var data in manifest.models)
            {
                var importer = AssetImporter.GetAtPath(data.assetPath) as ModelImporter;
                if (importer == null) throw new InvalidOperationException("FBX no importado: " + data.assetPath);
                foreach (var pair in palette)
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key), pair.Value);
                importer.SaveAndReimport();
                string path = Folder + "/Prefabs/" + data.id + ".prefab";
                // Before the migration succeeds these assets are still being assembled.
                // After Applied is written, Apply returns before rebuilding any prefab.
                var prefabRoot = new GameObject(data.id); prefabRoot.tag = RocketRouteTags.Obstacle;
                try
                {
                    var visual = new GameObject("Visual_Blender").transform;
                    visual.SetParent(prefabRoot.transform, false);
                    // Keep importer axis transforms: manifest boxes already use Unity handedness.
                    var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(data.assetPath));
                    model.transform.SetParent(visual, false);
                    var actual = RocketFlightIntegration.LocalBounds(prefabRoot.transform, model.GetComponentsInChildren<Renderer>());
                    if ((actual.center - data.boundsCenter).magnitude > .03f || (actual.size - data.boundsSize).magnitude > .03f)
                        throw new InvalidOperationException("FBX y colliders desalineados: " + data.id + "; importado=" + actual + "; esperado=" + data.boundsCenter + "/" + data.boundsSize);
                    foreach (var renderer in model.GetComponentsInChildren<Renderer>())
                        foreach (var material in renderer.sharedMaterials)
                            if (material == null || material.shader != shader) throw new InvalidOperationException("Material no remapeado: " + data.id);
                    for (int i = 0; i < data.boxes.Length; i++)
                    {
                        var child = new GameObject("Collider_" + i.ToString("D3"));
                        child.transform.SetParent(prefabRoot.transform, false); child.tag = RocketRouteTags.Obstacle;
                        var box = child.AddComponent<BoxCollider>(); box.center = data.boxes[i].center; box.size = data.boxes[i].size;
                        child.AddComponent<RocketRouteObstacle>();
                    }
                    result.Add(data.id, PrefabUtility.SaveAsPrefabAsset(prefabRoot, path));
                }
                finally { Object.DestroyImmediate(prefabRoot); }
            }
            return result;
        }

        private static void Place(GameObject prefab, Transform parent, RocketRoute route, Vector3 position, string name)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            Undo.RegisterCreatedObjectUndo(instance, "Colocar obstaculo Blender");
            instance.name = name; instance.transform.position = position;
            foreach (var hazard in instance.GetComponentsInChildren<RocketRouteObstacle>())
            { hazard.Configure(route); PrefabUtility.RecordPrefabInstancePropertyModifications(hazard); }
        }

        private static void BuildGuide(Transform parent, Vector3 from, Vector3 to, Material material)
        {
            int count = Mathf.CeilToInt(Vector3.Distance(from, to) / 1.8f);
            for (int i = 1; i < count; i++)
            {
                var item = GameObject.CreatePrimitive(PrimitiveType.Cube); item.name = "Guia";
                Undo.RegisterCreatedObjectUndo(item, "Actualizar guia vertical");
                item.transform.SetParent(parent, false);
                item.transform.position = Vector3.Lerp(from, to, i / (float)count) + Vector3.forward * 2.7f;
                item.transform.localScale = Vector3.one * .22f;
                item.GetComponent<Renderer>().sharedMaterial = material; Object.DestroyImmediate(item.GetComponent<Collider>());
            }
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/'); EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static void WriteStatus(Result result) { File.WriteAllText(Status, JsonUtility.ToJson(result, true)); }
    }
}
