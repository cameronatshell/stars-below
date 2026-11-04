/// <summary>
/// Categorizes a source of damage. Only <see cref="Physical"/> is dealt by any system
/// today; the rest exist so mitigation, resistances, and status effects have a fixed
/// vocabulary to build against later.
/// </summary>
public enum DamageType
{
    Physical,
    Fire,
    Cold,
    Electric,
    Poison
}
