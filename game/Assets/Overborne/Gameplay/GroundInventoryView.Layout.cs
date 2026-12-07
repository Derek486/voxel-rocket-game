using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using static GameplayPanels;

public sealed partial class GroundInventoryView
{
    const int Cell = 64;
    const int CargoVisibleRows = 7;
    internal static readonly Color Ink = new(.035f, .065f, .105f);
    internal static readonly Color Graphite = new(.075f, .12f, .17f);
    internal static readonly Color Metal = new(.13f, .21f, .30f);
    internal static readonly Color Edge = new(.23f, .36f, .46f);
    internal static readonly Color Text = new(.91f, .95f, .99f);
    internal static readonly Color Muted = new(.59f, .71f, .79f);
    internal static readonly Color Cyan = new(.24f, .94f, 1);
    internal static readonly Color SelectedFill = new(.085f, .26f, .33f);
    internal static readonly Color Orange = new(1, .59f, .25f);
    static readonly Color Invalid = new(1, .35f, .30f);

    readonly VisualElement overlay = new() { name = "Inventario", focusable = true, tabIndex = -1 };
    readonly VisualElement sheet = new() { name = "marco-inventario" };
    readonly VisualElement hud = new() { name = "Accesos rápidos", pickingMode = PickingMode.Ignore };
    VisualElement popupAnchor;
    Menu displayedMenu;
    Label statusLabel;

    void CreateLayout()
    {
        var s = overlay.style;
        s.position = Position.Absolute;
        s.left = s.right = s.top = s.bottom = 0;
        s.alignItems = Align.Center;
        s.justifyContent = Justify.Center;
        s.overflow = Overflow.Hidden;
        s.backgroundColor = new Color(.014f, .028f, .05f, .67f);
        overlay.RegisterCallback<NavigationMoveEvent>(evt => evt.StopImmediatePropagation());
        overlay.RegisterCallback<NavigationSubmitEvent>(evt => evt.StopImmediatePropagation());
        overlay.RegisterCallback<NavigationCancelEvent>(evt => evt.StopImmediatePropagation());
        overlay.RegisterCallback<FocusOutEvent>(_ =>
        {
            if (overlay.style.display == DisplayStyle.Flex)
                overlay.schedule.Execute(() => { if (overlay.style.display == DisplayStyle.Flex) overlay.Focus(); });
        });
        crew.Panels.AddOverlay(overlay);

        sheet.style.flexShrink = 0;
        sheet.style.paddingLeft = sheet.style.paddingRight = 15;
        sheet.style.paddingTop = sheet.style.paddingBottom = 10;
        Plate(sheet, Ink, Edge, 14, 2, true);
        overlay.Add(sheet);
        overlay.RegisterCallback<GeometryChangedEvent>(_ => FitSheet());
        sheet.RegisterCallback<GeometryChangedEvent>(_ => FitSheet());

        hud.style.position = Position.Absolute;
        hud.style.bottom = 14;
        hud.style.right = 14;
        crew.Panels.AddOverlay(hud);
    }

    void FitSheet()
    {
        if (overlay.layout.width <= 0 || overlay.layout.height <= 0 || sheet.layout.width <= 0 || sheet.layout.height <= 0) return;
        float scale = Mathf.Min(1, (overlay.layout.width - 16) / sheet.layout.width, (overlay.layout.height - 16) / sheet.layout.height);
        sheet.style.scale = new Scale(Vector2.one * Mathf.Max(.05f, scale));
    }

    void Render()
    {
        hud.Clear();
        DrawShortcuts(hud, false);
        if (!Open) return;

        sheet.Clear();
        popupAnchor = null;
        int gridWidth = Bag.Layout.Columns * Cell;
        sheet.style.width = gridWidth + (cargo == null ? 334 : 630);
        DrawHeader();
        var columns = Row(sheet);
        columns.style.alignItems = Align.Stretch;
        DrawGrid(columns);
        if (cargo != null) DrawCargo(columns);
        DrawDetails(columns);
        DrawShortcuts(sheet, true);
        var hints = TextLine(sheet, Hints(), 13, Muted);
        hints.name = "teclas-inventario";
        hints.style.marginTop = 5;
        hints.style.unityTextAlign = TextAnchor.MiddleCenter;
        DrawPopup();
    }

    string Hints()
    {
        if (Popup is { } menu)
        {
            string navigate = menu.Options.Count > 1 ? "WASD / ↑↓←→  Elegir    ·    " : "";
            string confirm = menu.Options[menu.Index].Enabled ? "E / Enter  Confirmar    ·    " : "";
            return navigate + confirm + "Esc  Volver    ·    Tab  Cerrar";
        }
        if (moving != null)
        {
            string rotate = moving.Item.width != moving.Item.height ? "    ·    R  Rotar" : "";
            return $"WASD / ↑↓←→  Mover{rotate}    ·    E / Enter  Colocar    ·    Esc  Cancelar    ·    Tab  Cerrar";
        }
        if (focus == Focus.Cargo)
        {
            string context = cargoCursor == -1 ? "Gestión" : "Acciones";
            string list = piles.Count > 0 ? "W/S / ↑↓  Lista    ·    " : "";
            return $"{list}A / ←  Mochila    ·    E / Enter  {context}    ·    Esc / Tab  Cerrar";
        }
        string toCargo = cargo != null && (Selected == null ? cursor.x == Bag.Layout.Columns - 1 :
            Selected.Position.x + Selected.Size.x == Bag.Layout.Columns) ? "    ·    D / →  Baúl" : "";
        string select = Selected != null ? "    ·    E / Enter  Acciones" : "";
        return $"WASD / ↑↓←→  Navegar{toCargo}{select}    ·    Esc / Tab  Cerrar";
    }

    void DrawHeader()
    {
        var header = Row(sheet);
        header.style.marginBottom = 9;
        header.style.paddingLeft = header.style.paddingRight = 11;
        header.style.height = 59;
        Plate(header, Metal, Edge, 9, 1, true);
        var identification = new VisualElement();
        identification.style.flexGrow = 1;
        header.Add(identification);
        var mark = TextLine(identification, "OVERBORNE  /  EQUIPO DE CAMPO", 11, Cyan, true);
        mark.style.letterSpacing = 1.45f;
        TextLine(identification, Bag.Layout.Name, 23, Text, true);
        var badge = new VisualElement();
        badge.style.width = 55;
        badge.style.height = 31;
        badge.style.alignItems = Align.Center;
        badge.style.justifyContent = Justify.Center;
        Plate(badge, Ink, Cyan, 6);
        TextLine(badge, $"T{Bag.Tier}", 19, Cyan, true);
        header.Add(badge);
    }

    void DrawGrid(VisualElement parent)
    {
        bool active = focus == Focus.Grid;
        var frame = new VisualElement();
        frame.style.flexShrink = 0;
        frame.style.paddingLeft = frame.style.paddingRight = 8;
        frame.style.paddingTop = frame.style.paddingBottom = 8;
        Plate(frame, Ink, active ? Edge : Metal, 8);
        parent.Add(frame);
        var caption = Row(frame);
        caption.style.marginBottom = 6;
        TextLine(caption, "MOCHILA", 12, active ? Cyan : Muted, true).style.flexGrow = 1;
        var layout = Bag.Layout;
        TextLine(caption, $"{Bag.UsedCells}/{layout.Columns * layout.Rows}  ·  {layout.Columns}×{layout.Rows}", 12, Muted);
        var grid = new VisualElement { name = "cuadricula-mochila", pickingMode = PickingMode.Ignore };
        grid.style.width = layout.Columns * Cell;
        grid.style.height = layout.Rows * Cell;
        grid.style.overflow = Overflow.Hidden;
        frame.Add(grid);

        var selected = active ? Selected : null;
        for (int y = 0; y < layout.Rows; y++)
        for (int x = 0; x < layout.Columns; x++)
        {
            var position = new Vector2Int(x, y);
            bool focused = active && moving == null && selected == null && position == cursor;
            var cell = new VisualElement { pickingMode = PickingMode.Ignore };
            PositionTile(cell, position, Vector2Int.one);
            Plate(cell, focused ? SelectedFill : Graphite, focused ? Cyan : Metal, 4, focused ? 2 : 1);
            grid.Add(cell);
        }
        foreach (var stack in Bag.Stacks)
        {
            bool focused = moving == null && stack == selected;
            bool equipped = stack == Bag.Equipped;
            var tile = new VisualElement { name = focused ? "objeto-en-foco" : "objeto-mochila", pickingMode = PickingMode.Ignore };
            PositionTile(tile, stack.Position, stack.Size);
            Plate(tile, focused ? SelectedFill : Graphite, focused ? Cyan : equipped ? Orange : Edge, 5, focused ? 2 : 1);
            tile.style.opacity = moving == stack ? .36f : 1;
            Icon(tile, stack.Item, stack.Rotated);
            if (stack.Item.StackLimit > 1) CornerLabel(tile, $"{stack.Amount}", Text);
            grid.Add(tile);
            if (focused) popupAnchor = tile;
        }
        if (moving == null) return;
        bool valid = Bag.CanPlace(moving.Item, destination, rotated, moving);
        Color border = valid ? Cyan : Invalid;
        var ghost = new VisualElement { name = "previsualizacion-movimiento", pickingMode = PickingMode.Ignore };
        PositionTile(ghost, destination, Backpack.Footprint(moving.Item, rotated));
        Plate(ghost, new Color(border.r, border.g, border.b, .22f), border, 5, 2);
        Icon(ghost, moving.Item, rotated).style.opacity = .62f;
        grid.Add(ghost);
    }

    void DrawCargo(VisualElement parent)
    {
        bool active = focus == Focus.Cargo;
        var column = new VisualElement();
        column.style.width = 282;
        column.style.flexShrink = 0;
        column.style.marginLeft = 8;
        column.style.paddingLeft = column.style.paddingRight = 8;
        column.style.paddingTop = column.style.paddingBottom = 8;
        Plate(column, Ink, active ? Edge : Metal, 8);
        parent.Add(column);

        bool management = active && cargoCursor < 0;
        var header = Row(column);
        header.name = "encabezado-baul";
        header.style.paddingLeft = header.style.paddingRight = 7;
        header.style.height = 30;
        header.style.marginBottom = 5;
        Plate(header, management ? SelectedFill : Graphite, management ? Cyan : Metal, 5);
        TextLine(header, "BAÚL  /  GESTIÓN", 12, active ? Cyan : Muted, true).style.flexGrow = 1;
        TextLine(header, $"{cargo.UsedSlots}/{cargo.Capacity}", 12, Muted);
        if (management) popupAnchor = header;
        if (piles.Count == 0) TextLine(column, "Baúl vacío", 15, Muted);

        if (cargoCursor >= 0)
            cargoTop = Mathf.Clamp(cargoTop, Mathf.Max(0, cargoCursor - CargoVisibleRows + 1), cargoCursor);
        else cargoTop = 0;
        cargoTop = Mathf.Min(cargoTop, Mathf.Max(0, piles.Count - CargoVisibleRows));
        int end = Mathf.Min(cargoTop + CargoVisibleRows, piles.Count);
        for (int i = cargoTop; i < end; i++)
        {
            var pile = piles[i];
            bool focused = active && i == cargoCursor;
            var row = Row(column);
            row.name = focused ? "pila-en-foco" : "pila-baul";
            row.style.paddingLeft = row.style.paddingRight = 7;
            row.style.height = 34;
            row.style.marginBottom = 3;
            Plate(row, focused ? SelectedFill : Graphite, focused ? Cyan : Metal, 4);
            Icon(row, pile.Item, size: 26);
            var title = TextLine(row, pile.Item.nombre, 13, focused ? Cyan : Text);
            title.style.marginLeft = 6;
            title.style.flexGrow = 1;
            TextLine(row, $"×{pile.Amount}", 13, Text, true);
            if (focused) popupAnchor = row;
        }
        if (piles.Count > CargoVisibleRows)
            TextLine(column, $"{cargoTop + 1:00}–{end:00} / {piles.Count:00}", 11, Muted);
    }

    void DrawDetails(VisualElement parent)
    {
        var details = new VisualElement { name = "ficha-objeto" };
        details.style.marginLeft = 8;
        details.style.paddingLeft = details.style.paddingRight = 12;
        details.style.paddingTop = details.style.paddingBottom = 10;
        details.style.flexGrow = 1;
        details.style.flexBasis = 0;
        Plate(details, Ink, Cyan, 10);
        parent.Add(details);
        var stack = focus == Focus.Grid ? Selected : null;
        var pile = focus == Focus.Cargo ? SelectedPile : null;
        var item = stack?.Item ?? pile?.Item;
        if (item != null)
        {
            var top = Row(details);
            var preview = new VisualElement();
            preview.style.width = preview.style.height = 59;
            preview.style.flexShrink = 0;
            preview.style.marginRight = 9;
            Plate(preview, Graphite, Edge, 5);
            Icon(preview, item);
            top.Add(preview);
            var title = new VisualElement();
            title.style.flexGrow = 1;
            title.style.flexBasis = 0;
            top.Add(title);
            TextLine(title, item.nombre, 18, Text, true);
            string amount = stack != null ? $"{stack.Size.x}×{stack.Size.y}   /   ×{stack.Amount}" : $"×{pile.Amount}   /   BAÚL";
            TextLine(title, stack != null && stack == Bag.Equipped ? amount + "   ·   EQUIPADO" : amount, 11, Cyan);
            Rule(details);
            TextLine(details, item.descripcion, 15, Text);
        }
        else
        {
            bool management = focus == Focus.Cargo;
            TextLine(details, management ? "Gestión del baúl" : "Casilla libre", 18, Text, true);
            Rule(details);
            TextLine(details, management ? "Deposita materiales o consulta la siguiente ampliación de la mochila."
                : "Navega hasta un objeto para consultar sus acciones.", 15, Muted);
        }
        statusLabel = TextLine(details, notice ?? "", 13, Orange);
        statusLabel.style.marginTop = 10;
        var spacer = new VisualElement();
        spacer.style.flexGrow = 1;
        details.Add(spacer);
        Rule(details);
        TextLine(details, "CAPACIDAD DE MOCHILA", 11, Muted, true);
        TextLine(details, $"{Bag.Layout.Columns * Bag.Layout.Rows} casillas", 22, Cyan, true);
    }

    void DrawShortcuts(VisualElement parent, bool full)
    {
        var row = Row(parent);
        row.pickingMode = PickingMode.Ignore;
        row.style.justifyContent = Justify.Center;
        if (full)
        {
            var frame = new VisualElement();
            frame.style.marginTop = 8;
            frame.style.paddingTop = 4;
            frame.style.paddingBottom = 6;
            Plate(frame, Graphite, Edge, 9);
            var label = TextLine(frame, "ACCESO RÁPIDO", 11, Muted, true);
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            label.style.marginBottom = 4;
            frame.Add(row);
            parent.Add(frame);
        }
        else parent.Add(row);

        int highlighted = Popup is { SlotPicker: true } menu ? menu.Index : Popup?.Shortcut ?? -1;
        for (int i = 0; i < Backpack.ShortcutCount; i++)
        {
            var stack = Bag.Shortcut(i);
            bool focused = full && i == highlighted;
            var tile = new VisualElement { pickingMode = PickingMode.Ignore };
            tile.style.width = full ? 68 : 47;
            tile.style.height = full ? 49 : 35;
            tile.style.marginLeft = tile.style.marginRight = 3;
            Plate(tile, focused ? SelectedFill : Ink, focused ? Cyan : stack != null && stack == Bag.Equipped ? Orange : Edge, 5);
            if (stack != null) Icon(tile, stack.Item);
            CornerLabel(tile, $"{i + 1}", focused ? Cyan : Text);
            row.Add(tile);
        }
    }

    void DrawPopup()
    {
        var menu = Popup;
        if (menu == null || popupAnchor == null)
        {
            displayedMenu = null;
            return;
        }
        var popup = new VisualElement { name = "menu-contextual", pickingMode = PickingMode.Ignore };
        popup.style.position = Position.Absolute;
        popup.style.width = 222;
        popup.style.paddingLeft = popup.style.paddingRight = 8;
        popup.style.paddingTop = popup.style.paddingBottom = 7;
        popup.style.visibility = Visibility.Hidden;
        Plate(popup, new Color(.052f, .09f, .15f), Cyan, 9, 2);
        var heading = TextLine(popup, menu.Title, 14, Text, true);
        heading.style.marginBottom = 4;
        if (menu.Description != null)
        {
            var description = TextLine(popup, menu.Description, 12, Muted);
            description.style.marginBottom = 4;
        }
        for (int i = 0; i < menu.Options.Count; i++)
        {
            var option = menu.Options[i];
            bool focused = i == menu.Index;
            var row = Row(popup);
            row.name = focused ? "opcion-en-foco" : "opcion-contextual";
            row.style.marginTop = 2;
            row.style.minHeight = 27;
            row.style.paddingLeft = row.style.paddingRight = 6;
            Plate(row, focused ? SelectedFill : Graphite, focused ? Cyan : Metal, 4);
            TextLine(row, focused ? "›" : "", 17, Cyan, true).style.width = 13;
            if (option.Item != null) Icon(row, option.Item, size: 22);
            TextLine(row, option.Label, 14, !option.Enabled ? Muted : focused ? Cyan : Text, focused).style.flexShrink = 1;
        }
        var anchor = popupAnchor;
        bool animate = displayedMenu != menu;
        displayedMenu = menu;
        popup.RegisterCallback<GeometryChangedEvent>(_ =>
        {
            var origin = anchor.ChangeCoordinatesTo(sheet, Vector2.zero);
            float left = origin.x + anchor.layout.width + 7;
            if (left + popup.layout.width > sheet.layout.width - 9) left = origin.x - popup.layout.width - 7;
            popup.style.left = Mathf.Round(Mathf.Clamp(left, 8, sheet.layout.width - popup.layout.width - 8));
            popup.style.top = Mathf.Round(Mathf.Clamp(origin.y, 8, sheet.layout.height - popup.layout.height - 29));
            if (popup.style.visibility == Visibility.Visible) return;
            popup.style.visibility = Visibility.Visible;
            if (animate) FadeIn(popup);
        });
        sheet.Add(popup);
    }

    static void FadeIn(VisualElement item)
    {
        item.style.transitionProperty = new List<StylePropertyName> { new("opacity") };
        item.style.transitionDuration = new List<TimeValue> { new(95, TimeUnit.Millisecond) };
        item.style.opacity = .18f;
        item.schedule.Execute(() => item.style.opacity = 1).StartingIn(16);
    }

    internal static Image Icon(VisualElement parent, ResourceDefinition item, bool rotated = false, int size = 0)
    {
        var icon = new Image { image = item.icon, pickingMode = PickingMode.Ignore, scaleMode = ScaleMode.ScaleToFit };
        if (size > 0)
        {
            icon.style.width = icon.style.height = size;
            icon.style.flexShrink = 0;
        }
        else
        {
            icon.style.position = Position.Absolute;
            icon.style.left = icon.style.right = icon.style.top = icon.style.bottom = 5;
            if (rotated && item.width != item.height)
            {
                // Rotate around the center of a square fitted into the rectangular footprint.
                if (item.height > item.width) icon.style.left = icon.style.right = 5 + Cell / 2;
                else icon.style.top = icon.style.bottom = 5 + Cell / 2;
                icon.style.rotate = new Rotate(new Angle(90));
            }
        }
        if (item.icon == null) icon.style.backgroundColor = item.color * .55f;
        parent.Add(icon);
        return icon;
    }

    static void CornerLabel(VisualElement tile, string text, Color color)
    {
        var label = TextLine(tile, text, 14, color, true);
        label.style.position = Position.Absolute;
        label.style.bottom = 2;
        label.style.right = 5;
    }

    static void PositionTile(VisualElement element, Vector2Int origin, Vector2Int size)
    {
        var s = element.style;
        s.position = Position.Absolute;
        s.left = origin.x * Cell;
        s.top = origin.y * Cell;
        s.width = size.x * Cell - 3;
        s.height = size.y * Cell - 3;
    }

    internal static Label TextLine(VisualElement parent, string text, int size, Color color, bool bold = false)
    {
        var label = Label(parent, text);
        label.pickingMode = PickingMode.Ignore;
        label.style.marginLeft = label.style.marginRight = label.style.marginTop = label.style.marginBottom = 0;
        label.style.fontSize = size;
        label.style.color = color;
        if (bold) label.style.unityFontStyleAndWeight = FontStyle.Bold;
        return label;
    }

    internal static void Rule(VisualElement parent)
    {
        var rule = new VisualElement { pickingMode = PickingMode.Ignore };
        rule.style.height = 1;
        rule.style.marginTop = rule.style.marginBottom = 9;
        rule.style.backgroundColor = Edge;
        parent.Add(rule);
    }

    internal static void Plate(VisualElement element, Color fill, Color edge, int bevel, int width = 1, bool trim = false)
    {
        element.generateVisualContent += ctx =>
        {
            float w = element.layout.width - .5f, h = element.layout.height - .5f;
            if (w <= bevel * 2 + 2 || h <= bevel * 2 + 2) return;
            var p = ctx.painter2D;
            p.lineWidth = width;
            p.strokeColor = edge;
            p.fillColor = fill;
            p.BeginPath();
            p.MoveTo(new Vector2(bevel, .5f)); p.LineTo(new Vector2(w - bevel, .5f));
            p.LineTo(new Vector2(w, bevel)); p.LineTo(new Vector2(w, h - bevel));
            p.LineTo(new Vector2(w - bevel, h)); p.LineTo(new Vector2(bevel, h));
            p.LineTo(new Vector2(.5f, h - bevel)); p.LineTo(new Vector2(.5f, bevel));
            p.ClosePath(); p.Fill(); p.Stroke();
            if (!trim) return;
            p.lineWidth = 2;
            p.strokeColor = Cyan;
            p.BeginPath();
            p.MoveTo(new Vector2(bevel + 10, 2)); p.LineTo(new Vector2(w * .40f, 2)); p.Stroke();
            p.strokeColor = Orange;
            for (int i = 0; i < 3; i++)
            {
                float x = w - bevel - 16 - i * 8;
                p.BeginPath();
                p.MoveTo(new Vector2(x, h - 2)); p.LineTo(new Vector2(x + 4, h - 6)); p.Stroke();
            }
        };
    }
}
