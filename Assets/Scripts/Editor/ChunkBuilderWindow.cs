using UnityEditor;
using UnityEngine;

/// <summary>
/// Level-authoring tool. Lets a designer place modular pieces from a
/// PiecePalette on a snapping grid to compose a chunk, then bake the
/// result into a chunk prefab and a matching ChunkConfig asset.
/// Edit-time only; does not run at runtime.
/// </summary>
public class ChunkBuilderWindow : EditorWindow
{
    const string ChunkFolder = "Assets/Chunks";

    PiecePalette palette;
    Transform chunkRoot;
    string selectedPieceName;
    bool placementActive;
    int currentRotationSteps;

    Vector2 paletteScroll;
    bool hasPreviewPoint;
    Vector3 previewPoint;

    [MenuItem("Devolve/Chunk Builder")]
    static void Open()
    {
        GetWindow<ChunkBuilderWindow>("Chunk Builder");
    }

    void OnEnable()
    {
        SceneView.duringSceneGui += OnSceneGUI;
    }

    void OnDisable()
    {
        SceneView.duringSceneGui -= OnSceneGUI;
    }

    void OnGUI()
    {
        palette = (PiecePalette)EditorGUILayout.ObjectField("Palette", palette, typeof(PiecePalette), false);

        EditorGUILayout.Space();
        chunkRoot = (Transform)EditorGUILayout.ObjectField("Chunk Root", chunkRoot, typeof(Transform), true);

        if (GUILayout.Button("Create New Chunk Root"))
        {
            CreateNewChunkRoot();
        }

        EditorGUILayout.Space();
        DrawPalette();

        EditorGUILayout.Space();
        placementActive = EditorGUILayout.Toggle("Placement Active", placementActive);

        EditorGUILayout.LabelField("Rotation", $"{currentRotationSteps * 90}\u00b0");
        EditorGUILayout.HelpBox("Press R in Scene view to rotate; left-click to place; right-click to delete.", MessageType.Info);

        EditorGUILayout.Space();
        DrawBakeSection();
    }

    void DrawPalette()
    {
        EditorGUILayout.LabelField("Piece Palette", EditorStyles.boldLabel);

        if (palette == null)
        {
            EditorGUILayout.HelpBox("Assign a Piece Palette to browse pieces.", MessageType.Info);
            return;
        }

        paletteScroll = EditorGUILayout.BeginScrollView(paletteScroll, GUILayout.Height(220));

        foreach (PieceCategory category in System.Enum.GetValues(typeof(PieceCategory)))
        {
            bool any = false;
            foreach (PieceDefinition piece in palette.GetByCategory(category))
            {
                if (!any)
                {
                    EditorGUILayout.LabelField(category.ToString(), EditorStyles.miniBoldLabel);
                    any = true;
                }

                bool isSelected = selectedPieceName == piece.displayName;
                GUI.backgroundColor = isSelected ? Color.cyan : Color.white;
                if (GUILayout.Button(piece.displayName))
                {
                    selectedPieceName = piece.displayName;
                }
            }
            GUI.backgroundColor = Color.white;
        }

        EditorGUILayout.EndScrollView();
    }

    void DrawBakeSection()
    {
        ChunkAuthoring authoring = chunkRoot != null ? chunkRoot.GetComponent<ChunkAuthoring>() : null;
        bool canBake = palette != null && chunkRoot != null && authoring != null && !string.IsNullOrEmpty(authoring.chunkId);

        if (!canBake)
        {
            EditorGUILayout.HelpBox("Bake requires a Palette, a Chunk Root with a ChunkAuthoring component, and a non-empty chunkId.", MessageType.Warning);
        }

        EditorGUI.BeginDisabledGroup(!canBake);
        if (GUILayout.Button("Bake Chunk"))
        {
            BakeChunk(authoring);
        }
        EditorGUI.EndDisabledGroup();
    }

    void CreateNewChunkRoot()
    {
        GameObject go = new GameObject("Chunk_New");
        Undo.RegisterCreatedObjectUndo(go, "Create Chunk Root");
        go.transform.position = Vector3.zero;
        go.AddComponent<ChunkAuthoring>();

        chunkRoot = go.transform;
        Selection.activeGameObject = go;
    }

    bool TryGetSelectedPiece(out PieceDefinition piece)
    {
        piece = default;
        if (palette == null || string.IsNullOrEmpty(selectedPieceName))
            return false;

        return palette.TryGetPiece(selectedPieceName, out piece);
    }

    void OnSceneGUI(SceneView sceneView)
    {
        if (!placementActive || palette == null || chunkRoot == null)
            return;

        if (!TryGetSelectedPiece(out PieceDefinition piece))
            return;

        int id = GUIUtility.GetControlID(FocusType.Passive);
        HandleUtility.AddDefaultControl(id);

        Event e = Event.current;

        Plane plane = new Plane(Vector3.up, new Vector3(0f, chunkRoot.position.y, 0f));
        Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);

        if (plane.Raycast(ray, out float distance))
        {
            Vector3 hitPoint = ray.GetPoint(distance);
            float cellSize = palette.cellSize;
            float snappedX = Mathf.Round(hitPoint.x / cellSize) * cellSize;
            float snappedZ = Mathf.Round(hitPoint.z / cellSize) * cellSize;
            previewPoint = new Vector3(snappedX, chunkRoot.position.y, snappedZ);
            hasPreviewPoint = true;
        }
        else
        {
            hasPreviewPoint = false;
        }

        if (hasPreviewPoint)
        {
            Vector3 size = new Vector3(
                piece.footprint.x * palette.cellSize,
                Mathf.Max(piece.footprint.y * palette.cellSize, 0.01f),
                piece.footprint.z * palette.cellSize);

            Handles.color = Color.yellow;
            Handles.DrawWireCube(previewPoint + Vector3.up * size.y * 0.5f, size);
        }

        if (e.type == EventType.MouseMove)
        {
            sceneView.Repaint();
        }
        else if (e.type == EventType.MouseDown && e.button == 0)
        {
            if (hasPreviewPoint && piece.prefab != null)
            {
                PlacePiece(piece);
            }
            e.Use();
        }
        else if (e.type == EventType.MouseDown && e.button == 1)
        {
            DeletePieceUnderCursor(e.mousePosition);
            e.Use();
        }
        else if (e.type == EventType.KeyDown && e.keyCode == KeyCode.R)
        {
            currentRotationSteps = (currentRotationSteps + 1) % 4;
            e.Use();
            sceneView.Repaint();
        }
    }

    void PlacePiece(PieceDefinition piece)
    {
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(piece.prefab);
        Undo.RegisterCreatedObjectUndo(instance, "Place Piece");

        instance.transform.SetParent(chunkRoot, false);
        instance.transform.position = previewPoint;
        instance.transform.rotation = Quaternion.Euler(0f, currentRotationSteps * 90f, 0f);
    }

    void DeletePieceUnderCursor(Vector2 mousePosition)
    {
        GameObject picked = HandleUtility.PickGameObject(mousePosition, false);
        if (picked == null || chunkRoot == null || picked == chunkRoot.gameObject)
            return;

        if (!picked.transform.IsChildOf(chunkRoot))
            return;

        Undo.DestroyObjectImmediate(picked);
    }

    void BakeChunk(ChunkAuthoring authoring)
    {
        if (chunkRoot == null || authoring == null || string.IsNullOrEmpty(authoring.chunkId))
        {
            EditorUtility.DisplayDialog("Chunk Builder", "Chunk Root must have a ChunkAuthoring component with a non-empty chunkId.", "OK");
            return;
        }

        if (!AssetDatabase.IsValidFolder(ChunkFolder))
        {
            AssetDatabase.CreateFolder("Assets", "Chunks");
        }

        string chunkId = authoring.chunkId;
        string prefabPath = $"{ChunkFolder}/{chunkId}.prefab";
        string configPath = $"{ChunkFolder}/{chunkId}_Config.asset";

        GameObject prefabAsset = PrefabUtility.SaveAsPrefabAsset(chunkRoot.gameObject, prefabPath);

        ChunkConfig config = AssetDatabase.LoadAssetAtPath<ChunkConfig>(configPath);
        bool isNew = config == null;
        if (isNew)
        {
            config = ScriptableObject.CreateInstance<ChunkConfig>();
        }

        config.chunkId = authoring.chunkId;
        config.type = ChunkType.Authored;
        config.prefab = prefabAsset;
        config.depthStart = 0;
        config.depthEnd = authoring.height;
        config.connections = authoring.connections;

        if (isNew)
        {
            AssetDatabase.CreateAsset(config, configPath);
        }

        EditorUtility.SetDirty(config);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"Baked chunk '{chunkId}' -> prefab: {prefabPath}, config: {configPath}");
    }
}
