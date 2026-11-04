using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Stack-based item container with a fixed capacity (max distinct stacks). Stacking
/// respects each item's <see cref="ItemDefinition.maxStack"/>. Deliberately unaware of
/// equipment — moving an item between an <see cref="Inventory"/> and an
/// <see cref="Equipment"/> is coordinated by a higher layer/UI, not here.
/// </summary>
public class Inventory : MonoBehaviour
{
    [Tooltip("Maximum number of distinct item stacks this inventory can hold.")]
    [SerializeField] private int capacity = 20;

    private readonly List<ItemInstance> items = new List<ItemInstance>();

    /// <summary>Fires whenever a stack is added, removed, or has its quantity changed.</summary>
    public event Action OnInventoryChanged;

    /// <summary>Read-only view of the current stacks.</summary>
    public IReadOnlyList<ItemInstance> Items => items;

    /// <summary>
    /// Adds <paramref name="amount"/> of <paramref name="def"/>, first topping up any
    /// existing stacks up to their maxStack, then creating new stacks while capacity
    /// allows. Adds as much as it can even when the request can't be fully satisfied.
    /// Returns true only if every unit was added.
    /// </summary>
    public bool AddItem(ItemDefinition def, int amount = 1)
    {
        if (def == null || amount <= 0) return false;

        int remaining = amount;
        bool changed = false;

        for (int i = 0; i < items.Count && remaining > 0; i++)
        {
            ItemInstance stack = items[i];
            if (stack.Definition != def) continue;

            int space = def.maxStack - stack.Quantity;
            if (space <= 0) continue;

            int add = Mathf.Min(space, remaining);
            stack.Quantity += add;
            remaining -= add;
            changed = true;
        }

        while (remaining > 0 && items.Count < capacity)
        {
            int add = Mathf.Min(def.maxStack, remaining);
            items.Add(new ItemInstance(def, add));
            remaining -= add;
            changed = true;
        }

        if (changed)
            OnInventoryChanged?.Invoke();

        return remaining == 0;
    }

    /// <summary>
    /// Removes <paramref name="amount"/> of <paramref name="def"/> across stacks,
    /// newest stacks first, deleting any stack it empties. Fails atomically (removes
    /// nothing and returns false) if the inventory doesn't hold enough in total.
    /// </summary>
    public bool RemoveItem(ItemDefinition def, int amount = 1)
    {
        if (def == null || amount <= 0) return false;
        if (GetCount(def) < amount) return false;

        int remaining = amount;
        for (int i = items.Count - 1; i >= 0 && remaining > 0; i--)
        {
            ItemInstance stack = items[i];
            if (stack.Definition != def) continue;

            int remove = Mathf.Min(stack.Quantity, remaining);
            stack.Quantity -= remove;
            remaining -= remove;

            if (stack.Quantity <= 0)
                items.RemoveAt(i);
        }

        OnInventoryChanged?.Invoke();
        return true;
    }

    /// <summary>Total quantity of <paramref name="def"/> held across all stacks.</summary>
    public int GetCount(ItemDefinition def)
    {
        int count = 0;
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i].Definition == def)
                count += items[i].Quantity;
        }

        return count;
    }

    /// <summary>Removes every stack. Raises <see cref="OnInventoryChanged"/> if it held anything.</summary>
    public void Clear()
    {
        if (items.Count == 0) return;

        items.Clear();
        OnInventoryChanged?.Invoke();
    }
}
