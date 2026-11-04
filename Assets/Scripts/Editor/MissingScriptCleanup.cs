using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// One-click cleanup that strips every "Missing (Mono Script)" component from all scenes
/// under <c>Assets/</c>. Use it to purge leftover references to deleted scripts — e.g. the
/// old <c>ShaftGenerator</c> (whose script no longer exists but whose GameObjects linger in
/// several scenes) and <c>SpriteBillboard</c> (deleted during the 2D→3D migration, which
/// leaves its former host GameObjects with a static 3D orientation and their other
/// components intact). Only components whose script asset is genuinely missing are removed;
/// valid components are never touched.
/// </summary>
public static class MissingScriptCleanup
{
    [MenuItem("Devolve/Cleanup/Remove Missing Scripts (All Scenes)")]
    private static void RemoveMissingScriptsAllScenes()
    {
        // Give the user a chance to save the currently-open scene before we swap scenes.
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        if (!EditorUtility.DisplayDialog(
                "Remove Missing Scripts",
                "This opens every scene under Assets/, removes all missing-script components, "
                    + "and saves any scene it changed. Continue?",
                "Clean",
                "Cancel"))
            return;

        // Remember the editor's current scene setup so we can restore it afterward.
        SceneSetup[] previousSetup = EditorSceneManager.GetSceneManagerSetup();

        string[] sceneGuids = AssetDatabase.FindAssets("t:Scene", new[] { "Assets" });
        int totalRemoved = 0;
        int scenesChanged = 0;

        foreach (string guid in sceneGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

            int removedInScene = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                // include-inactive so nested/disabled objects are cleaned too.
                Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < transforms.Length; i++)
                    removedInScene += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(transforms[i].gameObject);
            }

            if (removedInScene > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                scenesChanged++;
                totalRemoved += removedInScene;
                Debug.Log($"MissingScriptCleanup: removed {removedInScene} missing-script component(s) from \"{path}\".");
            }
        }

        // Restore whatever scene(s) the user had open before the cleanup.
        if (previousSetup != null && previousSetup.Length > 0)
            EditorSceneManager.RestoreSceneManagerSetup(previousSetup);

        Debug.Log($"MissingScriptCleanup: done — removed {totalRemoved} missing-script component(s) across {scenesChanged} scene(s).");
    }
}
