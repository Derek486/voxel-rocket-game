using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Owns its action instance; ship and camera never disable each other's inputs.</summary>
public sealed class RocketInputActions : IDisposable
{
    public InputActionAsset Asset { get; }
    public RocketInputActions(InputActionAsset source)
    {
        Asset = source != null ? UnityEngine.Object.Instantiate(source) : ScriptableObject.CreateInstance<InputActionAsset>();
        if (Asset.FindActionMap("Crew") == null)
        {
            var crew = Asset.AddActionMap("Crew");
            crew.AddAction("PrimaryAttack", InputActionType.Button, "<Mouse>/leftButton");
            crew.AddAction("Aim", InputActionType.Button, "<Mouse>/rightButton");
            crew.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2").AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/s").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/a").With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/d").With("Right", "<Keyboard>/rightArrow");
            crew.AddAction("Heal", InputActionType.Button, "<Keyboard>/h");
            crew.AddAction("Refuel", InputActionType.Button, "<Keyboard>/f");
            crew.AddAction("Repair", InputActionType.Button, "<Keyboard>/t");
            crew.AddAction("Interact", InputActionType.Button, "<Keyboard>/e");
        }
        if (source != null) return;
        var flight = Asset.AddActionMap("Flight");
        var move = flight.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2");
        move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
        move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
        move.AddBinding("<Gamepad>/leftStick");
        var boost = flight.AddAction("Boost", InputActionType.Button);
        boost.AddBinding("<Keyboard>/leftShift");
        boost.AddBinding("<Keyboard>/rightShift");
        boost.AddBinding("<Gamepad>/rightTrigger");
        var brake = flight.AddAction("Brake", InputActionType.Value);
        brake.AddBinding("<Keyboard>/space");
        brake.AddBinding("<Gamepad>/leftTrigger");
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
