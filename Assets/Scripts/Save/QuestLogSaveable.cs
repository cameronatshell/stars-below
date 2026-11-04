using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Adapts the <see cref="QuestLog"/> singleton to <see cref="ISaveable"/> by
/// capturing every tracked quest (any status: Active, Completed, or Failed) along
/// with its completed objective ids, and restoring each exactly via
/// <see cref="QuestLog.RestoreQuest"/>.
/// </summary>
public class QuestLogSaveable : MonoBehaviour, ISaveable
{
    public string SaveKey => "QuestLog";

    void OnEnable()
    {
        if (SaveManager.Instance != null)
            SaveManager.Instance.Register(this);
    }

    void OnDisable()
    {
        if (SaveManager.Instance != null)
            SaveManager.Instance.Unregister(this);
    }

    /// <summary>Captures every tracked quest's id, status, and completed objective ids.</summary>
    public string CaptureState()
    {
        var data = new QuestLogData { quests = new List<QuestEntry>() };

        if (QuestLog.Instance != null)
        {
            foreach (KeyValuePair<string, QuestStatus> quest in QuestLog.Instance.GetAllQuestStates())
            {
                var entry = new QuestEntry { questId = quest.Key, status = quest.Value, completedObjectiveIds = new List<string>() };
                foreach (string objectiveId in QuestLog.Instance.GetCompletedObjectives(quest.Key))
                    entry.completedObjectiveIds.Add(objectiveId);

                data.quests.Add(entry);
            }
        }

        return JsonUtility.ToJson(data);
    }

    /// <summary>Restores every saved quest's status and completed objectives exactly via <see cref="QuestLog.RestoreQuest"/>.</summary>
    public void RestoreState(string state)
    {
        if (string.IsNullOrEmpty(state)) return;

        if (QuestLog.Instance == null)
        {
            Debug.LogWarning("QuestLogSaveable: no QuestLog in scene; cannot restore.", this);
            return;
        }

        QuestLogData data = JsonUtility.FromJson<QuestLogData>(state);
        if (data?.quests == null) return;

        for (int i = 0; i < data.quests.Count; i++)
        {
            QuestEntry entry = data.quests[i];
            QuestLog.Instance.RestoreQuest(entry.questId, entry.status, entry.completedObjectiveIds);
        }
    }

    [Serializable]
    private class QuestEntry
    {
        public string questId;
        public QuestStatus status;
        public List<string> completedObjectiveIds;
    }

    [Serializable]
    private class QuestLogData
    {
        public List<QuestEntry> quests;
    }
}
