using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Generates 4 placeholder CodexEntry assets spanning Bestiary/Lore categories, plus a
/// populated CodexDatabase, so the codex/bestiary UI has data to bind to before real
/// content exists. Safe to re-run.
/// </summary>
public static class CodexSampleGenerator
{
    private const string RootFolder = "Assets/Codex";
    private const string DatabaseAssetPath = "Assets/Codex/CodexDatabase.asset";

    private class EntrySpec
    {
        public readonly string entryId;
        public readonly string title;
        public readonly string body;
        public readonly string category;

        public EntrySpec(string entryId, string title, string body, string category)
        {
            this.entryId = entryId;
            this.title = title;
            this.body = body;
            this.category = category;
        }
    }

    [MenuItem("Devolve/Generate Codex Samples")]
    private static void GenerateCodexSamples()
    {
        EnsureFolders();

        EntrySpec[] specs = BuildSpecs();
        var entries = new List<CodexEntry>();
        for (int i = 0; i < specs.Length; i++)
            entries.Add(CreateOrUpdateEntry(specs[i]));

        CodexDatabase database = BuildDatabase(entries);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Selection.activeObject = database;

        Debug.Log($"CodexSampleGenerator: generated {entries.Count} codex entries into {RootFolder} and database at {DatabaseAssetPath}.");
    }

    private static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder(RootFolder))
            AssetDatabase.CreateFolder("Assets", "Codex");
    }

    private static EntrySpec[] BuildSpecs()
    {
        return new[]
        {
            new EntrySpec("bestiary_tick", "Tick",
                "A skittering, chitin-plated pest drawn to warmth and motion. Rarely dangerous alone, but their bites fester if left untreated.",
                "Bestiary"),

            new EntrySpec("bestiary_deep_lurker", "Deep Lurker",
                "Something pale and long-limbed that clings to shaft ceilings below the lantern line. Miners who've seen one rarely agree on what it looked like.",
                "Bestiary"),

            new EntrySpec("lore_the_collapse", "The Collapse",
                "Decades ago the lower shafts fell silent overnight. Official records blame a structural failure; the miners who worked them tell a very different story.",
                "Lore"),

            new EntrySpec("lore_lantern_line", "The Lantern Line",
                "An informal boundary marking how deep sanctioned lantern-oil shipments reach. Below it, you're on your own light.",
                "Lore"),
        };
    }

    private static CodexEntry CreateOrUpdateEntry(EntrySpec spec)
    {
        string assetPath = $"{RootFolder}/{spec.entryId}.asset";

        CodexEntry entry = AssetDatabase.LoadAssetAtPath<CodexEntry>(assetPath);
        if (entry == null)
        {
            entry = ScriptableObject.CreateInstance<CodexEntry>();
            AssetDatabase.CreateAsset(entry, assetPath);
        }

        entry.entryId = spec.entryId;
        entry.title = spec.title;
        entry.body = spec.body;
        entry.category = spec.category;

        EditorUtility.SetDirty(entry);
        return entry;
    }

    private static CodexDatabase BuildDatabase(List<CodexEntry> entries)
    {
        var database = AssetDatabase.LoadAssetAtPath<CodexDatabase>(DatabaseAssetPath);
        if (database == null)
        {
            database = ScriptableObject.CreateInstance<CodexDatabase>();
            AssetDatabase.CreateAsset(database, DatabaseAssetPath);
        }

        database.entries.Clear();
        database.entries.AddRange(entries);

        EditorUtility.SetDirty(database);
        return database;
    }
}
