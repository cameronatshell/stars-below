using UnityEngine;

/// <summary>
/// Creates ChunkInstance objects from ChunkConfig data. For authored chunks
/// this instantiates the prefab; for procedural chunks it delegates to
/// an IChunkGenerator (set via SetProceduralGenerator, added in Phase 6).
/// </summary>
public static class ChunkInstantiator
{
    private static IChunkGenerator proceduralGenerator;

    public static void SetProceduralGenerator(IChunkGenerator generator)
    {
        proceduralGenerator = generator;
    }

    public static ChunkInstance Load(ChunkConfig config, ShaftConfig shaft)
    {
        var instance = new ChunkInstance(config);

        Vector3 position = shaft.worldOrigin + Vector3.down * config.depthStart;
        GameObject root = null;

        switch (config.type)
        {
            case ChunkType.Authored:
                if (config.prefab == null)
                {
                    Debug.LogError(
                        $"[ChunkInstantiator] Authored chunk '{config.chunkId}' has no prefab assigned.");
                    return instance;
                }
                root = Object.Instantiate(config.prefab, position, Quaternion.identity);
                break;

            case ChunkType.Procedural:
                if (proceduralGenerator == null)
                {
                    Debug.LogError(
                        $"[ChunkInstantiator] No procedural generator registered for chunk '{config.chunkId}'.");
                    return instance;
                }
                root = proceduralGenerator.Generate(config, shaft);
                root.transform.position = position;
                break;
        }

        if (root != null)
        {
            root.name = $"Chunk_{config.chunkId}_d{config.depthStart}";
            instance.SetRoot(root);
        }

        return instance;
    }
}
