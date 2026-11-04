using UnityEngine;

/// <summary>
/// One input required by a <see cref="CraftingRecipe"/>: an item and how many of it must be
/// held (and are consumed) to craft.
/// </summary>
[System.Serializable]
public struct Ingredient
{
    [Tooltip("Item consumed by this ingredient slot.")]
    public ItemDefinition item;

    [Tooltip("Quantity of the item consumed per craft.")]
    public int quantity;
}

/// <summary>
/// Authored recipe: a fixed set of input items/quantities consumed to produce a fixed
/// output item/quantity. Crafting itself is performed by <see cref="CraftingSystem"/>, which
/// reads this data but never modifies it.
/// </summary>
[CreateAssetMenu(fileName = "CraftingRecipe", menuName = "Devolve/Crafting Recipe")]
public class CraftingRecipe : ScriptableObject
{
    [Tooltip("Items and quantities consumed to craft this recipe.")]
    public Ingredient[] inputs;

    [Tooltip("Item produced by crafting this recipe.")]
    public ItemDefinition output;

    [Tooltip("Quantity of the output item produced per craft.")]
    public int outputQuantity = 1;
}
