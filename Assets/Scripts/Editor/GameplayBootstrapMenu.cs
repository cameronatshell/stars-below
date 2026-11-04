using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// One-click setup for the non-UI gameplay singletons: finds-or-creates a single
/// "GameplaySystems" GameObject and ensures it holds exactly one of each of
/// WorldClock, TickDirector, SaveManager, QuestLog, GameStateManager, AudioManager,
/// ReputationSystem, ZoneStateStore, DialogueRunner, and CodexService, auto-assigning
/// each service's database asset where one exists to assign. Every one of these
/// singletons enforces its own Instance/DontDestroyOnLoad in its own Awake, so this
/// menu never touches that — it only guarantees one of each lives in the scene and
/// wires up serialized database references GetComponent-or-AddComponent can't fill
/// in on its own. UI singletons (UIManager, Minimap) are intentionally excluded; see
/// UIShellMenu's "Devolve/Create UI Manager" for those. Follows
/// CombatTestSetup/UIShellMenu's conventions for Undo/Selection/logging. Safe to
/// re-run — GetComponent-or-AddComponent throughout means re-running adds nothing
/// that's already present, and database assignment is skipped once a reference is
/// already set so it never clobbers a deliberate manual override.
/// </summary>
public static class GameplayBootstrapMenu
{
    private const string RootObjectName = "GameplaySystems";

    [MenuItem("Devolve/Create Gameplay Bootstrap")]
    private static void CreateGameplayBootstrap()
    {
        GameObject root = GameObject.Find(RootObjectName);
        if (root == null)
        {
            root = new GameObject(RootObjectName);
            Undo.RegisterCreatedObjectUndo(root, "Create Gameplay Bootstrap");
        }

        int addedCount = 0;
        addedCount += AddIfMissing<WorldClock>(root) ? 1 : 0;
        addedCount += AddIfMissing<TickDirector>(root) ? 1 : 0;
        addedCount += AddIfMissing<SaveManager>(root) ? 1 : 0;
        addedCount += AddIfMissing<QuestLog>(root) ? 1 : 0;
        addedCount += AddIfMissing<GameStateManager>(root) ? 1 : 0;

        // AudioManager builds its own looping music AudioSource and pooled one-shot SFX
        // AudioSources in Awake — nothing for this menu to wire up.
        addedCount += AddIfMissing<AudioManager>(root) ? 1 : 0;

        // ReputationSystem has no serialized FactionDatabase (or any other database)
        // field — its only serialized fields are numeric clamp/standing thresholds — so
        // there is nothing to assign here beyond adding the component itself.
        addedCount += AddIfMissing<ReputationSystem>(root) ? 1 : 0;

        addedCount += AddIfMissing<ZoneStateStore>(root) ? 1 : 0;

        addedCount += AddIfMissing<DialogueRunner>(root) ? 1 : 0;
        Debug.Log("GameplayBootstrapMenu: DialogueRunner renders its own placeholder dialogue box via OnGUI (no Canvas/Text needed); it does not depend on the UI shell.");

        addedCount += AddIfMissing<CodexService>(root) ? 1 : 0;

        bool questDatabaseAssigned = AssignDatabase<QuestLog, QuestDatabase>(root.GetComponent<QuestLog>(), "database", "t:QuestDatabase");
        bool codexDatabaseAssigned = AssignDatabase<CodexService, CodexDatabase>(root.GetComponent<CodexService>(), "database", "t:CodexDatabase");

        EditorSceneManager.MarkSceneDirty(root.scene);

        Selection.activeGameObject = root;
        Debug.Log($"GameplayBootstrapMenu: gameplay bootstrap complete on \"{root.name}\" ({addedCount} component(s) added). "
            + $"QuestDatabase {(questDatabaseAssigned ? "assigned" : "NOT assigned")} on QuestLog; "
            + $"CodexDatabase {(codexDatabaseAssigned ? "assigned" : "NOT assigned")} on CodexService.");
    }

    private static bool AddIfMissing<T>(GameObject target) where T : Component
    {
        if (target.GetComponent<T>() != null) return false;

        Undo.AddComponent<T>(target);
        return true;
    }

    /// <summary>
    /// Assigns the first project asset matching <paramref name="findAssetsFilter"/> onto
    /// <paramref name="serializedFieldName"/> of <paramref name="component"/>, unless that
    /// field is already assigned (never clobbers a deliberate manual override on re-run).
    /// Warns and returns false if no matching asset exists in the project. Returns true if
    /// the field ends up with a non-null value, whether newly assigned or already set.
    /// </summary>
    private static bool AssignDatabase<TComponent, TDatabase>(TComponent component, string serializedFieldName, string findAssetsFilter)
        where TComponent : Component
        where TDatabase : Object
    {
        if (component == null) return false;

        var serialized = new SerializedObject(component);
        SerializedProperty property = serialized.FindProperty(serializedFieldName);

        if (property.objectReferenceValue != null) return true;

        string[] guids = AssetDatabase.FindAssets(findAssetsFilter);
        if (guids.Length == 0)
        {
            Debug.LogWarning($"GameplayBootstrapMenu: no {typeof(TDatabase).Name} asset found in the project; {typeof(TComponent).Name} will have no data until one is assigned.");
            return false;
        }

        var database = AssetDatabase.LoadAssetAtPath<TDatabase>(AssetDatabase.GUIDToAssetPath(guids[0]));
        property.objectReferenceValue = database;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        return true;
    }
}
