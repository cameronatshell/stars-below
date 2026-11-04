/// <summary>
/// Coarse relationship tier derived from a faction's numeric reputation value.
/// See <see cref="ReputationSystem.GetStanding"/> for the thresholds that produce each tier.
/// </summary>
public enum FactionStanding
{
    Hostile,
    Unfriendly,
    Neutral,
    Friendly,
    Allied
}
