using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Generates 10 placeholder QuestDefinition assets plus a populated QuestDatabase,
/// so journal UI and narrative systems have data to bind to before real content
/// exists. Safe to re-run.
/// </summary>
public static class PlaceholderQuestGenerator
{
    private const string RootFolder = "Assets/Quests";
    private const string DatabaseAssetPath = "Assets/Quests/QuestDatabase.asset";
    private const int QuestCount = 10;

    private static readonly string[] questNouns =
    {
        "Signal", "Lantern", "Cave-In", "Old Vein", "Broken Winch",
        "Sunken Shaft", "Rusted Gate", "Deep Echo", "Lost Miner", "Cold Well",
    };

    [MenuItem("Devolve/Generate Placeholder Quests")]
    private static void GeneratePlaceholderQuests()
    {
        EnsureFolders();

        var quests = new List<QuestDefinition>();
        for (int i = 1; i <= QuestCount; i++)
            quests.Add(CreateOrUpdateQuest(i));

        QuestDatabase database = BuildDatabase(quests);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Selection.activeObject = database;

        Debug.Log($"PlaceholderQuestGenerator: generated {quests.Count} quests into {RootFolder} and database at {DatabaseAssetPath}.");
    }

    private static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder(RootFolder))
            AssetDatabase.CreateFolder("Assets", "Quests");
    }

    private static QuestDefinition CreateOrUpdateQuest(int index)
    {
        string questId = $"quest_{index:00}";
        string assetPath = $"{RootFolder}/{questId}.asset";
        string noun = questNouns[(index - 1) % questNouns.Length];

        QuestDefinition quest = AssetDatabase.LoadAssetAtPath<QuestDefinition>(assetPath);
        if (quest == null)
        {
            quest = ScriptableObject.CreateInstance<QuestDefinition>();
            AssetDatabase.CreateAsset(quest, assetPath);
        }

        quest.questId = questId;
        quest.title = $"The {noun}";
        quest.description = $"Placeholder quest #{index}: investigate the {noun.ToLowerInvariant()} deep in the shafts and report back.";
        quest.objectives = BuildObjectives(index, noun);
        quest.rewardSummary = $"Placeholder reward: {index * 10} scrip and a lead on the {noun.ToLowerInvariant()}'s origin.";

        EditorUtility.SetDirty(quest);
        return quest;
    }

    private static QuestObjective[] BuildObjectives(int index, string noun)
    {
        int objectiveCount = 2 + (index % 2); // alternate between 2 and 3 objectives

        var objectives = new QuestObjective[objectiveCount];
        objectives[0] = new QuestObjective { objectiveId = "obj_1", description = $"Locate the {noun.ToLowerInvariant()}." };
        objectives[1] = new QuestObjective { objectiveId = "obj_2", description = $"Investigate the {noun.ToLowerInvariant()} and gather evidence." };
        if (objectiveCount > 2)
            objectives[2] = new QuestObjective { objectiveId = "obj_3", description = "Report back to the quest giver." };

        return objectives;
    }

    private static QuestDatabase BuildDatabase(List<QuestDefinition> quests)
    {
        var database = AssetDatabase.LoadAssetAtPath<QuestDatabase>(DatabaseAssetPath);
        if (database == null)
        {
            database = ScriptableObject.CreateInstance<QuestDatabase>();
            AssetDatabase.CreateAsset(database, DatabaseAssetPath);
        }

        database.quests.Clear();
        database.quests.AddRange(quests);

        EditorUtility.SetDirty(database);
        return database;
    }
}
