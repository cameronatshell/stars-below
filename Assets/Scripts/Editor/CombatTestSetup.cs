using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// One-click wiring for the tick-based combat POC: adds the required combat
/// components to the tagged Player (CharacterStats/Health/MeleeAttacker, plus
/// Inventory/Equipment/Interactor and their Inventory/Stats/Equipment saveables,
/// auto-assigning each saveable's ItemDatabase), and spawns a fully-wired,
/// damageable <see cref="TickEnemy"/> test dummy, so trying out combat requires no
/// manual Inspector setup. Follows GrayboxKitGenerator's conventions for
/// Undo/Selection/logging. Safe to re-run.
/// </summary>
public static class CombatTestSetup
{
    private const string PlayerTag = "Player";
    private const string TestEnemyName = "TestEnemy";
    private const float SpawnDistance = 3f;

    [MenuItem("Devolve/Setup Player Combat")]
    private static void SetupPlayerCombat()
    {
        GameObject player = GameObject.FindGameObjectWithTag(PlayerTag);
        if (player == null)
        {
            Debug.LogWarning($"CombatTestSetup: no GameObject tagged \"{PlayerTag}\" found in the scene. Aborting.");
            return;
        }

        int addedCount = 0;
        addedCount += AddIfMissing<CharacterStats>(player) ? 1 : 0;
        addedCount += AddIfMissing<Health>(player) ? 1 : 0;
        addedCount += AddIfMissing<MeleeAttacker>(player) ? 1 : 0;

        if (player.GetComponent<Collider>() == null)
            Debug.LogWarning($"CombatTestSetup: Player \"{player.name}\" has no Collider; MeleeAttacker hit detection relies on one existing.");

        // Order matters: Equipment/InventorySaveable/StatsSaveable/EquipmentSaveable each
        // [RequireComponent] a dependency, so add each dependency before its dependent.
        addedCount += AddIfMissing<Inventory>(player) ? 1 : 0;
        addedCount += AddIfMissing<Equipment>(player) ? 1 : 0; // requires CharacterStats, added above.
        addedCount += AddIfMissing<Interactor>(player) ? 1 : 0;
        addedCount += AddIfMissing<InventorySaveable>(player) ? 1 : 0; // requires Inventory, added above.
        addedCount += AddIfMissing<StatsSaveable>(player) ? 1 : 0; // requires CharacterStats, added above.
        addedCount += AddIfMissing<EquipmentSaveable>(player) ? 1 : 0; // requires Equipment, added above.

        bool inventoryItemDatabaseAssigned = AssignItemDatabase(player.GetComponent<InventorySaveable>());
        bool equipmentItemDatabaseAssigned = AssignItemDatabase(player.GetComponent<EquipmentSaveable>());
        if (!inventoryItemDatabaseAssigned || !equipmentItemDatabaseAssigned)
            Debug.LogWarning("CombatTestSetup: one or more saveables are missing their ItemDatabase; see warnings above for which.");

        EditorSceneManager.MarkSceneDirty(player.scene);

        Selection.activeGameObject = player;
        Debug.Log($"CombatTestSetup: Player combat setup complete on \"{player.name}\" ({addedCount} component(s) added).");
    }

    [MenuItem("Devolve/Spawn Test Enemy")]
    private static void SpawnTestEnemy()
    {
        GameObject player = GameObject.FindGameObjectWithTag(PlayerTag);
        Vector3 spawnPosition = player != null
            ? player.transform.position + player.transform.forward * SpawnDistance
            : new Vector3(0f, 0f, SpawnDistance);

        string uniqueName = GameObjectUtility.GetUniqueNameForSibling(null, TestEnemyName);

        GameObject enemy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        enemy.name = uniqueName;
        enemy.transform.position = spawnPosition;
        enemy.GetComponent<Renderer>().sharedMaterial = CreateEnemyMaterial();

        Undo.RegisterCreatedObjectUndo(enemy, "Spawn Test Enemy");

        enemy.AddComponent<CharacterStats>();
        Health health = enemy.AddComponent<Health>();
        enemy.AddComponent<MeleeAttacker>();
        enemy.AddComponent<TickEnemy>();

        var serializedHealth = new SerializedObject(health);
        serializedHealth.FindProperty("destroyOnDeath").boolValue = true;
        serializedHealth.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(enemy.scene);

        Selection.activeGameObject = enemy;
        Debug.Log($"CombatTestSetup: spawned test enemy \"{enemy.name}\" at {spawnPosition}.");
    }

    private static bool AddIfMissing<T>(GameObject target) where T : Component
    {
        if (target.GetComponent<T>() != null) return false;

        Undo.AddComponent<T>(target);
        return true;
    }

    /// <summary>
    /// Assigns the first project ItemDatabase asset onto <paramref name="target"/>'s
    /// serialized "itemDatabase" field (shared name on both InventorySaveable and
    /// EquipmentSaveable), unless that field is already assigned (never clobbers a
    /// deliberate manual override on re-run). Warns and returns false if no
    /// ItemDatabase asset exists in the project, or <paramref name="target"/> is null.
    /// </summary>
    private static bool AssignItemDatabase(Component target)
    {
        if (target == null) return false;

        var serialized = new SerializedObject(target);
        SerializedProperty itemDatabaseProp = serialized.FindProperty("itemDatabase");

        if (itemDatabaseProp.objectReferenceValue != null) return true;

        string[] guids = AssetDatabase.FindAssets("t:ItemDatabase");
        if (guids.Length == 0)
        {
            Debug.LogWarning($"CombatTestSetup: no ItemDatabase asset found in the project; {target.GetType().Name} will have no items until one is assigned.");
            return false;
        }

        var database = AssetDatabase.LoadAssetAtPath<ItemDatabase>(AssetDatabase.GUIDToAssetPath(guids[0]));
        itemDatabaseProp.objectReferenceValue = database;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        return true;
    }

    private static Material CreateEnemyMaterial()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var material = new Material(shader);
        material.SetColor("_BaseColor", Color.red);
        material.color = Color.red;
        return material;
    }
}
