using System;
using UnityEngine;

/// <summary>
/// Adapts a <see cref="CharacterStats"/> to <see cref="ISaveable"/>, exactly
/// capturing and restoring the six base attributes (Strength/Agility/Toughness/
/// Intelligence/Willpower/Ego), Level, Xp, SkillPoints, and current Health. Restore
/// overwrites progression and base attributes outright via
/// <see cref="CharacterStats.SetBaseAttributes"/> / <see cref="CharacterStats.SetProgression"/>
/// rather than re-deriving them through <see cref="CharacterStats.AddXp"/>, so the
/// saved state round-trips exactly regardless of what the live instance held before.
/// </summary>
[RequireComponent(typeof(CharacterStats))]
public class StatsSaveable : MonoBehaviour, ISaveable
{
    public string SaveKey => "Stats";

    private CharacterStats stats;

    void Awake()
    {
        stats = GetComponent<CharacterStats>();
    }

    void OnEnable()
    {
        if (SaveManager.Instance != null)
            SaveManager.Instance.Register(this);
    }

    void OnDisable()
    {
        if (SaveManager.Instance != null)
            SaveManager.Instance.Unregister(this);
    }

    /// <summary>Captures the six base attributes, Level, Xp, SkillPoints, and current Health.</summary>
    public string CaptureState()
    {
        var data = new StatsData
        {
            strength = stats.GetBaseAttribute(AttributeType.Strength),
            agility = stats.GetBaseAttribute(AttributeType.Agility),
            toughness = stats.GetBaseAttribute(AttributeType.Toughness),
            intelligence = stats.GetBaseAttribute(AttributeType.Intelligence),
            willpower = stats.GetBaseAttribute(AttributeType.Willpower),
            ego = stats.GetBaseAttribute(AttributeType.Ego),
            level = stats.Level,
            xp = stats.Xp,
            skillPoints = stats.SkillPoints,
            health = stats.Health.Current,
        };

        return JsonUtility.ToJson(data);
    }

    /// <summary>Restores base attributes, progression, and current Health exactly.</summary>
    public void RestoreState(string state)
    {
        if (string.IsNullOrEmpty(state)) return;

        StatsData data = JsonUtility.FromJson<StatsData>(state);
        if (data == null) return;

        stats.SetBaseAttributes(data.strength, data.agility, data.toughness, data.intelligence, data.willpower, data.ego);
        stats.SetProgression(data.level, data.xp, data.skillPoints);
        stats.Health.SetCurrent(data.health);
    }

    [Serializable]
    private class StatsData
    {
        public int strength;
        public int agility;
        public int toughness;
        public int intelligence;
        public int willpower;
        public int ego;
        public int level;
        public int xp;
        public int skillPoints;
        public int health;
    }
}
