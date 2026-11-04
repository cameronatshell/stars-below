using UnityEngine;

/// <summary>
/// Interactable that toggles a serialized target GameObject's active state when opened
/// (e.g. swapping in an open door mesh, or clearing a barrier). Logs instead of acting
/// if no target is assigned.
/// </summary>
public class DoorInteractable : MonoBehaviour, IInteractable
{
    [Tooltip("GameObject toggled active/inactive when this door is interacted with. If unassigned, interacting just logs.")]
    [SerializeField] private GameObject target;

    public string Prompt => "Open";

    public void Interact(GameObject interactor)
    {
        if (target == null)
        {
            Debug.Log($"DoorInteractable: '{gameObject.name}' opened (no target assigned).", this);
            return;
        }

        target.SetActive(!target.activeSelf);
    }
}
