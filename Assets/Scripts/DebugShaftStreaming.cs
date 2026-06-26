using UnityEngine;

/// <summary>
/// Drop-in replacement for DebugShaft that exercises the full open-world
/// shaft streaming pipeline. On Start it programmatically builds a
/// ShaftConfig with N procedural chunks, registers the PCG generator,
/// creates a ShaftStreamingManager (if needed), and enters the shaft.
///
/// Usage:
///   1. Disable or remove DebugShaft from the scene.
///   2. Add this component to any GameObject.
///   3. Hit Play -- the player spawns at the shaft mouth and falls
///      through procedurally streamed chunks.
///   4. Watch the Hierarchy: chunks appear/disappear as you descend.
///   5. Rotate (Q/E) to verify wall visibility per chunk.
///   6. Grapple to verify GrapplePoints work in streamed chunks.
/// </summary>
public class DebugShaftStreaming : MonoBehaviour
{
    [Header("Shaft Dimensions")]
    [Tooltip("Number of vertical chunks in the test shaft.")]
    [SerializeField] private int chunkCount = 20;

    [Tooltip("Height of each chunk in world units.")]
    [SerializeField] private int chunkHeight = 30;

    [Tooltip("Half-extent of the shaft cross-section.")]
    [SerializeField] private float shaftWidth = 15f;

    [Header("Generation")]
    [Tooltip("Base seed for procedural generation.")]
    [SerializeField] private int seed = 42;

    [Header("Shaft Origin")]
    [Tooltip("World-space position of depth 0 (shaft mouth). Uses this transform's position if left at zero.")]
    [SerializeField] private Vector3 originOverride;

    void Start()
    {
        ChunkInstantiator.SetProceduralGenerator(new ProceduralChunkGenerator());

        Vector3 origin = originOverride != Vector3.zero
            ? originOverride
            : transform.position;

        var shaft = CreateShaftConfig(origin);
        EnsureShaftStreamingManager();

        ShaftStreamingManager.Instance.EnterShaft(shaft);

        Debug.Log($"[DebugShaftStreaming] Entered shaft: {shaft.shaftId} " +
                  $"({shaft.chunks.Count} chunks, {shaft.chunks.Count * chunkHeight} units deep)");
    }

    private ShaftConfig CreateShaftConfig(Vector3 origin)
    {
        var shaft = ScriptableObject.CreateInstance<ShaftConfig>();
        shaft.shaftId = "debug_streaming";
        shaft.shaftWidth = shaftWidth;
        shaft.worldOrigin = origin;
        shaft.biome = "debug";

        for (int i = 0; i < chunkCount; i++)
        {
            var chunk = ScriptableObject.CreateInstance<ChunkConfig>();
            chunk.chunkId = $"debug_chunk_{i}";
            chunk.depthStart = i * chunkHeight;
            chunk.depthEnd = (i + 1) * chunkHeight;
            chunk.type = ChunkType.Procedural;
            chunk.seed = seed;
            chunk.connections = new ChunkConnection[0];

            shaft.chunks.Add(chunk);
        }

        return shaft;
    }

    private void EnsureShaftStreamingManager()
    {
        if (ShaftStreamingManager.Instance != null) return;

        var go = new GameObject("ShaftStreamingManager");
        go.AddComponent<ShaftStreamingManager>();
    }
}
