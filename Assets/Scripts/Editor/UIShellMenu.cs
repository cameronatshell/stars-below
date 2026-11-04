using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// One-click setup for the UI shell POC: adds a <see cref="UIManager"/> to the scene (it
/// builds its entire uGUI hierarchy programmatically once Play begins) and auto-assigns a
/// QuestDatabase asset for its journal panel to use, so testing the UI shell requires no
/// manual Inspector setup. Follows GrayboxKitGenerator/CombatTestSetup's conventions for
/// Undo/Selection/logging. Safe to re-run — warns instead of duplicating if a UIManager
/// already exists in the scene.
/// </summary>
public static class UIShellMenu
{
    [MenuItem("Devolve/Create UI Manager")]
    private static void CreateUIManager()
    {
        if (Object.FindFirstObjectByType<UIManager>() != null)
        {
            Debug.LogWarning("UIShellMenu: a UIManager already exists in the scene. Aborting.");
            return;
        }

        var go = new GameObject("UIManager");
        Undo.RegisterCreatedObjectUndo(go, "Create UI Manager");

        UIManager uiManager = go.AddComponent<UIManager>();
        AssignQuestDatabase(uiManager);

        EditorSceneManager.MarkSceneDirty(go.scene);

        Selection.activeGameObject = go;
        Debug.Log("UIShellMenu: created UIManager. Press Play to build and test the UI shell.");
    }

    private static void AssignQuestDatabase(UIManager uiManager)
    {
        string[] guids = AssetDatabase.FindAssets("t:QuestDatabase");
        if (guids.Length == 0)
        {
            Debug.LogWarning("UIShellMenu: no QuestDatabase asset found in the project; the journal panel will show no data until one is assigned.");
            return;
        }

        string path = AssetDatabase.GUIDToAssetPath(guids[0]);
        var database = AssetDatabase.LoadAssetAtPath<QuestDatabase>(path);

        var serialized = new SerializedObject(uiManager);
        serialized.FindProperty("questDatabase").objectReferenceValue = database;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
