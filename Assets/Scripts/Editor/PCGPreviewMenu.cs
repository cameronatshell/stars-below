using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor command that runs PaletteChunkGenerator against the first PiecePalette
/// found in the project, so a designer can preview procedural chunk output without
/// wiring up the shaft-streaming pipeline. Safe to re-run: reuses the existing
/// PCG_Preview root and regenerates its contents in place.
/// </summary>
public static class PCGPreviewMenu
{
    private const string PreviewRootName = "PCG_Preview";
    private const int SampleSeed = 12345;

    [MenuItem("Devolve/Generate PCG Chunk (Preview)")]
    private static void GeneratePcgChunkPreview()
    {
        PiecePalette palette = FindPalette();
        if (palette == null)
        {
            Debug.LogWarning("PCGPreviewMenu: no PiecePalette asset found in the project. Generate one first (e.g. Devolve/Generate Graybox Kit).");
            return;
        }

        GameObject root = GameObject.Find(PreviewRootName);
        if (root == null)
        {
            root = new GameObject(PreviewRootName);
            Undo.RegisterCreatedObjectUndo(root, "Create PCG Preview");
        }

        PaletteChunkGenerator generator = root.GetComponent<PaletteChunkGenerator>();
        if (generator == null)
            generator = Undo.AddComponent<PaletteChunkGenerator>(root);

        var serialized = new SerializedObject(generator);
        serialized.FindProperty("palette").objectReferenceValue = palette;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        Undo.RegisterFullObjectHierarchyUndo(root, "Generate PCG Chunk");
        generator.Generate(root.transform, SampleSeed);

        Selection.activeGameObject = root;

        Debug.Log($"PCGPreviewMenu: generated chunk from palette '{palette.name}' with seed {SampleSeed}, {root.transform.childCount} pieces placed.");
    }

    private static PiecePalette FindPalette()
    {
        string[] guids = AssetDatabase.FindAssets("t:PiecePalette");
        if (guids.Length == 0)
            return null;

        string path = AssetDatabase.GUIDToAssetPath(guids[0]);
        return AssetDatabase.LoadAssetAtPath<PiecePalette>(path);
    }
}
