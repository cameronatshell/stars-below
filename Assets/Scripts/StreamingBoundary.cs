using UnityEngine;

/// <summary>
/// Invisible trigger zone placed at the edge of an overworld scene.
/// When the player enters, it tells OverworldStreamingManager to begin
/// preloading a neighboring scene so it is ready before the player
/// actually crosses the boundary.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class StreamingBoundary : MonoBehaviour
{
    [Tooltip("Name of the scene to begin preloading when the player enters this zone.")]
    [SerializeField] private string sceneToPreload;

    void Awake()
    {
        GetComponent<BoxCollider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        var streaming = OverworldStreamingManager.Instance;
        if (streaming != null)
            streaming.PreloadScene(sceneToPreload);
    }
}
