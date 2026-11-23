using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CoheteVoxelTools
{
    public class RocketBalanceImporter : AssetPostprocessor
    {
        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (var path in imported)
                if (path == RocketVerticalBalance.Request) { EditorApplication.delayCall += RocketVerticalBalance.Auto; break; }
        }
    }
    [InitializeOnLoad]
    public static class RocketVerticalBalance
    {
        public const string Request = "Assets/CoheteVoxel/Flight/balance_requested.txt";
        const string Applied = "Assets/CoheteVoxel/Flight/balance_applied.txt";
        const string Revision = "vertical-balance-4-steering";
        [Serializable] public class Pair { public string names; public float mirrorError; public float dimensionsError; }
        [Serializable] public class Report
        {
            public string status = "RUNNING", error;
            public string revision = "vertical-balance-4-steering";
            public Vector3 visualCenterBefore, visualCenterAfter, centerOfMass, inertia;
            public Pair[] pairs;
            public int simulatedCycles;
            public float simulatedSeconds, maxHorizontalDrift, maxRollDegrees;
            public bool steeringTrialGrounded, steeringTrialLocked;
            public float steeringTrialThrottle, steeringTrialInput, steeringTrialApplied, steeringTrialAngularSpeed;
            public int steeringTrialConstraints;
            public Vector3 steeringTrialPosition, steeringTrialInertia;
            public float steeringTrialTorque;
            public Vector3[] enginePoints;
            public float[] enginePowers;
            public bool steeringUnlocksFlight, resetRestoresVertical, groundSteeringBlocked, unpoweredAirSteeringBlocked, gravityPullsDown;
        }
        static RocketVerticalBalance() { EditorApplication.delayCall += Auto; }
        internal static void Auto()
        {
            if (!File.Exists(Request) || Application.isBatchMode) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
            { EditorApplication.delayCall += Auto; return; }
            if (File.Exists(Applied) && File.ReadAllText(Applied) == Revision) return;
            FixAndValidate();
        }
        [MenuItem("Tools/Cohete Voxel/Verificar equilibrio y 60 despegues verticales")]
        public static void FixAndValidate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var report = new Report();
            var scene = SceneManager.GetSceneByPath(RocketFlightIntegration.ScenePath);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            if (!wasLoaded) scene = EditorSceneManager.OpenScene(RocketFlightIntegration.ScenePath, OpenSceneMode.Additive);
            try
            {
                NaveController ship = null; Collider platform = null;
                foreach (var root in scene.GetRootGameObjects())
                {
                    var n = root.GetComponentInChildren<NaveController>(true); if (n != null) ship = n;
                    if (root.name == "Plataforma") platform = root.GetComponent<Collider>();
                }
                if (ship == null) throw new Exception("No se encuentra Nave.");
                Undo.RegisterFullObjectHierarchyUndo(ship.gameObject, "Equilibrar cohete y trayectoria vertical");
                if (platform != null) ship.transform.position = new Vector3(platform.bounds.center.x, ship.transform.position.y, platform.bounds.center.z);
                FixShip(ship, report);
                var camera = UnityEngine.Object.FindAnyObjectByType<CameraController>();
                if (camera != null && camera.Objetivo == ship.transform)
                {
                    var cs = new SerializedObject(camera);
                    var bounds = RocketFlightIntegration.LocalBounds(ship.transform, ship.transform.Find("Visual_Cohete_Voxel").GetComponentsInChildren<Renderer>());
                    cs.FindProperty("centroVisual").vector3Value = new Vector3(0, bounds.center.y, 0); cs.ApplyModifiedPropertiesWithoutUndo();
                }
                EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
                string asset = "Assets/CoheteVoxel/Flight/CoheteJugador.prefab";
                if (File.Exists(asset))
                {
                    var contents = PrefabUtility.LoadPrefabContents(asset);
                    try { FixShip(contents.GetComponent<NaveController>(), null); PrefabUtility.SaveAsPrefabAsset(contents, asset); }
                    finally { PrefabUtility.UnloadPrefabContents(contents); }
                }
                SimulateVerticalCycles(ship, report);
                report.status = "PASS"; File.WriteAllText(Applied, Revision);
                Debug.Log("VX_VERTICAL_BALANCE_PASS: 60 ciclos, deriva maxima " + report.maxHorizontalDrift + " m.");
            }
            catch (Exception e) { report.status = "FAIL"; report.error = e.ToString(); Debug.LogException(e); }
            finally
            {
                File.WriteAllText("Assets/CoheteVoxel/Flight/balance_report.json", JsonUtility.ToJson(report, true));
                AssetDatabase.SaveAssets();
                if (!wasLoaded) EditorSceneManager.CloseScene(scene, true);
            }
        }
        static void FixShip(NaveController ship, Report report)
        {
            if (ship == null) throw new Exception("Prefab sin NaveController.");
            ship.transform.rotation = Quaternion.identity;
            var visual = ship.transform.Find("Visual_Cohete_Voxel");
            if (visual == null) throw new Exception("No existe el modelo seleccionado.");
            var renderers = visual.GetComponentsInChildren<Renderer>();
            var before = RocketFlightIntegration.LocalBounds(ship.transform, renderers);
            // Only re-center the entire assembly; do not displace its individual pieces.
            visual.localPosition -= new Vector3(before.center.x, 0, before.center.z);
            var after = RocketFlightIntegration.LocalBounds(ship.transform, renderers);
            var root = ship.transform.Find("FlightColliders");
            root.localPosition = Vector3.zero; root.localRotation = Quaternion.identity; root.localScale = Vector3.one;
            foreach (var c in root.GetComponentsInChildren<BoxCollider>())
            { var center = c.center; c.center = new Vector3(0, center.y, 0); EditorUtility.SetDirty(c); }
            var rb = ship.GetComponent<Rigidbody>(); rb.constraints = NaveController.RestriccionesVerticales;
            RocketPhysicsConceptsSetup.Configure(ship);
            var so = new SerializedObject(ship);
            so.FindProperty("mantenerTrayectoriaVertical").boolValue = true;
            so.FindProperty("umbralGiroIntencional").floatValue = .08f; so.ApplyModifiedPropertiesWithoutUndo();
            if (PrefabUtility.IsPartOfPrefabInstance(visual)) PrefabUtility.RecordPrefabInstancePropertyModifications(visual);
            if (PrefabUtility.IsPartOfPrefabInstance(rb)) PrefabUtility.RecordPrefabInstancePropertyModifications(rb);
            EditorUtility.SetDirty(rb); EditorUtility.SetDirty(ship);
            if (Mathf.Abs(after.center.x) > .00001f || Mathf.Abs(after.center.z) > .00001f) throw new Exception("Modelo descentrado.");
            var pairs = new List<Pair>();
            CheckPair(ship, renderers, "20_Fin_Left", "20_Fin_Right", 0, pairs);
            CheckPair(ship, renderers, "20_Fin_Front", "20_Fin_Rear", 2, pairs);
            foreach (var prefix in new[] { "10_Booster_", "11_Nozzle_", "12_Core_" })
            {
                CheckPair(ship, renderers, prefix+"FL", prefix+"FR", 0, pairs);
                CheckPair(ship, renderers, prefix+"RL", prefix+"RR", 0, pairs);
                CheckPair(ship, renderers, prefix+"FL", prefix+"RL", 2, pairs);
                CheckPair(ship, renderers, prefix+"FR", prefix+"RR", 2, pairs);
            }
            if (report != null)
            {
                report.visualCenterBefore = before.center; report.visualCenterAfter = after.center;
                report.centerOfMass = rb.centerOfMass; report.inertia = rb.inertiaTensor; report.pairs = pairs.ToArray();
            }
        }
        static void CheckPair(NaveController ship, Renderer[] all, string nameA, string nameB, int axis, List<Pair> report)
        {
            Renderer a = Array.Find(all, r => r.name == nameA), b = Array.Find(all, r => r.name == nameB);
            if (a == null || b == null) throw new Exception("Falta pieza: "+nameA+" / "+nameB);
            var ba = RocketFlightIntegration.LocalBounds(ship.transform,new[]{a});
            var bb = RocketFlightIntegration.LocalBounds(ship.transform,new[]{b});
            Vector3 mirrored = ba.center; mirrored[axis] *= -1;
            var row = new Pair { names = nameA+" / "+nameB, mirrorError = (mirrored-bb.center).magnitude, dimensionsError = (ba.size-bb.size).magnitude };
            report.Add(row);
            if (row.mirrorError > .00002f || row.dimensionsError > .00002f) throw new Exception("Asimetria: "+row.names);
        }
        static void SimulateVerticalCycles(NaveController original, Report report)
        {
            // Editor scenes must be created through EditorSceneManager, not SceneManager.CreateScene.
            var activeScene = SceneManager.GetActiveScene();
            var mode = Physics.simulationMode;
            var worldBodies = UnityEngine.Object.FindObjectsByType<Rigidbody>();
            var kinematic = new bool[worldBodies.Length];
            var positions = new Vector3[worldBodies.Length];var rotations = new Quaternion[worldBodies.Length];
            var velocities = new Vector3[worldBodies.Length];var angular = new Vector3[worldBodies.Length];
            for (int i=0;i<worldBodies.Length;i++)
            {
                kinematic[i]=worldBodies[i].isKinematic;positions[i]=worldBodies[i].position;rotations[i]=worldBodies[i].rotation;
                velocities[i]=worldBodies[i].linearVelocity;angular[i]=worldBodies[i].angularVelocity;
            }
            var worldColliders = UnityEngine.Object.FindObjectsByType<Collider>();
            var enabled = new bool[worldColliders.Length];
            for(int i=0;i<worldColliders.Length;i++)enabled[i]=worldColliders[i].enabled;
            Scene isolated = default(Scene);
            GameObject copy = null, pad = null;
            try
            {
                foreach(var body in worldBodies)body.isKinematic=true;
                foreach(var collider in worldColliders)collider.enabled=false;
                isolated=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
                Physics.simulationMode=SimulationMode.Script;
                copy = UnityEngine.Object.Instantiate(original.gameObject); copy.name = "BalanceTestRocket";
                SceneManager.MoveGameObjectToScene(copy, isolated);
                var ship = copy.GetComponent<NaveController>();
                ship.GetComponent<Rigidbody>().isKinematic=false;
                RocketConvexColliders.Ensure(ship.transform);
                var bounds = RocketFlightIntegration.LocalBounds(ship.transform,ship.transform.Find("Visual_Cohete_Voxel").GetComponentsInChildren<Renderer>());
                Vector3 spawn = new Vector3(0,.127f-bounds.min.y,0);
                copy.transform.SetPositionAndRotation(spawn,Quaternion.identity);
                ship.GetComponent<Rigidbody>().position=spawn;ship.GetComponent<Rigidbody>().rotation=Quaternion.identity;
                pad = GameObject.CreatePrimitive(PrimitiveType.Cube); SceneManager.MoveGameObjectToScene(pad,isolated);
                pad.transform.position = Vector3.zero; pad.transform.localScale = new Vector3(6,.25f,6);
                var type = typeof(NaveController); var flags = BindingFlags.Instance|BindingFlags.NonPublic;
                Physics.SyncTransforms();type.GetMethod("Awake",flags).Invoke(ship,null);
                ship.SendMessage("OnApplicationFocus",true);
                var fixedUpdate = type.GetMethod("FixedUpdate",flags);
                var thrust = type.GetField("solicitudMotor",flags); var steer = type.GetField("solicitudGiro",flags);
                var physics = isolated.GetPhysicsScene(); Physics.SyncTransforms();
                Vector3 start = ship.Body.position; float dt = Time.fixedDeltaTime;
                Action<float,float> step = (power,turn) =>
                {
                    thrust.SetValue(ship,power); steer.SetValue(ship,turn);
                    fixedUpdate.Invoke(ship,null); physics.Simulate(dt); report.simulatedSeconds += dt;
                    if (ship.TrayectoriaVerticalActiva)
                    {
                        Vector3 p = ship.Body.position;
                        report.maxHorizontalDrift = Mathf.Max(report.maxHorizontalDrift,new Vector2(p.x-start.x,p.z-start.z).magnitude);
                        report.maxRollDegrees = Mathf.Max(report.maxRollDegrees,Quaternion.Angle(ship.Body.rotation,Quaternion.identity));
                    }
                };
                for(int i=0;i<60;i++)step(0,1);
                report.groundSteeringBlocked = ship.EnSuelo && ship.TrayectoriaVerticalActiva && Mathf.Abs(ship.Body.angularVelocity.z)<.0001f;
                if(!report.groundSteeringBlocked)throw new Exception("Giro permitido en tierra sin propulsar.");
                ship.Body.position += Vector3.up*5;ship.Body.linearVelocity=Vector3.zero;ship.Body.WakeUp();Physics.SyncTransforms();
                for(int i=0;i<20;i++)step(0,1);
                report.unpoweredAirSteeringBlocked = !ship.EnSuelo && ship.TrayectoriaVerticalActiva && Mathf.Abs(ship.Body.angularVelocity.z)<.0001f;
                report.gravityPullsDown = ship.Body.linearVelocity.y < -2;
                if(!report.unpoweredAirSteeringBlocked || !report.gravityPullsDown)throw new Exception("Gravedad o bloqueo de giro sin motor incorrectos.");
                ship.Reiniciar();Physics.SyncTransforms();
                float[] durations = {.25f,.8f,1.6f,2.8f,.4f,1.2f};
                for (int cycle = 0; cycle < 60; cycle++)
                {
                    for (int i=0;i<Mathf.CeilToInt(durations[cycle%durations.Length]/dt);i++) step(1,0);
                    if(ship.Throttle01<.1f)throw new Exception("No se aplica potencia en ciclo "+cycle+"; revisar foco y entradas de la prueba.");
                    for (int i=0;i<Mathf.CeilToInt(8/dt);i++) step(0,0);
                    report.simulatedCycles++;
                    if (report.maxHorizontalDrift>.0001f || report.maxRollDegrees>.0001f) throw new Exception("Deriva vertical en ciclo "+cycle);
                    if (Mathf.Abs(ship.Body.linearVelocity.y)>.05f) throw new Exception("No aterrizo al terminar ciclo "+cycle);
                }
                for (int i=0;i<30;i++) step(.5f,.04f);
                if (!ship.TrayectoriaVerticalActiva) throw new Exception("Ruido de mando libero la trayectoria.");
                for (int i=0;i<60;i++) step(1,1);
                report.steeringTrialGrounded=ship.EnSuelo;report.steeringTrialLocked=ship.TrayectoriaVerticalActiva;
                report.steeringTrialThrottle=ship.Throttle01;report.steeringTrialInput=ship.DireccionLeida;
                report.steeringTrialApplied=ship.DireccionAplicada;report.steeringTrialAngularSpeed=ship.Body.angularVelocity.z;
                report.steeringTrialConstraints=(int)ship.Body.constraints;report.steeringTrialPosition=ship.Body.position;report.steeringTrialInertia=ship.Body.inertiaTensor;
                report.enginePoints=(Vector3[])type.GetField("puntosEmpuje",flags).GetValue(ship);
                report.enginePowers=new float[]{ship.PotenciaMotor(0),ship.PotenciaMotor(1),ship.PotenciaMotor(2),ship.PotenciaMotor(3)};
                for(int i=0;i<4;i++)report.steeringTrialTorque+=(report.enginePoints[i].x-ship.Body.centerOfMass.x)*28*report.enginePowers[i]/4;
                report.steeringUnlocksFlight = !ship.TrayectoriaVerticalActiva && ship.Body.constraints==NaveController.RestriccionesVuelo && Mathf.Abs(ship.Body.angularVelocity.z)>.05f;
                if (!report.steeringUnlocksFlight) throw new Exception("No se libera el giro manual.");
                ship.Reiniciar();
                report.resetRestoresVertical = ship.TrayectoriaVerticalActiva && ship.Body.constraints==NaveController.RestriccionesVerticales && (ship.Body.position-start).sqrMagnitude<.0000001f;
                if (!report.resetRestoresVertical) throw new Exception("Reinicio no restauro el eje.");
            }
            finally
            {
                if (copy!=null) UnityEngine.Object.DestroyImmediate(copy); if (pad!=null) UnityEngine.Object.DestroyImmediate(pad);
                if (activeScene.IsValid()) SceneManager.SetActiveScene(activeScene);
                if (isolated.IsValid()) EditorSceneManager.CloseScene(isolated,true);
                for(int i=0;i<worldBodies.Length;i++)if(worldBodies[i]!=null)
                {
                    var b=worldBodies[i];b.isKinematic=kinematic[i];b.position=positions[i];b.rotation=rotations[i];
                    if(!kinematic[i]){b.linearVelocity=velocities[i];b.angularVelocity=angular[i];}
                }
                for(int i=0;i<worldColliders.Length;i++)if(worldColliders[i]!=null)worldColliders[i].enabled=enabled[i];
                Physics.simulationMode=mode;Physics.SyncTransforms();
            }
        }
    }
}
