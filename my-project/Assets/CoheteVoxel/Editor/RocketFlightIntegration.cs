using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace CoheteVoxelTools
{
    public class RocketFlightIntegrationImporter : AssetPostprocessor
    {
        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (string path in imported)
                if (path == "Assets/CoheteVoxel/Flight/integrate.txt")
                { EditorApplication.delayCall += RocketFlightIntegration.Auto; break; }
        }
    }
    [InitializeOnLoad]
    public static class RocketFlightIntegration
    {
        public const string ScenePath = "Assets/Escenas/SampleScene.unity";
        public const string FlightRoot = "Assets/CoheteVoxel/Flight";
        const string Version = "voxel-flight-3-powered";
        static RocketFlightIntegration() { EditorApplication.delayCall += Auto; }
        internal static void Auto()
        {
            if (!File.Exists(FlightRoot + "/integrate.txt") || Application.isBatchMode) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
            { EditorApplication.delayCall += Auto; return; }
            if (File.Exists(FlightRoot + "/integration_applied.txt") && File.ReadAllText(FlightRoot + "/integration_applied.txt") == Version) return;
            try { Integrate(); } catch (Exception e) { Debug.LogException(e); }
        }
        [MenuItem("Tools/Cohete Voxel/Integrar cohete jugable y controles")]
        public static void Integrate()
        {
            Setup.Build(); VariantsSetup.Build();
            var scene = SceneManager.GetSceneByPath(ScenePath);
            bool loaded = scene.IsValid() && scene.isLoaded;
            if (!loaded) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            NaveController ship = null; Camera camera = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                var n = root.GetComponentInChildren<NaveController>(true); if (n != null) ship = n;
                var c = root.GetComponentInChildren<Camera>(true); if (c != null && c.CompareTag("MainCamera")) camera = c;
                if (root.name == "Cohetes_Comparacion") root.SetActive(false);
            }
            if (ship == null || camera == null) throw new InvalidOperationException("No se encuentra Nave o Main Camera en SampleScene.");
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(FlightRoot + "/CoheteFlight.inputactions");
            if (actions == null) throw new InvalidOperationException("Falta CoheteFlight.inputactions.");
            Undo.RegisterFullObjectHierarchyUndo(ship.gameObject, "Integrar cohete voxel");
            Transform visual = ship.transform.Find("Visual_Cohete_Voxel");
            float oldBottom = -.85f;
            if (visual == null)
            {
                var oldRenderers = ship.GetComponentsInChildren<Renderer>();
                if (oldRenderers.Length > 0) oldBottom = LocalBounds(ship.transform, oldRenderers).min.y;
                foreach (var r in oldRenderers) r.enabled = false;
                foreach (var collider in ship.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
                // Keep the original imported geometry inactive for recovery, retaining the gameplay root.
                foreach (Transform child in ship.transform)
                    if (child.GetComponentsInChildren<Renderer>(true).Length > 0) child.gameObject.SetActive(false);
                var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CoheteVoxel/CoheteVoxel.prefab");
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, ship.transform);
                visual = instance.transform; visual.name = "Visual_Cohete_Voxel";
                var bounds = LocalBounds(ship.transform, instance.GetComponentsInChildren<Renderer>());
                if (bounds.size.y < bounds.size.z) { visual.localRotation *= Quaternion.Euler(-90, 0, 0); bounds = LocalBounds(ship.transform, instance.GetComponentsInChildren<Renderer>()); }
                if (bounds.size.y < 3.5f || bounds.size.y > 5.1f) throw new InvalidOperationException("Orientacion o escala del modelo incorrecta: " + bounds.size);
                visual.localPosition += new Vector3(-bounds.center.x, oldBottom - bounds.min.y, -bounds.center.z);
            }
            var visualBounds = LocalBounds(ship.transform, visual.GetComponentsInChildren<Renderer>());
            visual.localPosition -= new Vector3(visualBounds.center.x, 0, visualBounds.center.z);
            visualBounds = LocalBounds(ship.transform, visual.GetComponentsInChildren<Renderer>());
            PrefabUtility.RecordPrefabInstancePropertyModifications(visual);
            if (ship.transform.Find("FlightColliders") == null)
            {
                var hull = new GameObject("FlightColliders"); hull.transform.SetParent(ship.transform, false);
                float floor = visualBounds.min.y;
                AddBox(hull, new Vector3(0, floor + 1.65f, 0), new Vector3(1.05f, 2.50f, 1.05f));
                AddBox(hull, new Vector3(0, floor + 3.18f, 0), new Vector3(.75f, .56f, .75f));
                AddBox(hull, new Vector3(0, floor + 3.65f, 0), new Vector3(.4f, .4f, .4f));
                AddBox(hull, new Vector3(0, floor + .57f, 0), new Vector3(1.89f, .72f, .12f));
                AddBox(hull, new Vector3(0, floor + .57f, 0), new Vector3(.12f, .72f, 1.89f));
                AddBox(hull, new Vector3(0, floor + .14f, 0), new Vector3(.77f, .28f, .77f));
            }
            var rb = ship.GetComponent<Rigidbody>();
            rb.mass = 1.5f; rb.linearDamping = .2f; rb.angularDamping = .6f;
            rb.interpolation = RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            rb.constraints = NaveController.RestriccionesVerticales;
            RocketPhysicsConceptsSetup.Configure(ship);
            var so = new SerializedObject(ship);
            so.FindProperty("acciones").objectReferenceValue = actions;
            so.FindProperty("fuerzaPropulsion").floatValue = 28;
            so.FindProperty("mantenerTrayectoriaVertical").boolValue = true;
            so.FindProperty("umbralGiroIntencional").floatValue = .08f;
            so.ApplyModifiedPropertiesWithoutUndo();
            Collider launchPlatform = null;
            foreach(var rootObject in scene.GetRootGameObjects())if(rootObject.name=="Plataforma")launchPlatform=rootObject.GetComponent<Collider>();
            RocketPoweredFlightSetup.Configure(ship,launchPlatform);
            var follow = camera.GetComponent<CameraController>();
            if (follow == null) follow = camera.gameObject.AddComponent<CameraController>();
            var cs = new SerializedObject(follow);
            cs.FindProperty("objetivo").objectReferenceValue = ship.transform;
            cs.FindProperty("acciones").objectReferenceValue = actions;
            Vector3 center = new Vector3(0, visualBounds.center.y, 0), offset = new Vector3(0, 2.5f, -12);
            cs.FindProperty("centroVisual").vector3Value = center; cs.FindProperty("offset").vector3Value = offset;
            cs.ApplyModifiedPropertiesWithoutUndo();
            camera.transform.position = ship.transform.position + center + offset;
            camera.transform.rotation = Quaternion.LookRotation(-offset.normalized, Vector3.up);
            camera.fieldOfView = 58; camera.nearClipPlane = .1f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(ship);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            // A reusable playable prefab includes the original audio, physics and controller.
            string prefab = FlightRoot + "/CoheteJugador.prefab";
            if (!File.Exists(prefab))
            {
                var copy = UnityEngine.Object.Instantiate(ship.gameObject); copy.name = "CoheteJugador";
                copy.transform.position = Vector3.zero; copy.transform.rotation = Quaternion.identity;
                try { PrefabUtility.SaveAsPrefabAsset(copy, prefab); }
                finally { UnityEngine.Object.DestroyImmediate(copy); }
            }
            File.WriteAllText(FlightRoot + "/integration_applied.txt", Version);
            File.WriteAllText(FlightRoot + "/integration_report.json", "{\"version\":\"" + Version + "\",\"scene\":\"" + ScenePath + "\",\"selected\":\"02_Actual\",\"active_ship_renderers\":" + visual.GetComponentsInChildren<Renderer>().Length + ",\"original_audio_preserved\":" + (ship.GetComponent<AudioSource>().clip != null ? "true" : "false") + "}");
            AssetDatabase.SaveAssets();
            if (!loaded) EditorSceneManager.CloseScene(scene, true);
            Debug.Log("VX_FLIGHT_INTEGRATED: segunda variante jugable; audio, combustible, entradas y camara configurados.");
        }
        static void AddBox(GameObject owner, Vector3 center, Vector3 size) { var c = owner.AddComponent<BoxCollider>(); c.center = center; c.size = size; }
        public static Bounds LocalBounds(Transform root, Renderer[] renderers)
        {
            bool first = true; Bounds b = new Bounds();
            foreach (var renderer in renderers)
            {
                var filter = renderer.GetComponent<MeshFilter>(); if (filter == null || filter.sharedMesh == null) continue;
                Bounds mb = filter.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 p = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    p = root.InverseTransformPoint(renderer.transform.TransformPoint(p));
                    if (first) { b = new Bounds(p, Vector3.zero); first = false; } else b.Encapsulate(p);
                }
            }
            return b;
        }
        public static void RunBatch()
        {
            try
            {
                Integrate();
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                SessionState.SetBool("VXFlightValidation", true);
                EditorApplication.isPlaying = true;
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(2); }
        }
    }
}
