using System;
using UnityEngine;
using UnityEngine.InputSystem;

internal sealed class InventoryInput : IDisposable
{
    readonly InputActionMap map = new("Inventory");
    readonly InputAction[] directions;
    readonly InputAction confirm, back, close, rotate;
    readonly Action<Vector2Int> navigate;
    readonly Action confirmSelection, goBack, closeScreen, rotateItem;
    int heldDirection = -1;
    float repeatAt;

    internal InventoryInput(Action<Vector2Int> navigate, Action confirmSelection, Action goBack,
        Action closeScreen = null, Action rotateItem = null)
    {
        this.navigate = navigate;
        this.confirmSelection = confirmSelection;
        this.goBack = goBack;
        this.closeScreen = closeScreen;
        this.rotateItem = rotateItem;
        directions = new[]
        {
            Bind("Up", "w", "upArrow"), Bind("Down", "s", "downArrow"),
            Bind("Left", "a", "leftArrow"), Bind("Right", "d", "rightArrow")
        };
        confirm = Bind("Confirm", "e", "enter", "numpadEnter");
        back = Bind("Back", "escape");
        if (closeScreen != null) close = Bind("Close", "tab", "i");
        if (rotateItem != null) rotate = Bind("Rotate", "r");
    }

    InputAction Bind(string name, params string[] keys)
    {
        var action = map.AddAction(name, InputActionType.Button);
        foreach (string key in keys) action.AddBinding($"<Keyboard>/{key}");
        return action;
    }

    internal void SetActive(bool active)
    {
        if (map.enabled == active) return;
        heldDirection = -1;
        if (active) map.Enable();
        else map.Disable();
    }

    internal void Read()
    {
        if (!map.enabled) return;
        if (close?.WasPressedThisFrame() == true) { closeScreen(); return; }
        if (back.WasPressedThisFrame()) { goBack(); return; }
        if (confirm.WasPressedThisFrame()) { confirmSelection(); return; }
        if (rotate?.WasPressedThisFrame() == true) { rotateItem(); return; }

        float now = Time.unscaledTime;
        for (int i = 0; i < directions.Length; i++)
        {
            if (!directions[i].WasPressedThisFrame()) continue;
            heldDirection = i;
            repeatAt = now + .30f;
            Step(i);
            return;
        }
        if (heldDirection < 0) return;
        if (!directions[heldDirection].IsPressed()) { heldDirection = -1; return; }
        if (now < repeatAt) return;
        repeatAt = now + .085f;
        Step(heldDirection);
    }

    void Step(int direction) => navigate(direction switch
    {
        0 => Vector2Int.down,
        1 => Vector2Int.up,
        2 => Vector2Int.left,
        _ => Vector2Int.right
    });

    public void Dispose() => map.Dispose();
}
