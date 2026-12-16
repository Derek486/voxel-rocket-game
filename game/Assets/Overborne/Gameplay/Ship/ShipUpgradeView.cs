using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;
using static GameplayPanels;
using static GroundInventoryView;

internal sealed class ShipUpgradeView
{
    const int Weapon = 0, Survival = 1, Expedition = 2;
    static readonly string[] BelCategories = { "Armamento", "Supervivencia", "Expedición" };
    static readonly Color PanelFill = new(.045f, .071f, .095f, .95f);
    static readonly Color FocusFill = new(.055f, .16f, .185f, .98f);
    static readonly Color UpgradeFill = new(.20f, .113f, .062f);
    static readonly Color Increase = new(.42f, .92f, .64f);
    static readonly CultureInfo Spanish = CultureInfo.GetCultureInfo("es-ES");
    static readonly string[][] Glyphs =
    {
        new[] { "..........", "........#.", ".########.", ".#.....###", ".#######..", "...##.#...", "..####....", "..##......", ".###......", ".........."},
        new[] { "..........", ".##....##.", "####..####", "##########", "##########", ".########.", "..######..", "...####...", "....##....", ".........."},
        new[] { "...####...", "..##..##..", "..######..", ".########.", ".##....##.", "##########", "##.####.##", "##.####.##", ".########.", ".........."},
        new[] { "....##....", "...####...", "...####...", "..######..", "..######..", ".###..###.", "####..####", "##......##", "....##....", ".........."},
        new[] { "...####...", "..######..", "..#.##.#..", "..######..", "...####...", "....##....", "..######..", ".##.##.##.", ".#.####.#.", ".........."}
    };

    readonly CrewSession crew;
    readonly int[] selected = new int[2];
    ShipSystems ship;
    Merchant merchant;
    EngineeringPreview preview;
    int tab, quotedLevel;
    bool showingNext, invalidated;
    string result;

    bool Bel => tab == 1;
    int CategoryIndex => selected[tab];
    string[] Categories => Bel ? BelCategories : ShipUpgradeCatalog.CategoryNames;
    ShipUpgradeCategory ShipCategory => ShipUpgradeCatalog.Categories[CategoryIndex];
    CombatBalance Balance => crew.Weapon.Balance;
    ShipUpgradeDefinition NextModule => ship.Catalog.Find(ShipCategory, ship.Levels[ShipCategory] + 1);
    WeaponUpgradeDefinition NextWeapon => Balance.Weapon(crew.Weapon.Tier + 1);
    SurvivalUpgradeDefinition NextSurvival => Balance.Survival(crew.Actor.SurvivalTier + 1);
    BackpackCatalog.Upgrade NextBag => crew.Inventory.Catalog.Get(crew.Inventory.Tier + 1);
    int Level => LevelAt(CategoryIndex);
    internal VisualElement Element { get; } = new() { name = "ingenieria" };
    internal bool IsOpen => ship != null;
    internal bool Confirming => quotedLevel != 0;
    ShipUpgradeCost[] NextCosts => !Bel ? NextModule?.Costs : CategoryIndex switch
    {
        Weapon => NextWeapon?.Costs,
        Survival => NextSurvival?.Costs,
        _ => NextBag?.Costs
    };

    internal ShipUpgradeView(CrewSession crew)
    {
        this.crew = crew;
        Element.style.flexGrow = 1;
        Element.style.flexBasis = 0;
    }

    internal void Open(ShipSystems systems, Merchant station, bool bel)
    {
        ship = systems;
        merchant = station;
        tab = bel ? 1 : 0;
        selected[0] = selected[1] = 0;
        showingNext = true;
        ship.Changed += Invalidate;
        crew.Inventory.Changed += Invalidate;
        preview = new EngineeringPreview(ship.Catalog);
        Render();
    }

    internal void Update()
    {
        preview?.Rotate(Time.unscaledDeltaTime);
        if (invalidated)
        {
            if (Confirming && quotedLevel != Level + 1) quotedLevel = 0;
            Render();
        }
    }

    void Invalidate() => invalidated = true;

    int LevelAt(int index) => !Bel ? ship.Levels[ShipUpgradeCatalog.Categories[index]] : index switch
    {
        Weapon => crew.Weapon.Tier,
        Survival => crew.Actor.SurvivalTier,
        _ => crew.Inventory.Tier
    };

    int LimitAt(int index)
    {
        if (!Bel) return ShipUpgradeCatalog.MaxTier;
        return index switch
        {
            Weapon => CombatBalance.MaxWeaponTier,
            Survival => Balance.SurvivalTiers?.Length ?? 1,
            _ => crew.Inventory.Catalog.Tiers.Length
        };
    }

    internal bool Navigate(Vector2Int direction)
    {
        if (!IsOpen) return false;
        if (Confirming) return true;
        if (direction.x != 0)
        {
            int next = tab + direction.x;
            if (next < 0 || next > 1) return false;
            SelectTab(next);
        }
        else SelectCategory(Mathf.Clamp(CategoryIndex + direction.y, 0, Categories.Length - 1));
        return true;
    }

    internal void SelectTab(int index)
    {
        if (tab == index || Confirming) return;
        tab = index;
        ResetPreview();
    }

    void SelectCategory(int index)
    {
        if (CategoryIndex == index || Confirming) return;
        selected[tab] = index;
        ResetPreview();
    }

    void ResetPreview()
    {
        result = null;
        showingNext = true;
        Render();
    }

    bool CanPreview => IsOpen && NextCosts != null && (!Bel || CategoryIndex != Survival);

    internal void TogglePreview()
    {
        if (Confirming || !CanPreview) return;
        showingNext = !showingNext;
        Render();
    }

    string Rejection() => !Bel ? ship.ValidateUpgrade(NextModule, crew, merchant) : CategoryIndex switch
    {
        Weapon => ship.ValidateWeaponUpgrade(crew, merchant),
        Survival => ship.ValidateSurvivalUpgrade(crew, merchant),
        _ => ship.ValidateBackpackUpgrade(crew, merchant)
    };

    internal void Purchase()
    {
        if (ship == null || NextCosts == null) return;
        result = Rejection();
        if (result != null) quotedLevel = 0;
        else if (!Confirming)
        {
            quotedLevel = Level + 1;
            showingNext = true;
        }
        else
        {
            bool validQuote = quotedLevel == Level + 1;
            quotedLevel = 0;
            if (!validQuote) result = "El nivel instalado cambió.";
            else if (Install()) showingNext = false;
        }
        Render();
    }

    bool Install()
    {
        return !Bel ? ship.TryUpgrade(NextModule, crew, merchant, out result) : CategoryIndex switch
        {
            Weapon => ship.TryUpgradeWeapon(crew, merchant, out result),
            Survival => ship.TryUpgradeSurvival(crew, merchant, out result),
            _ => ship.TryUpgradeBackpack(crew, merchant, out result)
        };
    }

    internal void CancelPurchase()
    {
        quotedLevel = 0;
        result = null;
        showingNext = false;
        Render();
    }

    void Render()
    {
        invalidated = false;
        Element.Clear();
        var tabs = Row(Element);
        tabs.style.marginBottom = 8;
        DrawTab(tabs, "NAVE", 0);
        DrawTab(tabs, "BEL", 1);
        var columns = Row(Element);
        columns.style.flexGrow = 1;
        columns.style.flexBasis = 0;
        columns.style.alignItems = Align.Stretch;
        DrawCategories(columns);
        DrawPreview(columns);
        var costs = NextCosts;
        string rejection = costs != null ? Rejection() : null;
        DrawDetails(columns, costs, rejection);
    }

    void DrawTab(VisualElement parent, string title, int index)
    {
        bool active = tab == index;
        var item = Row(parent);
        item.style.width = 129;
        item.style.height = 33;
        item.style.marginRight = 7;
        item.style.justifyContent = Justify.Center;
        Plate(item, active ? FocusFill : PanelFill, active ? Cyan : Edge, 5);
        DrawGlyph(item, index + 3, 20, active ? Cyan : Muted);
        TextLine(item, title, 15, active ? Cyan : Text, true).style.marginLeft = 8;
        item.AddManipulator(new Clickable(() => SelectTab(index)));
    }

    void DrawCategories(VisualElement parent)
    {
        var list = new VisualElement();
        list.style.width = 207;
        list.style.flexShrink = 0;
        parent.Add(list);
        TextLine(list, Bel ? "MEJORAS DE BEL" : "SISTEMAS DE NAVE", 17, Text, true).style.marginBottom = 8;
        for (int i = 0; i < Categories.Length; i++)
        {
            bool active = i == CategoryIndex;
            var card = Row(list);
            card.style.height = 62;
            card.style.marginBottom = 7;
            card.style.paddingLeft = 8;
            Plate(card, active ? FocusFill : PanelFill, active ? Cyan : Edge, 8, active ? 2 : 1);
            int index = i;
            card.AddManipulator(new Clickable(() => SelectCategory(index)));
            var tile = Row(card);
            tile.style.width = tile.style.height = 36;
            tile.style.justifyContent = Justify.Center;
            Plate(tile, Ink, active ? new Color(.25f, .51f, .55f) : Metal, 6);
            DrawCategoryIcon(tile, i, 25, active ? Cyan : Muted);
            var caption = new VisualElement();
            caption.style.marginLeft = 8;
            card.Add(caption);
            TextLine(caption, Categories[i].ToUpperInvariant(), 15, active ? Cyan : Text, true);
            var progress = Row(caption);
            progress.style.marginTop = 5;
            int level = LevelAt(i), max = LimitAt(i);
            TextLine(progress, $"NV. {level}/{max}", 12, Muted).style.marginRight = 9;
            for (int step = 1; step <= max; step++)
            {
                var segment = new VisualElement();
                segment.style.width = 10;
                segment.style.height = 8;
                segment.style.marginRight = 4;
                Plate(segment, step <= level ? (active ? Cyan : new Color(.30f, .66f, .70f)) : Metal, Metal, 1);
                progress.Add(segment);
            }
        }
    }

    void DrawPreview(VisualElement parent)
    {
        bool projected = showingNext && CanPreview;
        if (Bel)
            preview.ShowBel(crew, crew.Weapon.Tier + (projected && CategoryIndex == Weapon ? 1 : 0),
                crew.Inventory.Tier + (projected && CategoryIndex == Expedition ? 1 : 0), CategoryIndex == Expedition);
        else preview.ShowShip(projected ? ship.Levels.With(ShipCategory, NextModule.Tier) : ship.Levels);
        var center = new VisualElement();
        center.style.flexGrow = 1;
        center.style.flexBasis = 0;
        center.style.minWidth = 0;
        center.style.marginLeft = center.style.marginRight = 10;
        center.style.justifyContent = Justify.Center;
        parent.Add(center);
        var image = new Image { name = "vista-3d", image = preview.Texture, scaleMode = ScaleMode.ScaleToFit };
        image.style.flexGrow = 1;
        image.style.flexBasis = 0;
        center.Add(image);
        var mark = TextLine(center, projected ? $"VISTA PREVIA   /   NIVEL {Level + 1}" : "CONFIGURACIÓN INSTALADA",
            13, projected ? Cyan : Muted, true);
        mark.style.height = 29;
        mark.style.letterSpacing = 1.5f;
        mark.style.unityTextAlign = TextAnchor.MiddleCenter;
    }

    void DrawDetails(VisualElement parent, ShipUpgradeCost[] costs, string rejection)
    {
        var details = new VisualElement();
        details.style.width = 405;
        details.style.flexShrink = 0;
        details.style.paddingLeft = details.style.paddingRight = 15;
        details.style.paddingTop = details.style.paddingBottom = 10;
        Plate(details, PanelFill, Edge, 10);
        parent.Add(details);
        TextLine(details, Categories[CategoryIndex].ToUpperInvariant(), 23, Text, true);
        TextLine(details, $"NIVEL {Level} / {LimitAt(CategoryIndex)}", 14, Cyan, true);
        Rule(details);
        var heading = Row(details);
        TextLine(heading, "ESTADÍSTICAS", 11, Muted, true).style.flexGrow = 1;
        Value(heading, "ACTUAL", Muted, 11);
        if (costs != null) Value(heading, $"NIVEL {Level + 1}", Muted, 11);
        DrawStats(details);
        var spacer = new VisualElement();
        spacer.style.flexGrow = 1;
        details.Add(spacer);
        if (costs != null)
        {
            DrawCosts(details, costs);
            var action = Row(details);
            if (Confirming) action.name = "confirmar-mejora";
            bool allowed = rejection == null;
            action.style.height = 32;
            action.style.marginTop = 6;
            action.style.justifyContent = Justify.Center;
            Plate(action, allowed ? UpgradeFill : Ink, allowed ? Orange : Metal, 6, allowed ? 2 : 1);
            string key = ship.Campaign ? "Enter" : "E";
            string caption = Confirming ? $"[{key}] CONFIRMAR NIVEL {quotedLevel}" : $"[{key}] MEJORAR A NIVEL {Level + 1}";
            TextLine(action, caption, 16, allowed ? Orange : Muted, true);
            action.AddManipulator(new Clickable(Purchase));
            if (Confirming) TextLine(details, "Esc · Cancelar", 13, Muted).style.marginTop = 4;
        }
        string notice = rejection ?? result ?? (costs == null ? "NIVEL MÁXIMO" : null);
        if (notice != null)
            TextLine(details, notice, 13, rejection != null ? Orange : Cyan).style.marginTop = 6;
    }

    void DrawStats(VisualElement parent)
    {
        if (!Bel)
        {
            var next = NextModule;
            var projection = next != null ? ship.Catalog.Calculate(ship.Levels.With(ShipCategory, next.Tier)) : ship.Stats;
            using var future = projection.Readout(ShipCategory).GetEnumerator();
            foreach (var (name, value, unit) in ship.Stats.Readout(ShipCategory))
            {
                future.MoveNext();
                string title = name == "Giro máximo" ? "Maniobrabilidad" : name;
                bool lowerIsBetter = name is "Tiempo de autoalineación" or "Demora";
                Stat(parent, title, value, next == null ? null : future.Current.value, unit, lowerIsBetter);
            }
        }
        else if (CategoryIndex == Weapon)
        {
            var current = crew.Weapon.Stats;
            var next = NextWeapon?.Stats;
            Stat(parent, "Daño", current.Damage, next?.Damage);
            Stat(parent, "Intervalo de disparo", current.ShotInterval, next?.ShotInterval, "s", lowerIsBetter: true);
            Stat(parent, "Velocidad del proyectil", current.ProjectileSpeed, next?.ProjectileSpeed, "m/s");
        }
        else if (CategoryIndex == Survival)
        {
            var actor = crew.Actor;
            var definition = NextSurvival;
            var next = definition != null ? actor.SurvivalStats(definition) : default;
            Stat(parent, "Vida máxima", actor.MaxHealth, definition != null ? next.health : null);
            Stat(parent, "Resistencia", actor.DamageReduction * 100, definition != null ? next.resistance * 100 : null, "%");
            Stat(parent, "Eficiencia de curación", actor.HealingEfficiency * 100, definition != null ? next.healing * 100 : null, "%");
        }
        else
        {
            var bag = crew.Inventory.Layout;
            var next = NextBag;
            Stat(parent, "Capacidad de mochila", bag.Columns * bag.Rows, next != null ? next.Columns * next.Rows : null, "casillas");
        }
    }

    static void Stat(VisualElement parent, string name, float current, float? next, string unit = "", bool lowerIsBetter = false)
    {
        var row = Row(parent);
        row.style.minHeight = 23;
        row.style.marginTop = 2;
        row.style.paddingLeft = 8;
        Plate(row, Ink, Metal, 4);
        TextLine(row, name, 14, Text).style.flexGrow = 1;
        string suffix = unit.Length > 0 ? " " + unit : "";
        Value(row, current.ToString("0.##", Spanish) + suffix, Text);
        if (next is not float value) return;
        bool improved = !Mathf.Approximately(value, current) && (lowerIsBetter ? value < current : value > current);
        Value(row, $"›  {value.ToString("0.##", Spanish)}{suffix}", improved ? Increase : Muted);
    }

    static void Value(VisualElement parent, string text, Color color, int size = 14)
    {
        var value = TextLine(parent, text, size, color, true);
        value.style.width = 89;
        value.style.flexShrink = 0;
        value.style.marginRight = 8;
        value.style.unityTextAlign = TextAnchor.MiddleRight;
    }

    void DrawCosts(VisualElement parent, ShipUpgradeCost[] costs)
    {
        var header = Row(parent);
        TextLine(header, ship.Campaign ? "MATERIALES DEL BAÚL" : "MATERIALES DE LA MOCHILA", 12, Cyan, true).style.flexGrow = 1;
        TextLine(header, "DISP. / REQ.", 11, Muted, true);
        foreach (var cost in costs)
        {
            if (cost.Resource == null) continue;
            int available = ship.Campaign ? ship.Cargo.Count(cost.Resource) : crew.Inventory.Count(cost.Resource);
            var row = Row(parent);
            row.style.height = 21;
            row.style.borderBottomWidth = 1;
            row.style.borderBottomColor = Metal;
            Icon(row, cost.Resource, size: 18);
            var title = TextLine(row, cost.Resource.nombre, 14, Text);
            title.style.flexGrow = 1;
            title.style.marginLeft = 7;
            TextLine(row, $"{available:N0} / {cost.Amount:N0}", 15, available >= cost.Amount ? Text : Orange, true);
        }
    }

    void DrawCategoryIcon(VisualElement parent, int index, int size, Color tint)
    {
        if (!Bel && ship.Catalog.Icons?.Length > index && ship.Catalog.Icons[index] != null)
        {
            var image = new Image { image = ship.Catalog.Icons[index], tintColor = tint };
            image.style.width = image.style.height = size;
            parent.Add(image);
        }
        else DrawGlyph(parent, Bel ? index : 3, size, tint);
    }

    static void DrawGlyph(VisualElement parent, int index, int size, Color tint)
    {
        var glyph = new VisualElement { pickingMode = PickingMode.Ignore };
        glyph.style.width = glyph.style.height = size;
        glyph.style.flexShrink = 0;
        glyph.generateVisualContent += context =>
        {
            var pixels = Glyphs[index];
            var painter = context.painter2D;
            float unit = Mathf.Floor(glyph.layout.width / pixels.Length);
            float offset = (glyph.layout.width - unit * pixels.Length) * .5f;
            painter.fillColor = tint;
            for (int y = 0; y < pixels.Length; y++)
            for (int x = 0; x < pixels[y].Length; x++)
            {
                if (pixels[y][x] != '#') continue;
                Vector2 point = new(offset + x * unit, offset + y * unit);
                painter.BeginPath();
                painter.MoveTo(point);
                painter.LineTo(point + Vector2.right * unit);
                painter.LineTo(point + Vector2.one * unit);
                painter.LineTo(point + Vector2.up * unit);
                painter.ClosePath();
                painter.Fill();
            }
        };
        parent.Add(glyph);
    }

    internal void Close()
    {
        if (ship != null)
        {
            ship.Changed -= Invalidate;
            crew.Inventory.Changed -= Invalidate;
        }
        ship = null;
        merchant = null;
        quotedLevel = 0;
        invalidated = false;
        result = null;
        Element.RemoveFromHierarchy();
        Element.Clear();
        preview?.Dispose();
        preview = null;
    }
}
