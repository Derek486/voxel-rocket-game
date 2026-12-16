using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Controla la aparición secuencial de oleadas configuradas por Cap1WaveSetDefinition
/// desde plataformas teletransportadoras en la sala de combate.
/// Al limpiar todas las oleadas abre la puerta de tesoros y habilita la extracción.
/// </summary>
public sealed class Cap1WaveSpawner : MonoBehaviour
{
    [SerializeField] Cap1WaveSetDefinition waveSet;
    [SerializeField] Transform[] spawnPoints;
    [SerializeField] Material enemyProjectileMaterial;
    [SerializeField] Cap1GroundExtractionPoint extractionPoint;
    [SerializeField] Cap1TreasureGate treasureGate;
    [SerializeField] float combatRoomEntryZ = -13.0f;
    [SerializeField] bool waitForCombatRoomEntry = true;

    readonly List<Cap1GroundEnemy> aliveEnemies = new();
    GameObject inactiveStagingRoot;
    Cap1GroundPlayerController player;
    int currentWaveIndex = -1;
    float waveDelayTimer;
    bool combatStarted;
    bool waitingForNextWave;
    bool allWavesCleared;

    public int CurrentWaveNumber => Mathf.Max(0, currentWaveIndex + 1);
    public int TotalWaves => waveSet != null && waveSet.Waves != null ? waveSet.Waves.Count : 0;
    public int AliveCount => aliveEnemies.Count;
    public bool AllWavesCleared => allWavesCleared;

    public event Action OnWaveStateChanged;
    public event Action<string> OnWaveBanner;

    void Awake()
    {
        inactiveStagingRoot = new GameObject("Cap1WaveStaging");
        inactiveStagingRoot.SetActive(false);
    }

    void Start()
    {
        if (extractionPoint != null)
            extractionPoint.SetUnlocked(false);

        if (waveSet == null || waveSet.Waves == null || waveSet.Waves.Count == 0)
        {
            CompleteAllWaves();
            return;
        }

        if (!waitForCombatRoomEntry)
        {
            combatStarted = true;
            QueueNextWave();
        }
        else
        {
            OnWaveBanner?.Invoke("Avanza hacia la Sala de Combate para iniciar el asalto.");
            OnWaveStateChanged?.Invoke();
        }
    }

    void Update()
    {
        if (allWavesCleared)
            return;

        var mgr = Cap1RunManager.Instance;
        if (mgr != null && (mgr.Session.IsGameOver || mgr.Session.IsChapterCompleted))
            return;

        if (!combatStarted)
        {
            if (player == null)
                player = FindAnyObjectByType<Cap1GroundPlayerController>();
            if (player != null && player.transform.position.z >= combatRoomEntryZ)
            {
                combatStarted = true;
                QueueNextWave();
            }
            return;
        }

        if (!waitingForNextWave)
            return;

        waveDelayTimer -= Time.deltaTime;
        if (waveDelayTimer <= 0f)
        {
            waitingForNextWave = false;
            SpawnCurrentWave();
        }
    }

    void QueueNextWave()
    {
        currentWaveIndex++;
        if (currentWaveIndex >= TotalWaves)
        {
            CompleteAllWaves();
            return;
        }

        var wave = waveSet.Waves[currentWaveIndex];
        waveDelayTimer = Mathf.Max(0.4f, wave.delayBeforeWave);
        waitingForNextWave = true;
        OnWaveBanner?.Invoke($"Preparando {wave.waveTitle} ({currentWaveIndex + 1}/{TotalWaves})...");
        OnWaveStateChanged?.Invoke();
    }

    void SpawnCurrentWave()
    {
        var wave = waveSet.Waves[currentWaveIndex];
        var shuffledIndices = BuildShuffledPadIndices();
        int padCursor = 0;

        for (int i = 0; i < wave.enemies.Count; i++)
        {
            var entry = wave.enemies[i];
            if (entry == null) continue;

            for (int c = 0; c < entry.count; c++)
            {
                int padIdx = shuffledIndices.Count > 0
                    ? shuffledIndices[padCursor % shuffledIndices.Count]
                    : padCursor;
                padCursor++;

                Vector3 pos = GetSpawnPosition(padIdx, padCursor / Mathf.Max(1, shuffledIndices.Count));
                var enemy = SpawnEnemy(entry, pos);
                if (enemy != null)
                {
                    enemy.OnDied += HandleEnemyDied;
                    aliveEnemies.Add(enemy);
                }
            }
        }

        OnWaveBanner?.Invoke($"{wave.waveTitle} · {aliveEnemies.Count} enemigos teletransportándose");
        OnWaveStateChanged?.Invoke();

        if (aliveEnemies.Count == 0)
            QueueNextWave();
    }

    List<int> BuildShuffledPadIndices()
    {
        var list = new List<int>();
        if (spawnPoints == null) return list;
        for (int i = 0; i < spawnPoints.Length; i++)
            list.Add(i);
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
        return list;
    }

    Vector3 GetSpawnPosition(int index, int ringOffset)
    {
        if (spawnPoints != null && spawnPoints.Length > 0)
        {
            var t = spawnPoints[index % spawnPoints.Length];
            if (t != null)
            {
                float jitterRadius = ringOffset > 0 ? 1.6f : 0.45f;
                Vector2 jitter = UnityEngine.Random.insideUnitCircle * jitterRadius;
                return new Vector3(t.position.x + jitter.x, 0.15f, t.position.z + jitter.y);
            }
        }

        float angle = index * 1.1f;
        return new Vector3(Mathf.Cos(angle) * 10f, 0.15f, 2f + Mathf.Sin(angle) * 8f);
    }

    Cap1GroundEnemy SpawnEnemy(Cap1WaveSetDefinition.EnemySpawnEntry entry, Vector3 pos)
    {
        GameObject go;
        if (entry.enemyPrefab != null)
        {
            // Instanciar bajo raíz inactiva para que scripts legacy nunca ejecuten Awake/OnEnable
            go = Instantiate(entry.enemyPrefab, pos, Quaternion.identity, inactiveStagingRoot.transform);
            StripLegacyEnemyScripts(go);
            go.transform.SetParent(null, true);
            go.SetActive(true);
        }
        else
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.transform.position = pos + Vector3.up;
        }

        var cc = go.GetComponent<CharacterController>();
        if (cc == null)
        {
            cc = go.AddComponent<CharacterController>();
            cc.height = 1.9f;
            cc.radius = 0.45f;
            cc.center = new Vector3(0f, 0.95f, 0f);
        }

        var enemy = go.GetComponent<Cap1GroundEnemy>() ?? go.AddComponent<Cap1GroundEnemy>();
        enemy.Configure(entry.hp, entry.speed, entry.damage, entry.isRanged, entry.creditReward, enemyProjectileMaterial);
        enemy.SetSpawnDelay(0.95f);

        var materialize = go.AddComponent<Cap1SpawnMaterializeEffect>();
        materialize.Begin(0.95f);

        return enemy;
    }

    static void StripLegacyEnemyScripts(GameObject go)
    {
        var behaviours = go.GetComponentsInChildren<MonoBehaviour>(true);
        for (int i = 0; i < behaviours.Length; i++)
        {
            if (behaviours[i] != null)
            {
                behaviours[i].enabled = false;
                DestroyImmediate(behaviours[i]);
            }
        }
    }

    void HandleEnemyDied(Cap1GroundEnemy enemy)
    {
        aliveEnemies.Remove(enemy);
        OnWaveStateChanged?.Invoke();

        if (aliveEnemies.Count == 0 && !waitingForNextWave && !allWavesCleared)
            QueueNextWave();
    }

    void CompleteAllWaves()
    {
        if (allWavesCleared) return;
        allWavesCleared = true;

        var mgr = Cap1RunManager.Instance;
        if (mgr != null && waveSet != null)
        {
            if (waveSet.CompletionCredits > 0)
                mgr.Session.AddCredits(waveSet.CompletionCredits);
            if (waveSet.BonusResource != null && waveSet.BonusResourceAmount > 0)
                mgr.Session.AddResource(waveSet.BonusResource, waveSet.BonusResourceAmount);
        }

        if (treasureGate != null)
            treasureGate.OpenGate();

        if (extractionPoint != null)
            extractionPoint.SetUnlocked(true);

        OnWaveBanner?.Invoke("¡Oleadas completadas! Puerta de tesoros abierta y extracción disponible.");
        OnWaveStateChanged?.Invoke();
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (waveSet == null)
        {
            waveSet = UnityEditor.AssetDatabase.LoadAssetAtPath<Cap1WaveSetDefinition>(
                "Assets/Overborne/Gameplay/Content/Cap1/Cap1_WaveSet_Ruinas.asset");
        }
    }
#endif
}
