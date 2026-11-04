using UnityEngine;

/// <summary>
/// Interactable that grants a fixed amount of an <see cref="ItemDefinition"/> to the
/// interactor's <see cref="Inventory"/>, then disables itself so it can't be picked up
/// again.
/// </summary>
public class PickupInteractable : MonoBehaviour, IInteractable
{
    [Tooltip("Item granted when this pickup is interacted with.")]
    [SerializeField] private ItemDefinition item;

    [Tooltip("Quantity of Item granted.")]
    [SerializeField] private int amount = 1;

    public string Prompt => "Pick up";

    public void Interact(GameObject interactor)
    {
        if (item == null)
        {
            Debug.LogWarning("PickupInteractable: no ItemDefinition assigned.", this);
            return;
        }

        Inventory inventory = interactor.GetComponentInParent<Inventory>();
        if (inventory == null)
        {
            Debug.LogWarning("PickupInteractable: interactor has no Inventory.", this);
            return;
        }

        inventory.AddItem(item, amount);
        gameObject.SetActive(false);
    }
}
