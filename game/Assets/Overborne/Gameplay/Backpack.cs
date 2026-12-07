using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

public sealed class Backpack
{
    public const int ShortcutCount = 4;

    public sealed class Stack
    {
        public string Id { get; }
        public ResourceDefinition Item { get; }
        public int Amount { get; internal set; }
        public Vector2Int Position { get; internal set; }
        public bool Rotated { get; internal set; }
        public Vector2Int Size => Footprint(Item, Rotated);

        internal Stack(ResourceDefinition item, int amount, Vector2Int position, bool rotated, string id = null)
        {
            Item = item;
            Amount = amount;
            Position = position;
            Rotated = rotated;
            Id = id ?? Guid.NewGuid().ToString("N");
        }
    }

    readonly List<Stack> stacks = new();
    readonly string[] shortcuts = new string[ShortcutCount];
    readonly Dictionary<string, int> pickups = new();
    string equipped;

    public Backpack(BackpackCatalog catalog) => Catalog = catalog;
    public BackpackCatalog Catalog { get; }
    public int Tier { get; private set; } = 1;
    public BackpackCatalog.Upgrade Layout => Catalog.Get(Tier);
    public IReadOnlyList<Stack> Stacks => stacks;
    public int UsedCells => stacks.Sum(stack => stack.Size.x * stack.Size.y);
    public Stack Equipped => Find(equipped);
    public event Action Changed;
    public event Action Restored;

    public Stack Find(string id) => string.IsNullOrEmpty(id) ? null : stacks.Find(stack => stack.Id == id);
    public Stack Shortcut(int slot) => Find(shortcuts[slot]);
    public int Count(ResourceDefinition item) => stacks.Where(stack => stack.Item == item).Sum(stack => stack.Amount);
    public int RemainingPickup(string key, int initial) => pickups.TryGetValue(key, out int amount) ? Mathf.Min(initial, amount) : initial;
    public static Vector2Int Footprint(ResourceDefinition item, bool rotated) =>
        rotated ? new Vector2Int(item.height, item.width) : new Vector2Int(item.width, item.height);

    public bool CanPlace(ResourceDefinition item, Vector2Int position, bool rotated, Stack ignored = null)
    {
        var size = Footprint(item, rotated);
        if (position.x < 0 || position.y < 0 || size.x > Layout.Columns - position.x || size.y > Layout.Rows - position.y)
            return false;
        var rect = new RectInt(position, size);
        foreach (var stack in stacks)
            if (stack != ignored && rect.Overlaps(new RectInt(stack.Position, stack.Size))) return false;
        return true;
    }

    public bool Move(Stack stack, Vector2Int position, bool rotated)
    {
        if (!stacks.Contains(stack) || !CanPlace(stack.Item, position, rotated, stack)) return false;
        stack.Position = position;
        stack.Rotated = rotated;
        NotifyChanged();
        return true;
    }

    public int AddUpTo(ResourceDefinition item, int amount) => Collect(item, amount, null);

    public int Collect(ResourceDefinition item, int amount, string pickup)
    {
        int added = AddWithoutNotification(item, amount);
        if (added == 0) return 0;
        if (!string.IsNullOrEmpty(pickup)) pickups[pickup] = amount - added;
        NotifyChanged();
        return added;
    }

    int AddWithoutNotification(ResourceDefinition item, int amount)
    {
        if (item == null || item.IsRetiredWeapon || amount <= 0) return 0;
        int remaining = amount;
        foreach (var stack in stacks)
        {
            if (stack.Item != item) continue;
            int added = Mathf.Clamp(item.StackLimit - stack.Amount, 0, remaining);
            stack.Amount += added;
            remaining -= added;
            if (remaining == 0) return amount;
        }
        for (int y = 0; y < Layout.Rows && remaining > 0; y++)
        for (int x = 0; x < Layout.Columns && remaining > 0; x++)
        {
            var position = new Vector2Int(x, y);
            bool rotated = !CanPlace(item, position, false);
            if (rotated && (item.width == item.height || !CanPlace(item, position, true))) continue;
            int added = Mathf.Min(remaining, item.StackLimit);
            stacks.Add(new Stack(item, added, position, rotated));
            remaining -= added;
        }
        return amount - remaining;
    }

    // Stage the same stacking and placement rules as loot without changing the live grid.
    internal Backpack StageTrade(ResourceDefinition item, int amount, bool selling)
    {
        if (item == null || amount <= 0 || (selling && Count(item) < amount)) return null;
        var staged = new Backpack(Catalog) { Tier = Tier, equipped = equipped };
        shortcuts.CopyTo(staged.shortcuts, 0);
        foreach (var pickup in pickups) staged.pickups.Add(pickup.Key, pickup.Value);
        foreach (var stack in stacks)
            staged.stacks.Add(new Stack(stack.Item, stack.Amount, stack.Position, stack.Rotated, stack.Id));
        if (!selling) return staged.AddWithoutNotification(item, amount) == amount ? staged : null;

        for (int i = staged.stacks.Count - 1; i >= 0 && amount > 0; i--)
        {
            var stack = staged.stacks[i];
            if (stack.Item != item) continue;
            int removed = Mathf.Min(amount, stack.Amount);
            staged.RemoveWithoutNotification(stack, removed);
            amount -= removed;
        }
        return staged;
    }

    public bool Remove(Stack stack, int amount)
    {
        if (!stacks.Contains(stack) || amount <= 0 || amount > stack.Amount) return false;
        RemoveWithoutNotification(stack, amount);
        NotifyChanged();
        return true;
    }

    void RemoveWithoutNotification(Stack stack, int amount)
    {
        stack.Amount -= amount;
        if (stack.Amount != 0) return;
        stacks.Remove(stack);
        for (int i = 0; i < shortcuts.Length; i++)
            if (shortcuts[i] == stack.Id) shortcuts[i] = null;
        if (equipped == stack.Id) equipped = null;
    }

    public int Store(ResourceInventory cargo, Stack stack, int amount)
    {
        if (!stacks.Contains(stack) || amount <= 0) return 0;
        int moved = cargo.Fittable(stack.Item, Mathf.Min(amount, stack.Amount));
        if (moved == 0) return 0;
        cargo.Store(stack.Item, cargo.Count(stack.Item) + moved);
        RemoveWithoutNotification(stack, moved);
        cargo.NotifyChanged();
        NotifyChanged();
        return moved;
    }

    public int Retrieve(ResourceInventory cargo, ResourceDefinition item, int amount)
    {
        if (item == null || amount <= 0) return 0;
        int moved = AddWithoutNotification(item, Mathf.Min(amount, cargo.Count(item)));
        if (moved == 0) return 0;
        cargo.Store(item, cargo.Count(item) - moved);
        cargo.NotifyChanged();
        NotifyChanged();
        return moved;
    }

    public int DepositMaterials(ResourceInventory cargo)
    {
        int total = 0;
        for (int index = stacks.Count - 1; index >= 0; index--)
        {
            var stack = stacks[index];
            if (!stack.Item.QuickDeposit) continue;
            int moved = cargo.Fittable(stack.Item, stack.Amount);
            if (moved == 0) continue;
            cargo.Store(stack.Item, cargo.Count(stack.Item) + moved);
            RemoveWithoutNotification(stack, moved);
            total += moved;
        }
        if (total == 0) return 0;
        cargo.NotifyChanged();
        NotifyChanged();
        return total;
    }

    public bool Assign(int slot, Stack stack)
    {
        if (slot < 0 || slot >= shortcuts.Length || !stacks.Contains(stack) || !stack.Item.CanShortcut) return false;
        for (int i = 0; i < shortcuts.Length; i++)
            if (shortcuts[i] == stack.Id) shortcuts[i] = null;
        shortcuts[slot] = stack.Id;
        NotifyChanged();
        return true;
    }

    public bool Equip(Stack stack)
    {
        if (!stacks.Contains(stack) || !stack.Item.IsEquipment) return false;
        equipped = equipped == stack.Id ? null : stack.Id;
        NotifyChanged();
        return true;
    }

    public bool ClearShortcut(int slot)
    {
        if (slot < 0 || slot >= shortcuts.Length || string.IsNullOrEmpty(shortcuts[slot])) return false;
        shortcuts[slot] = null;
        NotifyChanged();
        return true;
    }

    internal void SetTier(int tier) => Tier = tier;
    internal void NotifyChanged() => Changed?.Invoke();

    public void Clear(bool resetTier = false)
    {
        stacks.Clear();
        Array.Clear(shortcuts, 0, shortcuts.Length);
        equipped = null;
        if (resetTier) Tier = 1;
        NotifyChanged();
    }

    internal BackpackSaveData Snapshot(int tier) => new()
    {
        Tier = tier,
        Shortcuts = (string[])shortcuts.Clone(),
        Equipped = equipped,
        Stacks = stacks.Select(stack => new BackpackSaveData.Entry
        {
            Id = stack.Id, Item = stack.Item.id, Amount = stack.Amount, Position = stack.Position, Rotated = stack.Rotated
        }).ToArray(),
        Pickups = pickups.Select(pair => new BackpackSaveData.Pickup { Id = pair.Key, Remaining = pair.Value }).ToArray()
    };

    internal Backpack Read(BackpackSaveData data, ResourceDefinition[] definitions)
    {
        var loaded = new Backpack(Catalog);
        if (data == null) return loaded;
        if (Catalog.Get(data.Tier) == null || data.Stacks == null || data.Shortcuts?.Length != ShortcutCount)
            throw new InvalidDataException("Mochila guardada inválida.");
        loaded.Tier = data.Tier;
        foreach (var saved in data.Stacks)
        {
            if (ResourceDefinition.IsRetiredWeaponId(saved.Item)) continue;
            var item = Array.Find(definitions, definition => definition.id == saved.Item);
            if (item == null || saved.Amount < 1 || saved.Amount > item.StackLimit || string.IsNullOrEmpty(saved.Id) ||
                loaded.Find(saved.Id) != null || !loaded.CanPlace(item, saved.Position, saved.Rotated))
                throw new InvalidDataException($"Objeto de mochila inválido: {saved.Item}");
            loaded.stacks.Add(new Stack(item, saved.Amount, saved.Position, saved.Rotated, saved.Id));
        }
        for (int i = 0; i < ShortcutCount; i++)
        {
            var stack = loaded.Find(data.Shortcuts[i]);
            if (stack != null && stack.Item.CanShortcut) loaded.Assign(i, stack);
        }
        if (loaded.Find(data.Equipped)?.Item.IsEquipment == true) loaded.equipped = data.Equipped;
        if (data.Pickups != null)
            foreach (var pickup in data.Pickups)
                if (string.IsNullOrEmpty(pickup.Id) || pickup.Remaining < 0 || !loaded.pickups.TryAdd(pickup.Id, pickup.Remaining))
                    throw new InvalidDataException("Suministro guardado inválido.");
        return loaded;
    }

    internal void Replace(Backpack loaded)
    {
        Tier = loaded.Tier;
        stacks.Clear();
        stacks.AddRange(loaded.stacks);
        loaded.shortcuts.CopyTo(shortcuts, 0);
        equipped = loaded.equipped;
        pickups.Clear();
        foreach (var pickup in loaded.pickups) pickups.Add(pickup.Key, pickup.Value);
    }

    internal void NotifyRestored()
    {
        Restored?.Invoke();
        NotifyChanged();
    }
}
