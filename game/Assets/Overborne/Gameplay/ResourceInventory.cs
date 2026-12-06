using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class ResourceInventory : MonoBehaviour
{
    readonly Dictionary<ResourceDefinition, int> items = new();
    [SerializeField, Min(1)] int unitsPerSlot = 10;
    public event Action Changed;
    public IReadOnlyDictionary<ResourceDefinition, int> Items => items;
    public int Count(ResourceDefinition resource) => items.TryGetValue(resource, out var amount) ? amount : 0;
    public int Capacity { get; private set; } = int.MaxValue;
    public long UsedSlots
    {
        get
        {
            long slots = 0;
            foreach (int amount in items.Values) slots += Slots(amount);
            return slots;
        }
    }

    long Slots(int amount) => (amount + (long)unitsPerSlot - 1) / unitsPerSlot;

    bool CanAdd(ResourceDefinition resource, int amount)
    {
        if (resource == null || amount <= 0) return false;
        int existing = Count(resource);
        if (existing > int.MaxValue - amount) return false;
        long extra = Slots(existing + amount) - Slots(existing);
        return Capacity == int.MaxValue || (extra == 0 || UsedSlots + extra <= Capacity);
    }

    public bool Add(ResourceDefinition resource, int amount)
    {
        if (!CanAdd(resource, amount)) return false;
        items[resource] = Count(resource) + amount;
        Changed?.Invoke();
        return true;
    }

    public bool Remove(ResourceDefinition resource, int amount)
    {
        if (resource == null || amount <= 0 || Count(resource) < amount) return false;
        Store(resource, Count(resource) - amount);
        Changed?.Invoke();
        return true;
    }

    public bool TransferTo(ResourceInventory target, ResourceDefinition resource, int amount)
    {
        if (target == null || target == this || !target.CanAdd(resource, amount) || Count(resource) < amount) return false;
        Store(resource, Count(resource) - amount);
        target.Store(resource, target.Count(resource) + amount);
        Changed?.Invoke();
        target.Changed?.Invoke();
        return true;
    }

    internal void SetCapacity(int capacity) => Capacity = capacity;

    internal void ReplaceContents(Dictionary<ResourceDefinition, int> contents)
    {
        items.Clear();
        foreach (var stack in contents) Store(stack.Key, stack.Value);
    }

    internal void NotifyChanged() => Changed?.Invoke();

    void Store(ResourceDefinition resource, int amount)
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
