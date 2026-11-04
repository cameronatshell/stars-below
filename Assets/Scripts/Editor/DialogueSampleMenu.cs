using UnityEditor;
using UnityEngine;

/// <summary>
/// Creates/updates a sample two-speaker <see cref="DialogueGraph"/> asset so the dialogue
/// and interaction systems have data to test against before real content exists. Also
/// offers a menu command to spawn a placeholder NPC wired to talk it. Both are safe to
/// re-run.
/// </summary>
public static class DialogueSampleMenu
{
    private const string RootFolder = "Assets/Dialogue";
    private const string SampleAssetPath = "Assets/Dialogue/SampleDialogue.asset";
    private const string PlayerTag = "Player";

    [MenuItem("Devolve/Create Sample Dialogue")]
    private static void CreateSampleDialogue()
    {
        EnsureFolders();

        DialogueGraph graph = AssetDatabase.LoadAssetAtPath<DialogueGraph>(SampleAssetPath);
        if (graph == null)
        {
            graph = ScriptableObject.CreateInstance<DialogueGraph>();
            AssetDatabase.CreateAsset(graph, SampleAssetPath);
        }

        graph.dialogueId = "sample_dialogue";
        graph.lines = new[]
        {
            new DialogueLine { speaker = "Old Miner", text = "You're new down here, aren't you? Careful — the deep shafts don't forgive mistakes." },
            new DialogueLine { speaker = "Player", text = "I'm just looking for a way through. Any advice?" },
            new DialogueLine { speaker = "Old Miner", text = "Keep to the lantern light, and mind the cave-ins. Lost more friends than I can count to the dark." },
            new DialogueLine { speaker = "Old Miner", text = "Take this before you go — you'll need it more than I will." },
        };

        EditorUtility.SetDirty(graph);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Selection.activeObject = graph;

        Debug.Log($"DialogueSampleMenu: created/updated sample dialogue at {SampleAssetPath}.");
    }

    [MenuItem("Devolve/Spawn Sample NPC")]
    private static void SpawnSampleNpc()
    {
        DialogueGraph graph = AssetDatabase.LoadAssetAtPath<DialogueGraph>(SampleAssetPath);
        if (graph == null)
        {
            Debug.LogWarning($"DialogueSampleMenu: no sample dialogue found at {SampleAssetPath}. Run \"Devolve/Create Sample Dialogue\" first.");
            return;
        }

        GameObject npc = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        npc.name = "SampleNPC";
        npc.transform.position = FindSpawnPosition();

        DialogueInteractable interactable = npc.AddComponent<DialogueInteractable>();
        var serialized = new SerializedObject(interactable);
        serialized.FindProperty("graph").objectReferenceValue = graph;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        Selection.activeObject = npc;

        Debug.Log($"DialogueSampleMenu: spawned '{npc.name}' near the player, wired to {graph.name}.");
    }

    private static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder(RootFolder))
            AssetDatabase.CreateFolder("Assets", "Dialogue");
    }

    private static Vector3 FindSpawnPosition()
    {
        GameObject player = GameObject.FindGameObjectWithTag(PlayerTag);
        if (player == null) return Vector3.zero;

        return player.transform.position + player.transform.forward * 2f;
    }
}
