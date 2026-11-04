/// <summary>
/// A runtime, owned quantity of an <see cref="ItemDefinition"/>. Deliberately a
/// reference type (not a struct): its identity matters, since an equipped instance is
/// used directly as the <see cref="StatModifier.Source"/> so all modifiers it grants
/// can be bulk-removed via <see cref="CharacterStats.RemoveModifiersFromSource"/>.
/// </summary>
public class ItemInstance
{
    /// <summary>The shared, authored data this instance is a quantity of.</summary>
    public ItemDefinition Definition { get; }

    /// <summary>How many of <see cref="Definition"/> this stack currently holds.</summary>
    public int Quantity { get; set; }

    public ItemInstance(ItemDefinition definition, int quantity = 1)
    {
        Definition = definition;
        Quantity = quantity;
    }
}
