using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Runtime attribute, health, and progression state for a character. Base attribute
/// values are authored in the Inspector; gear, mutations, and status effects push
/// <see cref="StatModifier"/>s on top via <see cref="AddModifier"/> /
/// <see cref="RemoveModifiersFromSource"/>. Combat, inventory, and skills read final
/// values through <see cref="GetAttribute"/> and never touch modifiers directly.
/// </summary>
public class CharacterStats : MonoBehaviour
{
    [Header("Base Attributes")]
    [Tooltip("Base Strength before modifiers.")]
    [SerializeField] private int strength = 10;

    [Tooltip("Base Agility before modifiers.")]
    [SerializeField] private int agility = 10;

    [Tooltip("Base Toughness before modifiers.")]
    [SerializeField] private int toughness = 10;

    [Tooltip("Base Intelligence before modifiers.")]
    [SerializeField] private int intelligence = 10;

    [Tooltip("Base Willpower before modifiers.")]
    [SerializeField] private int willpower = 10;

    [Tooltip("Base Ego before modifiers.")]
    [SerializeField] private int ego = 10;

    [Header("Health")]
    [Tooltip("Runtime health vital; Max is derived from Toughness in Awake and whenever stats change.")]
    [SerializeField] private Vital health;

    [Header("Progression")]
    [Tooltip("Current character level.")]
    [SerializeField] private int level = 1;

    [Tooltip("Experience accumulated toward the next level.")]
    [SerializeField] private int xp;

    [Tooltip("Unspent skill points available to spend via SpendSkillPoints.")]
    [SerializeField] private int skillPoints;

    private readonly List<StatModifier> modifiers = new List<StatModifier>();

    /// <summary>Fires whenever a modifier is added or removed, after attributes have changed.</summary>
    public event Action OnStatsChanged;

    /// <summary>Fires with the new level each time <see cref="AddXp"/> crosses a level threshold.</summary>
    public event Action<int> OnLevelUp;

    /// <summary>Runtime health resource. Max is kept in sync with Toughness.</summary>
    public Vital Health => health;

    public int Level => level;
    public int Xp => xp;
    public int SkillPoints => skillPoints;

    void Awake()
    {
        health = new Vital(CalculateMaxHealth());
        OnStatsChanged += RecomputeHealthMax;
    }

    void OnDestroy()
    {
        OnStatsChanged -= RecomputeHealthMax;
    }

    /// <summary>
    /// Final value of <paramref name="type"/> after all modifiers: base + sum of Flat,
    /// then scaled once by (1 + sum of PercentAdd), then scaled by (1 + Value) for each
    /// PercentMultiply in turn. Result is rounded to the nearest int.
    /// </summary>
    public int GetAttribute(AttributeType type)
    {
        float value = GetBaseValue(type);

        float flatSum = 0f;
        float percentAddSum = 0f;
        for (int i = 0; i < modifiers.Count; i++)
        {
            StatModifier m = modifiers[i];
            if (m.Target != type) continue;

            if (m.Type == StatModifierType.Flat)
                flatSum += m.Value;
            else if (m.Type == StatModifierType.PercentAdd)
                percentAddSum += m.Value;
        }

        value += flatSum;
        value *= 1f + percentAddSum;

        for (int i = 0; i < modifiers.Count; i++)
        {
            StatModifier m = modifiers[i];
            if (m.Target == type && m.Type == StatModifierType.PercentMultiply)
                value *= 1f + m.Value;
        }

        return Mathf.RoundToInt(value);
    }

    /// <summary>Adds a modifier and raises <see cref="OnStatsChanged"/>.</summary>
    public void AddModifier(StatModifier m)
    {
        if (m == null) return;

        modifiers.Add(m);
        OnStatsChanged?.Invoke();
    }

    /// <summary>Removes every modifier contributed by <paramref name="source"/> and, if any
    /// were removed, raises <see cref="OnStatsChanged"/>.</summary>
    public void RemoveModifiersFromSource(object source)
    {
        int removed = modifiers.RemoveAll(m => m.Source == source);
        if (removed > 0)
            OnStatsChanged?.Invoke();
    }

    /// <summary>
    /// Adds experience, leveling up (possibly multiple times) whenever accumulated Xp
    /// crosses the current level's threshold. Raises <see cref="OnLevelUp"/> once per
    /// level gained and grants one skill point per level.
    /// </summary>
    public void AddXp(int amount)
    {
        if (amount <= 0) return;

        xp += amount;

        int xpToNext = XpToNextLevel();
        while (xp >= xpToNext)
        {
            xp -= xpToNext;
            level++;
            skillPoints++;
            OnLevelUp?.Invoke(level);
            xpToNext = XpToNextLevel();
        }
    }

    /// <summary>Spends skill points if enough are available. Returns false otherwise.</summary>
    public bool SpendSkillPoints(int amount)
    {
        if (amount <= 0 || amount > skillPoints) return false;

        skillPoints -= amount;
        return true;
    }

    private int XpToNextLevel()
    {
        return 100 * level;
    }

    private int CalculateMaxHealth()
    {
        return 20 + GetAttribute(AttributeType.Toughness) * 5;
    }

    private void RecomputeHealthMax()
    {
        health.SetMax(CalculateMaxHealth(), keepRatio: true);
    }

    /// <summary>Returns the raw base value of <paramref name="type"/>, before modifiers.</summary>
    public int GetBaseAttribute(AttributeType type)
    {
        return GetBaseValue(type);
    }

    /// <summary>
    /// Sets all six base attributes directly and raises <see cref="OnStatsChanged"/>
    /// (which recomputes Health's max via the existing subscription). Intended for
    /// save/load restore and debug tooling, not gameplay-time mutation.
    /// </summary>
    public void SetBaseAttributes(int str, int agi, int tou, int intel, int wil, int ego)
    {
        strength = str;
        agility = agi;
        toughness = tou;
        intelligence = intel;
        willpower = wil;
        this.ego = ego;

        OnStatsChanged?.Invoke();
    }

    /// <summary>
    /// Overwrites Level, Xp, and SkillPoints outright — unlike <see cref="AddXp"/>,
    /// this does not trigger level-up logic or raise <see cref="OnLevelUp"/>. Level is
    /// clamped to at least 1; Xp and SkillPoints are clamped to at least 0. Raises
    /// <see cref="OnStatsChanged"/> so UI refreshes. Intended for save/load restore and
    /// debug tooling, where the saved level/xp/skillPoints split must be reproduced
    /// exactly rather than re-derived by re-simulating level-ups.
    /// </summary>
    public void SetProgression(int level, int xp, int skillPoints)
    {
        this.level = Mathf.Max(1, level);
        this.xp = Mathf.Max(0, xp);
        this.skillPoints = Mathf.Max(0, skillPoints);

        OnStatsChanged?.Invoke();
    }

    private int GetBaseValue(AttributeType type)
    {
        switch (type)
        {
            case AttributeType.Strength: return strength;
            case AttributeType.Agility: return agility;
            case AttributeType.Toughness: return toughness;
            case AttributeType.Intelligence: return intelligence;
            case AttributeType.Willpower: return willpower;
            case AttributeType.Ego: return ego;
            default: return 0;
        }
    }
}
