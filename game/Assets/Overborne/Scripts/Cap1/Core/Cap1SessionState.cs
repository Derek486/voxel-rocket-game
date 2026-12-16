using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Estado en memoria de una run del Capítulo I (sin guardado en disco).
/// Persiste entre nodos: combustible, integridad/escudo de nave, vida de Bel, créditos,
/// inventario de recursos, mejoras instaladas y progreso en el grafo de nodos.
/// </summary>
[Serializable]
public sealed class Cap1SessionState
{
    public const float BaseMaxFuel = 100f;
    public const float BaseMaxShipIntegrity = 100f;
    public const float BaseMaxShipShield = 40f;
    public const float BaseMaxBelHealth = 100f;
    public const int StartingCredits = 100;

    readonly Dictionary<string, int> inventory = new(StringComparer.OrdinalIgnoreCase);
    readonly HashSet<string> completedNodeIds = new(StringComparer.Ordinal);
    readonly HashSet<string> visitedNodeIds = new(StringComparer.Ordinal);

    public Cap1MapGraph ActiveMap { get; private set; }
    public string CurrentNodeId { get; private set; }

    public float Fuel { get; private set; }
    public float MaxFuel => BaseMaxFuel + Upgrades.BonusMaxFuel;

    public float ShipIntegrity { get; private set; }
    public float MaxShipIntegrity => BaseMaxShipIntegrity + Upgrades.BonusMaxShipIntegrity;

    public float ShipShield { get; private set; }
    public float MaxShipShield => BaseMaxShipShield;

    public float BelHealth { get; private set; }
    public float MaxBelHealth => BaseMaxBelHealth + Upgrades.BonusMaxBelHealth;

    public int Credits { get; private set; }
    public Cap1Upgrades Upgrades { get; } = new();

    public bool IsGameOver { get; private set; }
    public string GameOverReason { get; private set; }
    public bool IsChapterCompleted { get; private set; }

    public IReadOnlyDictionary<string, int> Inventory => inventory;
    public IReadOnlyCollection<string> CompletedNodeIds => completedNodeIds;
    public IReadOnlyCollection<string> VisitedNodeIds => visitedNodeIds;

    public event Action OnStateChanged;
    public event Action<string> OnGameOver;
    public event Action OnChapterCompleted;

    public Cap1NodeDefinition CurrentNode => ActiveMap != null ? ActiveMap.FindNode(CurrentNodeId) : null;
    public bool IsCurrentNodeCompleted => !string.IsNullOrEmpty(CurrentNodeId) && completedNodeIds.Contains(CurrentNodeId);
    public int CompletedNodesCount => completedNodeIds.Count;

    /// <summary>
    /// Reinicia por completo el estado de la run y sitúa al jugador en el nodo inicial del mapa.
    /// </summary>
    public void StartNewRun(Cap1MapGraph map)
    {
        ActiveMap = map;
        Upgrades.Reset();
        inventory.Clear();
        completedNodeIds.Clear();
        visitedNodeIds.Clear();

        Fuel = MaxFuel;
        ShipIntegrity = MaxShipIntegrity;
        ShipShield = MaxShipShield;
        BelHealth = MaxBelHealth;
        Credits = StartingCredits;

        IsGameOver = false;
        GameOverReason = string.Empty;
        IsChapterCompleted = false;

        if (map != null && map.StartNode != null)
        {
            CurrentNodeId = map.StartNode.NodeId;
            visitedNodeIds.Add(CurrentNodeId);
            // El nodo inicial (Taller de Bel) es zona segura: queda listo para despegar hacia arriba.
            if (map.StartNode.NodeType == Cap1NodeType.StoryStart)
                completedNodeIds.Add(CurrentNodeId);
        }
        else
        {
            CurrentNodeId = string.Empty;
        }

        OnStateChanged?.Invoke();
    }

    public bool IsNodeCompleted(string nodeId) => !string.IsNullOrEmpty(nodeId) && completedNodeIds.Contains(nodeId);
    public bool IsNodeVisited(string nodeId) => !string.IsNullOrEmpty(nodeId) && visitedNodeIds.Contains(nodeId);

    /// <summary>
    /// Determina si el jugador puede avanzar al nodo indicado respetando la regla de DAG de abajo hacia arriba:
    /// el nodo actual debe estar completado, el destino debe estar conectado hacia arriba y no haber sido visitado.
    /// </summary>
    public bool CanTravelTo(string targetNodeId)
    {
        if (IsGameOver || IsChapterCompleted || ActiveMap == null || string.IsNullOrEmpty(targetNodeId))
            return false;
        if (!IsCurrentNodeCompleted)
            return false;
        if (visitedNodeIds.Contains(targetNodeId))
            return false;

        var current = CurrentNode;
        if (current == null || current.NextNodes == null)
            return false;

        for (int i = 0; i < current.NextNodes.Count; i++)
        {
            var next = current.NextNodes[i];
            if (next != null && next.NodeId == targetNodeId)
                return true;
        }

        return false;
    }

    /// <summary>
    /// Viajar entre nodos en el mapa no consume combustible.
    /// </summary>
    public bool TravelTo(string targetNodeId)
    {
        if (!CanTravelTo(targetNodeId))
            return false;

        CurrentNodeId = targetNodeId;
        visitedNodeIds.Add(targetNodeId);

        // Las zonas seguras pueden completarse al entrar si no requieren combate/vuelo,
        // aunque también permiten interacción antes de volver al mapa.
        OnStateChanged?.Invoke();
        return true;
    }

    /// <summary>
    /// Marca el nodo actual como completado. Si corresponde al nodo final, cierra el Capítulo I.
    /// </summary>
    public void CompleteCurrentNode()
    {
        if (IsGameOver || IsChapterCompleted || string.IsNullOrEmpty(CurrentNodeId))
            return;

        completedNodeIds.Add(CurrentNodeId);

        var current = CurrentNode;
        if (current != null && (current.NodeType == Cap1NodeType.FinalBoss ||
            (ActiveMap != null && ActiveMap.FinalNode == current)))
        {
            IsChapterCompleted = true;
            OnStateChanged?.Invoke();
            OnChapterCompleted?.Invoke();
            return;
        }

        OnStateChanged?.Invoke();
    }

    public void AddFuel(float amount)
    {
        if (IsGameOver || amount <= 0f) return;
        Fuel = Mathf.Min(MaxFuel, Fuel + amount);
        OnStateChanged?.Invoke();
    }

    public void ConsumeFuel(float amount, bool triggerGameOverOnEmpty = true)
    {
        if (IsGameOver || amount <= 0f) return;
        Fuel = Mathf.Max(0f, Fuel - amount);
        if (triggerGameOverOnEmpty && Fuel <= 0f)
        {
            TriggerGameOver("Sin combustible para completar la travesía.");
            return;
        }
        OnStateChanged?.Invoke();
    }

    public void RepairShip(float amount)
    {
        if (IsGameOver || amount <= 0f) return;
        ShipIntegrity = Mathf.Min(MaxShipIntegrity, ShipIntegrity + amount);
        OnStateChanged?.Invoke();
    }

    public void RechargeShield(float amount)
    {
        if (IsGameOver || amount <= 0f) return;
        ShipShield = Mathf.Min(MaxShipShield, ShipShield + amount);
        OnStateChanged?.Invoke();
    }

    public void DamageShip(float amount)
    {
        if (IsGameOver || amount <= 0f) return;

        float remaining = amount;
        if (ShipShield > 0f)
        {
            float absorbed = Mathf.Min(ShipShield, remaining);
            ShipShield -= absorbed;
            remaining -= absorbed;
        }

        if (remaining > 0f)
            ShipIntegrity = Mathf.Max(0f, ShipIntegrity - remaining);

        if (ShipIntegrity <= 0f)
        {
            TriggerGameOver("La nave ha sido destruida.");
            return;
        }

        OnStateChanged?.Invoke();
    }

    public void HealBel(float amount)
    {
        if (IsGameOver || amount <= 0f) return;
        BelHealth = Mathf.Min(MaxBelHealth, BelHealth + amount);
        OnStateChanged?.Invoke();
    }

    public void DamageBel(float amount)
    {
        if (IsGameOver || amount <= 0f) return;
        BelHealth = Mathf.Max(0f, BelHealth - amount);
        if (BelHealth <= 0f)
        {
            TriggerGameOver("Bel ha caído en combate.");
            return;
        }
        OnStateChanged?.Invoke();
    }

    public void AddCredits(int amount)
    {
        if (IsGameOver || amount <= 0) return;
        Credits = Mathf.Min(int.MaxValue, Credits + amount);
        OnStateChanged?.Invoke();
    }

    public bool TrySpendCredits(int amount)
    {
        if (IsGameOver || amount < 0 || Credits < amount) return false;
        if (amount == 0) return true;
        Credits -= amount;
        OnStateChanged?.Invoke();
        return true;
    }

    public int GetResourceCount(string resourceId)
    {
        if (string.IsNullOrWhiteSpace(resourceId)) return 0;
        return inventory.TryGetValue(resourceId, out int count) ? count : 0;
    }

    public int GetResourceCount(ResourceDefinition resource) =>
        resource != null ? GetResourceCount(ResolveResourceKey(resource)) : 0;

    public void AddResource(ResourceDefinition resource, int amount)
    {
        if (resource == null || amount <= 0) return;
        AddResource(ResolveResourceKey(resource), amount);
    }

    public void AddResource(string resourceId, int amount)
    {
        if (IsGameOver || string.IsNullOrWhiteSpace(resourceId) || amount <= 0) return;
        inventory[resourceId] = GetResourceCount(resourceId) + amount;
        OnStateChanged?.Invoke();
    }

    public bool TryConsumeResource(ResourceDefinition resource, int amount) =>
        resource != null && TryConsumeResource(ResolveResourceKey(resource), amount);

    public bool TryConsumeResource(string resourceId, int amount)
    {
        if (IsGameOver || string.IsNullOrWhiteSpace(resourceId) || amount <= 0) return false;
        int current = GetResourceCount(resourceId);
        if (current < amount) return false;

        int next = current - amount;
        if (next == 0) inventory.Remove(resourceId);
        else inventory[resourceId] = next;

        OnStateChanged?.Invoke();
        return true;
    }

    public void TriggerGameOver(string reason)
    {
        if (IsGameOver) return;
        IsGameOver = true;
        GameOverReason = string.IsNullOrWhiteSpace(reason) ? "Fin de la expedición." : reason;
        OnStateChanged?.Invoke();
        OnGameOver?.Invoke(GameOverReason);
    }

    static string ResolveResourceKey(ResourceDefinition resource) =>
        !string.IsNullOrWhiteSpace(resource.id) ? resource.id : resource.name;
}
