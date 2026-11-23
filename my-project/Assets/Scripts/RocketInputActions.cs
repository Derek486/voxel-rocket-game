using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Owns its action instance; ship and camera never disable each other's inputs.</summary>
public sealed class RocketInputActions : IDisposable
{
    public InputActionAsset Asset { get; }
    public RocketInputActions(InputActionAsset source)
    {
        if (source != null) { Asset = UnityEngine.Object.Instantiate(source); return; }
        Asset = ScriptableObject.CreateInstance<InputActionAsset>();
        var flight = Asset.AddActionMap("Flight");
        var thrust = flight.AddAction("Thrust", InputActionType.Value);
        foreach (string path in new[] { "<Keyboard>/space", "<Keyboard>/w", "<Keyboard>/upArrow", "<Gamepad>/rightTrigger", "<Gamepad>/buttonSouth" }) thrust.AddBinding(path);
        var steer = flight.AddAction("Steer", InputActionType.Value);
        steer.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/a").With("Positive", "<Keyboard>/d");
        steer.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/leftArrow").With("Positive", "<Keyboard>/rightArrow");
        steer.AddBinding("<Gamepad>/leftStick/x", processors: "axisDeadzone(min=0.12,max=0.95)");
        var brake = flight.AddAction("Brake", InputActionType.Value);
        foreach (string path in new[] { "<Keyboard>/s", "<Keyboard>/downArrow", "<Gamepad>/leftTrigger" }) brake.AddBinding(path);
        var reset = flight.AddAction("Reset", InputActionType.Button);
        reset.AddBinding("<Keyboard>/r"); reset.AddBinding("<Gamepad>/start");
        var camera = Asset.AddActionMap("Camera");
        var zoom = camera.AddAction("Zoom", InputActionType.Value);
        zoom.AddBinding("<Mouse>/scroll/y");
        zoom.AddCompositeBinding("1DAxis").With("Negative", "<Gamepad>/dpad/down").With("Positive", "<Gamepad>/dpad/up");
        var recenter = camera.AddAction("Recenter", InputActionType.Button);
        recenter.AddBinding("<Keyboard>/c"); recenter.AddBinding("<Gamepad>/rightStickPress");
    }
    public void Dispose()
    {
        Asset.Disable();
        if (Application.isPlaying) UnityEngine.Object.Destroy(Asset);
        else UnityEngine.Object.DestroyImmediate(Asset);
    }
}
