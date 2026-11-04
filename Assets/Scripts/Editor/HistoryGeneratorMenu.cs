using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Generates a sample world history and saves it into an inspectable
/// GeneratedHistoryAsset, logging the full timeline plus a book excerpt and a
/// few rumors so the result is immediately visible in the Console. Safe to re-run.
/// </summary>
public static class HistoryGeneratorMenu
{
    private const string RootFolder = "Assets/Narrative";
    private const string AssetPath = "Assets/Narrative/SampleHistory.asset";
    private const int SampleSeed = 12345;
    private const int RumorCount = 3;

    [MenuItem("Devolve/Generate Sample History")]
    private static void GenerateSampleHistory()
    {
        EnsureFolders();

        GeneratedHistory history = HistoryGenerator.Generate(SampleSeed);

        GeneratedHistoryAsset asset = AssetDatabase.LoadAssetAtPath<GeneratedHistoryAsset>(AssetPath);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<GeneratedHistoryAsset>();
            AssetDatabase.CreateAsset(asset, AssetPath);
        }

        asset.seed = SampleSeed;
        asset.history = history;

        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Selection.activeObject = asset;

        // Separate RNG stream (still seed-derived) so derived flavor text is reproducible
        // without perturbing the history generation sequence itself.
        var flavorRng = new System.Random(SampleSeed + 1);
        string excerpt = RumorWeaver.BookExcerpt(history, flavorRng);
        var rumors = RumorWeaver.Rumors(history, RumorCount, flavorRng);

        var log = new StringBuilder();
        log.AppendLine(history.ToTimelineString());
        log.AppendLine("-- Book Excerpt --");
        log.AppendLine(excerpt);
        log.AppendLine("-- Rumors --");
        for (int i = 0; i < rumors.Count; i++)
            log.AppendLine($"  \"{rumors[i]}\"");

        Debug.Log($"HistoryGeneratorMenu: generated history (seed {SampleSeed}) into {AssetPath}.\n{log}");
    }

    private static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder(RootFolder))
            AssetDatabase.CreateFolder("Assets", "Narrative");
    }
}
