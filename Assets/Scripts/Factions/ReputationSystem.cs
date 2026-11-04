using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Singleton tracker of the player's numeric reputation with every faction, keyed by
/// factionId. Factions default to 0 reputation until first touched. Derives a coarse
/// <see cref="FactionStanding"/> tier from the numeric value via serialized thresholds.
/// Mirrors the <see cref="TimeService"/> singleton pattern.
/// </summary>
public class ReputationSystem : MonoBehaviour
{
    public static ReputationSystem Instance { get; private set; }

    [Header("Clamp Range")]
    [Tooltip("Minimum reputation value any faction can be clamped to.")]
    [SerializeField] private int minReputation = -100;

    [Tooltip("Maximum reputation value any faction can be clamped to.")]
    [SerializeField] private int maxReputation = 100;

    [Header("Standing Thresholds")]
    [Tooltip("Reputation at or below this value is Hostile.")]
    [SerializeField] private int hostileThreshold = -50;

    [Tooltip("Reputation at or below this value (and above the hostile threshold) is Unfriendly.")]
    [SerializeField] private int unfriendlyThreshold = -15;

    [Tooltip("Reputation below this value (and above the unfriendly threshold) is Neutral.")]
    [SerializeField] private int neutralThreshold = 15;

    [Tooltip("Reputation below this value (and above the neutral threshold) is Friendly. At or above this value is Allied.")]
    [SerializeField] private int friendlyThreshold = 50;

    private readonly Dictionary<string, int> reputationByFactionId = new Dictionary<string, int>();

    /// <summary>Fires with (factionId, newReputation) whenever a faction's reputation changes.</summary>
    public event Action<string, int> OnReputationChanged;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
    }

    /// <summary>Returns the current reputation for <paramref name="factionId"/>, defaulting to 0 if never set.</summary>
    public int GetReputation(string factionId)
    {
        if (string.IsNullOrEmpty(factionId)) return 0;

        reputationByFactionId.TryGetValue(factionId, out int reputation);
        return reputation;
    }

    /// <summary>
    /// Adds <paramref name="amount"/> (can be negative) to the reputation for
    /// <paramref name="factionId"/>, clamping the result to [<see cref="minReputation"/>,
    /// <see cref="maxReputation"/>]. Raises <see cref="OnReputationChanged"/> if the clamped
    /// value differs from the previous value. No-op if <paramref name="factionId"/> is empty.
    /// </summary>
    public void AddReputation(string factionId, int amount)
    {
        if (string.IsNullOrEmpty(factionId)) return;

        int current = GetReputation(factionId);
        int updated = Mathf.Clamp(current + amount, minReputation, maxReputation);
        if (updated == current) return;

        reputationByFactionId[factionId] = updated;
        OnReputationChanged?.Invoke(factionId, updated);
    }

    /// <summary>Derives the coarse standing tier for <paramref name="factionId"/> from its current reputation.</summary>
    public FactionStanding GetStanding(string factionId)
    {
        int reputation = GetReputation(factionId);

        if (reputation <= hostileThreshold) return FactionStanding.Hostile;
        if (reputation <= unfriendlyThreshold) return FactionStanding.Unfriendly;
        if (reputation < neutralThreshold) return FactionStanding.Neutral;
        if (reputation < friendlyThreshold) return FactionStanding.Friendly;
        return FactionStanding.Allied;
    }
}
