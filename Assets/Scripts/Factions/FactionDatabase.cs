using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Flat registry of every FactionDefinition known to the game, so UI, narrative, and
/// reputation code can resolve a stable factionId back to its definition.
/// </summary>
[CreateAssetMenu(fileName = "FactionDatabase", menuName = "Devolve/Faction Database")]
public class FactionDatabase : ScriptableObject
{
    [Tooltip("All faction definitions known to the game.")]
    public List<FactionDefinition> factions = new List<FactionDefinition>();

    public bool TryGetFaction(string factionId, out FactionDefinition faction)
    {
        for (int i = 0; i < factions.Count; i++)
        {
            if (factions[i] != null && factions[i].factionId == factionId)
            {
                faction = factions[i];
                return true;
            }
        }

        faction = null;
        return false;
    }
}
