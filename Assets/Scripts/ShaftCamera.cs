using UnityEngine;

/// <summary>
/// Orthographic camera that orbits the vertical shaft centre and tracks the player's Y position.
///
/// Setup:
///   1. Attach to your Camera GameObject.
///   2. Assign the player's Transform as the target.
///   3. Adjust orbitDistance (how far back the camera sits) and orthoSize to frame the shaft.
/// </summary>
[RequireComponent(typeof(Camera))]
public class ShaftCamera : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float orbitDistance = 30f;
    [SerializeField] private float orthoSize = 10f;
    [SerializeField] private float verticalSmoothTime = 0.2f;
    [SerializeField] private float horizontalSmoothTime = 0.15f;
    [SerializeField] private float verticalOffset = 2f;

    private Camera cam;
    private Vector3 smoothedTarget;
    private Vector3 targetVelocity;

    void Awake()
    {
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);

        cam = GetComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = orthoSize;
    }

    void Start()
    {
        if (target != null)
        {
            Vector3 lateral = StripDepth(target.position, WorldRotationManager.Instance);
            smoothedTarget = new Vector3(lateral.x, target.position.y + verticalOffset, lateral.z);
        }
    }

    void LateUpdate()
    {
        var rm = WorldRotationManager.Instance;
        if (rm == null || target == null) return;

        Vector3 lateral = StripDepth(target.position, rm);
        Vector3 desiredTarget = new Vector3(lateral.x, target.position.y + verticalOffset, lateral.z);

        float smoothX = Mathf.SmoothDamp(smoothedTarget.x, desiredTarget.x, ref targetVelocity.x, horizontalSmoothTime);
        float smoothY = Mathf.SmoothDamp(smoothedTarget.y, desiredTarget.y, ref targetVelocity.y, verticalSmoothTime);
        float smoothZ = Mathf.SmoothDamp(smoothedTarget.z, desiredTarget.z, ref targetVelocity.z, horizontalSmoothTime);
        smoothedTarget = new Vector3(smoothX, smoothY, smoothZ);

        Vector3 offset = rm.GetSmoothRotation() * new Vector3(0f, 0f, -orbitDistance);

        transform.position = smoothedTarget + offset;
        transform.LookAt(smoothedTarget, Vector3.up);
    }

    private static Vector3 StripDepth(Vector3 pos, WorldRotationManager rm)
    {
        Vector3 fwd = rm != null
            ? rm.GetSmoothRotation() * Vector3.forward
            : Vector3.forward;
        return pos - fwd * Vector3.Dot(pos, fwd);
    }
}
