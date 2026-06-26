using UnityEngine;
using UnityEngine.InputSystem;

public enum DoorEntryMode
{
    [InspectorName("Blocked (push back + message)")]
    Blocked,

    [InspectorName("Walk Through (enter on contact)")]
    Immediate,

    [InspectorName("Press Up To Enter")]
    RequireUp,

    [InspectorName("Not Visible")]
    Hidden
}

/// <summary>
/// Trigger zone placed as a child of a door/exit.
/// Each of the four camera facings can be configured independently.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class LevelChangeTrigger : MonoBehaviour
{
    [Header("Lock State")]
    [Tooltip("When locked, all facings act as Blocked regardless of per-facing settings. Unlock via script when conditions are met.")]
    [SerializeField] private bool locked = true;

    [Header("Per-Facing Behaviour (when unlocked)")]
    [Tooltip("Facing 0 — camera looks North (+Z)")]
    [SerializeField] private DoorEntryMode facing0Mode = DoorEntryMode.Blocked;
    [Tooltip("Facing 1 — camera looks East (+X)")]
    [SerializeField] private DoorEntryMode facing1Mode = DoorEntryMode.Blocked;
    [Tooltip("Facing 2 — camera looks South (-Z)")]
    [SerializeField] private DoorEntryMode facing2Mode = DoorEntryMode.Blocked;
    [Tooltip("Facing 3 — camera looks West (-X)")]
    [SerializeField] private DoorEntryMode facing3Mode = DoorEntryMode.Blocked;

    [Header("Target")]
    [SerializeField] private string targetScene;
    [SerializeField] private string areaDisplayName = "WASTES";
    [Tooltip("Which SpawnPoint to use in the target scene (matches SpawnPoint's Spawn Id).")]
    [SerializeField] private string targetSpawnId;

    [Header("Blocked Message")]
    [TextArea(2, 5)]
    [SerializeField] private string message = "The storms of The Wastes rage on making traversal a certain death sentence...";
    [SerializeField] private float messageDuration = 4f;
    [SerializeField] private float pushForce = 12f;

    [Header("RequireUp Proximity")]
    [Tooltip("How close the player must appear on-screen to interact with the door.")]
    [SerializeField] private float interactRadius = 3f;

    [Header("Debug Visual")]
    [SerializeField] private Color gizmoColor = new Color(1f, 0.4f, 0f, 0.35f);

    [Header("UI")]
    [SerializeField] private GameObject messageBoxPrefab;

    private GameObject activeMessageBox;
    private float hideTimer;
    private bool playerInTrigger;
    private PlayerInput playerInput;
    private Collider cachedPlayerCollider;
    private Renderer[] doorRenderers;
    private int lastFacingIndex = -1;

    void Awake()
    {
        var col = GetComponent<BoxCollider>();
        col.isTrigger = true;

        doorRenderers = GetComponentsInParent<Renderer>();

        if (Debug.isDebugBuild || Application.isEditor)
            CreateDebugVisual(col);
    }

    void Update()
    {
        if (activeMessageBox != null)
        {
            hideTimer -= Time.deltaTime;
            if (hideTimer <= 0f)
            {
                Destroy(activeMessageBox);
                activeMessageBox = null;
            }
        }

        UpdateVisibility();

        if (playerInTrigger)
            CheckDoorEntry();

        if (!playerInTrigger && GetCurrentMode() == DoorEntryMode.RequireUp)
            CheckProximityForRequireUp();
    }

    private void UpdateVisibility()
    {
        var rm = WorldRotationManager.Instance;
        if (rm == null) return;

        int facing = rm.FacingIndex;
        if (facing == lastFacingIndex) return;

        playerInTrigger = false;
        playerInput = null;

        lastFacingIndex = facing;

        bool hidden = GetModeForFacing(facing) == DoorEntryMode.Hidden;
        var parentRenderers = transform.parent != null
            ? transform.parent.GetComponentsInChildren<Renderer>()
            : doorRenderers;

        for (int i = 0; i < parentRenderers.Length; i++)
            parentRenderers[i].enabled = !hidden;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        var mode = GetCurrentMode();

        switch (mode)
        {
            case DoorEntryMode.Blocked:
                PushBack(other);
                ShowMessage();
                break;

            case DoorEntryMode.Immediate:
                EnterDoor();
                break;

            case DoorEntryMode.RequireUp:
                playerInTrigger = true;
                cachedPlayerCollider = other;
                playerInput = other.GetComponent<PlayerInput>()
                           ?? other.GetComponentInParent<PlayerInput>();
                break;
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        playerInTrigger = false;
        playerInput = null;
        cachedPlayerCollider = null;
    }

    private void CheckProximityForRequireUp()
    {
        var rm = WorldRotationManager.Instance;
        if (rm == null || rm.IsRotating) return;

        var player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return;

        if (!IsPlayerNearOnScreen(player.transform.position, rm)) return;

        playerInput = player.GetComponent<PlayerInput>()
                   ?? player.GetComponentInParent<PlayerInput>();
        playerInTrigger = true;
    }

    private bool IsPlayerNearOnScreen(Vector3 playerPos, WorldRotationManager rm)
    {
        Vector3 forward = rm.GetViewForward();
        Vector3 playerFlat = playerPos - forward * Vector3.Dot(playerPos, forward);
        Vector3 triggerFlat = transform.position - forward * Vector3.Dot(transform.position, forward);

        Vector3 diff = playerFlat - triggerFlat;
        diff.y = 0f;
        return diff.magnitude < interactRadius;
    }

    private void CheckDoorEntry()
    {
        var rm = WorldRotationManager.Instance;
        if (rm == null || rm.IsRotating) return;

        var mode = GetCurrentMode();
        if (mode != DoorEntryMode.RequireUp)
        {
            playerInTrigger = false;
            playerInput = null;
            return;
        }

        var player = GameObject.FindGameObjectWithTag("Player");
        if (player != null && !IsPlayerNearOnScreen(player.transform.position, rm))
        {
            playerInTrigger = false;
            playerInput = null;
            return;
        }

        if (playerInput == null) return;

        var moveAction = playerInput.actions.FindAction("Move");
        if (moveAction == null) return;

        float vertical = moveAction.ReadValue<Vector2>().y;
        if (vertical < 0.5f) return;

        EnterDoor();
    }

    private void EnterDoor()
    {
        if (string.IsNullOrEmpty(targetScene))
        {
            Debug.LogWarning($"[LevelChangeTrigger] No target scene set on {gameObject.name}.", this);
            return;
        }

        var transition = SceneTransitionManager.Instance;
        if (transition != null)
            transition.TransitionTo(targetScene, areaDisplayName, targetSpawnId);
        else
            UnityEngine.SceneManagement.SceneManager.LoadScene(targetScene);
    }

    public bool IsLocked => locked;

    public void Unlock() => locked = false;

    public void Lock() => locked = true;

    private DoorEntryMode GetCurrentMode()
    {
        if (locked) return DoorEntryMode.Blocked;
        var rm = WorldRotationManager.Instance;
        if (rm == null) return DoorEntryMode.Blocked;
        return GetModeForFacing(rm.FacingIndex);
    }

    private DoorEntryMode GetModeForFacing(int index)
    {
        if (locked) return DoorEntryMode.Blocked;
        return index switch
        {
            0 => facing0Mode,
            1 => facing1Mode,
            2 => facing2Mode,
            3 => facing3Mode,
            _ => DoorEntryMode.Blocked,
        };
    }

    private void PushBack(Collider col)
    {
        var rb = col.GetComponent<Rigidbody>();
        if (rb == null) rb = col.GetComponentInParent<Rigidbody>();
        if (rb == null) return;

        rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
        rb.AddForce(Vector3.right * pushForce, ForceMode.VelocityChange);
    }

    private void ShowMessage()
    {
        if (activeMessageBox != null) return;

        if (messageBoxPrefab != null)
        {
            activeMessageBox = Instantiate(messageBoxPrefab);
            var tm = activeMessageBox.GetComponentInChildren<TextMesh>();
            if (tm != null) tm.text = message;

            var tmp = activeMessageBox.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            if (tmp != null) tmp.text = message;
        }
        else
        {
            activeMessageBox = CreateFallbackMessageBox();
        }

        hideTimer = messageDuration;
    }

    private GameObject CreateFallbackMessageBox()
    {
        var canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            var canvasGo = new GameObject("MessageCanvas");
            canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
        }

        var box = new GameObject("TriggerMessage");
        box.transform.SetParent(canvas.transform, false);

        var rect = box.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.1f, 0.05f);
        rect.anchorMax = new Vector2(0.9f, 0.2f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        var bg = box.AddComponent<UnityEngine.UI.Image>();
        bg.color = new Color(0f, 0f, 0f, 0.8f);

        var textGo = new GameObject("Text");
        textGo.transform.SetParent(box.transform, false);

        var textRect = textGo.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(16f, 8f);
        textRect.offsetMax = new Vector2(-16f, -8f);

        var text = textGo.AddComponent<UnityEngine.UI.Text>();
        text.text = message;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 22;
        text.color = Color.white;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;

        return box;
    }

    private void CreateDebugVisual(BoxCollider col)
    {
        var visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
        visual.name = "DebugVisual";
        visual.transform.SetParent(transform, false);
        visual.transform.localPosition = col.center;
        visual.transform.localScale = col.size;

        Destroy(visual.GetComponent<BoxCollider>());

        var renderer = visual.GetComponent<MeshRenderer>();
        var shader = Shader.Find("Sprites/Default")
                  ?? Shader.Find("Universal Render Pipeline/Unlit")
                  ?? Shader.Find("Unlit/Transparent");

        if (shader == null)
        {
            Debug.LogWarning("[LevelChangeTrigger] No transparent shader found.", this);
            return;
        }

        var mat = new Material(shader);
        mat.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 0.25f);
        renderer.material = mat;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    void OnDrawGizmos()
    {
        var col = GetComponent<BoxCollider>();
        if (col == null) return;

        Matrix4x4 matrix = Matrix4x4.TRS(
            transform.TransformPoint(col.center),
            transform.rotation,
            transform.lossyScale
        );
        Gizmos.matrix = matrix;

        Gizmos.color = gizmoColor;
        Gizmos.DrawCube(Vector3.zero, col.size);

        Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 1f);
        Gizmos.DrawWireCube(Vector3.zero, col.size);

        Gizmos.matrix = Matrix4x4.identity;
    }
}
