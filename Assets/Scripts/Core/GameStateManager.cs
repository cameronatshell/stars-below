using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Singleton owner of top-level <see cref="GameState"/> flow (menu/playing/paused/game-over)
/// and minimal scene-load helpers. Mirrors the <see cref="TimeService"/> singleton pattern.
///
/// <para><b>Hard pause vs. WorldClock dilation:</b> this manager's <see cref="Pause"/> is a hard
/// menu pause implemented as <c>Time.timeScale = 0f</c>, which freezes everything driven by
/// scaled time — physics, animation, and the player included — exactly like a classic pause menu.
/// This is a completely different mechanism from <c>WorldClock.TimeScale</c>, which is a
/// gameplay-tempo dilation ("the world moves when you move"): it always keeps running at
/// <c>Time.timeScale = 1</c> and only slows how fast *world actors* perceive time via
/// <c>WorldClock.ScaledDeltaTime</c>, while the player itself always reads real, unscaled
/// <c>Time.deltaTime</c> so it never gets sluggish. Do not conflate the two: <see cref="Pause"/>
/// must never touch <c>WorldClock.TimeScale</c>, and <c>WorldClock</c> must never touch
/// <c>Time.timeScale</c>. Note that because <c>Time.deltaTime</c> itself becomes 0 while hard
/// paused, <c>WorldClock.ScaledDeltaTime</c> also reads 0 as a side effect — world actors freeze
/// too, but only because the underlying real time froze, not because WorldClock changed its
/// own scale.
/// </summary>
public class GameStateManager : MonoBehaviour
{
    public static GameStateManager Instance { get; private set; }

    [Header("Configuration")]
    [Tooltip("GameState to enter on Awake.")]
    [SerializeField] private GameState initialState = GameState.Boot;

    /// <summary>The currently active top-level game state.</summary>
    public GameState Current { get; private set; }

    /// <summary>Fires with (previous, current) whenever <see cref="ChangeState"/> commits a change.</summary>
    public event Action<GameState, GameState> OnStateChanged;

    /// <summary>Fires with the scene name once a scene load (sync or async) completes.</summary>
    public event Action<string> OnSceneLoaded;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);

        Current = initialState;
    }

    /// <summary>
    /// Transitions to <paramref name="next"/>. No-op if already in that state. Updates
    /// <see cref="Current"/>, raises <see cref="OnStateChanged"/>, and publishes a
    /// <see cref="GameStateChangedEvent"/> on <see cref="EventBus"/>. Entering
    /// <see cref="GameState.Paused"/> sets <c>Time.timeScale = 0f</c>; leaving it restores
    /// <c>Time.timeScale = 1f</c>. Other transitions never touch <c>Time.timeScale</c>, so they
    /// cannot stomp an active pause/resume.
    /// </summary>
    public void ChangeState(GameState next)
    {
        if (next == Current) return;

        GameState previous = Current;
        Current = next;

        if (next == GameState.Paused)
            Time.timeScale = 0f;
        else if (previous == GameState.Paused)
            Time.timeScale = 1f;

        OnStateChanged?.Invoke(previous, next);
        EventBus.Publish(new GameStateChangedEvent { previous = previous, current = next });
    }

    /// <summary>Hard-pauses gameplay. Only takes effect from <see cref="GameState.Playing"/>.</summary>
    public void Pause()
    {
        if (Current != GameState.Playing) return;
        ChangeState(GameState.Paused);
    }

    /// <summary>Resumes gameplay from a hard pause. Only takes effect from <see cref="GameState.Paused"/>.</summary>
    public void Resume()
    {
        if (Current != GameState.Paused) return;
        ChangeState(GameState.Playing);
    }

    /// <summary>Pauses if currently playing, resumes if currently paused; no-op otherwise.</summary>
    public void TogglePause()
    {
        if (Current == GameState.Playing) Pause();
        else if (Current == GameState.Paused) Resume();
    }

    /// <summary>
    /// Loads <paramref name="sceneName"/> synchronously via <see cref="SceneManager"/>. Resets
    /// <c>Time.timeScale</c> to 1 first so a scene never loads while hard-paused, and raises
    /// <see cref="OnSceneLoaded"/> once the load call completes.
    /// </summary>
    public void LoadScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogWarning("[GameStateManager] LoadScene called with an empty scene name.", this);
            return;
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
        OnSceneLoaded?.Invoke(sceneName);
    }

    /// <summary>
    /// Loads <paramref name="sceneName"/> asynchronously via a coroutine over
    /// <see cref="SceneManager.LoadSceneAsync(string)"/>. Resets <c>Time.timeScale</c> to 1
    /// before starting, invokes <paramref name="onLoaded"/> (if provided) once the scene finishes
    /// loading, and then raises <see cref="OnSceneLoaded"/>.
    /// </summary>
    public void LoadSceneAsync(string sceneName, Action onLoaded = null)
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogWarning("[GameStateManager] LoadSceneAsync called with an empty scene name.", this);
            return;
        }

        StartCoroutine(LoadSceneAsyncRoutine(sceneName, onLoaded));
    }

    private IEnumerator LoadSceneAsyncRoutine(string sceneName, Action onLoaded)
    {
        Time.timeScale = 1f;

        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        if (op == null)
        {
            Debug.LogError($"[GameStateManager] Failed to start loading scene '{sceneName}'.", this);
            yield break;
        }

        while (!op.isDone)
            yield return null;

        onLoaded?.Invoke();
        OnSceneLoaded?.Invoke(sceneName);
    }
}
