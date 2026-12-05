using UnityEngine;

public sealed class PlaygroundEnemySlot : MonoBehaviour
{
    [SerializeField] GroundEnemy prefab;
    [SerializeField] bool spawnOnStart = true;
    public bool SpawnOnStart => spawnOnStart;
    public string Variant => prefab.name;
    public GroundEnemy Enemy { get; private set; }

    public void Spawn(CrewSession crew, bool ai)
    {
        if (Enemy == null)
            Enemy = Instantiate(prefab, transform.position, transform.rotation, transform);
        else
        {
            Enemy.gameObject.SetActive(true);
            Enemy.ResetEnemy();
        }
        Enemy.SetTarget(crew);
        Enemy.SetAI(ai);
    }

    public void Remove()
    {
        if (Enemy == null) return;
        Enemy.ResetEnemy();
        Enemy.gameObject.SetActive(false);
    }
}
