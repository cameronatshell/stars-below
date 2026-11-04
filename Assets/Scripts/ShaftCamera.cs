using UnityEngine;

/// <summary>
/// Perspective third-person camera that follows the player and sits behind them along the
/// current world facing, easing/snapping its yaw with the world's 90-degree rotation.
///
/// Setup:
///   1. Attach to your Camera GameObject.
///   2. Assign the player's Transform as the target.
///   3. Adjust distance/height (camera offset behind and above the player) and fieldOfView.
/// </summary>
[RequireComponent(typeof(Camera))]
public class ShaftCamera : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float distance = 12f;
    [SerializeField] private float height = 4f;
    [SerializeField] private float fieldOfView = 50f;
    [SerializeField] private float followSmoothTime = 0.2f;
    [SerializeField] private float lookHeightOffset = 1.5f;

    private Camera cam;
    private Vector3 smoothedFollowPoint;
    private Vector3 followVelocity;

    void Awake()
    {
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);

        cam = GetComponent<Camera>();
        cam.orthographic = false;
        cam.fieldOfView = fieldOfView;
    }

    void Start()
    {
        if (target != null)
        {
            smoothedFollowPoint = target.position;
        }
    }

    void LateUpdate()
    {
        var rm = WorldRotationManager.Instance;
        if (rm == null || target == null) return;

        Vector3 desiredFollowPoint = target.position;
        smoothedFollowPoint = Vector3.SmoothDamp(smoothedFollowPoint, desiredFollowPoint, ref followVelocity, followSmoothTime);

        Vector3 offset = rm.GetSmoothRotation() * new Vector3(0f, height, -distance);
        transform.position = smoothedFollowPoint + offset;

        Vector3 lookPoint = smoothedFollowPoint + Vector3.up * lookHeightOffset;
        transform.LookAt(lookPoint, Vector3.up);
    }
}
