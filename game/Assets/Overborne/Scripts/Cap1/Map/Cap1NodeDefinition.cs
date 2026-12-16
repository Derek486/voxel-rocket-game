using System.Collections.Generic;
using UnityEngine;

public enum Cap1NodeType
{
    StoryStart,
    ShipFlight,
    GroundScavenge,
    GroundCombatWaves,
    SafeMerchant,
    SafeWorkshop,
    FinalBoss
}

/// <summary>
/// Definición de un nodo individual en el grafo del Capítulo I.
/// </summary>
[CreateAssetMenu(menuName = "Overborne/Cap1/Nodo de Mapa", fileName = "Cap1_Nodo")]
public sealed class Cap1NodeDefinition : ScriptableObject
{
    [Header("Identidad")]
    [SerializeField] string nodeId;
    [SerializeField] string displayName;
    [SerializeField] Cap1NodeType nodeType = Cap1NodeType.GroundScavenge;
    [TextArea(2, 4)]
    [SerializeField] string description;

    [Header("Posición en el Grafo (Abajo -> Arriba)")]
    [Min(0)]
    [SerializeField] int tier;
    [Tooltip("Coordenada normalizada en el mapa: X (0 izq - 1 der), Y (0 abajo - 1 arriba).")]
    [SerializeField] Vector2 normalizedPosition = new(0.5f, 0.5f);

    [Header("Conexiones Salientes (Hacia Arriba)")]
    [SerializeField] List<Cap1NodeDefinition> nextNodes = new();

    [Header("Contenido / Nivel Asociado")]
    [Tooltip("Nombre de escena opcional para fases posteriores. Si está vacío, se muestra la vista de nodo en el Hub.")]
    [SerializeField] string sceneName;
    [SerializeField] GameObject levelPrefab;

    public string NodeId => nodeId;
    public string DisplayName => displayName;
    public Cap1NodeType NodeType => nodeType;
    public string Description => description;
    public int Tier => tier;
    public Vector2 NormalizedPosition => normalizedPosition;
    public IReadOnlyList<Cap1NodeDefinition> NextNodes => nextNodes;
    public string SceneName => sceneName;
    public GameObject LevelPrefab => levelPrefab;

    public string TypeBadgeText => nodeType switch
    {
        Cap1NodeType.StoryStart => "INICIO · ZONA SEGURA",
        Cap1NodeType.ShipFlight => "NAVE · VUELO A → B",
        Cap1NodeType.GroundScavenge => "A PIE · RECOLECCIÓN",
        Cap1NodeType.GroundCombatWaves => "A PIE · OLEADAS",
        Cap1NodeType.SafeMerchant => "ZONA SEGURA · MERCADER",
        Cap1NodeType.SafeWorkshop => "ZONA SEGURA · TALLER",
        Cap1NodeType.FinalBoss => "JEFE FINAL · ÓRBITA",
        _ => "NODO"
    };

#if UNITY_EDITOR
    public void ConfigureForBuilder(
        string id,
        string title,
        Cap1NodeType type,
        string desc,
        int nodeTier,
        Vector2 normPos,
        string targetScene = "")
    {
        nodeId = id;
        displayName = title;
        nodeType = type;
        description = desc;
        tier = nodeTier;
        normalizedPosition = normPos;
        sceneName = targetScene;
    }

    public void SetNextNodesForBuilder(params Cap1NodeDefinition[] targets)
    {
        nextNodes.Clear();
        if (targets == null) return;
        for (int i = 0; i < targets.Length; i++)
        {
            if (targets[i] != null && targets[i] != this && !nextNodes.Contains(targets[i]))
                nextNodes.Add(targets[i]);
        }
    }
#endif
}
