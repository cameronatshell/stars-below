using UnityEngine;

/// <summary>
/// A single weighted possibility within a <see cref="LootTable"/>: an item, an inclusive
/// quantity range, and a relative weight used during the weighted roll.
/// </summary>
[System.Serializable]
public struct LootEntry
{
    [Tooltip("Item granted if this entry is rolled.")]
    public ItemDefinition item;

    [Tooltip("Minimum quantity granted (inclusive).")]
    public int minQty;

    [Tooltip("Maximum quantity granted (inclusive).")]
    public int maxQty;

    [Tooltip("Relative chance of this entry being picked, versus the sum of every entry's weight. Entries with a weight <= 0 are never picked.")]
    public float weight;
}

/// <summary>
/// Authored table of weighted loot possibilities, rolled to grant items directly into an
/// <see cref="Inventory"/>. Rolls are deterministic given the same <see cref="System.Random"/>
/// seed and call sequence, so drops can be reproduced and tested. Weight is relative — only
/// the ratio between entries' weights matters, not their absolute values.
/// </summary>
[CreateAssetMenu(fileName = "LootTable", menuName = "Devolve/Loot Table")]
public class LootTable : ScriptableObject
{
    [Tooltip("Weighted possibilities this table can roll.")]
    public LootEntry[] entries;

    /// <summary>
    /// Rolls one entry from <see cref="entries"/>, weighted by <see cref="LootEntry.weight"/>,
    /// and picks a uniform-random quantity within its inclusive range. Returns false (with
    /// default outputs) if the table is empty, every entry has a weight &lt;= 0, or the picked
    /// entry has no item assigned.
    /// </summary>
    public bool TryRoll(System.Random rng, out ItemDefinition item, out int qty)
    {
        item = null;
        qty = 0;

        if (rng == null || entries == null || entries.Length == 0)
            return false;

        float totalWeight = 0f;
        for (int i = 0; i < entries.Length; i++)
        {
            if (entries[i].weight > 0f)
                totalWeight += entries[i].weight;
        }

        if (totalWeight <= 0f)
            return false;

        double roll = rng.NextDouble() * totalWeight;
        float cumulative = 0f;

        for (int i = 0; i < entries.Length; i++)
        {
            if (entries[i].weight <= 0f) continue;

            cumulative += entries[i].weight;
            if (roll > cumulative) continue;

            LootEntry entry = entries[i];
            int min = Mathf.Min(entry.minQty, entry.maxQty);
            int max = Mathf.Max(entry.minQty, entry.maxQty);

            item = entry.item;
            qty = rng.Next(min, max + 1);
            return item != null && qty > 0;
        }

        return false;
    }

    /// <summary>
    /// Rolls this table <paramref name="rolls"/> times and adds every successful result
    /// directly into <paramref name="inv"/>. Individual failed rolls (e.g. an empty table, or
    /// a matched entry with no item) are skipped rather than aborting the remaining rolls.
    /// </summary>
    public void RollInto(Inventory inv, System.Random rng, int rolls)
    {
        if (inv == null || rng == null) return;

        for (int i = 0; i < rolls; i++)
        {
            if (TryRoll(rng, out ItemDefinition item, out int qty))
                inv.AddItem(item, qty);
        }
    }
}
