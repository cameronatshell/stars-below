using UnityEngine;

/// <summary>
/// Interactable that starts a fixed <see cref="DialogueGraph"/> via
/// <see cref="DialogueRunner"/> when the player interacts with it (e.g. an NPC).
/// </summary>
public class DialogueInteractable : MonoBehaviour, IInteractable
{
    [Tooltip("Dialogue graph played when the player talks to this object.")]
    [SerializeField] private DialogueGraph graph;

    public string Prompt => "Talk";

    public void Interact(GameObject interactor)
    {
        if (graph == null)
        {
            Debug.LogWarning("DialogueInteractable: no DialogueGraph assigned.", this);
            return;
        }

        if (DialogueRunner.Instance == null)
        {
            Debug.LogWarning("DialogueInteractable: no DialogueRunner in the scene.", this);
            return;
        }

        DialogueRunner.Instance.StartDialogue(graph);
    }
}
