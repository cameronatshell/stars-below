using UnityEngine;

/// <summary>
/// Place on the root of a chunk prefab. Stores metadata that
/// ChunkInstantiator uses to validate and position the chunk.
/// An editor script can sync these values to the corresponding
/// ChunkConfig ScriptableObject.
/// </summary>
public class ChunkAuthoring : MonoBehaviour
{
    [Tooltip("Must match the ChunkConfig's chunkId.")]
    public string chunkId;

    [Tooltip("Vertical extent of this chunk in world units.")]
    public int height = 30;

    [Tooltip("Connections to other shafts at specific local depths within this chunk.")]
    public ChunkConnection[] connections;

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 1f, 0f, 0.15f);
        Vector3 center = transform.position + Vector3.down * (height * 0.5f);
        Vector3 size = new Vector3(30f, height, 30f);
        Gizmos.DrawWireCube(center, size);

        Gizmos.color = new Color(0f, 1f, 0f, 0.5f);
        Gizmos.DrawLine(
            transform.position + Vector3.left * 15f,
            transform.position + Vector3.right * 15f);
    }
}
