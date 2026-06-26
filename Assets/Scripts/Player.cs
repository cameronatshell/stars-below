using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 3D player controller for the Fez-style rotating shaft.
///
/// Movement is always relative to the current camera facing — left/right input maps
/// to whichever world axis the camera treats as horizontal.  Gravity is always -Y.
/// During rotation the player is frozen; afterwards their depth is locked to the
/// axis perpendicular to the new view.
///
/// Setup:
///   - Rigidbody  (3D, NOT 2D)  — UseGravity on, FreezeRotation on all axes
///   - CapsuleCollider (or similar 3D collider)
///   - PlayerInput  with actions: Move, Jump, Attack, Grapple, RotateLeft, RotateRight
///   - Animator + SpriteRenderer on a child object
///   - GrappleRope component on same GameObject
///   - Empty child "GroundCheck" positioned at the feet
/// </summary>
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(PlayerInput))]
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(GrappleRope))]
public class Player : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 8f;
    [SerializeField] private float acceleration = 60f;
    [SerializeField] private float deceleration = 50f;

    [Header("Jump")]
    [SerializeField] private float jumpForce = 14f;
    [SerializeField] private float doubleJumpForce = 8f;
    [SerializeField] private int maxAirJumps = 1;
    [SerializeField] private float fallMultiplier = 6f;
    [SerializeField] private float lowJumpMultiplier = 5f;
    [SerializeField] private float coyoteTime = 0.1f;
    [SerializeField] private float jumpBufferTime = 0.1f;

    [Header("Ground Check")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.15f;
    [SerializeField] private LayerMask groundLayer;

    private Rigidbody rb;
    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private GrappleRope grappleRope;
    private WorldRotationManager rotationManager;

    private Vector2 moveInput;
    private bool jumpHeld;
    private bool isGrounded;
    private float coyoteTimer;
    private float jumpBufferTimer;
    private bool isFacingRight = true;
    private bool isAttacking;
    private int airJumpsLeft;

    // Preserve the player's lateral coordinate across rotation frames so that
    // depth-snapping in an intermediate facing doesn't corrupt the movement axis
    // of the original facing.  Facings 0/2 move along X; facings 1/3 along Z.
    private float? savedX;
    private float? savedZ;
    private int lastFacingIndex;

    private static readonly int AnimSpeed = Animator.StringToHash("Speed");
    private static readonly int AnimVelocityY = Animator.StringToHash("VelocityY");
    private static readonly int AnimIsGrounded = Animator.StringToHash("IsGrounded");
    private static readonly int AnimAttack = Animator.StringToHash("Attack");

    void Awake()
    {
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);

        rb = GetComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.FreezeRotation;
        rb.useGravity = true;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        animator = GetComponent<Animator>();
        grappleRope = GetComponent<GrappleRope>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        var playerInput = GetComponent<PlayerInput>();
        playerInput.actions.Disable();
        playerInput.actions.FindActionMap("Player").Enable();
    }

    void Start()
    {
        rotationManager = WorldRotationManager.Instance;
        if (rotationManager != null)
        {
            lastFacingIndex = rotationManager.FacingIndex;
            rotationManager.OnRotationStarted += OnWorldRotationStarted;
            rotationManager.OnRotationCompleted += OnWorldRotationCompleted;
        }
    }

    void OnDestroy()
    {
        if (rotationManager != null)
        {
            rotationManager.OnRotationStarted -= OnWorldRotationStarted;
            rotationManager.OnRotationCompleted -= OnWorldRotationCompleted;
        }
    }

    void Update()
    {
        if (rotationManager != null && rotationManager.IsRotating) return;

        CheckGround();
        HandleTimers();
        HandleJump();
        HandleFlip();
        HandleGrappleClimb();
        UpdateAnimator();
        BillboardSprite();
    }

    void FixedUpdate()
    {
        if (rotationManager != null && rotationManager.IsRotating)
        {
            rb.linearVelocity = Vector3.zero;
            return;
        }

        if (grappleRope.IsGrappling)
        {
            grappleRope.ApplySwingInput(moveInput.x);
        }
        else
        {
            ApplyMovement();
            ApplyGravityModifiers();
        }

        if (!grappleRope.IsGrappling)
        {
            ProjectDepth();
        }
        ZeroDepthVelocity();
    }

    #region Input Callbacks (PlayerInput via Send Messages)

    void OnMove(InputValue value)
    {
        moveInput = value.Get<Vector2>();
    }

    void OnJump(InputValue value)
    {
        if (value.isPressed)
        {
            jumpBufferTimer = jumpBufferTime;
            jumpHeld = true;
        }
        else
        {
            jumpHeld = false;
        }
    }

    void OnAttack(InputValue value)
    {
        if (value.isPressed && isGrounded && !isAttacking)
        {
            isAttacking = true;
            animator.SetTrigger(AnimAttack);
        }
    }

    void OnGrapple(InputValue value)
    {
        if (value.isPressed)
        {
            Vector3 right = rotationManager != null
                ? rotationManager.GetMovementRight()
                : Vector3.right;

            Vector3 aim = right * moveInput.x + Vector3.up * moveInput.y;
            if (aim.sqrMagnitude < 0.01f)
                aim = (isFacingRight ? right : -right) + Vector3.up;

            grappleRope.ToggleGrapple(aim.normalized);
        }
    }

    void OnRotateLeft(InputValue value)
    {
        if (value.isPressed) rotationManager?.Rotate(-1);
    }

    void OnRotateRight(InputValue value)
    {
        if (value.isPressed) rotationManager?.Rotate(1);
    }

    public void OnAttackFinished()
    {
        isAttacking = false;
    }

    #endregion

    #region World Rotation / Depth Constraint

    private void OnWorldRotationStarted()
    {
        // Save the lateral coordinate for the facing we're leaving
        if (lastFacingIndex % 2 == 0)
            savedX = rb.position.x;
        else
            savedZ = rb.position.z;

        // FacingIndex is already the NEW value — restore immediately so the
        // player is in the correct position before the camera starts rotating.
        int newFacing = rotationManager.FacingIndex;
        if (newFacing % 2 == 0 && savedX.HasValue)
        {
            Vector3 pos = rb.position;
            pos.x = savedX.Value;
            rb.position = pos;
        }
        else if (newFacing % 2 == 1 && savedZ.HasValue)
        {
            Vector3 pos = rb.position;
            pos.z = savedZ.Value;
            rb.position = pos;
        }

        lastFacingIndex = newFacing;

        if (grappleRope.IsGrappling)
            grappleRope.Detach();
    }

    private void OnWorldRotationCompleted() { }

    /// <summary>
    /// Core Fez mechanic.  Two mutually-exclusive phases:
    ///
    ///   Rising  — no depth snap at all; only a ceiling velocity-cap.
    ///             Depth-snapping while airborne teleports the player sideways,
    ///             letting them bypass ceilings at their original depth.
    ///   Falling / grounded — depth-spanning downward cast snaps the player to
    ///             whichever platform is visually beneath them, regardless of
    ///             its 3D depth.
    /// </summary>
    private void ProjectDepth()
    {
        if (rotationManager == null || rotationManager.IsRotating) return;

        Vector3 forward = rotationManager.GetViewForward();

        Vector3 halfExtents = new Vector3(0.3f, 0.05f, 0.3f);
        if (Mathf.Abs(forward.z) > 0.5f)
            halfExtents.z = 50f;
        else
            halfExtents.x = 50f;

        if (rb.linearVelocity.y > 0.1f)
        {
            // Rising — block visible ceilings at any depth, but never snap
            // depth so the player can't be teleported past same-depth surfaces.
            float lookUp = rb.linearVelocity.y * Time.fixedDeltaTime + 0.5f;
            if (Physics.BoxCast(rb.position, halfExtents, Vector3.up, out RaycastHit hitUp,
                    Quaternion.identity, lookUp, groundLayer))
            {
                Vector3 vel = rb.linearVelocity;
                vel.y = 0f;
                rb.linearVelocity = vel;
            }
            return;
        }

        // Falling / grounded — snap depth to the nearest visible platform below
        float playerDepth = Vector3.Dot(rb.position, forward);
        float lookDown = Mathf.Max(3f, Mathf.Abs(rb.linearVelocity.y) * Time.fixedDeltaTime * 3f);
        if (Physics.BoxCast(rb.position, halfExtents, Vector3.down, out RaycastHit hit,
                Quaternion.identity, lookDown, groundLayer))
        {
            SnapToDepth(hit.collider, forward, playerDepth);
        }
    }

    private void SnapToDepth(Collider platform, Vector3 forward, float playerDepth)
    {
        float platformDepth = Vector3.Dot(platform.bounds.center, forward);
        float diff = platformDepth - playerDepth;
        if (Mathf.Abs(diff) > 0.01f)
            rb.MovePosition(rb.position + forward * diff);
    }

    private void ZeroDepthVelocity()
    {
        if (rotationManager == null || rotationManager.IsRotating) return;

        Vector3 forward = rotationManager.GetViewForward();
        float depthVel = Vector3.Dot(rb.linearVelocity, forward);
        if (Mathf.Abs(depthVel) > 0.001f)
            rb.linearVelocity -= forward * depthVel;
    }

    #endregion

    #region Physics

    private void CheckGround()
    {
        isGrounded = Physics.CheckSphere(groundCheck.position, groundCheckRadius, groundLayer);
    }

    private void HandleTimers()
    {
        if (isGrounded)
        {
            coyoteTimer = coyoteTime;
            airJumpsLeft = maxAirJumps;
        }
        else
        {
            coyoteTimer -= Time.deltaTime;
        }

        jumpBufferTimer -= Time.deltaTime;
    }

    private void HandleJump()
    {
        if (grappleRope.IsGrappling && jumpBufferTimer > 0f)
        {
            grappleRope.Detach();
            Vector3 vel = rb.linearVelocity;
            vel.y = jumpForce;
            rb.linearVelocity = vel;
            jumpBufferTimer = 0f;
            airJumpsLeft = maxAirJumps;
            return;
        }

        if (jumpBufferTimer > 0f)
        {
            if (coyoteTimer > 0f)
            {
                Vector3 vel = rb.linearVelocity;
                vel.y = jumpForce;
                rb.linearVelocity = vel;
                jumpBufferTimer = 0f;
                coyoteTimer = 0f;
            }
            else if (airJumpsLeft > 0)
            {
                Vector3 vel = rb.linearVelocity;
                vel.y = doubleJumpForce;
                rb.linearVelocity = vel;
                jumpBufferTimer = 0f;
                airJumpsLeft--;
            }
        }
    }

    private void HandleGrappleClimb()
    {
        if (grappleRope.IsGrappling)
            grappleRope.Climb(moveInput.y);
    }

    private void ApplyMovement()
    {
        if (isAttacking || grappleRope.IsGrappling) return;

        Vector3 right = rotationManager != null
            ? rotationManager.GetMovementRight()
            : Vector3.right;

        float currentSpeed = Vector3.Dot(rb.linearVelocity, right);
        float targetSpeed = moveInput.x * moveSpeed;
        float rate = Mathf.Abs(targetSpeed) > 0.01f ? acceleration : deceleration;
        float newSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, rate * Time.fixedDeltaTime);

        rb.linearVelocity += right * (newSpeed - currentSpeed);
    }

    private void ApplyGravityModifiers()
    {
        if (rb.linearVelocity.y < 0f)
        {
            rb.linearVelocity += Vector3.up * (Physics.gravity.y * (fallMultiplier - 1f) * Time.fixedDeltaTime);
        }
        else if (rb.linearVelocity.y > 0f && !jumpHeld)
        {
            rb.linearVelocity += Vector3.up * (Physics.gravity.y * (lowJumpMultiplier - 1f) * Time.fixedDeltaTime);
        }
    }

    #endregion

    #region Visuals

    private void HandleFlip()
    {
        if (isAttacking) return;

        Vector3 right = rotationManager != null
            ? rotationManager.GetMovementRight()
            : Vector3.right;

        float lateralVel = Vector3.Dot(rb.linearVelocity, right);

        if (lateralVel > 0.1f)
            isFacingRight = true;
        else if (lateralVel < -0.1f)
            isFacingRight = false;

        spriteRenderer.flipX = !isFacingRight;
    }

    private void BillboardSprite()
    {
        if (spriteRenderer == null || rotationManager == null) return;
        spriteRenderer.transform.rotation = rotationManager.GetSmoothRotation();
    }

    private void UpdateAnimator()
    {
        Vector3 right = rotationManager != null
            ? rotationManager.GetMovementRight()
            : Vector3.right;

        float lateralSpeed = Mathf.Abs(Vector3.Dot(rb.linearVelocity, right));
        animator.SetFloat(AnimSpeed, lateralSpeed);
        animator.SetFloat(AnimVelocityY, rb.linearVelocity.y);
        animator.SetBool(AnimIsGrounded, isGrounded);
    }

    #endregion

    void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }
    }
}
