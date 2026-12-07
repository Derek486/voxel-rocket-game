using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using static GameplayPanels;

public sealed class ShipUpgradeView : IDisposable
{
    readonly CrewSession crew;
    readonly VisualElement panel;
    ShipSystems ship;
    ShipUpgradeCategory category;
    bool pistol;
    ShipPreview preview;
    float yaw = 35, pitch = 23;
    string result;

    public ShipUpgradeView(CrewSession crew)
    {
        this.crew = crew;
        panel = crew.Panels.Panel("Ingeniería", 760);
        Display(panel, false);
    }

    public void Open(ShipSystems systems)
    {
        Close();
        ship = systems;
        result = null;
        ship.Changed += Refresh;
        ship.Cargo.Changed += Refresh;
        preview = new ShipPreview(ship.Catalog);
        Refresh();
        UpdateVisibility();
    }

    public void UpdateVisibility()
    {
        bool visible = ship != null && !crew.DebugInputBlocked;
        Display(panel, visible);
        if (preview != null) preview.Visible = visible && !pistol;
    }

    void Refresh()
    {
        panel.Clear();
        var scroll = new ScrollView();
        panel.Add(scroll);
        var header = Row(scroll);
        int general = ship.Levels.GeneralTier;
        Label(header, $"INGENIERÍA   /   T{general} {ShipUpgradeCatalog.TierNames[general - 1]}", true).style.flexGrow = 1;
        Button(header, "Cerrar [Esc]", crew.CloseInventory, false);
        var tabs = Row(scroll);
        tabs.style.flexWrap = Wrap.Wrap;
        foreach (var option in ShipUpgradeCatalog.Categories)
        {
            int index = (int)option;
            int installed = ship.Levels[option];
            var tab = Button(tabs, "",
                () => { pistol = false; category = option; result = null; Refresh(); });
            var name = Row(tab);
            name.style.justifyContent = Justify.Center;
            if (ship.Catalog.Icons?.Length > index)
            {
                var icon = new Image { image = ship.Catalog.Icons[index], tintColor = Accent, pickingMode = PickingMode.Ignore };
                icon.style.width = icon.style.height = 16;
                name.Add(icon);
            }
            Label(name, ShipUpgradeCatalog.CategoryNames[index]).pickingMode = PickingMode.Ignore;
            var steps = Label(tab, $"T{installed} {new string('■', installed)}{new string('□', 5 - installed)}");
            steps.pickingMode = PickingMode.Ignore;
            if (!pistol && option == category) steps.style.color = Accent;
        }
        Button(tabs, $"Pistola T{crew.Weapon.Tier}", () => { pistol = true; result = null; Refresh(); });
        UpdateVisibility();
        if (pistol)
        {
            PistolDetails(scroll);
            return;
        }
        int tier = ship.Levels[category];
        var current = ship.Catalog.Find(category, tier);
        var next = ship.Catalog.Find(category, tier + 1);
        var projection = next != null ? ship.Levels.With(category, next.Tier) : ship.Levels;
        preview.Show(projection);
        preview.Orbit(yaw, pitch);
        var columns = Row(scroll);
        columns.style.alignItems = Align.FlexStart;
        var model = new VisualElement();
        model.style.width = Length.Percent(49);
        model.style.marginRight = 8;
        columns.Add(model);
        var image = new Image { name = "vista-modular", image = preview.Texture, scaleMode = ScaleMode.ScaleToFit };
        image.style.height = 212;
        image.style.backgroundColor = new Color(.04f, .065f, .095f);
        model.Add(image);
        Angle(model, "Giro", yaw, -180, 180, x => yaw = x);
        Angle(model, "Elevación", pitch, -12, 70, x => pitch = x);
        Button(model, "Ver pieza instalada", () => preview.Show(ship.Levels));
        if (next != null) Button(model, "Ver mejora", () => preview.Show(projection));
        var details = new VisualElement();
        details.style.width = Length.Percent(49);
        columns.Add(details);
        Label(details, $"INSTALADO   T{tier}  {current.Name}", true);
        Label(details, current.Description);
        if (next != null)
        {
            Label(details, $"PROPUESTA   T{next.Tier}  {next.Name}", true);
            Label(details, next.Description);
        }
        var values = ship.Catalog.Calculate(projection).Readout(category).ToArray();
        int i = 0;
        foreach (var (name, value, unit) in ship.Stats.Readout(category))
        {
            float future = values[i++].value;
            Label(details, next == null ? $"{name}: {value:0.##} {unit}"
                : $"{name}: {value:0.##} → {future:0.##} {unit} ({future - value:+0.##;-0.##;0})");
        }
        if (next != null)
        {
            Label(details, $"REQUISITOS · módulo T{next.RequiredTier} · nave aterrizada", true);
            if (!string.IsNullOrEmpty(next.Unlock))
                Label(details, $"{next.Unlock}: {(ship.IsUnlocked(next) ? "disponible" : "bloqueado")}");
            foreach (var cost in next.Costs)
            {
                int available = ship.Cargo.Count(cost.Resource);
                Label(details, $"{cost.Resource.nombre}: {available} / {cost.Amount}").style.color =
                    available >= cost.Amount ? Accent : new Color(1, .58f, .34f);
            }
            var reason = ship.ValidateUpgrade(next, crew);
            Button(details, "Confirmar mejora", () =>
            {
                ship.TryUpgrade(next, crew, out result);
                Refresh();
            }).SetEnabled(reason == null);
            if (reason != null) Label(details, reason);
        }
        else Label(details, "NIVEL MÁXIMO", true);
        if (!string.IsNullOrEmpty(result)) Label(scroll, result, true);
    }

    void PistolDetails(VisualElement parent)
    {
        var weapon = crew.Weapon;
        var current = weapon.Balance.Weapon(weapon.Tier);
        var next = weapon.Balance.Weapon(weapon.Tier + 1);
        Label(parent, $"INSTALADA · T{weapon.Tier} {current.Name}", true);
        Label(parent, current.Stats.ToString());
        if (next == null) Label(parent, "NIVEL MÁXIMO", true);
        else
        {
            Label(parent, $"PROPUESTA · T{weapon.Tier + 1} {next.Name}", true);
            Label(parent, next.Stats.ToString());
            foreach (var cost in next.Costs)
            {
                int available = ship.Cargo.Count(cost.Resource);
                Label(parent, $"{cost.Resource.nombre}: {available} / {cost.Amount}").style.color =
                    available >= cost.Amount ? Accent : new Color(1, .58f, .34f);
            }
            string reason = ship.ValidateWeaponUpgrade(crew);
            Button(parent, "Mejorar pistola", () => { ship.TryUpgradeWeapon(crew, out result); Refresh(); }).SetEnabled(reason == null);
            if (reason != null) Label(parent, reason);
        }
        if (!string.IsNullOrEmpty(result)) Label(parent, result, true);
    }

    void Angle(VisualElement parent, string name, float value, float min, float max, Action<float> change)
    {
        var slider = new Slider(name, min, max) { value = value };
        slider.RegisterValueChangedCallback(evt => { change(evt.newValue); preview.Orbit(yaw, pitch); });
        parent.Add(slider);
    }

    public void Close()
    {
        if (ship != null)
        {
            ship.Changed -= Refresh;
            ship.Cargo.Changed -= Refresh;
        }
        ship = null;
        preview?.Dispose();
        preview = null;
        panel.Clear();
        Display(panel, false);
    }

    public void Dispose() { Close(); panel.RemoveFromHierarchy(); }
}

public sealed class ShipPreview : IDisposable
{
    readonly ShipUpgradeCatalog catalog;
    readonly GameObject stage;
    readonly ShipVisualAssembler model;
    readonly Camera camera;
    public RenderTexture Texture { get; }
    public bool Visible { set => camera.enabled = value; }

    public ShipPreview(ShipUpgradeCatalog catalog)
    {
        this.catalog = catalog;
        stage = new GameObject("Previsualización · ingeniería", typeof(Camera));
        stage.transform.position = Vector3.up * 1500;
        camera = stage.GetComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.04f, .065f, .095f);
        camera.farClipPlane = 35;
        camera.orthographic = true;
        camera.orthographicSize = 3.55f;
        Texture = new RenderTexture(540, 350, 24) { name = "Ingeniería", antiAliasing = 4 };
        camera.targetTexture = Texture;
        model = UnityEngine.Object.Instantiate(catalog.PreviewPrefab);
        model.transform.position = Vector3.up * 1500;
    }

    public void Show(ShipUpgradeState state) => model.AssembleDisplay(catalog, state, true);

    public void Orbit(float yaw, float pitch)
    {
        stage.transform.position = model.transform.position + Quaternion.Euler(pitch, -yaw, 0) * (Vector3.back * 15);
        stage.transform.LookAt(model.transform.position + Vector3.up * .15f);
    }

    public void Dispose()
    {
        if (camera != null)
        {
            camera.enabled = false;
            camera.targetTexture = null;
        }
        if (Texture != null) { Texture.Release(); Release(Texture); }
        if (stage != null) Release(stage);
        if (model != null) Release(model.gameObject);
    }

    static void Release(UnityEngine.Object item)
    {
        if (Application.isPlaying) UnityEngine.Object.Destroy(item);
        else UnityEngine.Object.DestroyImmediate(item);
    }
}
