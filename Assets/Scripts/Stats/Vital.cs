using System;
using UnityEngine;

/// <summary>
/// A clamped, depletable resource (health, stamina, etc.). Plain serializable data
/// class owned by a runtime component such as <see cref="CharacterStats"/>; the
/// owner is responsible for calling <see cref="SetMax"/> when derived stats change.
/// </summary>
[Serializable]
public class Vital
{
    [SerializeField] private int max;
    [SerializeField] private int current;

    /// <summary>Fires with (current, max) whenever either value changes.</summary>
    public event Action<int, int> OnChanged;

    /// <summary>Fires once when Current reaches zero via <see cref="TakeDamage"/>.</summary>
    public event Action OnDepleted;

    /// <summary>Current amount, in [0, Max].</summary>
    public int Current => current;

    /// <summary>Maximum amount.</summary>
    public int Max => max;

    /// <summary>Current as a fraction of Max, in [0, 1]. 0 if Max is 0.</summary>
    public float Fraction => max > 0 ? (float)current / max : 0f;

    public Vital(int max)
    {
        this.max = Mathf.Max(0, max);
        current = this.max;
    }

    /// <summary>Reduces Current, clamped at 0. Raises <see cref="OnChanged"/> and, if this
    /// call brings Current to 0, <see cref="OnDepleted"/>.</summary>
    public void TakeDamage(int amount)
    {
        if (amount <= 0) return;

        int previous = current;
        current = Mathf.Max(0, current - amount);
        if (current == previous) return;

        OnChanged?.Invoke(current, max);
        if (current == 0)
            OnDepleted?.Invoke();
    }

    /// <summary>Increases Current, clamped at Max. Raises <see cref="OnChanged"/>.</summary>
    public void Heal(int amount)
    {
        if (amount <= 0) return;

        int previous = current;
        current = Mathf.Min(max, current + amount);
        if (current != previous)
            OnChanged?.Invoke(current, max);
    }

    /// <summary>
    /// Sets Current directly, clamped to [0, Max]. Raises <see cref="OnChanged"/> if the
    /// clamped value differs from the previous Current. Never raises
    /// <see cref="OnDepleted"/> — this is a state restore, not damage.
    /// </summary>
    public void SetCurrent(int value)
    {
        int clamped = Mathf.Clamp(value, 0, max);
        if (clamped == current) return;

        current = clamped;
        OnChanged?.Invoke(current, max);
    }

    /// <summary>
    /// Sets a new maximum. When <paramref name="keepRatio"/> is true, Current is
    /// rescaled to preserve its previous fraction of Max; otherwise it is only
    /// clamped down if the new max is smaller.
    /// </summary>
    public void SetMax(int newMax, bool keepRatio)
    {
        newMax = Mathf.Max(0, newMax);
        if (newMax == max) return;

        if (keepRatio)
        {
            float fraction = Fraction;
            max = newMax;
            current = Mathf.Clamp(Mathf.RoundToInt(fraction * max), 0, max);
        }
        else
        {
            max = newMax;
            current = Mathf.Min(current, max);
        }

        OnChanged?.Invoke(current, max);
    }
}
