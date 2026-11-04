/// <summary>
/// How a <see cref="StatModifier"/> combines with an attribute's base value.
/// Applied in stacking order: Flat, then all PercentAdd summed and applied once,
/// then each PercentMultiply applied independently in sequence.
/// </summary>
public enum StatModifierType
{
    /// <summary>Added directly to the base value.</summary>
    Flat,

    /// <summary>
    /// A fraction (0.1 = +10%) of the running value. All PercentAdd modifiers on the
    /// same attribute are summed together and applied once, after Flat modifiers.
    /// </summary>
    PercentAdd,

    /// <summary>
    /// A fraction (0.1 = +10%) multiplier applied to the running value. Each
    /// PercentMultiply modifier is applied independently, after PercentAdd.
    /// </summary>
    PercentMultiply
}

/// <summary>
/// A single change to an attribute's final value, contributed by gear, mutations,
/// status effects, etc. Modifiers are tagged with a <see cref="Source"/> so all
/// modifiers contributed by e.g. a removed item can be cleared in one call via
/// <see cref="CharacterStats.RemoveModifiersFromSource"/>.
/// </summary>
public class StatModifier
{
    /// <summary>Attribute this modifier affects.</summary>
    public AttributeType Target { get; }

    /// <summary>Magnitude of the modifier; interpretation depends on <see cref="Type"/>.</summary>
    public float Value { get; }

    /// <summary>How <see cref="Value"/> combines with the attribute's base value.</summary>
    public StatModifierType Type { get; }

    /// <summary>
    /// Whatever granted this modifier (an item instance, mutation, status effect, etc.).
    /// Used to bulk-remove modifiers via <see cref="CharacterStats.RemoveModifiersFromSource"/>.
    /// </summary>
    public object Source { get; }

    public StatModifier(AttributeType target, float value, StatModifierType type, object source)
    {
        Target = target;
        Value = value;
        Type = type;
        Source = source;
    }
}
