using System.Collections.Generic;
using UnityEngine;

public enum ShaftWallDirection { North, East, South, West }

/// <summary>
/// Marks a GameObject as belonging to one of the four shaft walls.
/// Self-registers on enable so ShaftWallController can toggle visibility
/// without expensive scene queries every frame.
/// </summary>
public class WallPiece : MonoBehaviour
{
    [field: SerializeField]
    public ShaftWallDirection Direction { get; set; }

    private static readonly List<WallPiece> registry = new List<WallPiece>();
    public static IReadOnlyList<WallPiece> All => registry;

    private Renderer[] renderers;

    void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>();
    }

    void OnEnable() => registry.Add(this);
    void OnDisable() => registry.Remove(this);

    public void SetVisible(bool visible)
    {
        for (int i = 0; i < renderers.Length; i++)
            renderers[i].enabled = visible;
    }
}
