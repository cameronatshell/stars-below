using UnityEngine;

/// <summary>
/// Marks a point of interest for the <see cref="Minimap"/>. Registers itself with the
/// minimap singleton while enabled so it is plotted as a labeled dot; unregisters on
/// disable. Safe to add/remove from the scene at any time.
/// </summary>
public class MapMarker : MonoBehaviour
{
    [Header("Configuration")]
    [Tooltip("Label shown near this marker's dot on the minimap.")]
    [SerializeField] private string label = "Marker";

    [Tooltip("Color of this marker's dot on the minimap.")]
    [SerializeField] private Color color = Color.yellow;

    /// <summary>Label shown near this marker's dot on the minimap.</summary>
    public string Label => label;

    /// <summary>Color of this marker's dot on the minimap.</summary>
    public Color MarkerColor => color;

    void OnEnable()
    {
        Minimap.Instance?.RegisterMarker(this);
    }

    void OnDisable()
    {
        Minimap.Instance?.UnregisterMarker(this);
    }
}
