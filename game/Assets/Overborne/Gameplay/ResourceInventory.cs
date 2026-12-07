using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class ResourceInventory : MonoBehaviour
{
    readonly Dictionary<ResourceDefinition, int> items = new();
    public event Action Changed;
    public IReadOnlyDictionary<ResourceDefinition, int> Items => items;
    public int Count(ResourceDefinition resource) => resource != null && items.TryGetValue(resource, out var amount) ? amount : 0;
    public int Capacity { get; private set; } = int.MaxValue;
    public long UsedSlots
    {
        get
        {
            long slots = 0;
            foreach (var stack in items) slots += Slots(stack.Key, stack.Value);
            return slots;
        }
    }

    static long Slots(ResourceDefinition item, int amount) => (amount + (long)item.StackLimit - 1) / item.StackLimit;

    internal int Fittable(ResourceDefinition item, int amount)
    {
        if (item == null || item.IsRetiredWeapon || amount <= 0) return 0;
        int existing = Count(item);
        long freeSlots = Math.Max(0, Capacity - UsedSlots);
        long space = (Slots(item, existing) + freeSlots) * item.StackLimit - existing;
        return (int)Math.Min(Math.Min(space, amount), int.MaxValue - existing);
    }

    public bool Add(ResourceDefinition resource, int amount)
    {
        if (amount <= 0 || Fittable(resource, amount) != amount) return false;
        Store(resource, Count(resource) + amount);
        NotifyChanged();
        return true;
    }

    public bool Remove(ResourceDefinition resource, int amount)
    {
        if (resource == null || amount <= 0 || Count(resource) < amount) return false;
        Store(resource, Count(resource) - amount);
        NotifyChanged();
        return true;
    }

    internal void SetCapacity(int capacity) => Capacity = capacity;

    internal void ReplaceContents(Dictionary<ResourceDefinition, int> contents)
    {
        items.Clear();
        foreach (var stack in contents) Store(stack.Key, stack.Value);
    }

    internal void NotifyChanged() => Changed?.Invoke();

    internal void Store(ResourceDefinition resource, int amount)
    {
        if (amount == 0) items.Remove(resource);
        else items[resource] = amount;
    }

    public void Clear()
    {
        items.Clear();
        Changed?.Invoke();
    }
}
