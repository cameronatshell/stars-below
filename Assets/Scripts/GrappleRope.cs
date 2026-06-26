using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 3D grapple-rope system for the Fez-style rotating shaft.
///
/// Replaces DistanceJoint2D with a manual distance constraint so the rope
/// works identically in full 3D.  Rope wrapping / unwrapping projects onto
/// the current camera plane so it behaves the same regardless of facing.
///
/// Setup:
///   - LineRenderer on same GameObject (width, material, etc.)
///   - No joint components needed — distance is enforced manually.
///   - GrapplePoint components in the scene mark valid targets.
/// </summary>
[RequireComponent(typeof(LineRenderer))]
public class GrappleRope : MonoBehaviour
{
    [Header("Targeting")]
    [SerializeField] private float maxRange = 25f;
    [SerializeField] private float aimAngle = 45f;
    [SerializeField] private LayerMask solidLayers;

    [Header("Rope")]
    [SerializeField] private float maxRopeLength = 15f;
    [SerializeField] private float climbSpeed = 5f;
    [SerializeField] private float minRopeLength = 1f;
    [SerializeField] private float ropeWidth = 0.05f;
    [SerializeField] private float wrapCheckRadius = 0.1f;
    [SerializeField] private float wrapOffset = 0.1f;
    [SerializeField] private float minWrapDistance = 0.3f;

    [Header("Swing Input")]
    [SerializeField] private float swingNudge = 30f;

    [Header("Launch")]
    [SerializeField] private float launchBoost = 1.2f;
    [SerializeField] private float maxLaunchSpeed = 22f;

    [Header("Attach Feel")]
    [SerializeField] private float initialRetractSpeed = 8f;
    [SerializeField] private float initialRetractPercent = 0.15f;

    [Header("Miss Animation")]
    [SerializeField] private float missDeploySpeed = 40f;
    [SerializeField] private float missRetractSpeed = 50f;
    [SerializeField] private float missDroopDuration = 0.25f;
    [SerializeField] private float missDroopGravity = 20f;

    private LineRenderer lineRenderer;
    private Rigidbody rb;
    private WorldRotationManager rotationManager;

    private GrapplePoint currentTarget;
    private bool isGrappling;
    private float totalRopeLength;
    private float maxTotalRopeLength;
    private float retractTarget;
    private bool isRetracting;

    private bool isMissing;
    private Coroutine missCoroutine;

    private Vector3 prevPlayerPos;

    private List<Vector3> pivots = new List<Vector3>();
    private List<int> wrapSigns = new List<int>();

    public bool IsGrappling => isGrappling;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();

        lineRenderer = GetComponent<LineRenderer>();
        lineRenderer.startWidth = ropeWidth;
        lineRenderer.endWidth = ropeWidth;
        lineRenderer.enabled = false;
    }

    void Start()
    {
        rotationManager = WorldRotationManager.Instance;
    }

    void FixedUpdate()
    {
        if (!isGrappling) return;

        HandleInitialRetract();

        int prevCount;
        for (int iter = 0; iter < 10; iter++)
        {
            prevCount = pivots.Count;
            CheckForWrap();
            CheckForUnwrap();
            if (pivots.Count == prevCount) break;
        }

        EnforceDistanceConstraint();

        prevPlayerPos = transform.position;
    }

    void LateUpdate()
    {
        if (!isGrappling || pivots.Count == 0) return;

        lineRenderer.positionCount = pivots.Count + 1;
        lineRenderer.SetPosition(0, transform.position);
        for (int i = 0; i < pivots.Count; i++)
        {
            lineRenderer.SetPosition(i + 1, pivots[pivots.Count - 1 - i]);
        }
    }

    public void ToggleGrapple(Vector3 aimDirection)
    {
        if (isMissing)
        {
            CancelMiss();
            return;
        }

        if (isGrappling)
            Detach();
        else
            TryAttach(aimDirection);
    }

    /// <summary>Climb up (positive) or down (negative). Modifies total rope length.</summary>
    public void Climb(float input)
    {
        if (!isGrappling) return;

        float lockedLength = GetLockedLength();
        totalRopeLength = Mathf.Clamp(
            totalRopeLength - input * climbSpeed * Time.deltaTime,
            lockedLength + minRopeLength,
            maxTotalRopeLength
        );
    }

    /// <summary>Horizontal nudge that only works when input matches swing direction.</summary>
    public void ApplySwingInput(float horizontalInput)
    {
        if (!isGrappling || Mathf.Abs(horizontalInput) < 0.1f) return;

        Vector3 right = rotationManager != null
            ? rotationManager.GetMovementRight()
            : Vector3.right;

        float velAlongRight = Vector3.Dot(rb.linearVelocity, right);
        if (horizontalInput * velAlongRight < 0f) return;

        Vector3 anchor = pivots[pivots.Count - 1];
        Vector3 ropeDir = FlattenToView(anchor - transform.position).normalized;

        float belowFactor = Mathf.Clamp01(ropeDir.y);
        if (belowFactor < 0.1f) return;

        rb.AddForce(right * (horizontalInput * swingNudge * belowFactor));
    }

    #region Distance Constraint

    private void EnforceDistanceConstraint()
    {
        if (pivots.Count == 0) return;

        Vector3 anchor = pivots[pivots.Count - 1];
        Vector3 toPlayerFlat = FlattenToView(rb.position - anchor);
        float currentDist = toPlayerFlat.magnitude;
        float activeLength = Mathf.Max(totalRopeLength - GetLockedLength(), minRopeLength);

        if (currentDist > activeLength && currentDist > 0.001f)
        {
            Vector3 dir = toPlayerFlat / currentDist;

            float outwardSpeed = Vector3.Dot(rb.linearVelocity, dir);
            if (outwardSpeed > 0f)
                rb.linearVelocity -= dir * outwardSpeed;

            float overshoot = currentDist - activeLength;
            rb.MovePosition(rb.position - dir * overshoot);
        }
    }

    #endregion

    #region Rope Wrapping

    private void CheckForWrap()
    {
        if (pivots.Count == 0) return;

        Vector3 playerPos = transform.position;
        Vector3 anchor = pivots[pivots.Count - 1];

        Vector3 viewFwd = rotationManager != null
            ? rotationManager.GetViewForward()
            : Vector3.forward;

        Vector3 anchorFlat = FlattenToView(anchor);
        Vector3 playerFlat = FlattenToView(playerPos);
        Vector3 ropeVec = playerFlat - anchorFlat;
        float ropeDist = ropeVec.magnitude;
        if (ropeDist < 0.5f) return;
        Vector3 ropeDir = ropeVec / ropeDist;

        bool hasPrev = prevPlayerPos != Vector3.zero && prevPlayerPos != playerPos;
        Vector3 prevFlat = hasPrev ? FlattenToView(prevPlayerPos) : playerFlat;

        // OverlapBox spanning the rope segment at all depths — unlike BoxCast
        // this never skips colliders that overlap the starting volume, so the
        // rope can detect multiple corners on the same platform.
        Vector3 mid = (anchor + playerPos) * 0.5f;
        Vector3 halfSize = new Vector3(
            Mathf.Abs(playerPos.x - anchor.x) * 0.5f + 0.5f,
            Mathf.Abs(playerPos.y - anchor.y) * 0.5f + 0.5f,
            Mathf.Abs(playerPos.z - anchor.z) * 0.5f + 0.5f);
        if (Mathf.Abs(viewFwd.z) > 0.5f) halfSize.z = 50f;
        else halfSize.x = 50f;

        Collider[] nearby = Physics.OverlapBox(mid, halfSize, Quaternion.identity, solidLayers);
        if (nearby.Length == 0) return;

        ViewCoords(anchor, viewFwd, out float aH, out float aV);
        ViewCoords(playerPos, viewFwd, out float pH, out float pV);
        ViewCoords(prevPlayerPos, viewFwd, out float ppH, out float ppV);

        Vector3 bestWrapPoint = Vector3.zero;
        float bestProj = float.MaxValue;
        bool found = false;

        foreach (Collider col in nearby)
        {
            Bounds b = col.bounds;
            ViewCoords(b.min, viewFwd, out float bMinH, out float bMinV);
            ViewCoords(b.max, viewFwd, out float bMaxH, out float bMaxV);

            bool crosses = SegmentCrossesRect(
                aH, aV, pH, pV, bMinH, bMinV, bMaxH, bMaxV);
            if (!crosses && hasPrev)
                crosses = SegmentCrossesRect(
                    aH, aV, ppH, ppV, bMinH, bMinV, bMaxH, bMaxV);
            if (!crosses) continue;

            float depthCenter = Mathf.Abs(viewFwd.z) > 0.5f ? b.center.z : b.center.x;
            Vector3[] corners = Mathf.Abs(viewFwd.z) > 0.5f
                ? new Vector3[]
                {
                    new Vector3(b.min.x, b.min.y, depthCenter),
                    new Vector3(b.max.x, b.min.y, depthCenter),
                    new Vector3(b.min.x, b.max.y, depthCenter),
                    new Vector3(b.max.x, b.max.y, depthCenter),
                }
                : new Vector3[]
                {
                    new Vector3(depthCenter, b.min.y, b.min.z),
                    new Vector3(depthCenter, b.min.y, b.max.z),
                    new Vector3(depthCenter, b.max.y, b.min.z),
                    new Vector3(depthCenter, b.max.y, b.max.z),
                };

            Vector3 centerFlat = FlattenToView(b.center);

            foreach (Vector3 corner in corners)
            {
                Vector3 cFlat = FlattenToView(corner);
                Vector3 toCorner = cFlat - anchorFlat;
                float proj = Vector3.Dot(toCorner, ropeDir);

                if (proj < minWrapDistance || proj > ropeDist - minWrapDistance) continue;

                Vector3 outward = cFlat - centerFlat;
                if (outward.magnitude > 0.001f) outward = outward.normalized;
                else outward = Vector3.up;
                Vector3 candidate = corner + outward * wrapOffset;

                if (FlattenToView(candidate - anchor).magnitude < minWrapDistance) continue;
                if (FlattenToView(candidate - playerPos).magnitude < minWrapDistance) continue;

                if (proj < bestProj)
                {
                    bestProj = proj;
                    bestWrapPoint = candidate;
                    found = true;
                }
            }
        }

        if (!found) return;

        int sign = CrossSign(anchor - bestWrapPoint, playerPos - bestWrapPoint);
        pivots.Add(bestWrapPoint);
        wrapSigns.Add(sign);
    }

    /// <summary>2D coordinates in the current view plane (horizontal, vertical).</summary>
    private void ViewCoords(Vector3 pos, Vector3 viewFwd, out float h, out float v)
    {
        if (Mathf.Abs(viewFwd.z) > 0.5f) { h = pos.x; v = pos.y; }
        else { h = pos.z; v = pos.y; }
    }

    /// <summary>Slab-based line-segment vs axis-aligned rect intersection.</summary>
    private static bool SegmentCrossesRect(
        float ax, float ay, float bx, float by,
        float minX, float minY, float maxX, float maxY)
    {
        float dx = bx - ax, dy = by - ay;
        float tMin = 0f, tMax = 1f;

        if (Mathf.Abs(dx) > 0.0001f)
        {
            float t1 = (minX - ax) / dx;
            float t2 = (maxX - ax) / dx;
            if (t1 > t2) { (t1, t2) = (t2, t1); }
            tMin = Mathf.Max(tMin, t1);
            tMax = Mathf.Min(tMax, t2);
            if (tMin > tMax) return false;
        }
        else if (ax < minX || ax > maxX) return false;

        if (Mathf.Abs(dy) > 0.0001f)
        {
            float t1 = (minY - ay) / dy;
            float t2 = (maxY - ay) / dy;
            if (t1 > t2) { (t1, t2) = (t2, t1); }
            tMin = Mathf.Max(tMin, t1);
            tMax = Mathf.Min(tMax, t2);
            if (tMin > tMax) return false;
        }
        else if (ay < minY || ay > maxY) return false;

        return true;
    }

    private void CheckForUnwrap()
    {
        if (pivots.Count < 2) return;

        Vector3 playerPos = transform.position;
        Vector3 currentPivot = pivots[pivots.Count - 1];
        Vector3 prevPivot = pivots[pivots.Count - 2];

        int currentSign = CrossSign(prevPivot - currentPivot, playerPos - currentPivot);

        if (currentSign != wrapSigns[wrapSigns.Count - 1])
        {
            pivots.RemoveAt(pivots.Count - 1);
            wrapSigns.RemoveAt(wrapSigns.Count - 1);
        }
    }

    private int CrossSign(Vector3 a, Vector3 b)
    {
        Vector3 cross = Vector3.Cross(a, b);
        Vector3 viewAxis = rotationManager != null
            ? rotationManager.GetViewForward()
            : Vector3.forward;
        return Vector3.Dot(cross, viewAxis) >= 0f ? 1 : -1;
    }

    #endregion

    #region Rope Length

    private float GetLockedLength()
    {
        float length = 0f;
        for (int i = 0; i < pivots.Count - 1; i++)
        {
            length += FlattenToView(pivots[i + 1] - pivots[i]).magnitude;
        }
        return length;
    }

    #endregion

    private Vector3 FlattenToView(Vector3 v)
    {
        Vector3 fwd = rotationManager != null
            ? rotationManager.GetViewForward()
            : Vector3.forward;
        return v - fwd * Vector3.Dot(v, fwd);
    }

    private void HandleInitialRetract()
    {
        if (!isRetracting) return;

        totalRopeLength = Mathf.MoveTowards(
            totalRopeLength, retractTarget, initialRetractSpeed * Time.fixedDeltaTime);

        if (Mathf.Approximately(totalRopeLength, retractTarget))
            isRetracting = false;
    }

    private void TryAttach(Vector3 aimDirection)
    {
        if (aimDirection.sqrMagnitude < 0.01f)
            aimDirection = Vector3.up;

        aimDirection.Normalize();

        GrapplePoint bestPoint = null;
        float bestScore = float.MaxValue;
        float cosThreshold = Mathf.Cos(aimAngle * Mathf.Deg2Rad);

        GrapplePoint[] points = FindObjectsByType<GrapplePoint>(FindObjectsSortMode.None);

        foreach (GrapplePoint point in points)
        {
            Vector3 toPoint = point.transform.position - transform.position;
            Vector3 toPointFlat = FlattenToView(toPoint);
            float distance = toPointFlat.magnitude;

            if (distance > maxRange || distance < 0.001f) continue;

            float dot = Vector3.Dot(aimDirection, toPointFlat.normalized);
            if (dot < cosThreshold) continue;

            if (Physics.Raycast(transform.position, toPointFlat.normalized, distance - 0.5f, solidLayers))
                continue;

            float score = distance * (1f - dot);
            if (score < bestScore)
            {
                bestScore = score;
                bestPoint = point;
            }
        }

        if (bestPoint == null) return;

        float attachDistance = FlattenToView(bestPoint.transform.position - transform.position).magnitude;

        if (attachDistance > maxRopeLength)
        {
            Vector3 missDir = FlattenToView(bestPoint.transform.position - transform.position).normalized;
            missCoroutine = StartCoroutine(MissAnimation(missDir));
            return;
        }

        currentTarget = bestPoint;
        isGrappling = true;
        prevPlayerPos = transform.position;

        totalRopeLength = attachDistance;
        maxTotalRopeLength = attachDistance;

        pivots.Clear();
        wrapSigns.Clear();
        pivots.Add(bestPoint.transform.position);

        retractTarget = attachDistance * (1f - initialRetractPercent);
        retractTarget = Mathf.Max(retractTarget, minRopeLength);
        isRetracting = true;

        lineRenderer.enabled = true;
    }

    #region Miss Animation

    private IEnumerator MissAnimation(Vector3 direction)
    {
        isMissing = true;
        lineRenderer.enabled = true;
        lineRenderer.positionCount = 2;

        Vector3 launchOrigin = transform.position;
        float traveled = 0f;

        while (traveled < maxRopeLength)
        {
            traveled = Mathf.MoveTowards(traveled, maxRopeLength, missDeploySpeed * Time.deltaTime);
            Vector3 tip = launchOrigin + direction * traveled;
            lineRenderer.SetPosition(0, transform.position);
            lineRenderer.SetPosition(1, tip);
            yield return null;
        }

        Vector3 tipPos = launchOrigin + direction * maxRopeLength;
        float droopVelocity = 0f;
        float timer = 0f;
        while (timer < missDroopDuration)
        {
            timer += Time.deltaTime;
            droopVelocity += missDroopGravity * Time.deltaTime;
            tipPos += Vector3.down * droopVelocity * Time.deltaTime;
            lineRenderer.SetPosition(0, transform.position);
            lineRenderer.SetPosition(1, tipPos);
            yield return null;
        }

        while (Vector3.Distance(tipPos, transform.position) > 0.2f)
        {
            tipPos = Vector3.MoveTowards(tipPos, transform.position, missRetractSpeed * Time.deltaTime);
            lineRenderer.SetPosition(0, transform.position);
            lineRenderer.SetPosition(1, tipPos);
            yield return null;
        }

        lineRenderer.enabled = false;
        isMissing = false;
        missCoroutine = null;
    }

    private void CancelMiss()
    {
        if (missCoroutine != null)
        {
            StopCoroutine(missCoroutine);
            missCoroutine = null;
        }
        isMissing = false;
        lineRenderer.enabled = false;
    }

    #endregion

    public void Detach()
    {
        if (isMissing)
        {
            CancelMiss();
            return;
        }

        if (!isGrappling) return;

        Vector3 right = rotationManager != null
            ? rotationManager.GetMovementRight()
            : Vector3.right;

        Vector3 vel = rb.linearVelocity;

        float lateralSpeed = Vector3.Dot(vel, right);
        vel += right * (lateralSpeed * (launchBoost - 1f));

        if (vel.y > 0f)
            vel.y *= Mathf.Lerp(1f, launchBoost, 0.5f);

        vel = Vector3.ClampMagnitude(vel, maxLaunchSpeed);
        rb.linearVelocity = vel;

        isGrappling = false;
        isRetracting = false;
        currentTarget = null;
        prevPlayerPos = Vector3.zero;
        pivots.Clear();
        wrapSigns.Clear();
        lineRenderer.enabled = false;
    }
}
