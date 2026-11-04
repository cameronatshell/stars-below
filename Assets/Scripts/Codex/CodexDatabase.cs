using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "CodexDatabase", menuName = "Devolve/Codex Database")]
public class CodexDatabase : ScriptableObject
{
    [Tooltip("All codex entries known to the game.")]
    public List<CodexEntry> entries = new List<CodexEntry>();

    public bool TryGetEntry(string entryId, out CodexEntry entry)
    {
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i] != null && entries[i].entryId == entryId)
            {
                entry = entries[i];
                return true;
            }
        }

        entry = null;
        return false;
    }
}
