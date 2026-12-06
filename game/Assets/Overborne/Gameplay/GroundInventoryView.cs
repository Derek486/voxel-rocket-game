using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using static GameplayPanels;

public sealed class GroundInventoryView : System.IDisposable
{
    readonly CrewSession crew;
    readonly VisualElement panel;
    ResourceInventory observedCargo;

    public GroundInventoryView(CrewSession owner)
    {
        crew = owner;
        panel = crew.Panels.Panel("Inventario", 360);
        panel.style.maxHeight = Length.Percent(68);
        crew.Inventory.Changed += Refresh;
        UpdateVisibility();
    }

    public void UpdateVisibility() => Display(panel, crew.ScreenMode is not (CrewSession.InventoryScreen.Closed or
        CrewSession.InventoryScreen.Engineering) && !crew.DebugInputBlocked);

    public void Refresh()
    {
        UpdateVisibility();
        bool manifest = crew.ScreenMode == CrewSession.InventoryScreen.Manifest;
        bool transfer = crew.ScreenMode == CrewSession.InventoryScreen.Cargo;
        var ship = crew.CurrentShip;
        var cargo = manifest || transfer ? ship.Cargo : null;
        if (observedCargo != cargo)
        {
            if (observedCargo != null) observedCargo.Changed -= Refresh;
            observedCargo = cargo;
            if (observedCargo != null) observedCargo.Changed += Refresh;
        }
        if (crew.ScreenMode is CrewSession.InventoryScreen.Closed or CrewSession.InventoryScreen.Engineering) return;
        panel.style.width = manifest || transfer ? 730 : 360;
        panel.Clear();
        var header = Row(panel);
        Label(header, manifest ? "MANIFIESTO · consulta" : transfer ? "ALMACENAMIENTO · nave" : "INVENTARIO · personaje", true)
            .style.flexGrow = 1;
        Button(header, "Cerrar [I / Esc]", crew.CloseInventory, false);
        var columns = Row(panel);
        columns.style.alignItems = Align.Stretch;
        DrawInventory(columns, "Mochila", crew.Inventory, transfer ? cargo : null, null);
        if (cargo != null)
            DrawInventory(columns, $"Bodega · {cargo.UsedSlots}/{cargo.Capacity} espacios", cargo,
                transfer ? crew.Inventory : null, transfer ? ship : null);
        Label(panel, transfer ? "⇄ mueve una unidad · Todo mueve la pila · Usar carga el tanque" : "Los recursos se agrupan por tipo.");
    }

    void DrawInventory(VisualElement columns, string title, ResourceInventory source, ResourceInventory target, ShipBoarding boarding)
    {
        var column = new VisualElement();
        column.style.flexBasis = 0;
        column.style.flexGrow = 1;
        column.style.paddingRight = 8;
        columns.Add(column);
        Label(column, title, true);
        var scroll = new ScrollView();
        scroll.style.maxHeight = 245;
        scroll.style.minHeight = 90;
        column.Add(scroll);
        if (source.Items.Count == 0) Label(scroll, "Sin recursos");
        foreach (var stack in source.Items.OrderBy(pair => pair.Key.nombre))
        {
            var resource = stack.Key;
            var row = Row(scroll);
            var text = Label(row, $"{resource.nombre} ×{stack.Value}");
            text.style.color = resource.color;
            text.style.flexGrow = 1;
            if (target != null)
            {
                var one = Button(row, "⇄", () => Transfer(source, target, resource, 1), false);
                one.tooltip = "Mover una unidad";
                Button(row, "Todo", () => Transfer(source, target, resource, stack.Value), false);
            }
            var ship = boarding != null ? boarding.Ship : null;
            if (ship != null && resource.combustiblePorUnidad > 0 && ship.Fuel01 < 1)
                Button(row, "Usar", () =>
                {
                    if (ship.Fuel01 >= 1 || !source.Remove(resource, 1)) return;
                    float restored = ship.RestaurarCombustible(resource.combustiblePorUnidad);
                    crew.Notify($"+{Mathf.RoundToInt(restored)} combustible");
                    Refresh();
                }, false);
            var systems = boarding != null ? boarding.Systems : null;
            if (systems != null && resource.integrityPerUnit > 0 && systems.Integrity01 < 1)
                Button(row, "Reparar", () =>
                {
                    if (systems.Repair(resource)) crew.Notify($"Integridad: {systems.Integrity:F0}/{systems.Stats.MaxIntegrity}");
                }, false);
            Label(scroll, resource.descripcion).style.marginBottom = 8;
        }
    }

    void Transfer(ResourceInventory source, ResourceInventory target, ResourceDefinition resource, int amount)
    {
        if (source.TransferTo(target, resource, amount)) crew.Notify($"Transferido: {resource.nombre} ×{amount}");
        else crew.Notify("Transferencia rechazada · comprueba los espacios disponibles");
    }

    public void Dispose()
    {
        crew.Inventory.Changed -= Refresh;
        if (observedCargo != null) observedCargo.Changed -= Refresh;
        panel.RemoveFromHierarchy();
    }
}
