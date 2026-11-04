using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Deterministic procedural chunk generator that composes modular pieces from a
/// shared <see cref="PiecePalette"/> into a grid-based cavern/platforming layout:
/// a continuous Ground floor row, Wall pieces along the left/right borders (plus
/// occasional interior walls), scattered Platform pieces at varied heights,
/// occasional GrapplePoint pieces above gaps in platform coverage, and a single
/// SpawnPoint. Grid cell (0,0) is the bottom-left / floor cell, matching
/// CellSimulation's convention.
///
/// Standalone MonoBehaviour rather than an <see cref="IChunkGenerator"/>: that
/// interface's Generate(ChunkConfig, ShaftConfig) contract is bound to the
/// depth-based shaft-streaming pipeline (world-space depth ranges, shaft width),
/// which has no bearing on a palette + grid based layout. This generator only
/// needs a PiecePalette, a seed, and a grid size, so it exposes its own
/// Generate(Transform, int) instead.
///
/// Deterministic: a single System.Random seeded from the given seed drives every
/// placement decision, and every pass iterates the grid in a fixed row-major
/// order, so the same palette + seed + gridSize always produces an identical
/// layout regardless of when or how often Generate is called.
/// </summary>
public class PaletteChunkGenerator : MonoBehaviour
{
    [Header("Source")]
    [Tooltip("Shared piece vocabulary this chunk is built from.")]
    [SerializeField] private PiecePalette palette;

    [Header("Grid")]
    [Tooltip("Chunk size in grid cells (x = width, y = height). Cell (0,0) is the bottom-left floor cell.")]
    [SerializeField] private Vector2Int gridSize = new Vector2Int(24, 14);

    [Header("Seed")]
    [Tooltip("Seed used by the parameterless Generate() overload.")]
    [SerializeField] private int defaultSeed = 12345;

    [Header("Placement Odds")]
    [Tooltip("Chance per row, per interior column, of spawning an interior wall segment instead of leaving it open.")]
    [SerializeField, Range(0f, 1f)] private float interiorWallChance = 0.06f;

    [Tooltip("Chance per free interior cell, per row, of spawning a platform.")]
    [SerializeField, Range(0f, 1f)] private float platformChance = 0.35f;

    [Tooltip("Chance a cell skipped for a platform (a gap in platform coverage) spawns a GrapplePoint instead.")]
    [SerializeField, Range(0f, 1f)] private float grapplePointChance = 0.25f;

    /// <summary>Cell occupancy for the layout currently being built. Rebuilt at the start of every Generate call.</summary>
    private bool[,] occupied;
    private System.Random rng;

    /// <summary>Regenerates the chunk under this component's own transform using the serialized default seed.</summary>
    public void Generate() => Generate(transform, defaultSeed);

    /// <summary>
    /// Deterministically builds a chunk of modular pieces under <paramref name="root"/>,
    /// clearing any previous children first. Same palette + seed + gridSize always
    /// produces an identical layout.
    /// </summary>
    public void Generate(Transform root, int seed)
    {
        if (palette == null)
        {
            Debug.LogWarning("PaletteChunkGenerator: no PiecePalette assigned, nothing generated.");
            return;
        }

        if (root == null) return;

        ClearChildren(root);

        rng = new System.Random(seed);
        occupied = new bool[Mathf.Max(gridSize.x, 1), Mathf.Max(gridSize.y, 1)];

        PlaceGroundRow(root);
        PlaceWalls(root);
        PlacePlatformsAndGrapplePoints(root);
        PlaceSpawnPoint(root);
    }

    private void ClearChildren(Transform root)
    {
        for (int i = root.childCount - 1; i >= 0; i--)
        {
            GameObject child = root.GetChild(i).gameObject;
            if (Application.isPlaying)
                Destroy(child);
            else
                DestroyImmediate(child);
        }
    }

    /// <summary>Fills the bottom row with Ground pieces edge-to-edge, using each piece's footprint width for spacing.</summary>
    private void PlaceGroundRow(Transform root)
    {
        List<PieceDefinition> groundPieces = GetCategoryPieces(PieceCategory.Ground);
        if (groundPieces.Count == 0) return;

        int x = 0;
        while (x < gridSize.x)
        {
            PieceDefinition piece = groundPieces[rng.Next(groundPieces.Count)];
            int footprintWidth = Mathf.Clamp(piece.footprint.x, 1, gridSize.x - x);

            Occupy(x, 0, footprintWidth);
            SpawnPiece(root, piece, x, 0, footprintWidth, $"Ground_{x}");

            x += footprintWidth;
        }
    }

    /// <summary>
    /// Lines the left/right border columns with Wall pieces for every row above the floor,
    /// and occasionally scatters an interior wall segment away from the borders.
    /// </summary>
    private void PlaceWalls(Transform root)
    {
        List<PieceDefinition> wallPieces = GetCategoryPieces(PieceCategory.Wall);
        if (wallPieces.Count == 0) return;

        int rightColumn = gridSize.x - 1;

        for (int y = 1; y < gridSize.y; y++)
        {
            PlaceWallCell(root, wallPieces, 0, y, "Wall_L");

            if (rightColumn != 0)
                PlaceWallCell(root, wallPieces, rightColumn, y, "Wall_R");

            if (gridSize.x > 3 && rng.NextDouble() < interiorWallChance)
            {
                int interiorX = 1 + rng.Next(gridSize.x - 2);
                PlaceWallCell(root, wallPieces, interiorX, y, "Wall_Interior");
            }
        }
    }

    private void PlaceWallCell(Transform root, List<PieceDefinition> wallPieces, int x, int y, string name)
    {
        if (!IsFree(x, y, 1)) return;

        PieceDefinition piece = wallPieces[rng.Next(wallPieces.Count)];
        Occupy(x, y, 1);
        SpawnPiece(root, piece, x, y, 1, $"{name}_{x}_{y}");
    }

    /// <summary>
    /// Walks every interior row/column and, per cell, either drops a Platform, leaves a
    /// gap, or -- if the cell was going to be a gap anyway -- occasionally fills that gap
    /// with a GrapplePoint so the player has a way across instead of a blind jump.
    /// </summary>
    private void PlacePlatformsAndGrapplePoints(Transform root)
    {
        List<PieceDefinition> platformPieces = GetCategoryPieces(PieceCategory.Platform);
        List<PieceDefinition> grapplePieces = GetCategoryPieces(PieceCategory.GrapplePoint);
        if (platformPieces.Count == 0 && grapplePieces.Count == 0) return;

        int lastInteriorColumn = gridSize.x - 1;

        for (int y = 1; y < gridSize.y - 1; y++)
        {
            int x = 1;
            while (x < lastInteriorColumn)
            {
                int consumedWidth = 1;

                if (platformPieces.Count > 0 && IsFree(x, y, 1) && rng.NextDouble() < platformChance)
                {
                    PieceDefinition piece = platformPieces[rng.Next(platformPieces.Count)];
                    int footprintWidth = Mathf.Clamp(piece.footprint.x, 1, lastInteriorColumn - x);

                    if (IsFree(x, y, footprintWidth))
                    {
                        Occupy(x, y, footprintWidth);
                        SpawnPiece(root, piece, x, y, footprintWidth, $"Platform_{x}_{y}");
                        consumedWidth = footprintWidth;
                    }
                }
                else if (grapplePieces.Count > 0 && IsFree(x, y, 1) && rng.NextDouble() < grapplePointChance)
                {
                    PieceDefinition piece = grapplePieces[rng.Next(grapplePieces.Count)];
                    Occupy(x, y, 1);
                    SpawnPiece(root, piece, x, y, 1, $"GrapplePoint_{x}_{y}");
                }

                x += consumedWidth;
            }
        }
    }

    /// <summary>Places exactly one SpawnPoint just above the floor near the left wall, at the first free cell found.</summary>
    private void PlaceSpawnPoint(Transform root)
    {
        List<PieceDefinition> spawnPieces = GetCategoryPieces(PieceCategory.SpawnPoint);
        if (spawnPieces.Count == 0) return;

        int x = gridSize.x > 2 ? 1 : 0;
        int y = 1;
        for (int candidateY = 1; candidateY < gridSize.y; candidateY++)
        {
            if (IsFree(x, candidateY, 1))
            {
                y = candidateY;
                break;
            }
        }

        Occupy(x, y, 1);
        SpawnPiece(root, spawnPieces[0], x, y, 1, "SpawnPoint");
    }

    /// <summary>Collects every piece in the palette for a category that has a prefab assigned (null-safe skip otherwise).</summary>
    private List<PieceDefinition> GetCategoryPieces(PieceCategory category)
    {
        var result = new List<PieceDefinition>();
        foreach (PieceDefinition piece in palette.GetByCategory(category))
        {
            if (piece.prefab != null)
                result.Add(piece);
        }
        return result;
    }

    private void Occupy(int x, int y, int width)
    {
        for (int dx = 0; dx < width; dx++)
        {
            int cx = x + dx;
            if (cx >= 0 && cx < occupied.GetLength(0) && y >= 0 && y < occupied.GetLength(1))
                occupied[cx, y] = true;
        }
    }

    private bool IsFree(int x, int y, int width)
    {
        if (y < 0 || y >= occupied.GetLength(1)) return false;

        for (int dx = 0; dx < width; dx++)
        {
            int cx = x + dx;
            if (cx < 0 || cx >= occupied.GetLength(0)) return false;
            if (occupied[cx, y]) return false;
        }
        return true;
    }

    /// <summary>Instantiates a piece and snaps it to the grid, centered over its footprint width within its single occupied row.</summary>
    private void SpawnPiece(Transform root, PieceDefinition piece, int cellX, int cellY, int footprintWidth, string name)
    {
        float cellSize = palette.cellSize;
        float posX = (cellX + footprintWidth * 0.5f) * cellSize;
        float posY = (cellY + 0.5f) * cellSize;

        GameObject instance = Instantiate(piece.prefab, root);
        instance.name = name;
        instance.transform.localPosition = new Vector3(posX, posY, 0f);
        instance.transform.localRotation = Quaternion.identity;
    }
}
