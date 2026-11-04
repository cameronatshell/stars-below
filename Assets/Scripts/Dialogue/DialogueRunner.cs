using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Singleton driver for the POC dialogue system. Plays a <see cref="DialogueGraph"/>'s
/// lines one at a time, advancing on Space, and renders the current line as a simple
/// bottom-of-screen box via <c>OnGUI</c>. Rendering is deliberately self-contained —
/// placeholder immediate-mode visuals only, with no dependency on any other UI code
/// (canvases, panels, etc.). Mirrors the <see cref="TimeService"/> singleton pattern.
/// </summary>
public class DialogueRunner : MonoBehaviour
{
    public static DialogueRunner Instance { get; private set; }

    [Header("Placeholder Visuals")]
    [Tooltip("Height in pixels of the bottom dialogue box.")]
    [SerializeField] private float boxHeight = 140f;

    [Tooltip("Horizontal margin in pixels from each screen edge.")]
    [SerializeField] private float sideMargin = 40f;

    private DialogueGraph currentGraph;
    private int lineIndex;
    private GUIStyle speakerStyle;
    private GUIStyle bodyStyle;

    /// <summary>True while a dialogue is actively being displayed/advanced.</summary>
    public bool IsRunning { get; private set; }

    /// <summary>The line currently on screen. Only meaningful while <see cref="IsRunning"/>.</summary>
    public DialogueLine CurrentLine
    {
        get
        {
            if (!IsRunning || currentGraph == null || currentGraph.lines == null
                || lineIndex < 0 || lineIndex >= currentGraph.lines.Length)
                return default;
            return currentGraph.lines[lineIndex];
        }
    }

    /// <summary>Fires with the newly-shown line whenever the current line changes, including the first.</summary>
    public event Action<DialogueLine> OnLineChanged;

    /// <summary>Fires once a dialogue completes (naturally or via <see cref="EndDialogue"/>).</summary>
    public event Action OnDialogueEnded;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
    }

    void Update()
    {
        if (!IsRunning || Keyboard.current == null) return;

        if (Keyboard.current.spaceKey.wasPressedThisFrame)
            Advance();
    }

    /// <summary>
    /// Begins playback of <paramref name="graph"/> from its first line. Ends any dialogue
    /// already running first. No-op with a warning if the graph is null or has no lines.
    /// </summary>
    public void StartDialogue(DialogueGraph graph)
    {
        if (graph == null || graph.lines == null || graph.lines.Length == 0)
        {
            Debug.LogWarning("DialogueRunner: StartDialogue called with a null/empty graph.", this);
            return;
        }

        if (IsRunning)
            EndDialogue();

        currentGraph = graph;
        lineIndex = 0;
        IsRunning = true;

        OnLineChanged?.Invoke(CurrentLine);
    }

    /// <summary>
    /// Moves to the next line, or ends the dialogue if it was already showing the last
    /// line. No-op if no dialogue is running.
    /// </summary>
    public void Advance()
    {
        if (!IsRunning) return;

        lineIndex++;
        if (lineIndex >= currentGraph.lines.Length)
        {
            EndDialogue();
            return;
        }

        OnLineChanged?.Invoke(CurrentLine);
    }

    /// <summary>Stops the current dialogue immediately, if any, and raises <see cref="OnDialogueEnded"/>.</summary>
    public void EndDialogue()
    {
        if (!IsRunning) return;

        IsRunning = false;
        currentGraph = null;
        lineIndex = 0;

        OnDialogueEnded?.Invoke();
    }

    void OnGUI()
    {
        if (!IsRunning) return;

        EnsureStyles();

        float width = Screen.width - sideMargin * 2f;
        Rect boxRect = new Rect(sideMargin, Screen.height - boxHeight - sideMargin, width, boxHeight);
        GUI.Box(boxRect, GUIContent.none);

        DialogueLine line = CurrentLine;

        Rect speakerRect = new Rect(boxRect.x + 16f, boxRect.y + 10f, boxRect.width - 32f, 24f);
        GUI.Label(speakerRect, line.speaker, speakerStyle);

        Rect textRect = new Rect(boxRect.x + 16f, speakerRect.yMax + 4f, boxRect.width - 32f, boxHeight - 60f);
        GUI.Label(textRect, line.text, bodyStyle);

        Rect hintRect = new Rect(boxRect.x + 16f, boxRect.yMax - 22f, boxRect.width - 32f, 20f);
        GUI.Label(hintRect, "[Space] continue");
    }

    private void EnsureStyles()
    {
        if (speakerStyle == null)
            speakerStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };

        if (bodyStyle == null)
            bodyStyle = new GUIStyle(GUI.skin.label) { wordWrap = true };
    }
}
