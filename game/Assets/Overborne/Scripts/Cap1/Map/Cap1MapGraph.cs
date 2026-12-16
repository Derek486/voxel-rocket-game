using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Grafo dirigido acíclico (DAG) de nodos del Capítulo I, orientado de abajo hacia arriba.
/// </summary>
[CreateAssetMenu(menuName = "Overborne/Cap1/Grafo de Mapa", fileName = "Cap1_MapGraph")]
public sealed class Cap1MapGraph : ScriptableObject
{
    [SerializeField] Cap1NodeDefinition startNode;
    [SerializeField] Cap1NodeDefinition finalNode;
    [SerializeField] List<Cap1NodeDefinition> nodes = new();

    public Cap1NodeDefinition StartNode => startNode;
    public Cap1NodeDefinition FinalNode => finalNode;
    public IReadOnlyList<Cap1NodeDefinition> Nodes => nodes;

    public Cap1NodeDefinition FindNode(string nodeId)
    {
        if (string.IsNullOrEmpty(nodeId)) return null;
        for (int i = 0; i < nodes.Count; i++)
        {
            var n = nodes[i];
            if (n != null && string.Equals(n.NodeId, nodeId, StringComparison.Ordinal))
                return n;
        }
        return null;
    }

    public List<Cap1NodeDefinition> GetReachableNextNodes(Cap1SessionState session)
    {
        var result = new List<Cap1NodeDefinition>();
        if (session == null || !session.IsCurrentNodeCompleted)
            return result;

        var current = session.CurrentNode;
        if (current == null || current.NextNodes == null)
            return result;

        for (int i = 0; i < current.NextNodes.Count; i++)
        {
            var next = current.NextNodes[i];
            if (next != null && session.CanTravelTo(next.NodeId))
                result.Add(next);
        }

        return result;
    }

#if UNITY_EDITOR
    public void ConfigureForBuilder(Cap1NodeDefinition start, Cap1NodeDefinition final, params Cap1NodeDefinition[] allNodes)
    {
        startNode = start;
        finalNode = final;
        nodes.Clear();
        if (allNodes == null) return;
        for (int i = 0; i < allNodes.Length; i++)
        {
            if (allNodes[i] != null && !nodes.Contains(allNodes[i]))
                nodes.Add(allNodes[i]);
        }
    }
#endif
}
