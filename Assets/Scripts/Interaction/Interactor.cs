using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Placed on the player. Each frame, scans an overlap sphere around this transform for
/// the nearest <see cref="IInteractable"/>, shows its <see cref="IInteractable.Prompt"/>
/// via a self-contained <c>OnGUI</c> prompt, and calls <see cref="IInteractable.Interact"/>
/// on it when the player presses F. Detection is suspended entirely while a
/// <see cref="DialogueRunner"/> dialogue is active, so a conversation can't be interrupted
/// by another interaction.
/// </summary>
public class Interactor : MonoBehaviour
{
    [Header("Detection")]
    [Tooltip("Radius of the overlap sphere used to find nearby interactables.")]
    [SerializeField] private float interactRadius = 2.5f;

    [Tooltip("Layers the overlap check considers when looking for interactables.")]
    [SerializeField] private LayerMask interactMask = ~0;

    private readonly Collider[] overlapBuffer = new Collider[16];

    /// <summary>The nearest interactable in range this frame, or null if none.</summary>
    public IInteractable CurrentTarget { get; private set; }

    void Update()
    {
        if (DialogueRunner.Instance != null && DialogueRunner.Instance.IsRunning)
        {
            CurrentTarget = null;
            return;
        }

        CurrentTarget = FindNearestInteractable();

        if (CurrentTarget != null && Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
            CurrentTarget.Interact(gameObject);
    }

    private IInteractable FindNearestInteractable()
    {
        int count = Physics.OverlapSphereNonAlloc(transform.position, interactRadius, overlapBuffer, interactMask);

        IInteractable nearest = null;
        float nearestSqrDist = float.MaxValue;

        for (int i = 0; i < count; i++)
        {
            IInteractable candidate = overlapBuffer[i].GetComponentInParent<IInteractable>();
            if (candidate == null) continue;

            float sqrDist = (overlapBuffer[i].transform.position - transform.position).sqrMagnitude;
            if (sqrDist >= nearestSqrDist) continue;

            nearest = candidate;
            nearestSqrDist = sqrDist;
        }

        return nearest;
    }

    void OnGUI()
    {
        if (CurrentTarget == null) return;

        const float width = 220f;
        const float height = 30f;
        Rect rect = new Rect((Screen.width - width) * 0.5f, Screen.height * 0.75f, width, height);

        GUI.Box(rect, $"[F] {CurrentTarget.Prompt}");
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, interactRadius);
    }
}
