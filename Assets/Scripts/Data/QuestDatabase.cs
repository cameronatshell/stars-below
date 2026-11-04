using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "QuestDatabase", menuName = "Devolve/Quest Database")]
public class QuestDatabase : ScriptableObject
{
    [Tooltip("All quest definitions known to the game.")]
    public List<QuestDefinition> quests = new List<QuestDefinition>();

    public bool TryGetQuest(string questId, out QuestDefinition quest)
    {
        for (int i = 0; i < quests.Count; i++)
        {
            if (quests[i] != null && quests[i].questId == questId)
            {
                quest = quests[i];
                return true;
            }
        }

        quest = null;
        return false;
    }
}
