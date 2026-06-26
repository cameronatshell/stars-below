using UnityEngine;

public enum ChunkType
{
    Authored,
    Procedural
}

[System.Serializable]
public struct ChunkConnection
{
    [Tooltip("ID of the shaft this connection leads to.")]
    public string targetShaftId;

    [Tooltip("Depth in the target shaft where the connection emerges.")]
    public int depthInTargetShaft;

    [Tooltip("Local depth within this chunk where the connection is located.")]
    public int localDepth;
}

[CreateAssetMenu(fileName = "NewChunk", menuName = "Devolve/Chunk Config")]
public class ChunkConfig : ScriptableObject
{
    [Tooltip("Unique identifier within the parent shaft.")]
    public string chunkId;

    [Tooltip("World-unit depth where this chunk begins (top edge).")]
    public int depthStart;

    [Tooltip("World-unit depth where this chunk ends (bottom edge).")]
    public int depthEnd;

    public ChunkType type = ChunkType.Authored;

    [Tooltip("Prefab containing platforms, walls, grapple points, etc. Used when type is Authored.")]
    public GameObject prefab;

    [Tooltip("Seed for procedural generation. Used when type is Procedural.")]
    public int seed;

    [Tooltip("Connections to other shafts within this chunk's depth range.")]
    public ChunkConnection[] connections;
}
