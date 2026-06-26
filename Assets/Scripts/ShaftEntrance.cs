using UnityEngine;

/// <summary>
/// Placed in an overworld scene at the mouth of a shaft. When the player
/// enters the trigger, shaft streaming activates for the referenced shaft.
/// When the player ascends back above depth 0, shaft streaming deactivates
/// and the player returns to the overworld.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class ShaftEntrance : MonoBehaviour
{
    [SerializeField] private ShaftConfig shaftConfig;

    [Tooltip("Use a fade transition when entering / exiting the shaft.")]
    [SerializeField] private bool useFadeTransition = true;

    [SerializeField] private string areaDisplayName;

    [Tooltip("How far above depth 0 the player must climb to trigger shaft exit.")]
    [SerializeField] private float exitThreshold = 2f;

    private bool playerInShaft;

    void Awake()
    {
        GetComponent<BoxCollider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (playerInShaft) return;
        EnterShaft();
    }

    void Update()
    {
        if (!playerInShaft) return;

        var streaming = ShaftStreamingManager.Instance;
        if (streaming == null || !streaming.IsActive) return;

        var player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return;

        float depth = shaftConfig.worldOrigin.y - player.transform.position.y;
        if (depth < -exitThreshold)
            ExitShaft();
    }

    private void EnterShaft()
    {
        var streaming = ShaftStreamingManager.Instance;
        if (streaming == null)
        {
            Debug.LogError("[ShaftEntrance] No ShaftStreamingManager found.");
            return;
        }

        playerInShaft = true;

        if (useFadeTransition && !string.IsNullOrEmpty(areaDisplayName))
        {
            // SceneTransitionManager could show the area name here in a future pass
        }

        streaming.EnterShaft(shaftConfig);
    }

    private void ExitShaft()
    {
        playerInShaft = false;

        var streaming = ShaftStreamingManager.Instance;
        if (streaming != null)
            streaming.ExitShaft();
    }

    void OnDrawGizmos()
    {
        var col = GetComponent<BoxCollider>();
        if (col == null) return;

        Gizmos.color = new Color(0f, 1f, 1f, 0.3f);
        Matrix4x4 matrix = Matrix4x4.TRS(
            transform.TransformPoint(col.center),
            transform.rotation,
            transform.lossyScale);
        Gizmos.matrix = matrix;
        Gizmos.DrawCube(Vector3.zero, col.size);
        Gizmos.DrawWireCube(Vector3.zero, col.size);
        Gizmos.matrix = Matrix4x4.identity;
    }
}
