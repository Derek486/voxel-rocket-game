using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;

namespace CoheteVoxelTools
{
    /// <summary>Batch-only play-mode integration checks using real Input System events and physics.</summary>
    [InitializeOnLoad]
    public static class RocketFlightValidation
    {
        static NaveController ship;
        static Camera camera;
        static Keyboard keyboard;
        static Gamepad pad;
        static RenderTexture target;
        static Vector3 initial;
        static float angular;
        static int phase = -1;
        static double since;
        static readonly List<string> checks = new List<string>();
        static RocketFlightValidation()
        {
            if (SessionState.GetBool("VXFlightValidation", false)) EditorApplication.update += Tick;
        }
        [MenuItem("Tools/Cohete Voxel/Validar vuelo en Play Mode")]
        public static void RunInEditor()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().path != RocketFlightIntegration.ScenePath)
            { Debug.LogError("Abre SampleScene para validar el vuelo."); return; }
            RocketFlightIntegration.Integrate();
            SessionState.SetBool("VXFlightValidation", true); EditorApplication.isPlaying = true;
        }
        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
            checks.Add(message);
        }
        static void Keys(params Key[] keys) { InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys)); }
        static void Pad(float thrust = 0, float steer = 0) { InputSystem.QueueStateEvent(pad, new GamepadState { rightTrigger = thrust, leftStick = new Vector2(steer, 0) }); }
        static void Advance(int next) { phase = next; since = EditorApplication.timeSinceStartup; }
        static void Tick()
        {
            if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
            try
            {
                double elapsed = EditorApplication.timeSinceStartup - since;
                if (phase < 0)
                {
                    var ships = UnityEngine.Object.FindObjectsByType<NaveController>();
                    if (ships.Length == 0) return;
                    Require(ships.Length == 1, "one active playable rocket"); ship = ships[0];
                    Require(ship.GetComponentsInChildren<Renderer>().Length == 33, "only chosen voxel model is rendered");
                    Require(ship.GetComponent<AudioSource>().clip != null, "original engine audio clip preserved");
                    Require(ship.Body.constraints == NaveController.RestriccionesVerticales && ship.TrayectoriaVerticalActiva, "initial flight constrained to vertical path");
                    camera = Camera.main;
                    Require(camera != null && camera.GetComponent<CameraController>().Objetivo == ship.transform, "camera follows gameplay root");
                    keyboard = InputSystem.AddDevice<Keyboard>("FlightValidationKeyboard"); pad = InputSystem.AddDevice<Gamepad>("FlightValidationGamepad");
                    ship.SendMessage("OnApplicationFocus", true); ship.Reiniciar(); initial = ship.transform.position;
                    if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                    { target = new RenderTexture(1280, 720, 24); target.Create(); camera.targetTexture = target; }
                    Keys(Key.Space); Advance(0); return;
                }
                if (phase == 0 && elapsed > 1.1)
                {
                    Require(ship.Throttle01 > .9f, "keyboard thrust ramps to full power");
                    Require(ship.transform.position.y > initial.y + .1f, "thrust lifts rocket with real physics");
                    Require(Mathf.Abs(ship.transform.position.x-initial.x)<.00001f, "thrust alone produces no lateral drift");
                    Require(ship.Fuel01 < .95f, "fuel is consumed during thrust");
                    Capture(); Keys(Key.Space, Key.A); Advance(1);
                }
                else if (phase == 1 && elapsed > .55)
                {
                    angular = Mathf.Abs(ship.Body.angularVelocity.z);
                    Require(!ship.TrayectoriaVerticalActiva && ship.Body.constraints == NaveController.RestriccionesVuelo, "deliberate steering unlocks lateral flight");
                    Require(ship.Body.angularVelocity.z > .05f, "A steers left"); Keys(); Advance(2);
                }
                else if (phase == 2 && elapsed > .8)
                {
                    Require(Mathf.Abs(ship.Body.angularVelocity.z) < angular, "angular damping reduces coasting spin without an artificial servo");
                    Require(Mathf.Abs(Mathf.DeltaAngle(camera.transform.eulerAngles.z, 0)) < .01f, "camera does not roll with rocket");
                    ship.Body.position += Vector3.up*8; ship.Body.linearVelocity = Vector3.zero; Keys(Key.S); Advance(3);
                }
                else if (phase == 3 && elapsed > .65)
                {
                    Require(ship.Throttle01 < .01f && ship.Body.linearVelocity.y < -2f, "cutting engines leaves gravity active"); Keys(Key.R); Advance(4);
                }
                else if (phase == 4 && elapsed > .12)
                {
                    Require(Vector3.Distance(ship.transform.position, initial) < .5f && ship.Fuel01 > .98f, "R restores spawn and fuel");
                    Keys(); Pad(1, .8f); Advance(5);
                }
                else if (phase == 5 && elapsed > .6)
                {
                    Require(ship.Throttle01 > .9f && ship.Body.angularVelocity.z < -.05f, "gamepad trigger and stick control flight");
                    Pad(); Keys(Key.Space);
                    typeof(NaveController).GetField("combustibleActual", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(ship, .005f);
                    Advance(6);
                }
                else if (phase == 6 && elapsed > .22)
                {
                    Require(ship.Fuel01 < .001f && ship.Throttle01 < .01f, "empty fuel stops thrust without free pulses"); Keys(); Advance(7);
                }
                else if (phase == 7 && elapsed > 2.3)
                {
                    Require(ship.Fuel01 > .1f, "fuel regenerates after releasing throttle"); Keys(Key.Space); Advance(8);
                }
                else if (phase == 8 && elapsed > .3)
                {
                    Require(ship.Throttle01 > .8f, "engine restarts after refuelling");
                    Keys(); ship.Body.useGravity = false; ship.Body.linearVelocity = new Vector3(99, 99, 0); Advance(9);
                }
                else if (phase == 9 && elapsed > .15)
                {
                    Require(ship.Body.linearVelocity.x <= 12.1f && ship.Body.linearVelocity.y <= 16.5f, "speed limits remain bounded");
                    ship.SendMessage("OnApplicationFocus", false);
                    Require(ship.Throttle01 == 0, "focus loss clears held throttle"); ship.SendMessage("OnApplicationFocus", true);
                    ship.Body.useGravity = true; ship.Reiniciar(); Finish(true, null);
                }
                if (phase >= 0 && elapsed > 20) throw new TimeoutException("Play-mode phase timeout: " + phase);
            }
            catch (Exception e) { Debug.LogException(e); Finish(false, e.ToString()); }
        }
        static void Capture()
        {
            if (target == null) return;
            var old = RenderTexture.active; RenderTexture.active = target;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0); image.Apply();
            Directory.CreateDirectory("FlightValidation"); File.WriteAllBytes("FlightValidation/preview_unity.png", image.EncodeToPNG());
            RenderTexture.active = old; UnityEngine.Object.Destroy(image);
            checks.Add("Unity gameplay camera rendered selected rocket");
        }
        [Serializable] class Report { public string status; public string error; public string[] checks; }
        static void Finish(bool pass, string error)
        {
            EditorApplication.update -= Tick; SessionState.SetBool("VXFlightValidation", false);
            Directory.CreateDirectory("FlightValidation");
            File.WriteAllText("FlightValidation/playmode_report.json", JsonUtility.ToJson(new Report { status = pass ? "PASS" : "FAIL", error = error, checks = checks.ToArray() }, true));
            if (keyboard != null) InputSystem.RemoveDevice(keyboard); if (pad != null) InputSystem.RemoveDevice(pad);
            if (camera != null) camera.targetTexture = null;
            if (target != null) { target.Release(); UnityEngine.Object.Destroy(target); }
            Debug.Log("VX_FLIGHT_PLAYMODE_" + (pass ? "PASS" : "FAIL"));
            EditorApplication.isPlaying = false;
            if (Application.isBatchMode) EditorApplication.delayCall += () => EditorApplication.Exit(pass ? 0 : 2);
        }
    }
}
