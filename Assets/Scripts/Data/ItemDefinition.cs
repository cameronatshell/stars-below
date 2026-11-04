using UnityEngine;

/// <summary>
/// A single stat bonus granted to the wearer while an item is equipped. Translated
/// into a <see cref="StatModifier"/> by <see cref="Equipment"/> at equip time, with
/// the equipped <see cref="ItemInstance"/> as the modifier source.
/// </summary>
[System.Serializable]
public struct EquippedModifier
{
    [Tooltip("Attribute this modifier affects while the item is equipped.")]
    public AttributeType target;

    [Tooltip("Magnitude of the modifier; interpretation depends on Type.")]
    public float value;

    [Tooltip("How Value combines with the attribute's base value.")]
    public StatModifierType type;
}

/// <summary>
/// Authored definition of an item: identity, stacking rules, and (if equippable) the
/// stat modifiers it grants while worn. Shared, immutable data — owned quantity and
/// equip state live on <see cref="ItemInstance"/> / <see cref="Equipment"/>, never here.
/// </summary>
[CreateAssetMenu(fileName = "Item", menuName = "Devolve/Item Definition")]
public class ItemDefinition : ScriptableObject
{
    [Tooltip("Stable unique identifier for this item (e.g. 'item_01'). Referenced by inventory/equipment save data.")]
    public string itemId;

    [Tooltip("Player-facing item name.")]
    public string displayName;

    [TextArea]
    [Tooltip("Player-facing item description / flavor text.")]
    public string description;

    [Tooltip("Icon shown in inventory/equipment UI.")]
    public Sprite icon;

    [Tooltip("Broad category used for UI filtering/sorting and gameplay rules.")]
    public ItemType itemType;

    [Tooltip("Maximum quantity a single inventory stack of this item can hold.")]
    public int maxStack = 1;

    [Tooltip("Equipment slot this item occupies when equipped. None means it cannot be equipped.")]
    public EquipmentSlot equipSlot = EquipmentSlot.None;

    [Tooltip("Stat modifiers granted to the wearer while this item is equipped.")]
    public EquippedModifier[] equippedModifiers;

    /// <summary>True if this item can be equipped into a slot.</summary>
    public bool IsEquippable => equipSlot != EquipmentSlot.None;

    /// <summary>True if more than one of this item can occupy a single inventory stack.</summary>
    public bool IsStackable => maxStack > 1;
}
