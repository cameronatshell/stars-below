using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Runtime quest tracker. Holds per-quest status and per-quest objective completion,
/// and raises events for journal UI / narrative systems to bind to. Quest content
/// (titles, descriptions, objectives) lives in <see cref="QuestDatabase"/> /
/// <see cref="QuestDefinition"/>; this service only tracks runtime progress.
/// </summary>
public class QuestLog : MonoBehaviour
{
    public static QuestLog Instance { get; private set; }

    [Header("Configuration")]
    [Tooltip("Database of all quest definitions known to the game.")]
    [SerializeField] private QuestDatabase database;

    /// <summary>Fires with the questId when a quest transitions to Active.</summary>
    public event Action<string> OnQuestStarted;

    /// <summary>Fires with the questId when an objective on that quest is completed.</summary>
    public event Action<string> OnQuestUpdated;

    /// <summary>Fires with the questId when a quest transitions to Completed.</summary>
    public event Action<string> OnQuestCompleted;

    /// <summary>Fires with the questId when a quest transitions to Failed.</summary>
    public event Action<string> OnQuestFailed;

    private readonly Dictionary<string, QuestStatus> questStates = new Dictionary<string, QuestStatus>();
    private readonly Dictionary<string, HashSet<string>> completedObjectives = new Dictionary<string, HashSet<string>>();

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
    }

    /// <summary>Marks a quest Active. No-op (with a warning) for unknown quest ids.</summary>
    public void StartQuest(string questId)
    {
        if (!TryGetDefinition(questId, out _)) return;

        questStates[questId] = QuestStatus.Active;
        OnQuestStarted?.Invoke(questId);
    }

    /// <summary>
    /// Marks an objective complete for the given quest. Auto-completes the quest
    /// (and raises <see cref="OnQuestCompleted"/>) once every objective is done.
    /// Returns false for unknown quest/objective ids, or if the quest isn't
    /// currently Active (objectives can only progress on an Active quest).
    /// </summary>
    public bool CompleteObjective(string questId, string objectiveId)
    {
        if (!TryGetDefinition(questId, out QuestDefinition definition)) return false;

        if (GetStatus(questId) != QuestStatus.Active)
        {
            Debug.LogWarning($"QuestLog: quest \"{questId}\" is not Active; cannot complete objective \"{objectiveId}\".");
            return false;
        }

        if (!HasObjective(definition, objectiveId))
        {
            Debug.LogWarning($"QuestLog: quest \"{questId}\" has no objective \"{objectiveId}\".");
            return false;
        }

        if (!completedObjectives.TryGetValue(questId, out HashSet<string> completed))
        {
            completed = new HashSet<string>();
            completedObjectives[questId] = completed;
        }

        completed.Add(objectiveId);
        OnQuestUpdated?.Invoke(questId);

        if (AreAllObjectivesComplete(definition, completed))
            CompleteQuest(questId);

        return true;
    }

    /// <summary>Marks a quest Completed. No-op (with a warning) for unknown quest ids.</summary>
    public void CompleteQuest(string questId)
    {
        if (!TryGetDefinition(questId, out _)) return;

        questStates[questId] = QuestStatus.Completed;
        OnQuestCompleted?.Invoke(questId);
    }

    /// <summary>Marks a quest Failed. No-op (with a warning) for unknown quest ids.</summary>
    public void FailQuest(string questId)
    {
        if (!TryGetDefinition(questId, out _)) return;

        questStates[questId] = QuestStatus.Failed;
        OnQuestFailed?.Invoke(questId);
    }

    /// <summary>Returns the current status of a quest, or NotStarted for unknown/untracked quest ids.</summary>
    public QuestStatus GetStatus(string questId)
    {
        if (!TryGetDefinition(questId, out _)) return QuestStatus.NotStarted;

        return questStates.TryGetValue(questId, out QuestStatus status) ? status : QuestStatus.NotStarted;
    }

    /// <summary>Returns whether the given objective on the given quest has been completed.</summary>
    public bool IsObjectiveComplete(string questId, string objectiveId)
    {
        return completedObjectives.TryGetValue(questId, out HashSet<string> completed) && completed.Contains(objectiveId);
    }

    /// <summary>Returns the ids of all quests currently tracked as Active.</summary>
    public IEnumerable<string> GetActiveQuestIds()
    {
        foreach (KeyValuePair<string, QuestStatus> entry in questStates)
        {
            if (entry.Value == QuestStatus.Active)
                yield return entry.Key;
        }
    }

    /// <summary>Returns every tracked quest id and its status, regardless of state
    /// (Active, Completed, or Failed — quests that were never started aren't tracked
    /// at all, so they don't appear here). Intended for save/load capture.</summary>
    public IEnumerable<KeyValuePair<string, QuestStatus>> GetAllQuestStates()
    {
        foreach (KeyValuePair<string, QuestStatus> entry in questStates)
            yield return entry;
    }

    /// <summary>Returns the completed objective ids for <paramref name="questId"/>, or
    /// empty if the quest is unknown or has no completed objectives.</summary>
    public IEnumerable<string> GetCompletedObjectives(string questId)
    {
        if (!completedObjectives.TryGetValue(questId, out HashSet<string> completed))
            yield break;

        foreach (string objectiveId in completed)
            yield return objectiveId;
    }

    /// <summary>
    /// Bulk-restores a quest's status and completed objectives, as captured by
    /// <see cref="GetAllQuestStates"/> / <see cref="GetCompletedObjectives"/>. Unlike
    /// <see cref="StartQuest"/>/<see cref="CompleteObjective"/>/<see cref="CompleteQuest"/>,
    /// this sets state directly without any per-transition completion logic (no
    /// auto-complete-on-all-objectives-done, no <see cref="OnQuestCompleted"/> or
    /// <see cref="OnQuestFailed"/>) — it's a snapshot restore, not gameplay progress,
    /// so it should never re-trigger completion rewards/notifications. No-op (with a
    /// warning) for unknown quest ids. Objective ids in
    /// <paramref name="completedObjectiveIds"/> that don't exist on the quest's
    /// definition are silently dropped, mirroring <see cref="HasObjective"/>. Raises
    /// <see cref="OnQuestStarted"/> so journal-style UI registers the quest exists,
    /// and <see cref="OnQuestUpdated"/> if it has any completed objectives, so
    /// objective-progress UI refreshes to match.
    /// </summary>
    public void RestoreQuest(string questId, QuestStatus status, IEnumerable<string> completedObjectiveIds)
    {
        if (!TryGetDefinition(questId, out QuestDefinition definition)) return;

        questStates[questId] = status;

        var completed = new HashSet<string>();
        if (completedObjectiveIds != null)
        {
            foreach (string objectiveId in completedObjectiveIds)
            {
                if (HasObjective(definition, objectiveId))
                    completed.Add(objectiveId);
            }
        }
        completedObjectives[questId] = completed;

        OnQuestStarted?.Invoke(questId);
        if (completed.Count > 0)
            OnQuestUpdated?.Invoke(questId);
    }

    bool TryGetDefinition(string questId, out QuestDefinition definition)
    {
        if (database == null)
        {
            Debug.LogWarning("QuestLog: no QuestDatabase assigned.");
            definition = null;
            return false;
        }

        if (!database.TryGetQuest(questId, out definition))
        {
            Debug.LogWarning($"QuestLog: unknown quest id \"{questId}\".");
            return false;
        }

        return true;
    }

    static bool HasObjective(QuestDefinition definition, string objectiveId)
    {
        if (definition.objectives == null) return false;

        for (int i = 0; i < definition.objectives.Length; i++)
        {
            if (definition.objectives[i].objectiveId == objectiveId)
                return true;
        }

        return false;
    }

    static bool AreAllObjectivesComplete(QuestDefinition definition, HashSet<string> completed)
    {
        if (definition.objectives == null || definition.objectives.Length == 0) return false;

        for (int i = 0; i < definition.objectives.Length; i++)
        {
            if (!completed.Contains(definition.objectives[i].objectiveId))
                return false;
        }

        return true;
    }
}
