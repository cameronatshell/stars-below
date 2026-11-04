using UnityEngine;

/// <summary>
/// Contract for anything that can receive <see cref="DamageInfo"/> — health pools,
/// destructible props, etc. Attackers only ever need to know about this interface,
/// never the concrete component behind it.
/// </summary>
public interface IDamageable
{
    /// <summary>Applies a hit. Implementations are responsible for their own mitigation
    /// and for ignoring further damage once dead.</summary>
    void ApplyDamage(DamageInfo info);

    /// <summary>True once this target has been reduced to zero health (or equivalent).</summary>
    bool IsDead { get; }

    /// <summary>Transform of the underlying GameObject, for range/positional checks.</summary>
    Transform Transform { get; }
}
