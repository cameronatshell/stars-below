using System;
using UnityEngine;

/// <summary>
/// Manages Fez-style 90-degree world rotation around the vertical axis of the shaft.
/// Place on a dedicated GameObject in the scene. Singleton — access via Instance.
///
/// The Player forwards RotateLeft / RotateRight input to Rotate(-1) / Rotate(+1).
/// Other systems subscribe to OnRotationStarted / OnRotationCompleted.
/// </summary>
public class WorldRotationManager : MonoBehaviour
{
    public static WorldRotationManager Instance { get; private set; }

    [Tooltip("How quickly the rotation eases to the target (seconds).")]
    [SerializeField] private float smoothTime = 0.3f;

    public event Action OnRotationStarted;
    public event Action OnRotationCompleted;

    public bool IsRotating { get; private set; }

    /// <summary>0-3, each step is a 90-degree increment clockwise (viewed from above).</summary>
    public int FacingIndex { get; private set; }

    /// <summary>Smoothly interpolated angle for camera / visual use.</summary>
    public float SmoothedAngle { get; private set; }

    private float targetAngle;
    private float angularVelocity;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
    }

    void Update()
    {
        if (!IsRotating) return;

        SmoothedAngle = Mathf.SmoothDampAngle(
            SmoothedAngle, targetAngle, ref angularVelocity, smoothTime);

        if (Mathf.Abs(Mathf.DeltaAngle(SmoothedAngle, targetAngle)) < 0.5f)
        {
            SmoothedAngle = targetAngle;
            IsRotating = false;
            OnRotationCompleted?.Invoke();
        }
    }

    /// <param name="direction">+1 clockwise, -1 counter-clockwise (viewed from above).</param>
    public void Rotate(int direction)
    {
        if (IsRotating) return;

        FacingIndex = (FacingIndex + direction + 4) % 4;
        targetAngle += direction * 90f;
        angularVelocity = 0f;
        IsRotating = true;
        OnRotationStarted?.Invoke();
    }

    public void ResetFacing()
    {
        FacingIndex = 0;
        SmoothedAngle = 0f;
        targetAngle = 0f;
        angularVelocity = 0f;
        IsRotating = false;
    }

    /// <summary>Smooth rotation quaternion — use for camera orbit and sprite billboarding.</summary>
    public Quaternion GetSmoothRotation() => Quaternion.Euler(0f, SmoothedAngle, 0f);

    /// <summary>
    /// World-space "right" for the current (snapped, not smooth) facing.
    /// Maps to the player's left/right movement axis.
    /// </summary>
    public Vector3 GetMovementRight()
    {
        return Quaternion.Euler(0f, FacingIndex * 90f, 0f) * Vector3.right;
    }

    /// <summary>
    /// World-space "forward" (into the screen / depth axis) for the current facing.
    /// Used for depth constraint after rotation completes.
    /// </summary>
    public Vector3 GetViewForward()
    {
        return Quaternion.Euler(0f, FacingIndex * 90f, 0f) * Vector3.forward;
    }
}
