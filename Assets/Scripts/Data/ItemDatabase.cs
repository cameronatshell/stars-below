using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Flat registry of every ItemDefinition known to the game, so UI and save/load code
/// can resolve a stable itemId back to its definition.
/// </summary>
[CreateAssetMenu(fileName = "ItemDatabase", menuName = "Devolve/Item Database")]
public class ItemDatabase : ScriptableObject
{
    [Tooltip("All item definitions known to the game.")]
    public List<ItemDefinition> items = new List<ItemDefinition>();

    public bool TryGetItem(string itemId, out ItemDefinition item)
    {
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i] != null && items[i].itemId == itemId)
            {
                item = items[i];
                return true;
            }
        }

        item = null;
        return false;
    }
}
