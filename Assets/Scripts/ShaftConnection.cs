using UnityEngine;

/// <summary>
/// Placed inside a chunk at a depth where two shafts connect.
/// When the player enters the trigger, ShaftStreamingManager swaps
/// from the current shaft to the target shaft at the specified depth.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class ShaftConnection : MonoBehaviour
{
    [SerializeField] private ShaftConfig targetShaft;

    [Tooltip("Depth in the target shaft where the player emerges.")]
    [SerializeField] private int targetDepth;

    [Tooltip("Use a fade transition when crossing between shafts.")]
    [SerializeField] private bool useFadeTransition = true;

    [SerializeField] private string areaDisplayName;

    void Awake()
    {
        GetComponent<BoxCollider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        var streaming = ShaftStreamingManager.Instance;
        if (streaming == null) return;

        if (targetShaft == null)
        {
            Debug.LogWarning("ShaftConnection: targetShaft is not assigned; cannot cross shafts.", this);
            return;
        }

        Vector3 targetPos = targetShaft.worldOrigin + Vector3.down * targetDepth;

        if (useFadeTransition && !string.IsNullOrEmpty(areaDisplayName))
        {
            // SceneTransitionManager could coordinate a fade here in a future pass
        }

        streaming.EnterShaft(targetShaft);

        var rb = other.GetComponent<Rigidbody>()
              ?? other.GetComponentInParent<Rigidbody>();

        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.position = targetPos;
            other.transform.position = targetPos;
        }
        else
        {
            other.transform.position = targetPos;
        }
    }

    void OnDrawGizmos()
    {
        var col = GetComponent<BoxCollider>();
        if (col == null) return;

        Gizmos.color = new Color(1f, 0.5f, 0f, 0.3f);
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
