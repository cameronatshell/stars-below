using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Streams vertical shaft chunks around the player's Y position.
/// Maintains a sliding window of active chunks (gameplay-ready) surrounded
/// by a buffer of loaded-but-inactive chunks for seamless transitions.
///
/// Lifecycle: Unloaded → Loading → Ready → Active → Ready → Unloading → Unloaded
///
/// Place on a dedicated GameObject in the first scene. Persists via
/// DontDestroyOnLoad. Activate a shaft by calling EnterShaft().
/// </summary>
public class ShaftStreamingManager : MonoBehaviour
{
    public static ShaftStreamingManager Instance { get; private set; }

    [Header("Streaming Window")]
    [Tooltip("Number of chunks above and below the player that are fully active.")]
    [SerializeField] private int activeRadius = 2;

    [Tooltip("Extra chunks beyond activeRadius that are loaded but inactive (buffer).")]
    [SerializeField] private int bufferRadius = 1;

    [Tooltip("Re-evaluate chunk loading every N frames.")]
    [SerializeField] private int evaluationInterval = 5;

    private ShaftConfig activeShaft;
    private readonly Dictionary<string, ChunkInstance> instances = new Dictionary<string, ChunkInstance>();
    private readonly Dictionary<string, int> chunkIndexCache = new Dictionary<string, int>();
    private Transform playerTransform;
    private int frameCounter;

    public ShaftConfig ActiveShaft => activeShaft;
    public bool IsActive => activeShaft != null;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
    }

    /// <summary>
    /// Activate streaming for the given shaft. If another shaft is active
    /// it is exited first (all its chunks are unloaded).
    /// </summary>
    public void EnterShaft(ShaftConfig shaft)
    {
        if (activeShaft != null)
            ExitShaft();

        activeShaft = shaft;
        RebuildIndexCache();
        AcquirePlayer();
        EvaluateChunks();
    }

    /// <summary>
    /// Tear down all loaded chunks and deactivate shaft streaming.
    /// </summary>
    public void ExitShaft()
    {
        foreach (var kvp in instances)
            kvp.Value.Unload();

        instances.Clear();
        chunkIndexCache.Clear();
        activeShaft = null;
    }

    void Update()
    {
        if (activeShaft == null) return;

        if (playerTransform == null)
            AcquirePlayer();
        if (playerTransform == null) return;

        frameCounter++;
        if (frameCounter >= evaluationInterval)
        {
            frameCounter = 0;
            EvaluateChunks();
        }
    }

    private void EvaluateChunks()
    {
        if (activeShaft == null || playerTransform == null) return;

        float playerDepth = GetPlayerDepth();
        int playerChunkIdx = GetChunkIndexAtDepth(playerDepth);

        int count = activeShaft.chunks.Count;
        int activeMin = Mathf.Max(0, playerChunkIdx - activeRadius);
        int activeMax = Mathf.Min(count - 1, playerChunkIdx + activeRadius);
        int bufferMin = Mathf.Max(0, playerChunkIdx - activeRadius - bufferRadius);
        int bufferMax = Mathf.Min(count - 1, playerChunkIdx + activeRadius + bufferRadius);

        UnloadOutOfRange(bufferMin, bufferMax);
        LoadAndActivateRange(bufferMin, bufferMax, activeMin, activeMax);
    }

    private void UnloadOutOfRange(int bufferMin, int bufferMax)
    {
        List<string> toRemove = null;

        foreach (var kvp in instances)
        {
            if (!chunkIndexCache.TryGetValue(kvp.Key, out int idx))
                idx = -1;

            if (idx < bufferMin || idx > bufferMax)
            {
                kvp.Value.Unload();
                if (toRemove == null) toRemove = new List<string>();
                toRemove.Add(kvp.Key);
            }
        }

        if (toRemove != null)
        {
            for (int i = 0; i < toRemove.Count; i++)
                instances.Remove(toRemove[i]);
        }
    }

    private void LoadAndActivateRange(int bufferMin, int bufferMax, int activeMin, int activeMax)
    {
        for (int i = bufferMin; i <= bufferMax; i++)
        {
            var config = activeShaft.chunks[i];

            if (!instances.TryGetValue(config.chunkId, out var instance))
            {
                instance = ChunkInstantiator.Load(config, activeShaft);
                instances[config.chunkId] = instance;
            }

            bool shouldBeActive = i >= activeMin && i <= activeMax;

            if (shouldBeActive && instance.State == ChunkState.Ready)
                instance.Activate();
            else if (!shouldBeActive && instance.State == ChunkState.Active)
                instance.Deactivate();
        }
    }

    /// <summary>
    /// Player depth is the vertical distance below the shaft's world origin.
    /// Positive = deeper underground.
    /// </summary>
    private float GetPlayerDepth()
    {
        return activeShaft.worldOrigin.y - playerTransform.position.y;
    }

    private int GetChunkIndexAtDepth(float depth)
    {
        var chunks = activeShaft.chunks;
        for (int i = 0; i < chunks.Count; i++)
        {
            if (depth >= chunks[i].depthStart && depth < chunks[i].depthEnd)
                return i;
        }

        if (depth < 0 || chunks.Count == 0) return 0;
        return chunks.Count - 1;
    }

    private void RebuildIndexCache()
    {
        chunkIndexCache.Clear();
        if (activeShaft == null) return;
        for (int i = 0; i < activeShaft.chunks.Count; i++)
            chunkIndexCache[activeShaft.chunks[i].chunkId] = i;
    }

    private void AcquirePlayer()
    {
        var player = GameObject.FindGameObjectWithTag("Player");
        playerTransform = player != null ? player.transform : null;
    }
}
