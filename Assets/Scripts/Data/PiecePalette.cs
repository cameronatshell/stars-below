using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Classifies a modular building block for level authoring.
/// </summary>
public enum PieceCategory
{
    Ground,
    Platform,
    Wall,
    Ramp,
    GrapplePoint,
    Door,
    SpawnPoint,
    Prop
}

[System.Serializable]
public struct PieceDefinition
{
    [Tooltip("Name shown in the tool palette.")]
    public string displayName;

    public PieceCategory category;

    [Tooltip("Prefab instantiated when this piece is placed.")]
    public GameObject prefab;

    [Tooltip("Size in grid cells (e.g. 1, 1, 1).")]
    public Vector3Int footprint;
}

/// <summary>
/// Shared piece vocabulary for authored and procedural level content.
/// </summary>
[CreateAssetMenu(fileName = "PiecePalette", menuName = "Devolve/Piece Palette")]
public class PiecePalette : ScriptableObject
{
    [Tooltip("World-unit size of a single grid cell used when snapping pieces.")]
    public float cellSize = 1f;

    [Tooltip("All building-block pieces available to the level-authoring tool.")]
    public List<PieceDefinition> pieces = new List<PieceDefinition>();

    public bool TryGetPiece(string displayName, out PieceDefinition piece)
    {
        for (int i = 0; i < pieces.Count; i++)
        {
            if (pieces[i].displayName == displayName)
            {
                piece = pieces[i];
                return true;
            }
        }

        piece = default;
        return false;
    }

    public IEnumerable<PieceDefinition> GetByCategory(PieceCategory category)
    {
        for (int i = 0; i < pieces.Count; i++)
        {
            if (pieces[i].category == category)
                yield return pieces[i];
        }
    }
}
