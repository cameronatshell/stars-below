using UnityEngine;

/// <summary>
/// Marks a position as the player spawn point for a scene.
/// Place an empty GameObject with this component where the player should appear.
/// SceneTransitionManager matches by spawnId to pick the correct one.
/// </summary>
public class SpawnPoint : MonoBehaviour
{
    [Tooltip("Unique ID so the correct spawn is chosen (e.g. 'fromWastes', 'fromForest').")]
    [SerializeField] private string spawnId;

    public string SpawnId => spawnId;

    void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, 0.5f);
        Gizmos.DrawLine(transform.position, transform.position + Vector3.up * 2f);
    }
}
