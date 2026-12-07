using UnityEngine;

// randomly generated loot at the start of the level
// every spawn point has a chance to get a random pickup, so each run is a bit different
public class LootSpawner : MonoBehaviour
{
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private LootEntry[] lootTable;
    [Range(0f, 1f)] [SerializeField] private float spawnChance = 0.75f;
    [SerializeField] private float randomOffset = 0.6f;   // moves the pickup a bit left/right

    void Start()
    {
        foreach (Transform point in spawnPoints)
        {
            if (Random.value > spawnChance) continue;

            Pickup prefab = LootDropper.PickRandom(lootTable);
            Vector3 pos = point.position + Vector3.right * Random.Range(-randomOffset, randomOffset);
            Instantiate(prefab, pos, Quaternion.identity, transform);
        }
    }

    void OnDrawGizmos()
    {
        if (spawnPoints == null) return;
        Gizmos.color = Color.yellow;
        foreach (Transform point in spawnPoints)
        {
            if (point != null) Gizmos.DrawWireCube(point.position, Vector3.one * 0.5f);
        }
    }
}
