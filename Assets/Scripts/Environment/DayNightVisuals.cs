using UnityEngine;

/// <summary>
/// Interpreter layer for a 3D day/night cycle. Reads
/// <see cref="TimeService.Instance.TimeOfDay01"/> each frame and maps it to a directional
/// <see cref="Light"/>'s color, intensity, and sky-arc rotation (and optionally the camera
/// background) via Inspector-authored gradients and curves — not code branches. Never
/// advances time. Place on a per-scene rig referencing the scene's sun light.
/// </summary>
public class DayNightVisuals : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Directional light driven by this rig, representing the sun.")]
    [SerializeField] private Light sun;

    [Header("Light Over Day")]
    [Tooltip("Sun color over the day (0 = midnight, 0.5 = noon).")]
    [SerializeField] private Gradient lightColor;

    [Tooltip("Sun intensity over the day (0 = night, 1 = midday peak).")]
    [SerializeField] private AnimationCurve lightIntensity = new AnimationCurve(
        new Keyframe(0f, 0.15f),
        new Keyframe(0.22f, 0.15f),
        new Keyframe(0.25f, 0.35f),
        new Keyframe(0.5f, 1f),
        new Keyframe(0.75f, 0.35f),
        new Keyframe(0.78f, 0.15f),
        new Keyframe(1f, 0.15f));

    [Header("Sun Rotation")]
    [Tooltip("When enabled, the sun's transform rotation is driven along a day/night arc.")]
    [SerializeField] private bool rotateSun = true;

    [Tooltip("Compass heading (degrees around world Y) of the sun's rising-to-setting arc. " +
        "At TimeOfDay01 = 0.25 the sun rises toward this heading; at 0.75 it sets toward the opposite heading.")]
    [SerializeField] private float sunAxisYaw = 0f;

    [Tooltip("Altitude (degrees above the horizon) the sun reaches at noon. 90 = directly overhead.")]
    [Range(0f, 90f)]
    [SerializeField] private float sunPeakAltitude = 90f;

    [Header("Sky / Background (optional)")]
    [Tooltip("When enabled, camera background color is driven by backgroundColor.")]
    [SerializeField] private bool controlCameraBackground = false;

    [Tooltip("Camera whose background is tinted. Falls back to Camera.main when null.")]
    [SerializeField] private Camera skyCamera;

    [Tooltip("Camera background color over the day.")]
    [SerializeField] private Gradient backgroundColor;

    private bool warnedNoTimeService;

    void Update()
    {
        if (TimeService.Instance == null)
        {
            if (!warnedNoTimeService)
            {
                Debug.LogWarning("[DayNightVisuals] No TimeService in scene; day/night visuals will not update.");
                warnedNoTimeService = true;
            }
            return;
        }

        warnedNoTimeService = false;

        float t = TimeService.Instance.TimeOfDay01;

        if (sun != null)
        {
            sun.color = lightColor.Evaluate(t);
            sun.intensity = Mathf.Max(0f, lightIntensity.Evaluate(t));

            if (rotateSun)
                sun.transform.rotation = EvaluateSunRotation(t);
        }

        if (controlCameraBackground)
        {
            Camera cam = skyCamera != null ? skyCamera : Camera.main;
            if (cam != null)
                cam.backgroundColor = backgroundColor.Evaluate(t);
        }
    }

    /// <summary>
    /// Maps normalized time-of-day to the sun's world rotation. A directional light shines
    /// along its local +Z axis (<see cref="Transform.forward"/>), so this returns the
    /// rotation whose forward vector points from the sun toward the ground.
    ///
    /// The sun sweeps a single great-circle arc once per day:
    /// - 0.25 (sunrise): forward is horizontal, aimed toward <see cref="sunAxisYaw"/> — the
    ///   sun sits low on the eastern horizon.
    /// - 0.5 (noon): forward reaches its steepest downward pitch (<see cref="sunPeakAltitude"/>
    ///   above the horizon) — the sun is at its highest point.
    /// - 0.75 (sunset): forward is horizontal again, aimed toward the opposite heading — the
    ///   sun sits low on the western horizon.
    /// - Outside [0.25, 0.75] (night): the arc continues below the horizon, bottoming out at
    ///   1.0 / 0.0 (midnight). The light curve should evaluate near 0 there, so the exact
    ///   angle is unimportant.
    /// </summary>
    Quaternion EvaluateSunRotation(float t)
    {
        // Hour angle: 0 at sunrise, 90 at noon, 180 at sunset, 270 at midnight.
        float hourAngle = (t - 0.25f) * 360f;

        // Rotating a horizontal forward vector by hourAngle around the world +X axis traces
        // an arc that peaks straight down (90° altitude) at noon. Tilting that rotation axis
        // around +Z lowers the peak to sunPeakAltitude while keeping the sunrise/sunset
        // horizon points unchanged.
        float axisTilt = 90f - sunPeakAltitude;
        Vector3 arcAxis = Quaternion.Euler(0f, 0f, axisTilt) * Vector3.right;
        Quaternion arc = Quaternion.AngleAxis(hourAngle, arcAxis);

        // Orient the whole arc plane to the desired compass heading.
        Quaternion heading = Quaternion.Euler(0f, sunAxisYaw, 0f);

        return heading * arc;
    }

    void Reset()
    {
        lightColor = new Gradient();
        lightColor.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.35f, 0.4f, 0.6f), 0f),
                new GradientColorKey(new Color(1f, 0.6f, 0.35f), 0.25f),
                new GradientColorKey(new Color(1f, 0.97f, 0.9f), 0.5f),
                new GradientColorKey(new Color(1f, 0.5f, 0.3f), 0.75f),
                new GradientColorKey(new Color(0.35f, 0.4f, 0.6f), 1f),
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(1f, 1f),
            });

        backgroundColor = new Gradient();
        backgroundColor.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.02f, 0.03f, 0.08f), 0f),
                new GradientColorKey(new Color(0.9f, 0.5f, 0.4f), 0.25f),
                new GradientColorKey(new Color(0.4f, 0.6f, 0.85f), 0.5f),
                new GradientColorKey(new Color(0.85f, 0.45f, 0.35f), 0.75f),
                new GradientColorKey(new Color(0.02f, 0.03f, 0.08f), 1f),
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(1f, 1f),
            });

        lightIntensity = new AnimationCurve(
            new Keyframe(0f, 0.15f),
            new Keyframe(0.22f, 0.15f),
            new Keyframe(0.25f, 0.35f),
            new Keyframe(0.5f, 1f),
            new Keyframe(0.75f, 0.35f),
            new Keyframe(0.78f, 0.15f),
            new Keyframe(1f, 0.15f));

        rotateSun = true;
        sunAxisYaw = 0f;
        sunPeakAltitude = 90f;
    }
}
