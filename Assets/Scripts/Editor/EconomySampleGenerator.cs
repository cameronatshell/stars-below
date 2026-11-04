using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Generates sample economy assets — a LootTable and two CraftingRecipes — wired up against
/// whatever ItemDefinitions already exist in the project's ItemDatabase, so the
/// currency/loot/crafting systems have real data to test against before hand-authored
/// content exists. Safe to re-run.
/// </summary>
public static class EconomySampleGenerator
{
    private const string RootFolder = "Assets/Economy";
    private const string LootTableAssetPath = "Assets/Economy/SampleLootTable.asset";
    private const string RecipeAlloyPath = "Assets/Economy/SampleCraftingRecipe_Alloy.asset";
    private const string RecipeSalvagePath = "Assets/Economy/SampleCraftingRecipe_Salvage.asset";

    private static readonly float[] lootWeights = { 50f, 25f, 15f, 10f };

    [MenuItem("Devolve/Generate Economy Samples")]
    private static void GenerateEconomySamples()
    {
        ItemDatabase database = FindItemDatabase();
        if (database == null)
        {
            Debug.LogWarning("EconomySampleGenerator: no ItemDatabase asset found in the project. Aborting.");
            return;
        }

        List<ItemDefinition> items = database.items;
        if (items == null || items.Count == 0)
        {
            Debug.LogWarning("EconomySampleGenerator: ItemDatabase has no items to sample from. Aborting.");
            return;
        }

        if (items.Count < 4)
            Debug.LogWarning($"EconomySampleGenerator: ItemDatabase only has {items.Count} item(s); sample assets will reuse entries as needed.");

        EnsureFolders();

        LootTable lootTable = BuildLootTable(items);
        CraftingRecipe recipeAlloy = BuildRecipe(RecipeAlloyPath, items,
            inputIndices: new[] { 0, 1 }, inputQuantities: new[] { 2, 1 },
            outputIndex: 2, outputQuantity: 1);
        CraftingRecipe recipeSalvage = BuildRecipe(RecipeSalvagePath, items,
            inputIndices: new[] { 3 }, inputQuantities: new[] { 3 },
            outputIndex: 4, outputQuantity: 2);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Selection.activeObject = lootTable;

        Debug.Log($"EconomySampleGenerator: generated 1 loot table ({lootTable.entries.Length} entries) and 2 crafting recipes " +
            $"('{recipeAlloy.name}', '{recipeSalvage.name}') into {RootFolder}, sampled from {items.Count} item(s) in {database.name}.");
    }

    private static ItemDatabase FindItemDatabase()
    {
        string[] guids = AssetDatabase.FindAssets("t:ItemDatabase");
        if (guids.Length == 0) return null;

        string path = AssetDatabase.GUIDToAssetPath(guids[0]);
        return AssetDatabase.LoadAssetAtPath<ItemDatabase>(path);
    }

    private static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder(RootFolder))
            AssetDatabase.CreateFolder("Assets", "Economy");
    }

    /// <summary>Cyclically indexes into <paramref name="items"/> so any item count (even 1) works.</summary>
    private static ItemDefinition ItemAt(List<ItemDefinition> items, int index)
    {
        return items[index % items.Count];
    }

    private static LootTable BuildLootTable(List<ItemDefinition> items)
    {
        LootTable table = AssetDatabase.LoadAssetAtPath<LootTable>(LootTableAssetPath);
        if (table == null)
        {
            table = ScriptableObject.CreateInstance<LootTable>();
            AssetDatabase.CreateAsset(table, LootTableAssetPath);
        }

        int entryCount = Mathf.Min(lootWeights.Length, items.Count);
        var entries = new LootEntry[entryCount];
        for (int i = 0; i < entryCount; i++)
        {
            entries[i] = new LootEntry
            {
                item = ItemAt(items, i),
                minQty = 1,
                maxQty = (i % 2 == 0) ? 1 : 3,
                weight = lootWeights[i],
            };
        }

        table.entries = entries;

        EditorUtility.SetDirty(table);
        return table;
    }

    private static CraftingRecipe BuildRecipe(string assetPath, List<ItemDefinition> items,
        int[] inputIndices, int[] inputQuantities, int outputIndex, int outputQuantity)
    {
        CraftingRecipe recipe = AssetDatabase.LoadAssetAtPath<CraftingRecipe>(assetPath);
        if (recipe == null)
        {
            recipe = ScriptableObject.CreateInstance<CraftingRecipe>();
            AssetDatabase.CreateAsset(recipe, assetPath);
        }

        var inputs = new Ingredient[inputIndices.Length];
        for (int i = 0; i < inputIndices.Length; i++)
        {
            inputs[i] = new Ingredient
            {
                item = ItemAt(items, inputIndices[i]),
                quantity = inputQuantities[i],
            };
        }

        recipe.inputs = inputs;
        recipe.output = ItemAt(items, outputIndex);
        recipe.outputQuantity = outputQuantity;

        EditorUtility.SetDirty(recipe);
        return recipe;
    }
}
