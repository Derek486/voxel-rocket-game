using UnityEngine;

public sealed class PlaygroundEnemySlot : MonoBehaviour
{
    [SerializeField] GroundEnemy prefab;
    [SerializeField] bool spawnOnStart = true;
    public bool SpawnOnStart => spawnOnStart;
    public string Variant => prefab.TypeName;
    public EnemyRank[] AvailableRanks => prefab.AvailableRanks;
    public bool UsesProjectiles => prefab.UsesProjectiles;
    public EnemyRank SelectedRank { get; private set; }
    public GroundEnemy Enemy { get; private set; }

    public void SelectRank(EnemyRank rank)
    {
        SelectedRank = rank;
        if (Enemy != null && Enemy.gameObject.activeSelf) Enemy.SetRank(rank);
    }

    public void Spawn(CrewSession crew, bool ai)
    {
        if (Enemy == null)
            Enemy = Instantiate(prefab, transform.position, transform.rotation, transform);
        else
        {
            Enemy.gameObject.SetActive(true);
            Enemy.ResetEnemy();
        }
        if (SelectedRank != 0) Enemy.SetRank(SelectedRank);
        else SelectedRank = Enemy.Rank;
        Enemy.SetTarget(crew);
        Enemy.SetAI(ai);
    }

    public void Defeat()
    {
        if (Enemy != null && Enemy.gameObject.activeSelf) DamageSystem.Apply(Enemy.Actor, int.MaxValue);
    }

    public void Remove()
    {
        if (Enemy == null) return;
        Enemy.ResetEnemy();
        Enemy.gameObject.SetActive(false);
    }
}
