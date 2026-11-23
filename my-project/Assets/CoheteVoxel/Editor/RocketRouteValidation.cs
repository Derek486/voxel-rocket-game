using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

namespace CoheteVoxelTools
{
    /// <summary>Pruebas reales en Play Mode: triggers, colisiones, recarga, orden y reinicio.</summary>
    [InitializeOnLoad]
    public static class RocketRouteValidation
    {
        private const string Running = "VoxelRouteValidationRunning";
        private const string ReportPath = RocketRouteSetup.Folder + "/route_validation.json";
        private const string AutoRequest = RocketVerticalRouteSetup.Folder + "/validation_requested.txt";
        private const string AutoApplied = RocketVerticalRouteSetup.Folder + "/validation_applied.txt";
        [Serializable] private class Report
        {
            public string status = "RUNNING";
            public string error;
            public List<string> passed = new List<string>();
            public int checkpoints, pickups, obstacleColliders, blenderModels, obstacleInstances;
            public float continuousAscentSeconds;
            public float previousSteeringRate, tunedSteeringRate;
        }
        private static Report report;
        private static RocketRoute route;
        private static NaveController ship;
        private static RocketRouteCheckpoint[] points;
        private static RocketFuelPickup[] pickups;
        private static int stage;
        private static float waitUntil;
        private static double deadline;
        private static double nextRequestCheck;
        private static Gamepad testPad;
        private static float ascentStarted;
        private static float tunedImbalance, tunedMaxRate, tunedResponse;

        static RocketRouteValidation()
        {
            EditorApplication.playModeStateChanged += OnPlayMode;
            EditorApplication.update += CheckRequest;
            if (SessionState.GetBool(Running, false)) EditorApplication.update += Tick;
        }

        private static void CheckRequest()
        {
            if (EditorApplication.timeSinceStartup < nextRequestCheck) return;
            nextRequestCheck = EditorApplication.timeSinceStartup + 2;
            if (!File.Exists(AutoRequest) || !File.Exists(RocketVerticalRouteSetup.Folder + "/vertical_applied.txt")) return;
            string request = File.ReadAllText(AutoRequest).Trim();
            if (File.Exists(AutoApplied) && File.ReadAllText(AutoApplied).Trim() == request) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return;
            File.WriteAllText(AutoApplied, request); // One run per request, including failures.
            Run();
        }

        [MenuItem("Tools/Cohete Voxel/Validar ruta A-B en Play Mode")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Sal de Play Mode antes de validar.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Guarda las escenas abiertas antes de validar; no se descartaron cambios.");
            EditorSceneManager.OpenScene(RocketFlightIntegration.ScenePath);
            RocketRouteSetup.Install();
            SessionState.SetBool(Running, true);
            EditorApplication.EnterPlaymode();
        }

        public static void InstallAndValidate() { Run(); }

        private static void OnPlayMode(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Running, false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                report = new Report(); stage = 0; waitUntil = 0;
                deadline = EditorApplication.timeSinceStartup + 60;
                EditorApplication.update -= Tick; EditorApplication.update += Tick;
            }
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.SetBool(Running, false); EditorApplication.update -= Tick;
                if (Application.isBatchMode) EditorApplication.Exit(File.Exists(ReportPath) && File.ReadAllText(ReportPath).Contains("\"PASS\"") ? 0 : 1);
            }
        }

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
            report.passed.Add(message);
        }

        private static void Move(Vector3 position)
        {
            ship.Body.isKinematic = false; ship.Body.useGravity = false;
            ship.Body.position = position; ship.Body.rotation = Quaternion.identity;
            ship.Body.linearVelocity = Vector3.zero; ship.Body.angularVelocity = Vector3.zero;
            // El corredor inicial es parte del control, no de los triggers bajo prueba.
            ship.Body.constraints = NaveController.RestriccionesVuelo;
            typeof(NaveController).GetProperty("TrayectoriaVerticalActiva").GetSetMethod(true).Invoke(ship, new object[] { false });
            Physics.SyncTransforms();
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying || report == null) return;
            try
            {
                if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("La validacion excedio 60 s.");
                if (Time.time < waitUntil) return;
                switch (stage++)
                {
                    case 0:
                        route = Object.FindAnyObjectByType<RocketRoute>();
                        Check(route != null, "Ruta cargada en SampleScene"); ship = route.Nave;
                        ship.SendMessage("OnApplicationFocus", false);
                        points = route.GetComponentsInChildren<RocketRouteCheckpoint>();
                        pickups = route.GetComponentsInChildren<RocketFuelPickup>(true);
                        report.checkpoints = points.Length; report.pickups = pickups.Length;
                        report.obstacleColliders = route.GetComponentsInChildren<RocketRouteObstacle>().Length;
                        Check(points.Length == 5 && pickups.Length == 3 && report.obstacleColliders >= 35, "5 balizas, 3 recargas y colliders solidos variados");
                        CheckVerticalLayout();
                        CheckBlenderModels();
                        Check(ship.CompareTag(RocketRouteTags.Player), "Tag Player en raiz Rigidbody");
                        foreach (var p in points) Check(p.GetComponent<BoxCollider>().isTrigger, "Trigger de " + p.name);
                        foreach (var p in pickups) Check(p.CompareTag(RocketRouteTags.Fuel) && p.GetComponent<BoxCollider>().isTrigger, "Tag y trigger de " + p.name);
                        foreach (var obstacle in route.GetComponentsInChildren<RocketRouteObstacle>())
                            if (!obstacle.CompareTag(RocketRouteTags.Obstacle) || obstacle.GetComponent<BoxCollider>().isTrigger)
                                throw new Exception("Obstaculo sin tag o collider solido: " + obstacle.name);
                        report.passed.Add("Todos los obstaculos tienen tag Obstacle y BoxCollider solido");
                        CheckCorridor();
                        Move(points[4].transform.position); break;
                    case 1:
                        Check(route.SiguienteIndice == 0 && route.Estado == RocketRoute.RouteState.Flying, "Meta fuera de orden rechazada por trigger real");
                        Move(points[0].transform.position); break;
                    case 2:
                        Check(route.SiguienteIndice == 1 && points[0].Alcanzado, "Primer checkpoint activado por collider compuesto");
                        typeof(NaveController).GetField("combustibleActual", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(ship, 0f);
                        typeof(NaveController).GetField("combustibleAgotado", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(ship, true);
                        Move(points[1].transform.position); break;
                    case 3:
                        Check(route.SiguienteIndice == 2, "Segundo checkpoint activado");
                        Check(ship.Fuel01 > .99f && pickups[0].Recogido && !pickups[0].gameObject.activeSelf, "Recarga por trigger restaura deposito vacio y desactiva pickup");
                        Check(!(bool)typeof(NaveController).GetField("combustibleAgotado", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(ship), "Recarga desbloquea motor agotado");
                        Check(route.RecargasRecogidas == 1, "Multiples colliders no duplican recarga");
                        Check(ship.RestaurarCombustible(1000) == 0 && ship.Fuel01 <= 1, "Combustible limitado a capacidad maxima");
                        Check(ship.RestaurarCombustible(float.NaN) == 0 && ship.RestaurarCombustible(-5) == 0, "Recargas invalidas rechazadas");
                        Move(points[2].transform.position); break;
                    case 4:
                        Check(route.SiguienteIndice == 3, "Tercer checkpoint activado");
                        Check(!pickups[1].Recogido, "Deposito lleno no desperdicia potenciador");
                        Move(points[3].transform.position); break;
                    case 5:
                        Check(route.SiguienteIndice == 4, "Cuarto checkpoint activado");
                        Move(points[4].transform.position); break;
                    case 6:
                        Check(route.Estado == RocketRoute.RouteState.Completed && !ship.VueloHabilitado, "Meta B completa ruta ordenada y detiene motores");
                        ship.Reiniciar(); break;
                    case 7:
                        Check(route.SiguienteIndice == 0 && route.Estado == RocketRoute.RouteState.Flying && ship.VueloHabilitado, "Reinicio restaura vuelo y progreso");
                        Check(route.RecargasRecogidas == 0 && pickups[0].gameObject.activeSelf && !pickups[0].Recogido && !points[0].Alcanzado, "Reinicio repone recargas y balizas");
                        Move(route.transform.Find("03_Obstaculos_Solidos/Roca_Inicio_Izquierda").GetComponentInChildren<BoxCollider>().bounds.center); break;
                    case 8:
                        Check(route.Estado == RocketRoute.RouteState.Crashed && !ship.VueloHabilitado, "Colision fisica real con obstaculo registra choque");
                        waitUntil = Time.time + 1.7f; return;
                    case 9:
                        Check(route.Estado == RocketRoute.RouteState.Flying && ship.VueloHabilitado && ship.Fuel01 > .99f, "Choque reinicia automaticamente desde A con combustible");
                        Move(new Vector3(-100, 20, 0)); break;
                    case 10:
                        Check(route.Estado == RocketRoute.RouteState.Crashed, "Salir de limites reinicia intento");
                        ship.Reiniciar(); break;
                    case 11:
                        ship.SendMessage("OnApplicationFocus", true);
                        testPad = InputSystem.AddDevice<Gamepad>("VerticalRouteValidationPad");
                        InputSystem.QueueStateEvent(testPad, new GamepadState { rightTrigger = 1 });
                        ascentStarted = Time.time; break;
                    case 12:
                        ship.SendMessage("OnApplicationFocus", true);
                        if (route.Estado == RocketRoute.RouteState.Crashed) throw new Exception("El ascenso continuo colisiono antes de B.");
                        if (route.Estado != RocketRoute.RouteState.Completed)
                        {
                            if (Time.time - ascentStarted > 20) throw new TimeoutException("Ascenso continuo sin completar: " + ship.Body.position + ", fuel=" + ship.Fuel01);
                            stage--; waitUntil = Time.time + .1f; return;
                        }
                        report.continuousAscentSeconds = Time.time - ascentStarted;
                        Check(ship.Body.position.y > 89, "Ascenso continuo A-B con empuje de mando virtual y fisica real, sin teletransportes");
                        Check(route.SiguienteIndice == 5 && route.RecargasRecogidas == 3, "Ascenso continuo cruza cinco balizas y recoge las tres recargas");
                        Check(Mathf.Abs(ship.Body.position.x) < .01f, "Trazado permite ascender recto; maniobras laterales no son obligatorias");
                        tunedImbalance = ReadSteering("diferenciaEmpuje");
                        tunedMaxRate = ReadSteering("velocidadAngularMaxima");
                        tunedResponse = ReadSteering("respuestaDireccion");
                        StartSteeringTrial(.65f, 1.2f, 5f);
                        waitUntil = Time.time + .65f; return;
                    case 13:
                        report.previousSteeringRate = Mathf.Abs(ship.Body.angularVelocity.z);
                        StartSteeringTrial(tunedImbalance, tunedMaxRate, tunedResponse);
                        waitUntil = Time.time + .65f; return;
                    case 14:
                        report.tunedSteeringRate = Mathf.Abs(ship.Body.angularVelocity.z);
                        Check(report.previousSteeringRate > .1f && report.tunedSteeringRate > report.previousSteeringRate * 1.1f,
                            "Giro con mando virtual mas rapido que perfil anterior tras 0.65 s de empuje");
                        Check(report.tunedSteeringRate <= tunedMaxRate + .05f, "Giro agil respeta limite angular configurado");
                        report.status = "PASS"; Finish(); return;
                }
                waitUntil = Time.time + .15f;
            }
            catch (Exception exception)
            {
                report.status = "FAIL"; report.error = exception.ToString();
                Debug.LogException(exception); Finish();
            }
        }

        private static void Finish()
        {
            EditorApplication.update -= Tick;
            if (testPad != null) { InputSystem.RemoveDevice(testPad); testPad = null; }
            File.WriteAllText(ReportPath, JsonUtility.ToJson(report, true));
            Debug.Log("VX_ROUTE_VALIDATION_" + report.status + ": " + report.passed.Count + " comprobaciones.");
            EditorApplication.ExitPlaymode();
        }

        private static float ReadSteering(string name)
        {
            return (float)typeof(NaveController).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(ship);
        }

        private static void StartSteeringTrial(float imbalance, float maxRate, float response)
        {
            // Cambios transitorios en Play Mode; nunca se guardan en escena ni prefab.
            typeof(NaveController).GetField("diferenciaEmpuje", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(ship, imbalance);
            typeof(NaveController).GetField("velocidadAngularMaxima", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(ship, maxRate);
            typeof(NaveController).GetField("respuestaDireccion", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(ship, response);
            ship.Reiniciar(); Move(new Vector3(0, 105, ship.Body.position.z));
            // Desbloquear por la misma rama que A/D: tambien recalcula la inercia tras quitar Constraints.
            ship.Body.constraints = NaveController.RestriccionesVerticales;
            typeof(NaveController).GetProperty("TrayectoriaVerticalActiva").GetSetMethod(true).Invoke(ship, new object[] { true });
            ship.Body.maxAngularVelocity = maxRate;
            ship.SendMessage("OnApplicationFocus", true);
            InputSystem.QueueStateEvent(testPad, new GamepadState { rightTrigger = 1, leftStick = Vector2.right });
        }

        private static void CheckCorridor()
        {
            Physics.SyncTransforms();
            var shapes = ship.transform.Find("FlightColliders").GetComponents<BoxCollider>();
            Vector3 from = ship.Body.position;
            foreach (var point in points)
            {
                Vector3 to = point.transform.position;
                int steps = Mathf.CeilToInt(Vector3.Distance(from, to) / .25f);
                for (int i = 0; i <= steps; i++)
                    foreach (float lateral in new[] { -4f, 0f, 4f })
                        foreach (float angle in new[] { -25f, 0f, 25f })
                            foreach (var shape in shapes)
                            {
                                Quaternion rotation = Quaternion.Euler(0, 0, angle);
                                Vector3 center = Vector3.Lerp(from, to, i / (float)steps) + Vector3.right * lateral + rotation * shape.center;
                                foreach (var hit in Physics.OverlapBox(center, shape.size * .5f, rotation, ~0, QueryTriggerInteraction.Ignore))
                                    if (hit.CompareTag(RocketRouteTags.Obstacle))
                                        throw new Exception("Corredor bloqueado por " + hit.transform.parent.name + "/" + hit.name + " cerca de " + center + ", giro=" + angle);
                            }
                from = to;
            }
            report.passed.Add("Corredor vertical libre cada 0.25 m, offsets laterales -4/0/+4 m y giros -25/0/+25 grados, seis hulls");
        }

        private static void CheckVerticalLayout()
        {
            Vector3 previous = ship.Body.position;
            foreach (var point in points)
            {
                Vector3 delta = point.transform.position - previous;
                Check(delta.y >= 10 && Mathf.Abs(delta.x) <= delta.y * .3f, "Tramo ascendente con desplazamiento lateral suave: " + point.name);
                Check(point.GetComponent<BoxCollider>().size.x >= 14, "Baliza amplia de 14 m: " + point.name);
                previous = point.transform.position;
            }
            foreach (var pickup in pickups) Check(pickup.GetComponent<BoxCollider>().size.x >= 10, "Recarga con recogida lateral amplia: " + pickup.name);
            Check(points[4].transform.position.y == 96 && Mathf.Abs(points[4].transform.position.x) <= 3, "Meta vertical a Y=96 m, no horizontal");
        }

        private static void CheckBlenderModels()
        {
            var folder = route.transform.Find("03_Obstaculos_Solidos");
            var paths = new HashSet<string>();
            int instances = 0;
            foreach (Transform instance in folder)
            {
                bool fbx = false;
                foreach (var filter in instance.GetComponentsInChildren<MeshFilter>())
                {
                    string path = AssetDatabase.GetAssetPath(filter.sharedMesh);
                    if (!path.StartsWith(RocketVerticalRouteSetup.Folder + "/Models/") || !path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)) continue;
                    paths.Add(path); fbx = true;
                    string prefab = RocketVerticalRouteSetup.Folder + "/Prefabs/" + Path.GetFileNameWithoutExtension(path) + ".prefab";
                    if (AssetDatabase.LoadAssetAtPath<GameObject>(prefab) == null) throw new Exception("Falta prefab importado: " + prefab);
                }
                if (!fbx) throw new Exception("Obstaculo sin malla FBX de Blender: " + instance.name);
                instances++;
            }
            report.blenderModels = paths.Count; report.obstacleInstances = instances;
            Check(paths.Count == 6 && instances == 12, "Seis prefabs distintos con mallas FBX Blender, doce instancias en escena");
        }
    }
}
