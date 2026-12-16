using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using static GameplayPanels;
using static GroundInventoryView;

internal sealed class TradeView : IDisposable
{
    const int Width = 1030, Height = 600;
    const int VisibleRows = 6;
    const int EngineeringTab = 2;
    readonly CrewSession crew;
    readonly InventoryInput input;
    readonly ShipUpgradeView engineering;
    readonly VisualElement overlay = new() { name = "Comercio", focusable = true, tabIndex = -1 };
    readonly VisualElement sheet = new();
    readonly List<Offer> offers = new();
    Merchant merchant;
    bool choosingQuantity;
    int tab;
    int selected, firstRow, quantity, openedFrame;
    string notice;

    readonly struct Offer
    {
        public readonly TradeKind Kind;
        public readonly ResourceDefinition Item, IconSource;
        public readonly string Name, Description;
        public readonly int Price;
        public bool Materials => Item != null && Kind is TradeKind.Fuel or TradeKind.Repair;

        public Offer(TradeKind kind, ResourceDefinition item, ResourceDefinition icon, string name, string description, int price)
        {
            Kind = kind;
            Item = item;
            IconSource = icon;
            Name = name;
            Description = description;
            Price = price;
        }
    }

    ShipSystems Ship => crew.HomeShip;
    bool selling => tab == 1;
    bool CanUseEngineering => tab == EngineeringTab && merchant.HasEngineering && merchant.CanService(Ship);

    internal TradeView(CrewSession crew)
    {
        this.crew = crew;
        engineering = new ShipUpgradeView(crew);
        input = new InventoryInput(Navigate, Confirm, Back, rotateItem: engineering.TogglePreview);
        var style = overlay.style;
        style.position = Position.Absolute;
        style.left = style.right = style.top = style.bottom = 0;
        style.alignItems = Align.Center;
        style.justifyContent = Justify.Center;
        style.overflow = Overflow.Hidden;
        style.backgroundColor = new Color(.014f, .028f, .05f, .75f);
        sheet.style.width = Width;
        sheet.style.height = Height;
        sheet.style.flexShrink = 0;
        sheet.style.paddingLeft = sheet.style.paddingRight = 15;
        sheet.style.paddingTop = sheet.style.paddingBottom = 13;
        Plate(sheet, Ink, Edge, 14, 2, true);
        overlay.Add(sheet);
        overlay.RegisterCallback<NavigationMoveEvent>(evt => evt.StopImmediatePropagation());
        overlay.RegisterCallback<NavigationSubmitEvent>(evt => evt.StopImmediatePropagation());
        overlay.RegisterCallback<NavigationCancelEvent>(evt => evt.StopImmediatePropagation());
        overlay.RegisterCallback<GeometryChangedEvent>(_ =>
        {
            float scale = Mathf.Min(1, (overlay.layout.width - 16) / Width, (overlay.layout.height - 16) / Height);
            sheet.style.scale = new Scale(Vector2.one * Mathf.Max(.05f, scale));
        });
        Display(overlay, false);
        crew.Panels.AddOverlay(overlay);
    }

    internal void Open(Merchant target)
    {
        merchant = target;
        tab = 0;
        choosingQuantity = false;
        selected = firstRow = 0;
        notice = null;
        openedFrame = Time.frameCount;
        BuildOffers();
        Display(overlay, true);
        input.SetActive(true);
        Render();
        overlay.Focus();
    }

    internal void OpenEngineering(bool bel) => SelectTab(EngineeringTab, bel);

    internal void Close()
    {
        engineering.Close();
        merchant = null;
        input.SetActive(false);
        Display(overlay, false);
    }

    internal void ReadInput()
    {
        if (CanUseEngineering != engineering.IsOpen)
        {
            UpdateEngineering();
            Render();
        }
        engineering.Update();
        if (Time.frameCount == openedFrame) return;
        if (Ship.Campaign && Keyboard.current is Keyboard keys)
        {
            if (keys.eKey.wasPressedThisFrame || keys.qKey.wasPressedThisFrame)
            {
                if (engineering.IsOpen) engineering.SelectTab(keys.eKey.wasPressedThisFrame ? 1 : 0);
                return;
            }
        }
        input.Read();
    }

    void UpdateEngineering(bool bel = false)
    {
        if (CanUseEngineering) engineering.Open(Ship, merchant, bel);
        else engineering.Close();
    }

    void SelectTab(int next, bool bel = false)
    {
        if (next == tab || choosingQuantity || engineering.Confirming) return;
        tab = next;
        selected = firstRow = 0;
        notice = null;
        UpdateEngineering(bel);
        BuildOffers();
        Render();
    }

    void BuildOffers()
    {
        offers.Clear();
        if (tab == EngineeringTab) return;
        TradeKind kind = selling ? TradeKind.Sell : TradeKind.Buy;
        foreach (var product in merchant.Catalog.Products)
        {
            var item = product?.Item;
            int price = Ship.TradePrice(merchant, kind, item);
            if (price > 0) offers.Add(new Offer(kind, item, item, item.nombre, item.descripcion, price));
        }
        if (selling) return;
        AddService(TradeKind.Fuel, "Abastecer combustible", "Añade combustible directamente al tanque de la nave.");
        AddService(TradeKind.Repair, "Reparar integridad", "Restaura directamente la integridad estructural de la nave.");
    }

    void AddService(TradeKind kind, string title, string description)
    {
        var service = merchant.Catalog.GetService(kind);
        if (!(service?.Price > 0)) return;
        offers.Add(new Offer(kind, null, service.IconSource, title, description + " El último punto parcial cuesta una unidad.", service.Price));
        if (!Ship.Campaign) return;
        foreach (var item in Ship.Catalog.Resources)
        {
            float units = ShipSystems.ServiceUnits(kind, item);
            if (units <= 0) continue;
            string action = kind == TradeKind.Fuel ? "Repostar" : "Reparar";
            offers.Add(new Offer(kind, item, item, $"{action} · {item.nombre}",
                $"1 del baúl aporta hasta {units:0.#} puntos. El último material se consume entero.", 0));
        }
    }

    int Available(Offer offer) => Ship.TradeAvailability(merchant, offer.Kind, offer.Item);

    string Unavailable(Offer offer) => offer.Kind switch
    {
        TradeKind.Buy => "Producto agotado.",
        TradeKind.Sell => "No tienes este objeto en la mochila.",
        _ when !merchant.CanService(Ship) => "La nave debe estar aterrizada en esta ubicación.",
        _ when offer.Materials && Ship.Cargo.Count(offer.Item) == 0 => "Deposita el material en el baúl exterior.",
        TradeKind.Fuel => "El tanque está lleno.",
        _ => "La integridad está al máximo."
    };

    void Navigate(Vector2Int direction)
    {
        notice = null;
        if (choosingQuantity)
        {
            int available = Available(offers[selected]);
            int step = direction.x != 0 ? direction.x : -direction.y;
            quantity = (int)Math.Clamp((long)quantity + step, 1, Mathf.Max(1, available));
        }
        else if ((!Ship.Campaign || direction.x == 0) && engineering.Navigate(direction)) return;
        else if (direction.x != 0)
        {
            SelectTab(Mathf.Clamp(tab + direction.x, 0, merchant.HasEngineering ? EngineeringTab : 1));
            return;
        }
        else if (direction.y != 0 && offers.Count > 0)
        {
            selected = Mathf.Clamp(selected + direction.y, 0, offers.Count - 1);
            firstRow = Mathf.Clamp(firstRow, Mathf.Max(0, selected - VisibleRows + 1), selected);
        }
        Render();
    }

    void Confirm()
    {
        if (tab == EngineeringTab)
        {
            engineering.Purchase();
            return;
        }
        if (offers.Count == 0) return;
        var offer = offers[selected];
        notice = null;
        if (choosingQuantity)
        {
            if (Ship.TryTrade(crew, merchant, offer.Kind, offer.Item, quantity, out notice)) choosingQuantity = false;
        }
        else if (Available(offer) == 0) notice = Unavailable(offer);
        else
        {
            quantity = 1;
            choosingQuantity = true;
        }
        Render();
    }

    void Back()
    {
        if (engineering.Confirming) { engineering.CancelPurchase(); return; }
        if (!choosingQuantity) { crew.CloseTrade(); return; }
        choosingQuantity = false;
        notice = null;
        Render();
    }

    void Render()
    {
        sheet.Clear();
        var header = Row(sheet);
        header.style.height = 64;
        header.style.paddingLeft = header.style.paddingRight = 14;
        Plate(header, Metal, Edge, 9, trim: true);
        var title = new VisualElement();
        title.style.flexGrow = 1;
        header.Add(title);
        TextLine(title, "OVERBORNE  /  INTERCAMBIO LOCAL", 11, Cyan, true).style.letterSpacing = 1.4f;
        TextLine(title, merchant.Catalog.DisplayName, 23, Text, true);
        TextLine(header, $"{Ship.Credits:N0} CR", 24, Orange, true);

        var tabs = Row(sheet);
        tabs.style.marginTop = tabs.style.marginBottom = 8;
        Tab(tabs, "COMPRAR", 0);
        Tab(tabs, "VENDER", 1);
        if (merchant.HasEngineering) Tab(tabs, "INGENIERÍA", EngineeringTab);
        if (Ship.Campaign)
            TextLine(tabs, "A/D · Pestaña    Q/E · Nave/Bel    W/S · Elegir    R · Vista    Enter · Aceptar    Esc · Volver", 12, Text)
                .style.alignSelf = Align.Center;

        if (tab == EngineeringTab)
        {
            if (engineering.IsOpen) sheet.Add(engineering.Element);
            else TextLine(sheet, "Aterriza en el atraque de esta instalación.", 19, Orange, true);
        }
        else
        {
            var columns = Row(sheet);
            columns.style.alignItems = Align.Stretch;
            columns.style.flexGrow = 1;
            DrawList(columns);
            DrawDetails(columns);
        }
        if (choosingQuantity) DrawQuantity(offers[selected]);
    }

    void Tab(VisualElement parent, string caption, int index)
    {
        bool active = tab == index;
        var item = Row(parent);
        item.style.width = 129;
        item.style.height = 32;
        item.style.marginRight = 5;
        item.style.justifyContent = Justify.Center;
        Plate(item, active ? SelectedFill : Graphite, active ? Cyan : Metal, 4);
        TextLine(item, caption, 14, active ? Cyan : Muted, true);
        item.AddManipulator(new Clickable(() => SelectTab(index)));
    }

    void DrawList(VisualElement parent)
    {
        var list = new VisualElement();
        list.style.width = 554;
        list.style.paddingLeft = list.style.paddingRight = 8;
        list.style.paddingTop = 7;
        Plate(list, Graphite, Edge, 8);
        parent.Add(list);

        var headings = Row(list);
        headings.style.paddingLeft = headings.style.paddingRight = 8;
        headings.style.height = 23;
        TextLine(headings, selling ? "OBJETOS ACEPTADOS" : "OFERTA", 11, Cyan, true).style.flexGrow = 1;
        TextLine(headings, "CR / UD.", 11, Muted, true).style.width = 82;
        TextLine(headings, selling ? "MOCHILA" : "DISPONIBLE", 11, Muted, true).style.width = 84;
        if (offers.Count == 0) TextLine(list, "No hay ofertas en esta pestaña.", 15, Muted);
        int end = Mathf.Min(firstRow + VisibleRows, offers.Count);
        for (int i = firstRow; i < end; i++)
        {
            var offer = offers[i];
            bool active = i == selected;
            int available = Available(offer);
            var row = Row(list);
            row.style.height = 37;
            row.style.marginBottom = 3;
            row.style.paddingLeft = row.style.paddingRight = 8;
            Plate(row, active ? SelectedFill : Ink, active ? Cyan : Metal, 4);
            var icon = new VisualElement();
            icon.style.width = icon.style.height = 27;
            icon.style.flexShrink = 0;
            icon.style.marginRight = 8;
            row.Add(icon);
            if (offer.IconSource != null) Icon(icon, offer.IconSource, size: 27);
            TextLine(row, offer.Name, 15, active ? Cyan : Text, active).style.flexGrow = 1;
            TextLine(row, offer.Materials ? "Baúl" : $"{offer.Price:N0}", 14, Text).style.width = 82;
            TextLine(row, available == 0 && offer.Kind == TradeKind.Buy ? "Agotado" : $"{available:N0}", 14,
                available > 0 ? Text : Orange).style.width = 84;
        }
        if (offers.Count > VisibleRows) TextLine(list, $"{firstRow + 1}–{end} / {offers.Count}", 11, Muted);
    }

    void DrawDetails(VisualElement parent)
    {
        var details = new VisualElement();
        details.style.flexGrow = 1;
        details.style.flexBasis = 0;
        details.style.marginLeft = 8;
        details.style.paddingLeft = details.style.paddingRight = 13;
        details.style.paddingTop = 11;
        Plate(details, Graphite, Cyan, 8);
        parent.Add(details);
        if (offers.Count == 0) return;
        var offer = offers[selected];
        if (offer.IconSource != null) Icon(details, offer.IconSource, size: 60);
        TextLine(details, offer.Name, 20, Text, true);
        Rule(details);
        TextLine(details, offer.Description, 16, Text);
        if (offer.Kind == TradeKind.Fuel)
            TextLine(details, $"Tanque · {Ship.Flight.CombustibleActual:0.##}/{Ship.Stats.MaxFuel:0.##}", 14, Cyan);
        if (offer.Kind == TradeKind.Repair)
            TextLine(details, $"Casco · {Ship.Integrity:0.##}/{Ship.Stats.MaxIntegrity:0.##}", 14, Cyan);
        if (!choosingQuantity && (notice != null || Available(offer) == 0))
            TextLine(details, notice ?? Unavailable(offer), 15, Orange).style.marginTop = 12;
    }

    void DrawQuantity(Offer offer)
    {
        var shade = new VisualElement();
        shade.style.position = Position.Absolute;
        shade.style.left = shade.style.right = shade.style.top = shade.style.bottom = 0;
        shade.style.backgroundColor = new Color(.014f, .028f, .05f, .72f);
        shade.style.justifyContent = Justify.Center;
        shade.style.alignItems = Align.Center;
        sheet.Add(shade);
        var popup = new VisualElement { name = "cantidad-comercio" };
        popup.style.width = 388;
        popup.style.paddingLeft = popup.style.paddingRight = 15;
        popup.style.paddingTop = popup.style.paddingBottom = 13;
        Plate(popup, Ink, Cyan, 10, 2, true);
        shade.Add(popup);
        TextLine(popup, offer.Materials ? "SERVICIO  /  MATERIALES DEL BAÚL" :
            $"{(selling ? "VENDER" : "COMPRAR")}  /  {offer.Price:N0} CR POR UNIDAD", 11, Cyan, true);
        TextLine(popup, offer.Name, 21, Text, true);
        Rule(popup);
        var counter = Row(popup);
        TextLine(counter, $"Cantidad   ‹  {quantity:N0}  ›", 19, Cyan, true).style.flexGrow = 1;
        TextLine(counter, offer.Materials ? $"−{quantity} ud." : $"{(long)offer.Price * quantity:N0} CR", 23, Orange, true);
        if (notice != null) TextLine(popup, notice, 15, Orange).style.marginTop = 8;
        Rule(popup);
        TextLine(popup, "WASD / ↑↓←→ · Cantidad", 14, Muted);
        TextLine(popup, "Enter · Confirmar     Esc · Cancelar", 14, Text);
    }

    public void Dispose()
    {
        Close();
        input.Dispose();
        overlay.RemoveFromHierarchy();
    }
}
