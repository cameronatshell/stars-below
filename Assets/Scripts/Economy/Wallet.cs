using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tracks a set of independent currency balances (e.g. Scrip, Shards) for one holder,
/// typically the player. Each <see cref="CurrencyType"/> starts at zero and balances
/// never go negative — <see cref="Spend"/> fails without modifying anything if the
/// balance is insufficient.
/// </summary>
public class Wallet : MonoBehaviour
{
    private readonly Dictionary<CurrencyType, int> balances = new Dictionary<CurrencyType, int>();

    /// <summary>Fires whenever a currency's balance changes, with the currency and its new total.</summary>
    public event Action<CurrencyType, int> OnBalanceChanged;

    /// <summary>Current balance of <paramref name="currency"/>; 0 if it has never changed.</summary>
    public int Get(CurrencyType currency)
    {
        return balances.TryGetValue(currency, out int amount) ? amount : 0;
    }

    /// <summary>
    /// Adds <paramref name="amount"/> to <paramref name="currency"/>'s balance and raises
    /// <see cref="OnBalanceChanged"/>. No-op if <paramref name="amount"/> is not positive.
    /// </summary>
    public void Add(CurrencyType currency, int amount)
    {
        if (amount <= 0) return;

        int total = Get(currency) + amount;
        balances[currency] = total;
        OnBalanceChanged?.Invoke(currency, total);
    }

    /// <summary>
    /// Deducts <paramref name="amount"/> from <paramref name="currency"/>'s balance if enough
    /// is held, raising <see cref="OnBalanceChanged"/>. Returns false (balance left unchanged)
    /// if there isn't enough, or if <paramref name="amount"/> is not positive.
    /// </summary>
    public bool Spend(CurrencyType currency, int amount)
    {
        if (amount <= 0) return false;

        int current = Get(currency);
        if (current < amount) return false;

        int total = current - amount;
        balances[currency] = total;
        OnBalanceChanged?.Invoke(currency, total);
        return true;
    }
}
