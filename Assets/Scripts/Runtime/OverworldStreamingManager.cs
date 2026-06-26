using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Additively loads and unloads overworld scenes based on the player's
/// XZ position and each scene's world-space bounds (defined in WorldConfig).
///
/// Scenes within loadRadius are loaded additively; scenes beyond unloadRadius
/// are removed. StreamingBoundary triggers can call PreloadScene() for
/// early loading before the player reaches the distance threshold.
///
/// Coexists with SceneTransitionManager, which remains available for hard
/// transitions (building interiors, cutscene teleports, etc.).
/// </summary>
public class OverworldStreamingManager : MonoBehaviour
{
    public static OverworldStreamingManager Instance { get; private set; }

    [SerializeField] private WorldConfig worldConfig;

    [Header("Streaming Distances")]
    [Tooltip("Distance from scene bounds at which the scene begins loading.")]
    [SerializeField] private float loadRadius = 150f;

    [Tooltip("Distance from scene bounds beyond which the scene is unloaded.")]
    [SerializeField] private float unloadRadius = 200f;

    [Header("Evaluation")]
    [Tooltip("Seconds between proximity checks.")]
    [SerializeField] private float evaluationInterval = 0.5f;

    private readonly Dictionary<string, SceneStreamState> sceneStates =
        new Dictionary<string, SceneStreamState>();

    private Transform playerTransform;
    private float evalTimer;

    private enum SceneStreamState { Unloaded, Loading, Loaded, Unloading }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        AcquirePlayer();
        InitSceneStates();
    }

    void Update()
    {
        if (worldConfig == null) return;

        if (playerTransform == null)
            AcquirePlayer();
        if (playerTransform == null) return;

        evalTimer -= Time.unscaledDeltaTime;
        if (evalTimer > 0f) return;
        evalTimer = evaluationInterval;

        EvaluateScenes();
    }

    /// <summary>
    /// Force-preload a scene regardless of distance. Called by StreamingBoundary
    /// when the player enters a preload trigger zone.
    /// </summary>
    public void PreloadScene(string sceneName)
    {
        if (!sceneStates.ContainsKey(sceneName)) return;
        if (sceneStates[sceneName] != SceneStreamState.Unloaded) return;
        StartCoroutine(LoadSceneAdditive(sceneName));
    }

    private void EvaluateScenes()
    {
        Vector3 playerPos = playerTransform.position;

        foreach (var entry in worldConfig.overworldScenes)
        {
            float dist = DistanceToBounds(playerPos, entry.worldBounds);
            var state = sceneStates[entry.sceneName];

            if (dist <= loadRadius && state == SceneStreamState.Unloaded)
            {
                StartCoroutine(LoadSceneAdditive(entry.sceneName));
            }
            else if (dist > unloadRadius && state == SceneStreamState.Loaded)
            {
                StartCoroutine(UnloadSceneAdditive(entry.sceneName));
            }
        }
    }

    private IEnumerator LoadSceneAdditive(string sceneName)
    {
        sceneStates[sceneName] = SceneStreamState.Loading;

        var op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
        if (op == null)
        {
            Debug.LogError($"[OverworldStreaming] Failed to start loading scene '{sceneName}'.");
            sceneStates[sceneName] = SceneStreamState.Unloaded;
            yield break;
        }

        while (!op.isDone)
            yield return null;

        sceneStates[sceneName] = SceneStreamState.Loaded;
    }

    private IEnumerator UnloadSceneAdditive(string sceneName)
    {
        sceneStates[sceneName] = SceneStreamState.Unloading;

        var op = SceneManager.UnloadSceneAsync(sceneName);
        if (op == null)
        {
            sceneStates[sceneName] = SceneStreamState.Loaded;
            yield break;
        }

        while (!op.isDone)
            yield return null;

        sceneStates[sceneName] = SceneStreamState.Unloaded;
    }

    private void InitSceneStates()
    {
        if (worldConfig == null)
        {
            Debug.LogWarning("[OverworldStreaming] No WorldConfig assigned.");
            return;
        }

        foreach (var entry in worldConfig.overworldScenes)
        {
            bool alreadyLoaded = SceneManager.GetSceneByName(entry.sceneName).isLoaded;
            sceneStates[entry.sceneName] =
                alreadyLoaded ? SceneStreamState.Loaded : SceneStreamState.Unloaded;
        }
    }

    private void AcquirePlayer()
    {
        var player = GameObject.FindGameObjectWithTag("Player");
        playerTransform = player != null ? player.transform : null;
    }

    private static float DistanceToBounds(Vector3 point, Bounds bounds)
    {
        return Vector3.Distance(point, bounds.ClosestPoint(point));
    }
}
