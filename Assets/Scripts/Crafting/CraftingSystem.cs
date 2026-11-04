using UnityEngine;

/// <summary>
/// Stateless crafting service: checks whether an <see cref="Inventory"/> holds enough of a
/// <see cref="CraftingRecipe"/>'s inputs, and performs the craft atomically — either every
/// input is consumed and the output is granted, or nothing in the inventory changes at all.
/// </summary>
public static class CraftingSystem
{
    /// <summary>
    /// True if <paramref name="recipe"/> is well-formed and <paramref name="inv"/> holds at
    /// least <see cref="Ingredient.quantity"/> of every one of its inputs.
    /// </summary>
    public static bool CanCraft(CraftingRecipe recipe, Inventory inv)
    {
        if (recipe == null || inv == null) return false;
        if (recipe.output == null || recipe.outputQuantity <= 0) return false;
        if (recipe.inputs == null || recipe.inputs.Length == 0) return false;

        for (int i = 0; i < recipe.inputs.Length; i++)
        {
            Ingredient ingredient = recipe.inputs[i];
            if (ingredient.item == null || ingredient.quantity <= 0) return false;
            if (inv.GetCount(ingredient.item) < ingredient.quantity) return false;
        }

        return true;
    }

    /// <summary>
    /// Crafts <paramref name="recipe"/> against <paramref name="inv"/>: verifies every input
    /// is available via <see cref="CanCraft"/> first, then removes them all and grants the
    /// output. Because availability is fully verified up front, inputs are never removed
    /// unless the craft can complete in full — no partial consumption on failure.
    /// </summary>
    public static bool TryCraft(CraftingRecipe recipe, Inventory inv)
    {
        if (!CanCraft(recipe, inv)) return false;

        for (int i = 0; i < recipe.inputs.Length; i++)
        {
            Ingredient ingredient = recipe.inputs[i];
            inv.RemoveItem(ingredient.item, ingredient.quantity);
        }

        inv.AddItem(recipe.output, recipe.outputQuantity);

        Debug.Log($"CraftingSystem: crafted {recipe.outputQuantity}x {recipe.output.displayName}.");
        return true;
    }
}
