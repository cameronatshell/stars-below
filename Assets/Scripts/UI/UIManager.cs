using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Builds the entire POC UI shell at runtime (Canvas + every panel) so testing needs only
/// this one component in the scene — see <see cref="UIShellMenu"/>. Locates the
/// "Player"-tagged object's stat/inventory/equipment components and wires each data panel
/// to them, then routes per-frame hotkeys (via the new Input System's Keyboard.current) to
/// show/hide panels and to drive pause through <see cref="GameStateManager"/>.
///
/// Building is guarded on <see cref="Application.isPlaying"/> so the "Devolve/Create UI
/// Manager" menu command can add this component in the editor without leaving a half-built
/// uGUI tree sitting in the saved scene (Awake normally runs immediately when a component
/// is added in the editor, even outside Play mode).
/// </summary>
public class UIManager : MonoBehaviour
{
    private const string PlayerTag = "Player";

    [Header("Configuration")]
    [Tooltip("Quest database used by the journal panel to resolve titles/objectives. Auto-assigned by Devolve/Create UI Manager if a QuestDatabase asset exists in the project.")]
    [SerializeField] private QuestDatabase questDatabase;

    private StatsPanel statsPanel;
    private JournalPanel journalPanel;
    private InventoryPanel inventoryPanel;
    private EquipmentPanel equipmentPanel;
    private PauseMenuPanel pauseMenuPanel;
    private SettingsPanel settingsPanel;

    private GameStateManager gameStateManager;
    private bool warnedMissingPlayer;
    private bool playerPanelsWired;

    void Awake()
    {
        if (!Application.isPlaying) return;

        Canvas canvas = UIFactory.CreateCanvas("UICanvas", transform);

        statsPanel = CreatePanel<StatsPanel>(canvas.transform, "StatsPanel");
        journalPanel = CreatePanel<JournalPanel>(canvas.transform, "JournalPanel");
        inventoryPanel = CreatePanel<InventoryPanel>(canvas.transform, "InventoryPanel");
        equipmentPanel = CreatePanel<EquipmentPanel>(canvas.transform, "EquipmentPanel");
        pauseMenuPanel = CreatePanel<PauseMenuPanel>(canvas.transform, "PauseMenuPanel");
        settingsPanel = CreatePanel<SettingsPanel>(canvas.transform, "SettingsPanel");

        journalPanel.SetQuestDatabase(questDatabase);

        WirePlayerPanels();
    }

    void Start()
    {
        // GameStateManager is a DontDestroyOnLoad singleton set up in its own Awake;
        // resolving it here (rather than in this component's Awake) guarantees that
        // Awake has already run, regardless of GameObject/script initialization order.
        gameStateManager = GameStateManager.Instance;
        if (gameStateManager != null)
            pauseMenuPanel.Bind(gameStateManager, settingsPanel.Show, settingsPanel.Hide);
        else
            Debug.LogWarning("UIManager: no GameStateManager in the scene; Esc/pause menu will be inert.", this);
    }

    void Update()
    {
        if (!playerPanelsWired)
            WirePlayerPanels();

        if (Keyboard.current == null) return;

        if (Keyboard.current.cKey.wasPressedThisFrame) TogglePanel(statsPanel);
        if (Keyboard.current.jKey.wasPressedThisFrame) TogglePanel(journalPanel);
        if (Keyboard.current.iKey.wasPressedThisFrame) TogglePanel(inventoryPanel);
        if (Keyboard.current.eKey.wasPressedThisFrame) TogglePanel(equipmentPanel);
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (gameStateManager != null && gameStateManager.Current == GameState.Paused)
                settingsPanel.Hide();
            gameStateManager?.TogglePause();
        }
    }

    private void WirePlayerPanels()
    {
        GameObject player = GameObject.FindGameObjectWithTag(PlayerTag);
        if (player == null)
        {
            if (!warnedMissingPlayer)
            {
                Debug.LogWarning($"UIManager: no GameObject tagged \"{PlayerTag}\" found; data panels will show placeholder state until the Player appears.", this);
                warnedMissingPlayer = true;
            }

            return;
        }

        statsPanel.Bind(player.GetComponentInParent<CharacterStats>());
        inventoryPanel.Bind(player.GetComponentInParent<Inventory>());
        equipmentPanel.Bind(player.GetComponentInParent<Equipment>());
        playerPanelsWired = true;
    }

    private static void TogglePanel(UIPanel panel)
    {
        if (panel == null) return;

        if (panel.IsVisible) panel.Hide();
        else panel.Show();
    }

    private static T CreatePanel<T>(Transform parent, string name) where T : UIPanel
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.AddComponent<T>();
    }
}
