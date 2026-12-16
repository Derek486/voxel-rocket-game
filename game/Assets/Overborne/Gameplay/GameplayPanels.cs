using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public sealed class GameplayPanels : MonoBehaviour
{
    // En 6000.6 el lector de escena y la UI pueden registrar estilos simultáneamente
    // al arrancar el Player. Inicializar el documento en el hilo principal primero.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
    static void PrepareDocument() =>
        System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(UIDocument).TypeHandle);

    readonly List<VisualElement> windows = new();
    VisualElement Root => GetComponent<UIDocument>().rootVisualElement;
    public static readonly Color Accent = new(.48f, .93f, 1);

    public void AddOverlay(VisualElement overlay)
    {
        Root.pickingMode = PickingMode.Ignore;
        Root.Add(overlay);
    }

    public VisualElement Panel(string title, float width, bool right = false)
    {
        var panel = new VisualElement { name = title };
        var s = panel.style;
        s.position = Position.Absolute;
        s.top = 13;
        if (right) s.right = 13;
        else s.left = 13;
        s.width = width;
        s.maxWidth = Length.Percent(94);
        s.maxHeight = Length.Percent(96);
        s.backgroundColor = new Color(.065f, .12f, .18f, .97f);
        s.color = new Color(.92f, .96f, 1);
        s.paddingTop = s.paddingBottom = 9;
        s.paddingLeft = s.paddingRight = 12;
        s.borderTopColor = Accent;
        s.borderTopWidth = 2;
        Root.pickingMode = PickingMode.Ignore;
        Root.Add(panel);
        windows.Add(panel);
        return panel;
    }

    public bool HasOpenWindow
    {
        get
        {
            foreach (var window in windows)
                if (window.panel != null && window.style.display != DisplayStyle.None) return true;
            return false;
        }
    }

    public bool Covers(Vector2 position)
    {
        var root = Root;
        if (root?.panel == null) return false;
        var coordinates = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(position.x, Screen.height - position.y));
        var element = root.panel.Pick(coordinates);
        return element != null && element != root && root.Contains(element);
    }

    public static Label Label(VisualElement parent, string text = "", bool heading = false)
    {
        var label = new Label(text);
        label.style.whiteSpace = WhiteSpace.Normal;
        if (heading)
        {
            label.style.color = Accent;
            label.style.unityFontStyleAndWeight = FontStyle.Bold;
            label.style.marginTop = 5;
        }
        parent.Add(label);
        return label;
    }

    public static VisualElement Row(VisualElement parent)
    {
        var row = new VisualElement();
        row.style.flexDirection = FlexDirection.Row;
        row.style.alignItems = Align.Center;
        parent.Add(row);
        return row;
    }

    public static Button Button(VisualElement parent, string title, Action click, bool expand = true)
    {
        var button = new Button(click) { text = title };
        if (expand) button.style.flexGrow = 1;
        parent.Add(button);
        return button;
    }

    public static Toggle Toggle(VisualElement parent, string title, bool value, Action<bool> change)
    {
        var toggle = new Toggle(title) { value = value };
        toggle.RegisterValueChangedCallback(evt => change(evt.newValue));
        parent.Add(toggle);
        return toggle;
    }

    public static void Display(VisualElement element, bool displayed)
    {
        element.style.display = displayed ? DisplayStyle.Flex : DisplayStyle.None;
    }
}
