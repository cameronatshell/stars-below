using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Generates a handful of placeholder FactionDefinition assets plus a populated
/// FactionDatabase, so reputation UI and narrative systems have data to bind to before
/// real content exists. Safe to re-run.
/// </summary>
public static class FactionSampleGenerator
{
    private const string RootFolder = "Assets/Factions";
    private const string DatabaseAssetPath = "Assets/Factions/FactionDatabase.asset";

    private struct SampleFaction
    {
        public string factionId;
        public string displayName;
        public string description;

        public SampleFaction(string factionId, string displayName, string description)
        {
            this.factionId = factionId;
            this.displayName = displayName;
            this.description = description;
        }
    }

    private static readonly SampleFaction[] sampleFactions =
    {
        new SampleFaction(
            "deepwardens",
            "The Deepwardens",
            "Guardians of the lower shafts who believe the deep places must be tended, not plundered."),
        new SampleFaction(
            "ash_nomads",
            "Ash Nomads",
            "Wanderers who drift between surface ruins, trading salvage and rumors for safe passage."),
        new SampleFaction(
            "chrome_choir",
            "Chrome Choir",
            "A cult of augmented true-believers convinced the old machines are singing to them."),
    };

    [MenuItem("Devolve/Generate Faction Samples")]
    private static void GenerateFactionSamples()
    {
        EnsureFolders();

        var factions = new List<FactionDefinition>();
        for (int i = 0; i < sampleFactions.Length; i++)
            factions.Add(CreateOrUpdateFaction(sampleFactions[i]));

        FactionDatabase database = BuildDatabase(factions);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Selection.activeObject = database;

        Debug.Log($"FactionSampleGenerator: generated {factions.Count} factions into {RootFolder} and database at {DatabaseAssetPath}.");
    }

    private static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder(RootFolder))
            AssetDatabase.CreateFolder("Assets", "Factions");
    }

    private static FactionDefinition CreateOrUpdateFaction(SampleFaction sample)
    {
        string assetPath = $"{RootFolder}/{sample.factionId}.asset";

        FactionDefinition faction = AssetDatabase.LoadAssetAtPath<FactionDefinition>(assetPath);
        if (faction == null)
        {
            faction = ScriptableObject.CreateInstance<FactionDefinition>();
            AssetDatabase.CreateAsset(faction, assetPath);
        }

        faction.factionId = sample.factionId;
        faction.displayName = sample.displayName;
        faction.description = sample.description;

        EditorUtility.SetDirty(faction);
        return faction;
    }

    private static FactionDatabase BuildDatabase(List<FactionDefinition> factions)
    {
        var database = AssetDatabase.LoadAssetAtPath<FactionDatabase>(DatabaseAssetPath);
        if (database == null)
        {
            database = ScriptableObject.CreateInstance<FactionDatabase>();
            AssetDatabase.CreateAsset(database, DatabaseAssetPath);
        }

        database.factions.Clear();
        database.factions.AddRange(factions);

        EditorUtility.SetDirty(database);
        return database;
    }
}
