using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Generates 12 placeholder ItemDefinition assets spanning weapons, armor,
/// consumables, and materials, plus a populated ItemDatabase, so inventory/equipment
/// UI has data to bind to before real content exists. Safe to re-run.
/// </summary>
public static class PlaceholderItemGenerator
{
    private const string RootFolder = "Assets/Items";
    private const string DatabaseAssetPath = "Assets/Items/ItemDatabase.asset";

    private class ItemSpec
    {
        public readonly string displayName;
        public readonly string description;
        public readonly ItemType itemType;
        public readonly int maxStack;
        public readonly EquipmentSlot equipSlot;
        public readonly EquippedModifier[] modifiers;

        public ItemSpec(string displayName, string description, ItemType itemType, int maxStack,
            EquipmentSlot equipSlot, EquippedModifier[] modifiers)
        {
            this.displayName = displayName;
            this.description = description;
            this.itemType = itemType;
            this.maxStack = maxStack;
            this.equipSlot = equipSlot;
            this.modifiers = modifiers;
        }
    }

    [MenuItem("Devolve/Generate Placeholder Items")]
    private static void GeneratePlaceholderItems()
    {
        EnsureFolders();

        ItemSpec[] specs = BuildSpecs();
        var items = new List<ItemDefinition>();
        for (int i = 0; i < specs.Length; i++)
            items.Add(CreateOrUpdateItem(i + 1, specs[i]));

        ItemDatabase database = BuildDatabase(items);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Selection.activeObject = database;

        Debug.Log($"PlaceholderItemGenerator: generated {items.Count} items into {RootFolder} and database at {DatabaseAssetPath}.");
    }

    private static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder(RootFolder))
            AssetDatabase.CreateFolder("Assets", "Items");
    }

    private static ItemSpec[] BuildSpecs()
    {
        return new[]
        {
            // Weapons — MainHand, Strength/Agility modifiers.
            new ItemSpec("Rusted Shortsword", "A pitted blade that has seen better days. Still cuts.",
                ItemType.Weapon, 1, EquipmentSlot.MainHand,
                new[] { Mod(AttributeType.Strength, 2f, StatModifierType.Flat) }),

            new ItemSpec("Bent Pipe Wrench", "Scavenged maintenance tool, swung in anger. Heavy but clumsy.",
                ItemType.Weapon, 1, EquipmentSlot.MainHand,
                new[]
                {
                    Mod(AttributeType.Strength, 3f, StatModifierType.Flat),
                    Mod(AttributeType.Agility, -1f, StatModifierType.Flat),
                }),

            new ItemSpec("Miner's Pick", "Balanced for digging, passable for fighting.",
                ItemType.Weapon, 1, EquipmentSlot.MainHand,
                new[]
                {
                    Mod(AttributeType.Strength, 1f, StatModifierType.Flat),
                    Mod(AttributeType.Agility, 2f, StatModifierType.Flat),
                }),

            // Armor — Head/Body/OffHand/Accessory, Toughness (and one Willpower) modifiers.
            new ItemSpec("Cracked Helm", "Dented headgear that still turns a glancing blow.",
                ItemType.Armor, 1, EquipmentSlot.Head,
                new[] { Mod(AttributeType.Toughness, 2f, StatModifierType.Flat) }),

            new ItemSpec("Patched Coat", "Layered scrap padding sewn into a work coat.",
                ItemType.Armor, 1, EquipmentSlot.Body,
                new[] { Mod(AttributeType.Toughness, 3f, StatModifierType.Flat) }),

            new ItemSpec("Salvage Buckler", "A shield hammered from a hull plate.",
                ItemType.Armor, 1, EquipmentSlot.OffHand,
                new[] { Mod(AttributeType.Toughness, 2f, StatModifierType.Flat) }),

            new ItemSpec("Tarnished Ring", "An old signet ring, its crest worn smooth.",
                ItemType.Armor, 1, EquipmentSlot.Accessory,
                new[] { Mod(AttributeType.Willpower, 2f, StatModifierType.Flat) }),

            // Consumables — stackable, no equip slot.
            new ItemSpec("Stim Injector", "A single-use injector that steadies shaking hands.",
                ItemType.Consumable, 10, EquipmentSlot.None, System.Array.Empty<EquippedModifier>()),

            new ItemSpec("Ration Pack", "Dense, flavorless, and reliably edible.",
                ItemType.Consumable, 10, EquipmentSlot.None, System.Array.Empty<EquippedModifier>()),

            new ItemSpec("Oxygen Canister", "Compressed air for the deepest shafts.",
                ItemType.Consumable, 10, EquipmentSlot.None, System.Array.Empty<EquippedModifier>()),

            // Materials / Misc — stackable, no equip slot.
            new ItemSpec("Scrap Metal", "Twisted offcuts, useful to someone with a forge.",
                ItemType.Material, 50, EquipmentSlot.None, System.Array.Empty<EquippedModifier>()),

            new ItemSpec("Broken Trinket", "A small mechanism, purpose unknown.",
                ItemType.Misc, 20, EquipmentSlot.None, System.Array.Empty<EquippedModifier>()),
        };
    }

    private static EquippedModifier Mod(AttributeType target, float value, StatModifierType type)
    {
        return new EquippedModifier { target = target, value = value, type = type };
    }

    private static ItemDefinition CreateOrUpdateItem(int index, ItemSpec spec)
    {
        string itemId = $"item_{index:00}";
        string assetPath = $"{RootFolder}/{itemId}.asset";

        ItemDefinition item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(assetPath);
        if (item == null)
        {
            item = ScriptableObject.CreateInstance<ItemDefinition>();
            AssetDatabase.CreateAsset(item, assetPath);
        }

        item.itemId = itemId;
        item.displayName = spec.displayName;
        item.description = spec.description;
        item.icon = null;
        item.itemType = spec.itemType;
        item.maxStack = spec.maxStack;
        item.equipSlot = spec.equipSlot;
        item.equippedModifiers = spec.modifiers;

        EditorUtility.SetDirty(item);
        return item;
    }

    private static ItemDatabase BuildDatabase(List<ItemDefinition> items)
    {
        var database = AssetDatabase.LoadAssetAtPath<ItemDatabase>(DatabaseAssetPath);
        if (database == null)
        {
            database = ScriptableObject.CreateInstance<ItemDatabase>();
            AssetDatabase.CreateAsset(database, DatabaseAssetPath);
        }

        database.items.Clear();
        database.items.AddRange(items);

        EditorUtility.SetDirty(database);
        return database;
    }
}
