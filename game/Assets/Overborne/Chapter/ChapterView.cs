using System;
using UnityEngine;
using UnityEngine.UIElements;

internal sealed class ChapterView : IDisposable
{
    static readonly Color Ink = new(.9f, .95f, 1), Dim = new(.43f, .58f, .68f),
        Panel = new(.036f, .075f, .125f, .97f), Cyan = GameplayPanels.Accent;
    static readonly string[] Logo =
    {
        "11110 10001 11111 11110 11110 11111 11110 10001 11111",
        "10001 10001 10000 10001 10001 10001 10001 11001 10000",
        "10001 10001 11110 11110 11110 10001 11110 10101 11110",
        "10001 01010 10000 10100 10001 10001 10100 10011 10000",
        "01111 00100 11111 10011 11110 11111 10011 10001 11111"
    };
    readonly VisualElement overlay;
    VisualElement status, equipment;
    Label locationLabel, hintLabel, messageLabel, safetyLabel;
    Label meters, interaction, notice;
    ChapterSession.Screen lastCut;
    int lastCaption = -1;

    internal ChapterView(GameplayPanels panels)
    {
        overlay = new VisualElement { name = "Chapter I", pickingMode = PickingMode.Ignore };
        overlay.style.position = Position.Absolute;
        overlay.style.top = overlay.style.right = overlay.style.bottom = overlay.style.left = 0;
        panels.AddOverlay(overlay);
    }

    internal void Clear()
    {
        overlay.Clear();
        overlay.style.backgroundColor = Color.clear;
        status = equipment = null;
        lastCaption = -1;
    }

    internal void Hud(CrewSession crew, ShipSystems ship, bool visible, string location, string text, string message, bool safety)
    {
        if (status == null)
        {
            status = HudBlock();
            status.style.top = 20;
            equipment = HudBlock();
            equipment.style.bottom = 20;
            locationLabel = Label(status, "", 14, Cyan, true);
            hintLabel = Label(status, "", 15, Ink);
            messageLabel = Label(status, "", 16, Ink);
            safetyLabel = Label(status, "H · Solicitar remolque de emergencia", 14, new Color(1, .73f, .36f));
            meters = Label(equipment, "", 14, Ink, true);
            interaction = Label(equipment, "", 15, Cyan);
            notice = Label(equipment, "", 14, Ink);
        }
        GameplayPanels.Display(status, visible);
        GameplayPanels.Display(equipment, visible);
        if (!visible) return;
        locationLabel.text = location.ToUpperInvariant();
        hintLabel.text = text;
        messageLabel.text = message ?? "";
        GameplayPanels.Display(messageLabel, message != null);
        GameplayPanels.Display(safetyLabel, safety);
        var weapon = crew.Weapon;
        string load = weapon.Reloading ? $"Recarga {weapon.ReloadRemaining:0.0} s" : $"{weapon.Charges}/{weapon.Stats.MagazineCapacity}";
        var details = crew.Mode switch
        {
            CrewSession.TravelMode.Pilot => $"OUTCAST   {ship.Flight.Fuel01:P0} combustible  /  {ship.Integrity01:P0} casco",
            CrewSession.TravelMode.Cabin => "CAMAROTE",
            _ => $"PISTOLA T{weapon.Tier}   {load}"
        };
        meters.text = $"VIDA  {crew.Actor.Health}/{crew.Actor.MaxHealth}     ·     {details}";
        string prompt = !crew.Actor.Alive ? "R · Reaparecer" : crew.InteractionPrompt is string action ? $"[E] {action}" : null;
        interaction.text = prompt ?? "";
        notice.text = crew.Notice ?? "";
        GameplayPanels.Display(interaction, prompt != null);
        GameplayPanels.Display(notice, crew.Notice != null);
    }

    VisualElement HudBlock()
    {
        var panel = Block(overlay);
        var s = panel.style;
        s.position = Position.Absolute;
        s.left = 24;
        s.maxWidth = Length.Percent(75);
        s.backgroundColor = new Color(.026f, .06f, .11f, .84f);
        s.paddingTop = s.paddingBottom = 8;
        s.paddingLeft = s.paddingRight = 12;
        s.borderLeftWidth = 2;
        s.borderLeftColor = Cyan;
        return panel;
    }

    internal void Menu(string title, string subtitle, int choice, string error, bool firstDisabled, params string[] options)
    {
        Clear();
        bool titleScreen = title == "OVERBORNE";
        overlay.style.backgroundColor = titleScreen ? new Color(.015f, .034f, .073f, .10f) : new Color(.012f, .025f, .05f, .55f);
        var frame = Block(overlay);
        frame.style.position = Position.Absolute;
        frame.style.left = Length.Percent(7);
        frame.style.top = Length.Percent(19);
        frame.style.width = 452;
        frame.style.maxWidth = Length.Percent(84);
        if (titleScreen)
        {
            Label(frame, "O U T C A S T       /       R E G I S T R O   D E   V U E L O", 12, Cyan, true);
            var logo = Block(frame);
            logo.style.height = 62;
            logo.style.marginTop = 5;
            logo.generateVisualContent += PaintLogo;
        }
        else Label(frame, title, 36, Ink, true);
        var sub = Label(frame, subtitle, 15, Ink, true);
        sub.style.marginBottom = 18;
        AddOptions(frame, choice, firstDisabled ? 0 : -1, options);
        if (!string.IsNullOrEmpty(error)) Label(frame, error, 14, new Color(1, .64f, .42f));
        Footer("W / S   NAVEGAR       E / ENTER   CONFIRMAR       ESC   VOLVER");
    }

    internal void Popup(string title, string detail, int choice, string error, bool disabled)
    {
        Clear();
        overlay.style.backgroundColor = new Color(.02f, .037f, .07f, .63f);
        overlay.style.alignItems = Align.Center;
        overlay.style.justifyContent = Justify.Center;
        var panel = Block(overlay);
        panel.style.width = 390;
        panel.style.maxWidth = Length.Percent(90);
        panel.style.paddingLeft = panel.style.paddingRight = 18;
        panel.style.paddingTop = panel.style.paddingBottom = 14;
        panel.style.backgroundColor = Panel;
        panel.style.borderTopColor = Cyan;
        panel.style.borderTopWidth = 2;
        Label(panel, title, 22, Ink, true);
        var description = Label(panel, detail, 15, Ink);
        description.style.marginBottom = 12;
        AddOptions(panel, choice, disabled ? 1 : -1, "Volver", "Confirmar");
        if (error != null) Label(panel, error, 14, new Color(1, .64f, .42f));
    }

    void AddOptions(VisualElement parent, int selected, int disabled, params string[] options)
    {
        for (int i = 0; i < options.Length; i++)
        {
            bool active = i == selected;
            var line = Label(parent, (active ? "▸   " : "     ") + options[i], 18, i == disabled ? Dim : active ? Cyan : Ink, active);
            line.style.backgroundColor = active ? new Color(.075f, .19f, .28f, .92f) : new Color(.028f, .063f, .12f, .68f);
            line.style.marginBottom = 3;
            line.style.paddingLeft = 12;
            line.style.paddingTop = line.style.paddingBottom = 7;
            line.style.borderLeftColor = active ? Cyan : Color.clear;
            line.style.borderLeftWidth = 3;
            line.style.maxWidth = 330;
        }
    }

    internal void Chart(ChapterSession chapter, ChapterLocation selected)
    {
        Clear();
        overlay.style.backgroundColor = new Color(.02f, .043f, .088f);
        overlay.style.alignItems = Align.Stretch;
        overlay.style.justifyContent = Justify.FlexStart;
        var sky = Block(overlay);
        sky.style.flexGrow = 1;
        sky.generateVisualContent += context => PaintChart(context, chapter, selected);
        foreach (var node in chapter.Locations)
        {
            bool here = node == chapter.Current, active = node == selected, visited = chapter.Visited(node);
            bool reachable = chapter.HasRoute(node);
            var marker = Block(sky);
            marker.style.position = Position.Absolute;
            marker.style.left = Length.Percent(node.chartPosition.x * 100);
            marker.style.top = Length.Percent(node.chartPosition.y * 100);
            marker.style.translate = new Translate(Length.Percent(-50), -22, 0);
            marker.style.alignItems = Align.Center;
            marker.style.width = 154;

            var body = Block(marker);
            body.style.width = 48;
            body.style.height = 44;
            body.style.backgroundImage = node.chartBody;
            var name = Label(marker, node.title, 14, here ? Color.white : active || reachable ? Cyan : visited ? Ink : Dim, here || active);
            name.style.backgroundColor = new Color(.025f, .048f, .094f, .94f);
            name.style.paddingLeft = name.style.paddingRight = 6;
            name.style.borderBottomWidth = active || here ? 2 : 0;
            name.style.borderBottomColor = active ? Cyan : Color.white;
            var tag = Label(marker, here ? "ACTUAL" : visited ? "VISITADA" : "", 10, here ? Color.white : Dim, true);
            tag.style.height = 18;
            tag.style.backgroundColor = here || visited ? Panel : Color.clear;
        }
        var heading = Label(overlay, "C A R T A   E S T E L A R", 18, Ink, true);
        heading.style.position = Position.Absolute;
        heading.style.top = 22;
        heading.style.left = 24;
        Footer("WASD / FLECHAS   SELECCIONAR       E / ENTER   CONFIRMAR       ESC   VOLVER");
    }

    static void PaintChart(MeshGenerationContext context, ChapterSession chapter, ChapterLocation selected)
    {
        var size = context.visualElement.contentRect.size;
        var painter = context.painter2D;
        var random = new System.Random(15041);
        for (int i = 0; i < 155; i++)
        {
            var center = new Vector2((float)random.NextDouble() * size.x, (float)random.NextDouble() * size.y);
            float width = i % 13 == 0 ? 2 : 1;
            Quad(painter, center, new Vector2(width, width), i % 13 == 0 ? new Color(.26f, .49f, .61f) : new Color(.16f, .24f, .37f));
        }
        for (int i = 0; i < 31; i++)
        {
            var p = new Vector2(size.x * (.065f + i * .026f), size.y * (.73f - i * .018f + (float)random.NextDouble() * .13f));
            Quad(painter, p, new Vector2(34 + i % 4 * 9, 18 + i % 3 * 6), new Color(.24f, .28f, .55f, .095f));
        }
        foreach (var route in chapter.Routes)
        {
            ChapterLocation other = route.From == chapter.Current ? route.To : route.To == chapter.Current ? route.From : null;
            bool available = other != null && chapter.CanPlot(other);
            painter.strokeColor = available ? new Color(.29f, .76f, .86f, .9f) : new Color(.23f, .31f, .4f, .66f);
            painter.lineWidth = available && selected == other ? 2.3f : 1.2f;
            var a = Vector2.Scale(route.From.chartPosition, size);
            var b = Vector2.Scale(route.To.chartPosition, size);
            int pieces = Mathf.Max(1, Mathf.RoundToInt(Vector2.Distance(a, b) / 12));
            painter.BeginPath();
            for (int i = 0; i < pieces; i++)
            {
                painter.MoveTo(Vector2.Lerp(a, b, i / (float)pieces));
                painter.LineTo(Vector2.Lerp(a, b, (i + .61f) / pieces));
            }
            painter.Stroke();
        }
    }

    static void PaintLogo(MeshGenerationContext context)
    {
        float unit = Mathf.Min(7.8f, context.visualElement.contentRect.width / Logo[0].Length);
        var painter = context.painter2D;
        for (int row = 0; row < Logo.Length; row++)
            for (int col = 0; col < Logo[row].Length; col++)
                if (Logo[row][col] == '1')
                {
                    var cell = new Vector2(col * unit, row * unit + 9);
                    Quad(painter, cell + new Vector2(1, 3), Vector2.one * unit, new Color(.08f, .33f, .44f));
                    Quad(painter, cell, Vector2.one * unit, row > 2 ? new Color(.52f, .82f, .9f) : Ink);
                }
    }

    static void Quad(Painter2D painter, Vector2 p, Vector2 extent, Color color)
    {
        painter.fillColor = color;
        painter.BeginPath();
        painter.MoveTo(p);
        painter.LineTo(p + Vector2.right * extent.x);
        painter.LineTo(p + extent);
        painter.LineTo(p + Vector2.up * extent.y);
        painter.ClosePath();
        painter.Fill();
    }

    internal void Cinematic(ChapterSession.Screen cut, float t)
    {
        bool intro = cut == ChapterSession.Screen.Intro;
        int caption = intro ? t < 5.5f ? 0 : t < 10.5f ? 1 : 2 : t < 4.5f ? 0 : 1;
        if (cut == lastCut && caption == lastCaption) return;
        Clear();
        lastCut = cut;
        lastCaption = caption;
        var top = Block(overlay);
        top.style.position = Position.Absolute;
        top.style.top = top.style.left = top.style.right = 0;
        top.style.height = Length.Percent(8);
        top.style.backgroundColor = new Color(.01f, .02f, .04f);
        var bottom = Block(overlay);
        bottom.style.position = Position.Absolute;
        bottom.style.bottom = bottom.style.left = bottom.style.right = 0;
        bottom.style.height = Length.Percent(17);
        bottom.style.backgroundColor = new Color(.01f, .02f, .04f);
        bottom.style.paddingTop = 10;
        bottom.style.paddingLeft = Length.Percent(6);
        Label(bottom, intro ? "T I E R R A    /    Ú L T I M A   V E N T A N A   D E   S A L I D A" :
            "O U T C A S T    /    U M B R A L   A B I E R T O", 13, Cyan, true);
        string line = intro ? caption switch
        {
            0 => "CONTROL TERRESTRE · Carguero Outcast, apague motores. Éste es el último aviso.",
            1 => "PILOTO · El casco no aguantará otra pasada. Dame un segundo más, Outcast.",
            _ => "PILOTO · Ya no hay una Tierra a la que pueda volver. Busquemos dónde aterrizar."
        } : caption == 0 ? "PILOTO · No era una advertencia. Era una ruta de evacuación."
            : "SEÑAL DESCONOCIDA · Outcast… te esperábamos al otro lado.";
        Label(bottom, line, 17, Ink);
        Footer("E / ENTER / ESC   OMITIR");
    }

    void Footer(string text)
    {
        var label = Label(overlay, text, 12, Ink);
        label.style.position = Position.Absolute;
        label.style.left = Length.Percent(6);
        label.style.bottom = 13;
    }

    static VisualElement Block(VisualElement parent)
    {
        var element = new VisualElement { pickingMode = PickingMode.Ignore };
        parent.Add(element);
        return element;
    }

    static Label Label(VisualElement parent, string text, int size, Color color, bool bold = false)
    {
        var label = GameplayPanels.Label(parent, text);
        label.pickingMode = PickingMode.Ignore;
        label.style.fontSize = size;
        label.style.color = color;
        label.style.unityFontStyleAndWeight = bold ? FontStyle.Bold : FontStyle.Normal;
        return label;
    }

    public void Dispose() => overlay.RemoveFromHierarchy();
}
