using UnityEngine;

// one row of the loot table: which pickup and how likely it is
[System.Serializable]
public class LootEntry
{
    public Pickup prefab;
    public float weight = 1f;
}

// on enemies and crates: when they die/break there is a chance to drop a random pickup
public class LootDropper : MonoBehaviour
{
    [SerializeField] private LootEntry[] lootTable;
    [Range(0f, 1f)] [SerializeField] private float dropChance = 0.6f;

    public void Drop()
    {
        if (Random.value > dropChance) return;

        Pickup prefab = PickRandom(lootTable);
        if (prefab == null) return;

        Pickup pickup = Instantiate(prefab, transform.position + Vector3.up * 0.3f, Quaternion.identity);
        pickup.DropToGround();
    }

    // weighted random: bigger weight = more chance
    // e.g. weights 6,1,1 -> the first one comes 6 times more often
    public static Pickup PickRandom(LootEntry[] table)
    {
        if (table == null || table.Length == 0) return null;

        float total = 0f;
        foreach (LootEntry entry in table) total += entry.weight;

        float roll = Random.value * total;
        foreach (LootEntry entry in table)
        {
            roll -= entry.weight;
            if (roll <= 0f) return entry.prefab;
        }
        return table[table.Length - 1].prefab;
    }
}
