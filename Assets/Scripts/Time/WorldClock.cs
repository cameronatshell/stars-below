using UnityEngine;

/// <summary>
/// Global "the world moves when you move" clock (SUPERHOT-style time dilation).
/// The player and camera always run on real time; everything else in the world should
/// read <see cref="ScaledDeltaTime"/> / <see cref="ScaledFixedDeltaTime"/> instead of
/// <c>Time.deltaTime</c> / <c>Time.fixedDeltaTime</c> so it advances only as fast as the
/// player is active. Drives the discrete tick economy via <see cref="TickDirector"/>.
/// </summary>
public class WorldClock : MonoBehaviour
{
    public static WorldClock Instance { get; private set; }

    [Header("Time Scale")]
    [Tooltip("World time scale while the player is idle. The world creeps but never fully freezes.")]
    [SerializeField] private float idleTimeScale = 0.05f;

    [Tooltip("Player speed (planar + vertical) at or above which TimeScale reaches 1 (full real time).")]
    [SerializeField] private float speedForFullTime = 4f;

    [Tooltip("Lerp rate for TimeScale easing toward its target, so it doesn't strobe.")]
    [SerializeField] private float smoothing = 8f;

    /// <summary>Current world time scale in [idleTimeScale, 1].</summary>
    public float TimeScale { get; private set; }

    /// <summary>Real Time.deltaTime scaled by <see cref="TimeScale"/>. Use for world actors' per-frame motion.</summary>
    public float ScaledDeltaTime => Time.deltaTime * TimeScale;

    /// <summary>Real Time.fixedDeltaTime scaled by <see cref="TimeScale"/>. Use for world actors' physics steps.</summary>
    public float ScaledFixedDeltaTime => Time.fixedDeltaTime * TimeScale;

    private Player player;
    private bool forceFullTimeThisFrame;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);

        TimeScale = idleTimeScale;
    }

    void Update()
    {
        FindPlayerIfNeeded();

        float playerActivity = player != null ? player.ActivitySpeed : 0f;
        float target = forceFullTimeThisFrame
            ? 1f
            : Mathf.Lerp(idleTimeScale, 1f, Mathf.Clamp01(playerActivity / speedForFullTime));

        TimeScale = Mathf.MoveTowards(TimeScale, target, smoothing * Time.deltaTime);
        forceFullTimeThisFrame = false;
    }

    /// <summary>
    /// Forces the target TimeScale to 1 for this frame only, overriding the player-activity
    /// derived target. Intended for future committed actions (e.g. grappling) that should run
    /// at full real time regardless of measured player speed. Not currently called by anything;
    /// callers must invoke it every frame they want the override to apply.
    /// </summary>
    public void RequestFullTime()
    {
        forceFullTimeThisFrame = true;
    }

    private void FindPlayerIfNeeded()
    {
        if (player != null) return;

        var playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
            player = playerObject.GetComponent<Player>();
    }
}
