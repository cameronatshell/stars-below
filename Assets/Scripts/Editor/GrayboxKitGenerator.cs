using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Generates a starter set of graybox building-block prefabs (Ground, Platform,
/// Walls, Ramp, GrapplePoint, SpawnPoint, Door, Prop) plus a populated
/// PiecePalette asset, so a level designer can immediately start placing pieces
/// with the Chunk Builder tool. Follows ProceduralChunkGenerator's conventions
/// for layers and materials. Safe to re-run.
/// </summary>
public static class GrayboxKitGenerator
{
    private const string RootFolder = "Assets/GrayboxKit";
    private const string PrefabFolder = "Assets/GrayboxKit/Prefabs";
    private const string PaletteAssetPath = "Assets/GrayboxKit/GrayboxPalette.asset";

    private static readonly Color[] wallColors =
    {
        new Color(0.2f, 0.4f, 0.8f), // North
        new Color(0.2f, 0.7f, 0.3f), // East
        new Color(0.8f, 0.2f, 0.2f), // South
        new Color(0.9f, 0.7f, 0.1f), // West
    };

    [MenuItem("Devolve/Generate Graybox Kit")]
    private static void GenerateGrayboxKit()
    {
        EnsureFolders();

        int groundLayer = LayerMask.NameToLayer("Ground");
        if (groundLayer < 0)
            Debug.LogWarning("GrayboxKitGenerator: layer \"Ground\" does not exist. Ground pieces will be left on their default layer.");

        var pieces = new List<PieceDefinition>
        {
            CreateGroundTile(groundLayer),
            CreatePlatform(groundLayer),
            CreateWall(ShaftWallDirection.North),
            CreateWall(ShaftWallDirection.East),
            CreateWall(ShaftWallDirection.South),
            CreateWall(ShaftWallDirection.West),
            CreateRamp(groundLayer),
            CreateGrapplePointAnchor(),
            CreateSpawnPointMarker(),
            CreateDoor(),
            CreateProp(),
        };

        PiecePalette palette = BuildPalette(pieces);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Selection.activeObject = palette;

        Debug.Log($"GrayboxKitGenerator: generated {pieces.Count} pieces into {PrefabFolder} and palette at {PaletteAssetPath}.");
    }

    private static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder(RootFolder))
            AssetDatabase.CreateFolder("Assets", "GrayboxKit");

        if (!AssetDatabase.IsValidFolder(PrefabFolder))
            AssetDatabase.CreateFolder(RootFolder, "Prefabs");
    }

    private static PieceDefinition CreateGroundTile(int groundLayer)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "GroundTile";
        if (groundLayer >= 0)
            go.layer = groundLayer;

        go.transform.localScale = new Vector3(4f, 1f, 4f);
        go.GetComponent<Renderer>().material = CreateMaterial(new Color(0.5f, 0.5f, 0.5f));

        return SavePiece(go, "GroundTile", PieceCategory.Ground, new Vector3Int(4, 1, 4));
    }

    private static PieceDefinition CreatePlatform(int groundLayer)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Platform";
        if (groundLayer >= 0)
            go.layer = groundLayer;

        go.transform.localScale = new Vector3(4f, 0.5f, 2f);
        go.GetComponent<Renderer>().material = CreateMaterial(new Color(0.45f, 0.45f, 0.5f));

        return SavePiece(go, "Platform", PieceCategory.Platform, new Vector3Int(4, 1, 2));
    }

    private static PieceDefinition CreateWall(ShaftWallDirection direction)
    {
        string name = $"Wall_{direction}";
        bool northSouth = direction == ShaftWallDirection.North || direction == ShaftWallDirection.South;

        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.localScale = northSouth ? new Vector3(4f, 4f, 0.2f) : new Vector3(0.2f, 4f, 4f);
        go.GetComponent<Renderer>().material = CreateMaterial(wallColors[(int)direction]);

        var wallPiece = go.AddComponent<WallPiece>();
        wallPiece.Direction = direction;

        Vector3Int footprint = northSouth ? new Vector3Int(4, 4, 1) : new Vector3Int(1, 4, 4);
        return SavePiece(go, name, PieceCategory.Wall, footprint);
    }

    private static PieceDefinition CreateRamp(int groundLayer)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Ramp";
        if (groundLayer >= 0)
            go.layer = groundLayer;

        go.transform.localScale = new Vector3(4f, 0.3f, 5f);
        go.transform.localRotation = Quaternion.Euler(30f, 0f, 0f);
        go.GetComponent<Renderer>().material = CreateMaterial(new Color(0.55f, 0.5f, 0.4f));

        return SavePiece(go, "Ramp", PieceCategory.Ramp, new Vector3Int(4, 2, 4));
    }

    private static PieceDefinition CreateGrapplePointAnchor()
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "GrapplePointAnchor";

        go.transform.localScale = Vector3.one * 0.4f;
        go.GetComponent<Renderer>().material = CreateMaterial(new Color(0.2f, 0.9f, 0.9f));
        go.AddComponent<GrapplePoint>();

        return SavePiece(go, "GrapplePointAnchor", PieceCategory.GrapplePoint, new Vector3Int(1, 1, 1));
    }

    private static PieceDefinition CreateSpawnPointMarker()
    {
        var go = new GameObject("SpawnPointMarker");
        var spawnPoint = go.AddComponent<SpawnPoint>();

        var serialized = new SerializedObject(spawnPoint);
        serialized.FindProperty("spawnId").stringValue = "default";
        serialized.ApplyModifiedPropertiesWithoutUndo();

        return SavePiece(go, "SpawnPointMarker", PieceCategory.SpawnPoint, new Vector3Int(1, 1, 1));
    }

    private static PieceDefinition CreateDoor()
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Door";

        go.transform.localScale = new Vector3(2f, 4f, 0.2f);
        go.GetComponent<Renderer>().material = CreateMaterial(new Color(0.6f, 0.35f, 0.1f));

        return SavePiece(go, "Door", PieceCategory.Door, new Vector3Int(2, 4, 1));
    }

    private static PieceDefinition CreateProp()
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Prop";

        go.transform.localScale = Vector3.one * 0.5f;
        go.GetComponent<Renderer>().material = CreateMaterial(new Color(0.3f, 0.55f, 0.3f));

        return SavePiece(go, "Prop", PieceCategory.Prop, new Vector3Int(1, 1, 1));
    }

    private static PieceDefinition SavePiece(GameObject instance, string prefabName, PieceCategory category, Vector3Int footprint)
    {
        string path = $"{PrefabFolder}/{prefabName}.prefab";
        var savedPrefab = PrefabUtility.SaveAsPrefabAsset(instance, path);
        Object.DestroyImmediate(instance);

        return new PieceDefinition
        {
            displayName = prefabName,
            category = category,
            prefab = savedPrefab,
            footprint = footprint,
        };
    }

    private static PiecePalette BuildPalette(List<PieceDefinition> pieces)
    {
        var palette = AssetDatabase.LoadAssetAtPath<PiecePalette>(PaletteAssetPath);
        if (palette == null)
        {
            palette = ScriptableObject.CreateInstance<PiecePalette>();
            AssetDatabase.CreateAsset(palette, PaletteAssetPath);
        }

        palette.cellSize = 1f;
        palette.pieces.Clear();
        palette.pieces.AddRange(pieces);

        EditorUtility.SetDirty(palette);
        return palette;
    }

    private static Material CreateMaterial(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                     ?? Shader.Find("Universal Render Pipeline/Unlit")
                     ?? Shader.Find("Standard");

        var mat = new Material(shader);
        mat.SetColor("_BaseColor", color);
        mat.color = color;
        return mat;
    }
}
