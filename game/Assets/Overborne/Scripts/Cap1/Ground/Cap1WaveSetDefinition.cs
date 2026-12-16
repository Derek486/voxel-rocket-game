using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ScriptableObject configurable para definir oleadas de Androides Penitenciales y recompensas en el Capítulo I.
/// </summary>
[CreateAssetMenu(menuName = "Overborne/Cap1/Configuración de Oleadas", fileName = "Cap1_WaveSet")]
public sealed class Cap1WaveSetDefinition : ScriptableObject
{
    [Serializable]
    public sealed class EnemySpawnEntry
    {
        public GameObject enemyPrefab;
        [Min(1)] public int count = 2;
        public bool isRanged;
        [Min(10f)] public float hp = 60f;
        [Min(1f)] public float speed = 4.2f;
        [Min(1f)] public float damage = 14f;
        [Min(0)] public int creditReward = 15;
    }

    [Serializable]
    public sealed class WaveEntry
    {
        public string waveTitle = "Oleada";
        [Min(0f)] public float delayBeforeWave = 1.5f;
        public List<EnemySpawnEntry> enemies = new();
    }

    [Header("Oleadas")]
    [SerializeField] List<WaveEntry> waves = new();

    [Header("Recompensa al Completar")]
    [SerializeField] int completionCredits = 75;
    [SerializeField] ResourceDefinition bonusResource;
    [SerializeField] int bonusResourceAmount = 2;

    public IReadOnlyList<WaveEntry> Waves => waves;
    public int CompletionCredits => completionCredits;
    public ResourceDefinition BonusResource => bonusResource;
    public int BonusResourceAmount => bonusResourceAmount;

#if UNITY_EDITOR
    public void ConfigureForBuilder(List<WaveEntry> waveList, int credits, ResourceDefinition bonusRes, int bonusQty)
    {
        waves = waveList ?? new List<WaveEntry>();
        completionCredits = credits;
        bonusResource = bonusRes;
        bonusResourceAmount = bonusQty;
    }
#endif
}
