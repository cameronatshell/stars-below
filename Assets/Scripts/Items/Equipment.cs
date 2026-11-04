using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tracks one equipped <see cref="ItemInstance"/> per <see cref="EquipmentSlot"/> and
/// applies/removes its <see cref="EquippedModifier"/>s on the owning
/// <see cref="CharacterStats"/>. Deliberately decoupled from <see cref="Inventory"/> —
/// moving items between the two is left to a higher-level UI/controller.
/// </summary>
[RequireComponent(typeof(CharacterStats))]
public class Equipment : MonoBehaviour
{
    private CharacterStats stats;
    private readonly Dictionary<EquipmentSlot, ItemInstance> equipped = new Dictionary<EquipmentSlot, ItemInstance>();

    /// <summary>Fires whenever an item is equipped or unequipped.</summary>
    public event Action OnEquipmentChanged;

    /// <summary>Read-only view of every currently occupied slot and its equipped item.</summary>
    public IReadOnlyDictionary<EquipmentSlot, ItemInstance> Equipped => equipped;

    void Awake()
    {
        stats = GetComponent<CharacterStats>();
    }

    /// <summary>
    /// Equips <paramref name="item"/> into its definition's equip slot, unequipping
    /// (and stripping the modifiers of) whatever currently occupies that slot first.
    /// Applies each of the item's EquippedModifiers to CharacterStats with
    /// <paramref name="item"/> itself as the modifier source. Returns false without
    /// side effects if the item is null or not equippable.
    /// </summary>
    public bool Equip(ItemInstance item)
    {
        if (item?.Definition == null || !item.Definition.IsEquippable)
            return false;

        EquipmentSlot slot = item.Definition.equipSlot;

        if (equipped.ContainsKey(slot))
            Unequip(slot);

        equipped[slot] = item;

        EquippedModifier[] mods = item.Definition.equippedModifiers;
        if (mods != null)
        {
            for (int i = 0; i < mods.Length; i++)
            {
                EquippedModifier m = mods[i];
                stats.AddModifier(new StatModifier(m.target, m.value, m.type, item));
            }
        }

        OnEquipmentChanged?.Invoke();
        return true;
    }

    /// <summary>
    /// Unequips whatever occupies <paramref name="slot"/>, removing every modifier it
    /// contributed via <see cref="CharacterStats.RemoveModifiersFromSource"/>. Returns
    /// the removed instance, or null if the slot was already empty.
    /// </summary>
    public ItemInstance Unequip(EquipmentSlot slot)
    {
        if (!equipped.TryGetValue(slot, out ItemInstance item))
            return null;

        equipped.Remove(slot);
        stats.RemoveModifiersFromSource(item);
        OnEquipmentChanged?.Invoke();
        return item;
    }

    /// <summary>Returns the item currently equipped in <paramref name="slot"/>, or null.</summary>
    public ItemInstance GetEquipped(EquipmentSlot slot)
    {
        return equipped.TryGetValue(slot, out ItemInstance item) ? item : null;
    }

    /// <summary>Unequips every occupied slot via <see cref="Unequip"/>, stripping all
    /// modifiers and raising <see cref="OnEquipmentChanged"/> once per slot cleared.</summary>
    public void Clear()
    {
        // Copy keys first: Unequip mutates the dictionary we'd otherwise be iterating.
        var slots = new List<EquipmentSlot>(equipped.Keys);
        for (int i = 0; i < slots.Count; i++)
            Unequip(slots[i]);
    }
}
