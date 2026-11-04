using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Placeholder codex/bestiary singleton. Mirrors the <see cref="TimeService"/> singleton
/// pattern. Tracks which <see cref="CodexEntry"/> ids have been discovered and toggles a
/// simple reader with B (via <see cref="OnGUI"/>) that lists discovered entries and shows
/// the selected entry's body. Self-contained — does not depend on any other UI code.
/// </summary>
public class CodexService : MonoBehaviour
{
    public static CodexService Instance { get; private set; }

    [Header("Configuration")]
    [Tooltip("Database of all codex entries known to the game.")]
    [SerializeField] private CodexDatabase database;

    [Tooltip("POC convenience: discovers every entry in the database on Start so the reader has something to show.")]
    [SerializeField] private bool discoverAllOnStart = true;

    /// <summary>Whether the codex reader is currently visible.</summary>
    public bool IsVisible { get; private set; }

    /// <summary>Fires with the entryId whenever a previously-undiscovered entry is discovered.</summary>
    public event Action<string> OnEntryDiscovered;

    private readonly HashSet<string> discoveredEntryIds = new HashSet<string>();
    private readonly List<CodexEntry> discoveredOrder = new List<CodexEntry>();
    private CodexEntry selectedEntry;
    private Vector2 listScroll;
    private GUIStyle titleStyle;
    private GUIStyle categoryStyle;
    private GUIStyle bodyStyle;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        if (!discoverAllOnStart || database == null) return;

        for (int i = 0; i < database.entries.Count; i++)
        {
            CodexEntry entry = database.entries[i];
            if (entry != null)
                Discover(entry.entryId);
        }
    }

    void Update()
    {
        if (Keyboard.current == null) return;

        if (Keyboard.current.bKey.wasPressedThisFrame)
            IsVisible = !IsVisible;
    }

    /// <summary>Marks an entry id as discovered. No-op if already discovered or unknown.</summary>
    public void Discover(string entryId)
    {
        if (string.IsNullOrEmpty(entryId) || discoveredEntryIds.Contains(entryId)) return;

        if (database == null || !database.TryGetEntry(entryId, out CodexEntry entry))
        {
            Debug.LogWarning($"CodexService: unknown codex entry id \"{entryId}\".");
            return;
        }

        discoveredEntryIds.Add(entryId);
        discoveredOrder.Add(entry);
        if (selectedEntry == null)
            selectedEntry = entry;

        OnEntryDiscovered?.Invoke(entryId);
    }

    /// <summary>Returns whether the given entry id has been discovered.</summary>
    public bool IsDiscovered(string entryId)
    {
        return discoveredEntryIds.Contains(entryId);
    }

    void OnGUI()
    {
        if (!IsVisible) return;

        EnsureStyles();

        var windowRect = new Rect(Screen.width * 0.5f - 220f, Screen.height * 0.5f - 160f, 440f, 320f);
        GUI.Box(windowRect, "Codex (B)");

        var listRect = new Rect(windowRect.x + 8f, windowRect.y + 24f, 150f, windowRect.height - 32f);
        var detailRect = new Rect(listRect.xMax + 8f, windowRect.y + 24f, windowRect.width - listRect.width - 24f, windowRect.height - 32f);

        DrawEntryList(listRect);
        DrawEntryDetail(detailRect);
    }

    void DrawEntryList(Rect rect)
    {
        GUILayout.BeginArea(rect);
        listScroll = GUILayout.BeginScrollView(listScroll);

        if (discoveredOrder.Count == 0)
        {
            GUILayout.Label("No entries discovered.", bodyStyle);
        }
        else
        {
            for (int i = 0; i < discoveredOrder.Count; i++)
            {
                CodexEntry entry = discoveredOrder[i];
                if (GUILayout.Button(entry.title))
                    selectedEntry = entry;
            }
        }

        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    void DrawEntryDetail(Rect rect)
    {
        GUILayout.BeginArea(rect);

        if (selectedEntry == null)
        {
            GUILayout.Label("Select an entry.", bodyStyle);
        }
        else
        {
            GUILayout.Label(selectedEntry.title, titleStyle);
            GUILayout.Label($"[{selectedEntry.category}]", categoryStyle);
            GUILayout.Space(6f);
            GUILayout.Label(selectedEntry.body, bodyStyle);
        }

        GUILayout.EndArea();
    }

    void EnsureStyles()
    {
        if (titleStyle != null) return;

        titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold, wordWrap = true };
        categoryStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, fontStyle = FontStyle.Italic, wordWrap = true };
        bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true };
    }
}
