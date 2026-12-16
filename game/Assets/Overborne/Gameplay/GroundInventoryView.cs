using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using static GameplayPanels;

public sealed partial class GroundInventoryView : IDisposable
{
    enum Focus { Grid, Cargo }
    readonly struct Option
    {
        public readonly string Label;
        public readonly Action Choose;
        public Option(string label, Action choose)
        {
            Label = label;
            Choose = choose;
        }
    }

    sealed class CargoPile
    {
        public readonly ResourceDefinition Item;
        public readonly int Number, Amount;

        public CargoPile(ResourceDefinition item, int number, int amount)
        {
            Item = item;
            Number = number;
            Amount = amount;
        }
    }

    sealed class Menu
    {
        public readonly string Title;
        public readonly IReadOnlyList<Option> Options;
        public int Index;
        public int Amount = 1, Maximum;

        public Menu(string title, IReadOnlyList<Option> options)
        {
            Title = title;
            Options = options;
        }
    }

    readonly CrewSession crew;
    readonly InventoryInput input;
    readonly AudioSource feedback;
    readonly Stack<Menu> menus = new();
    readonly List<CargoPile> piles = new();
    ResourceInventory cargo;
    Focus focus;
    Vector2Int cursor, destination;
    int cargoCursor, cargoTop;
    Backpack.Stack moving;
    bool rotated;
    string notice;
    IVisualElementScheduledItem clearMessage;

    Backpack Bag => crew.Inventory;
    Backpack.Stack Selected => Bag.Stacks.FirstOrDefault(s => new RectInt(s.Position, s.Size).Contains(cursor));
    CargoPile SelectedPile => cargoCursor >= 0 && cargoCursor < piles.Count ? piles[cargoCursor] : null;
    Menu Popup => menus.TryPeek(out var menu) ? menu : null;
    bool Open => crew.ScreenMode is CrewSession.InventoryScreen.Personal or CrewSession.InventoryScreen.Cargo;
    bool CargoAvailable => cargo != null && !crew.DebugInputBlocked && crew.CanAccess(crew.OpenHatch);

    public GroundInventoryView(CrewSession owner, AudioClip clip)
    {
        crew = owner;
        input = new InventoryInput(Navigate, Confirm, Back, Close, Rotate);
        if (clip != null)
        {
            feedback = crew.Panels.gameObject.AddComponent<AudioSource>();
            feedback.playOnAwake = false;
            feedback.spatialBlend = 0;
            feedback.volume = .13f;
            feedback.clip = clip;
        }
        CreateLayout();
        Bag.Changed += ContentsChanged;
        SetScreen();
    }

    public void SetScreen()
    {
        clearMessage?.Pause();
        notice = null;
        menus.Clear();
        moving = null;
        focus = Focus.Grid;
        cursor = Bag.Stacks.OrderBy(s => s.Position.y).ThenBy(s => s.Position.x).FirstOrDefault()?.Position ?? Vector2Int.zero;
        cargoCursor = -1;
        cargoTop = 0;
        if (cargo != null) cargo.Changed -= ContentsChanged;
        cargo = crew.OpenHatch != null ? crew.OpenHatch.Systems.Cargo : null;
        if (cargo != null) cargo.Changed += ContentsChanged;
        UpdatePiles();
        if (piles.Count > 0) cargoCursor = 0;
        UpdateVisibility();
        Render();
        if (Open) Sound(1.25f);
    }

    void ContentsChanged()
    {
        menus.Clear();
        moving = null;
        cursor = ClampToGrid(cursor);
        UpdatePiles();
        Render();
    }

    void UpdatePiles()
    {
        var previous = SelectedPile;
        piles.Clear();
        if (cargo != null)
        {
            foreach (var pair in cargo.Items.OrderBy(pair => pair.Key.nombre))
            {
                var item = pair.Key;
                int number = 0;
                for (int remaining = pair.Value; remaining > 0;)
                {
                    int amount = Mathf.Min(remaining, item.StackLimit);
                    piles.Add(new CargoPile(item, number++, amount));
                    remaining -= amount;
                }
            }
        }
        if (previous != null)
        {
            int samePile = piles.FindIndex(pile => pile.Item == previous.Item && pile.Number == previous.Number);
            if (samePile >= 0) cargoCursor = samePile;
        }
        cargoCursor = Mathf.Clamp(cargoCursor, -1, piles.Count - 1);
    }

    public void UpdateVisibility()
    {
        bool visible = Open && crew.CanExplore && !crew.DebugInputBlocked;
        bool wasVisible = overlay.style.display == DisplayStyle.Flex;
        Display(overlay, visible);
        input.SetActive(visible);
        if (visible && !wasVisible)
        {
            overlay.Focus();
            FadeIn(sheet);
        }
        else if (!visible && wasVisible) overlay.Blur();
    }

    public void ReadInput() => input.Read();

    internal void Close()
    {
        Sound(.9f);
        crew.CloseInventory();
    }

    internal void Back()
    {
        if (moving != null) moving = null;
        else if (menus.Count > 0) menus.Pop();
        else { Close(); return; }
        Sound(.95f);
        Render();
    }

    internal void Rotate()
    {
        if (moving == null || moving.Item.width == moving.Item.height) return;
        rotated = !rotated;
        Sound(1.55f);
        Render();
    }

    internal void Navigate(Vector2Int direction)
    {
        if (Popup is { } menu)
        {
            if (menu.Maximum > 1 && direction.x != 0)
            {
                menu.Index = 0;
                menu.Amount = Mathf.Clamp(menu.Amount + direction.x, 1, menu.Maximum);
                Render();
                return;
            }
            int count = menu.Options.Count;
            if (count < 2) return;
            int step = direction.x != 0 ? direction.x : direction.y;
            menu.Index = (menu.Index + step + count) % count;
        }
        else if (moving != null)
        {
            var next = ClampToGrid(destination + direction);
            if (next == destination) return;
            destination = next;
        }
        else if (focus == Focus.Cargo)
        {
            int next = Mathf.Clamp(cargoCursor + direction.y, -1, piles.Count - 1);
            if (direction.x < 0) focus = Focus.Grid;
            else if (next == cargoCursor) return;
            cargoCursor = next;
        }
        else
        {
            var stack = Selected;
            var next = cursor + direction;
            // Leave a multi-cell item in one step while keeping the perpendicular coordinate.
            if (stack != null)
            {
                var footprint = new RectInt(stack.Position, stack.Size);
                while (footprint.Contains(next)) next += direction;
            }
            if (next.x >= Bag.Layout.Columns && cargo != null) focus = Focus.Cargo;
            else
            {
                next = ClampToGrid(next);
                if (next == cursor) return;
                cursor = next;
            }
        }
        Sound(2f);
        Render();
    }

    Vector2Int ClampToGrid(Vector2Int point) =>
        new(Mathf.Clamp(point.x, 0, Bag.Layout.Columns - 1), Mathf.Clamp(point.y, 0, Bag.Layout.Rows - 1));

    internal void Confirm()
    {
        if (Popup is { } menu)
        {
            var option = menu.Options[menu.Index];
            Sound(1.4f);
            option.Choose();
            Render();
        }
        else if (moving != null) ConfirmMove();
        else if (focus == Focus.Cargo && CargoAvailable)
        {
            if (SelectedPile is { } pile) OpenCargoItem(pile);
            else OpenCargoManagement();
            Sound(1.4f);
            Render();
        }
        else if (focus == Focus.Grid && Selected is { } stack)
        {
            OpenItem(stack);
            Sound(1.4f);
            Render();
        }
    }

    void OpenItem(Backpack.Stack stack)
    {
        var item = stack.Item;
        var options = new List<Option>
        {
            new("Mover", () =>
            {
                menus.Clear();
                moving = stack;
                destination = stack.Position;
                rotated = stack.Rotated;
            })
        };
        if (CargoAvailable) options.Add(new("Almacenar", () => OpenQuantity("Almacenar", stack.Amount, amount => Deposit(stack, amount))));
        options.Add(new("Descartar", () => OpenQuantity("¿Descartar objeto?", stack.Amount, amount =>
        {
            if (Bag.Remove(stack, amount)) crew.Notify($"Descartado · {item.nombre} ×{amount}");
        })));
        menus.Push(new Menu(item.nombre, options));
    }

    void ConfirmMove()
    {
        if (!Bag.CanPlace(moving.Item, destination, rotated, moving))
        {
            Sound(.72f);
            ShowMessage("Posición ocupada o fuera de la mochila.");
            return;
        }
        var stack = moving;
        moving = null;
        cursor = destination;
        Sound(1.4f);
        Bag.Move(stack, destination, rotated);
        ClearNotice();
    }

    void OpenQuantity(string title, int amount, Action<int> apply)
    {
        var options = new List<Option>();
        var quantity = new Menu(title, options) { Maximum = amount };
        options.Add(new("Una unidad", () => Finish(() => apply(quantity.Amount))));
        if (amount > 1) options.Add(new($"Pila completa ×{amount}", () => Finish(() => apply(amount))));
        menus.Push(quantity);
    }

    void OpenCargoItem(CargoPile pile)
    {
        var item = pile.Item;
        var systems = crew.OpenHatch.Systems;
        var options = new List<Option>
        {
            new("Recuperar", () => OpenQuantity("Recuperar", pile.Amount, amount => Retrieve(item, amount)))
        };
        if (!systems.Campaign && item.combustiblePorUnidad > 0)
            options.Add(new("Repostar nave", () => Finish(() => UseSupply(systems, item, false))));
        if (!systems.Campaign && item.integrityPerUnit > 0)
            options.Add(new("Reparar nave", () => Finish(() => UseSupply(systems, item, true))));
        menus.Push(new Menu(item.nombre, options));
    }

    void UseSupply(ShipSystems systems, ResourceDefinition item, bool repair)
    {
        if (!CargoAvailable) return;
        systems.TryUseSupply(crew, repair, out string message, item);
        crew.Notify(message);
    }

    void OpenCargoManagement()
    {
        var options = new List<Option> { new("Depositar recursos", () => Finish(() =>
        {
            if (!CargoAvailable) return;
            int moved = Bag.DepositResources(cargo);
            crew.Notify(moved > 0 ? $"Recursos depositados · {moved} unidades" : "Sin recursos transferibles o baúl lleno.");
        })) };
        menus.Push(new Menu("Gestión del baúl", options));
    }

    void Deposit(Backpack.Stack stack, int amount)
    {
        if (!CargoAvailable) return;
        int moved = Bag.Store(cargo, stack, amount);
        crew.Notify(moved > 0 ? $"Guardado · {stack.Item.nombre} ×{moved}" : "Baúl lleno.");
    }

    void Retrieve(ResourceDefinition item, int amount)
    {
        if (!CargoAvailable) return;
        int moved = Bag.Retrieve(cargo, item, amount);
        crew.Notify(moved == 0 ? "No hay espacio en la mochila." :
            $"Recuperado · {item.nombre} ×{moved}" + (moved < amount ? $" · {amount - moved} quedan en el baúl" : ""));
    }

    void Finish(Action apply)
    {
        menus.Clear();
        ClearNotice();
        apply();
    }

    public void ShowMessage(string text)
    {
        if (!Open) return;
        notice = text;
        if (statusLabel != null) statusLabel.text = text;
        clearMessage?.Pause();
        clearMessage = overlay.schedule.Execute(ClearNotice).StartingIn(3000);
    }

    void ClearNotice()
    {
        notice = null;
        if (statusLabel != null) statusLabel.text = "";
    }

    void Sound(float pitch)
    {
        if (feedback == null) return;
        feedback.pitch = pitch;
        feedback.volume = .13f * ChapterSound.EffectGain;
        feedback.Play();
    }

    public void Dispose()
    {
        Bag.Changed -= ContentsChanged;
        if (cargo != null) cargo.Changed -= ContentsChanged;
        input.Dispose();
        if (feedback != null) UnityEngine.Object.Destroy(feedback);
        overlay.RemoveFromHierarchy();
    }
}
