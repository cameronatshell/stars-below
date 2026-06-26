using UnityEngine;

/// <summary>
/// Keeps a sprite (or any transform) facing the camera as the shaft rotates.
/// Attach to any GameObject with a SpriteRenderer — platforms, decorations, NPCs, etc.
/// The Player handles its own billboarding internally, so this is for everything else.
///
/// Un-parents itself at runtime so non-uniform parent scale (e.g. stretched 3D
/// platform cubes) cannot distort the billboard rotation.
/// </summary>
public class SpriteBillboard : MonoBehaviour
{
    private Transform followTarget;
    private Vector3 localOffset;
    private Quaternion flipRotation;

    void Start()
    {
        float z = transform.localEulerAngles.z;
        flipRotation = Quaternion.Euler(0f, 0f, z);

        if (transform.parent != null)
        {
            followTarget = transform.parent;
            localOffset = transform.localPosition;
            transform.SetParent(null, true);

            if (followTarget.CompareTag("Player"))
                DontDestroyOnLoad(gameObject);
        }
    }

    void LateUpdate()
    {
        if (followTarget != null)
            transform.position = followTarget.TransformPoint(localOffset);

        var rm = WorldRotationManager.Instance;
        if (rm != null)
            transform.rotation = rm.GetSmoothRotation() * flipRotation;
    }
}
