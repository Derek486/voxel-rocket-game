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
        lastCaption = -1;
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
            if (!chapter.Visible(node)) continue;
            bool here = node == chapter.Current, active = node == selected, visited = chapter.Visited(node);
            bool reachable = chapter.HasRoute(node);
            var marker = Block(sky);
            marker.style.position = Position.Absolute;
            marker.style.left = Length.Percent(node.chartPosition.x * 100);
            marker.style.top = Length.Percent(node.chartPosition.y * 100);
            marker.style.translate = new Translate(Length.Percent(-50), -10, 0);
            marker.style.alignItems = Align.Center;
            marker.style.width = 154;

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
        var briefing = Label(overlay, $"{selected.title}   /   {chapter.ChartBriefing(selected)}", 15, Ink);
        briefing.style.position = Position.Absolute;
        briefing.style.left = Length.Percent(6);
        briefing.style.bottom = 39;
        briefing.style.maxWidth = Length.Percent(88);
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
            if (!chapter.Visible(route.From) || !chapter.Visible(route.To)) continue;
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
        int caption = t < 5.5f ? 0 : t < 10.5f ? 1 : 2;
        if (caption == lastCaption) return;
        Clear();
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
        Label(bottom, "T I E R R A    /    Ú L T I M A   V E N T A N A   D E   S A L I D A", 13, Cyan, true);
        string line = caption switch
        {
            0 => "VENN · ¡Despega, Bel! Los Penitentes están cerrando el corredor.",
            1 => "BEL · Volveré por ti, Ren. Te lo prometo.",
            _ => "VENN · Vas a necesitar más que una nave. Busca a Sera en Vesper…"
        };
        Label(bottom, line, 17, Ink);
        Footer("E / ENTER / ESC   OMITIR");
    }

    internal void Dialogue(string location, ChapterBeat beat, int index)
    {
        Clear();
        string text = beat.lines[index];
        int separator = text.IndexOf('|');
        var panel = Block(overlay);
        panel.style.position = Position.Absolute;
        panel.style.left = panel.style.right = Length.Percent(6);
        panel.style.bottom = Length.Percent(7);
        panel.style.backgroundColor = Panel;
        panel.style.paddingLeft = panel.style.paddingRight = 24;
        panel.style.paddingTop = 14;
        panel.style.paddingBottom = 18;
        panel.style.borderLeftWidth = 4;
        panel.style.borderLeftColor = Cyan;
        Label(panel, $"{(separator > 0 ? text[..separator] : location)}    /    {index + 1:00} · {beat.lines.Length:00}", 14, Cyan, true);
        var line = Label(panel, text[(separator + 1)..], 20, Ink);
        line.style.whiteSpace = WhiteSpace.Normal;
        line.style.marginTop = 6;
        Footer("E / ENTER   SIGUIENTE         ESC   OMITIR SECUENCIA");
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
        label.style.whiteSpace = WhiteSpace.Normal;
        label.style.color = color;
        label.style.unityFontStyleAndWeight = bold ? FontStyle.Bold : FontStyle.Normal;
        return label;
    }

    public void Dispose() => overlay.RemoveFromHierarchy();
}
