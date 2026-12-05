using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class ResourceInventory : MonoBehaviour
{
    readonly Dictionary<ResourceDefinition, int> items = new();
    public event Action Changed;
    public IReadOnlyDictionary<ResourceDefinition, int> Items => items;
    public int Count(ResourceDefinition resource) => items.TryGetValue(resource, out var amount) ? amount : 0;

    public bool Add(ResourceDefinition resource, int amount)
    {
        if (resource == null || amount <= 0 || Count(resource) > int.MaxValue - amount) return false;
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
        if (target == null || target == this || resource == null || amount <= 0 || Count(resource) < amount ||
            target.Count(resource) > int.MaxValue - amount) return false;
        Store(resource, Count(resource) - amount);
        target.Store(resource, target.Count(resource) + amount);
        Changed?.Invoke();
        target.Changed?.Invoke();
        return true;
    }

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
