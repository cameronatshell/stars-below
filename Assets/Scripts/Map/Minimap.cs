using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Placeholder top-down minimap singleton. Mirrors the <see cref="TimeService"/> singleton
/// pattern. Toggled with M; while visible, draws (via <see cref="OnGUI"/>) a simple boxed
/// top-down view with the "Player"-tagged object centered and every registered
/// <see cref="MapMarker"/> plotted as a colored dot from its world XZ offset to the player,
/// scaled by <see cref="worldToMapScale"/> and clamped inside the map rect. Self-contained —
/// does not depend on any other UI code.
/// </summary>
public class Minimap : MonoBehaviour
{
    private const string PlayerTag = "Player";

    public static Minimap Instance { get; private set; }

    [Header("Configuration")]
    [Tooltip("Screen-space size (width, height in pixels) of the minimap box.")]
    [SerializeField] private Vector2 mapSize = new Vector2(220f, 220f);

    [Tooltip("Screen-space top-left corner of the minimap box.")]
    [SerializeField] private Vector2 mapOrigin = new Vector2(20f, 20f);

    [Tooltip("Map pixels per world unit of XZ offset from the player.")]
    [SerializeField] private float worldToMapScale = 4f;

    [Tooltip("Radius, in pixels, of each marker/player dot.")]
    [SerializeField] private float dotRadius = 5f;

    /// <summary>Whether the minimap is currently visible.</summary>
    public bool IsVisible { get; private set; }

    private readonly List<MapMarker> markers = new List<MapMarker>();
    private GUIStyle labelStyle;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
    }

    void Update()
    {
        if (Keyboard.current == null) return;

        if (Keyboard.current.mKey.wasPressedThisFrame)
            IsVisible = !IsVisible;
    }

    /// <summary>Registers a marker so it is plotted while the minimap is visible.</summary>
    public void RegisterMarker(MapMarker marker)
    {
        if (marker != null && !markers.Contains(marker))
            markers.Add(marker);
    }

    /// <summary>Unregisters a previously-registered marker.</summary>
    public void UnregisterMarker(MapMarker marker)
    {
        markers.Remove(marker);
    }

    void OnGUI()
    {
        if (!IsVisible) return;

        EnsureStyles();

        var mapRect = new Rect(mapOrigin.x, mapOrigin.y, mapSize.x, mapSize.y);
        Vector2 center = mapRect.center;

        GUI.Box(mapRect, "Map (M)");

        GameObject player = GameObject.FindGameObjectWithTag(PlayerTag);
        if (player == null)
        {
            GUI.Label(new Rect(mapRect.x + 4f, mapRect.yMax - 18f, mapRect.width - 8f, 16f),
                "No Player found.", labelStyle);
            return;
        }

        Vector3 playerPos = player.transform.position;

        // Player dot is always drawn centered; markers are plotted relative to it.
        DrawDot(center, Color.cyan);
        GUI.Label(new Rect(center.x + dotRadius + 2f, center.y - 8f, 100f, 16f), "You", labelStyle);

        for (int i = 0; i < markers.Count; i++)
        {
            MapMarker marker = markers[i];
            if (marker == null) continue;

            Vector3 worldOffset = marker.transform.position - playerPos;
            Vector2 mapOffset = new Vector2(worldOffset.x, worldOffset.z) * worldToMapScale;
            Vector2 point = ClampToMapRect(center + mapOffset, mapRect);

            DrawDot(point, marker.MarkerColor);
            GUI.Label(new Rect(point.x + dotRadius + 2f, point.y - 8f, 100f, 16f), marker.Label, labelStyle);
        }
    }

    void EnsureStyles()
    {
        if (labelStyle != null) return;

        labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 10, normal = { textColor = Color.white } };
    }

    static Vector2 ClampToMapRect(Vector2 point, Rect rect)
    {
        const float margin = 6f;
        point.x = Mathf.Clamp(point.x, rect.xMin + margin, rect.xMax - margin);
        point.y = Mathf.Clamp(point.y, rect.yMin + margin, rect.yMax - margin);
        return point;
    }

    void DrawDot(Vector2 center, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(new Rect(center.x - dotRadius, center.y - dotRadius, dotRadius * 2f, dotRadius * 2f), Texture2D.whiteTexture);
        GUI.color = previous;
    }
}
