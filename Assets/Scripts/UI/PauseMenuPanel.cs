using System;
using UnityEngine;

/// <summary>
/// POC pause menu: Resume / Settings / Quit. Visibility is fully driven by
/// <see cref="GameStateManager.OnStateChanged"/> — shown only while the game is
/// <see cref="GameState.Paused"/>, hidden for every other state. Because this is UI
/// (unaffected by Time.timeScale), it keeps working even while gameplay is hard-paused.
/// </summary>
public class PauseMenuPanel : UIPanel
{
    private GameStateManager gameStateManager;
    private Action onOpenSettings;
    private Action onHideSettings;

    void Awake()
    {
        GameObject content = UIFactory.CreatePanel(transform, "PauseMenuContent", Vector2.zero, new Vector2(360f, 260f));
        SetRoot(content);

        UIFactory.CreateLabel(content.transform, "PAUSED", 24);
        UIFactory.CreateButton(content.transform, "Resume", HandleResumeClicked);
        UIFactory.CreateButton(content.transform, "Settings", HandleSettingsClicked);
        UIFactory.CreateButton(content.transform, "Quit", HandleQuitClicked);

        Hide();
    }

    void OnDestroy()
    {
        Unbind();
    }

    /// <summary>
    /// Attaches the GameStateManager driving visibility, a callback invoked by the
    /// Settings button (typically <c>settingsPanel.Show</c>, wired by UIManager), and a
    /// callback to hide settings when resuming or leaving pause.
    /// </summary>
    public void Bind(GameStateManager source, Action openSettings, Action hideSettings)
    {
        Unbind();
        gameStateManager = source;
        onOpenSettings = openSettings;
        onHideSettings = hideSettings;

        if (gameStateManager != null)
            gameStateManager.OnStateChanged += HandleStateChanged;

        Refresh();
    }

    private void Unbind()
    {
        if (gameStateManager == null) return;
        gameStateManager.OnStateChanged -= HandleStateChanged;
    }

    private void HandleStateChanged(GameState previous, GameState current)
    {
        Refresh();
    }

    private void HandleResumeClicked()
    {
        onHideSettings?.Invoke();
        gameStateManager?.Resume();
    }

    private void HandleSettingsClicked()
    {
        onOpenSettings?.Invoke();
    }

    private void HandleQuitClicked()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public override void Refresh()
    {
        bool paused = gameStateManager != null && gameStateManager.Current == GameState.Paused;
        if (!paused)
            onHideSettings?.Invoke();
        SetRootActive(paused);
    }
}
