using System;
using UnityEngine;
using UnityEngine.UIElements;
using static GameplayPanels;
using static GroundInventoryView;

internal sealed class CrewHud : IDisposable
{
    static readonly Color Red = new(.98f, .31f, .32f), Amber = new(1, .69f, .24f), Green = new(.47f, .95f, .67f);
    readonly CrewSession crew;
    readonly VisualElement ground, flight, context;
    readonly Label medicine, prompt, notice, tow, shieldWarning, hullWarning, fuelWarning;
    readonly Meter health, shield, hull, fuel;
    int lastKits = -1, lastHealth = -1, lastMax;
    string lastKey, lastInteraction, actionHint, lastNotice, lastObjective;

    internal CrewHud(CrewSession crew)
    {
        this.crew = crew;
        ground = Block("HUD terrestre", 200);
        flight = Block("HUD de la nave", 200);
        context = Block("Interacciones", 390);
        context.style.top = StyleKeyword.Auto;
        context.style.bottom = 14;
        health = new Meter(ground, "VIDA", Green);
        var row = Row(ground);
        row.pickingMode = PickingMode.Ignore;
        row.style.marginTop = 6;
        if (crew.Medkit != null) Icon(row, crew.Medkit, size: 25).style.marginRight = 7;
        medicine = TextLine(row, "", 14, Text, true);
        shield = new Meter(flight, "ESCUDO", Cyan);
        hull = new Meter(flight, "INTEGRIDAD", Red);
        fuel = new Meter(flight, "COMBUSTIBLE", Amber);
        shieldWarning = TextLine(flight, "ESCUDO AGOTADO", 11, Cyan, true);
        hullWarning = TextLine(flight, "INTEGRIDAD CRÍTICA", 11, Red, true);
        fuelWarning = TextLine(flight, "COMBUSTIBLE BAJO", 11, Amber, true);
        prompt = TextLine(context, "", 14, Cyan, true);
        notice = TextLine(context, "", 13, Text);
        tow = TextLine(context, "[J] Solicitar remolque de emergencia", 13, Amber, true);
    }

    VisualElement Block(string name, int width)
    {
        var block = new VisualElement { name = name, pickingMode = PickingMode.Ignore };
        var style = block.style;
        style.position = Position.Absolute;
        style.top = style.left = 14;
        style.width = width;
        style.maxWidth = Length.Percent(92);
        style.paddingLeft = style.paddingRight = 10;
        style.paddingTop = style.paddingBottom = 7;
        Plate(block, new Color(.035f, .065f, .105f, .88f), Edge, 7, 2, true);
        crew.Panels.AddOverlay(block);
        Display(block, false);
        return block;
    }

    internal void Update(bool visible, string chapterNotice, bool canRecover)
    {
        bool pilot = crew.Mode == CrewSession.TravelMode.Pilot;
        Display(ground, visible && !pilot && !crew.Passenger);
        Display(flight, visible && pilot && !crew.EscapePod);
        if (!visible) { Display(context, false); return; }

        string action = null;
        if (pilot)
        {
            var ship = crew.CurrentShip.Systems;
            shield.Set(ship.Shield01);
            hull.Set(ship.Integrity01);
            fuel.Set(ship.Flight.Fuel01);
            Display(shieldWarning, ship.Shield <= 0);
            Display(hullWarning, ship.Integrity01 <= .25f);
            Display(fuelWarning, ship.Flight.Fuel01 <= .2f);
            action = crew.CapsuleReleaseReady ? "[E] Expulsar la cápsula" :
                crew.FlightOnly ? null : ship.Flight.Docking ? "Atraque en curso…" :
                ship.Boarding.Parked ? (crew.Actor.Healing ? "Curando…" : "[E] Desembarcar") :
                ship.Flight.CanDock ? (crew.EscapePod ? "[E] Aterrizar" : "[E] Estacionar") : null;
        }
        else
        {
            var actor = crew.Actor;
            if (lastHealth != actor.Health || lastMax != actor.MaxHealth)
            {
                lastHealth = actor.Health;
                lastMax = actor.MaxHealth;
                health.Set(lastHealth / (float)lastMax, $"{lastHealth}/{lastMax}");
            }
            int count = crew.MedkitCount;
            string key = crew.HealKey;
            if (lastKits != count || lastKey != key)
            {
                lastKits = count;
                lastKey = key;
                medicine.text = $"×{count}   [{key}] Curar";
            }
            string interaction = crew.InteractionPrompt;
            if (interaction != lastInteraction)
            {
                lastInteraction = interaction;
                actionHint = interaction == null ? null : $"[E] {interaction}";
            }
            action = !actor.Alive ? "[R] Reaparecer" : actor.Healing ? "Curando…" : actionHint;
            if (interaction == chapterNotice) chapterNotice = null;
        }
        string message = crew.Notice;
        Display(tow, canRecover && pilot);
        SetLine(prompt, action);
        if (lastNotice != message || lastObjective != chapterNotice)
        {
            lastNotice = message;
            lastObjective = chapterNotice;
            SetLine(notice, message == null ? chapterNotice : chapterNotice == null ? message : $"{message}\n{chapterNotice}");
        }
        bool treatingInFlight = pilot && crew.Actor.Healing;
        notice.style.color = treatingInFlight ? Green : Text;
        notice.style.opacity = treatingInFlight ? .8f + .2f * Mathf.Sin(Time.time * 22) : 1;
        Display(context, action != null || message != null || chapterNotice != null || canRecover);
    }

    static void SetLine(Label label, string value)
    {
        label.text = value ?? "";
        Display(label, value != null);
    }

    public void Dispose()
    {
        ground.RemoveFromHierarchy();
        flight.RemoveFromHierarchy();
        context.RemoveFromHierarchy();
    }

    sealed class Meter
    {
        readonly Label value;
        readonly VisualElement[] fills = new VisualElement[12];
        float previous = -1;

        internal Meter(VisualElement parent, string title, Color color)
        {
            var label = Row(parent);
            label.pickingMode = PickingMode.Ignore;
            TextLine(label, title, 11, color, true).style.flexGrow = 1;
            value = TextLine(label, "", 11, Text, true);
            var row = Row(parent);
            row.pickingMode = PickingMode.Ignore;
            row.style.marginBottom = 4;
            for (int i = 0; i < fills.Length; i++)
            {
                var segment = new VisualElement { pickingMode = PickingMode.Ignore };
                segment.style.flexGrow = 1;
                segment.style.flexBasis = 0;
                segment.style.height = 7;
                segment.style.marginRight = 2;
                segment.style.backgroundColor = Metal;
                var fill = new VisualElement { pickingMode = PickingMode.Ignore };
                fill.style.height = Length.Percent(100);
                fill.style.backgroundColor = color;
                segment.Add(fill);
                row.Add(segment);
                fills[i] = fill;
            }
        }

        internal void Set(float fraction, string readout = null)
        {
            if (readout != null) value.text = readout;
            if (fraction == previous) return;
            if (readout == null) value.text = $"{fraction:P0}";
            previous = fraction;
            for (int i = 0; i < fills.Length; i++)
                fills[i].style.width = Length.Percent(Mathf.Clamp01(fraction * fills.Length - i) * 100);
        }
    }
}
