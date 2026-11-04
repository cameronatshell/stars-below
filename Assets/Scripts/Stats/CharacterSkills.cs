using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tracks which skills a character has learned and mediates learning new ones
/// against available skill points (via <see cref="CharacterStats"/>) and any
/// attribute gate declared on the <see cref="SkillDefinition"/>.
/// </summary>
[RequireComponent(typeof(CharacterStats))]
public class CharacterSkills : MonoBehaviour
{
    private CharacterStats stats;
    private readonly HashSet<string> learnedSkillIds = new HashSet<string>();

    /// <summary>Fires with the learned skill when <see cref="TryLearn"/> succeeds.</summary>
    public event Action<SkillDefinition> OnSkillLearned;

    void Awake()
    {
        stats = GetComponent<CharacterStats>();
    }

    /// <summary>
    /// True if <paramref name="skill"/> is not already learned, enough skill points
    /// are available, and its attribute gate (if any) is met.
    /// </summary>
    public bool CanLearn(SkillDefinition skill)
    {
        if (skill == null || string.IsNullOrEmpty(skill.skillId)) return false;
        if (learnedSkillIds.Contains(skill.skillId)) return false;
        if (stats.SkillPoints < skill.cost) return false;
        if (skill.requiredValue > 0 && stats.GetAttribute(skill.requiredAttribute) < skill.requiredValue) return false;

        return true;
    }

    /// <summary>
    /// Attempts to learn <paramref name="skill"/>, spending skill points and raising
    /// <see cref="OnSkillLearned"/> on success.
    /// </summary>
    public bool TryLearn(SkillDefinition skill)
    {
        if (!CanLearn(skill)) return false;
        if (!stats.SpendSkillPoints(skill.cost)) return false;

        learnedSkillIds.Add(skill.skillId);
        OnSkillLearned?.Invoke(skill);
        return true;
    }

    /// <summary>True if a skill with the given ID has been learned.</summary>
    public bool HasSkill(string skillId)
    {
        return learnedSkillIds.Contains(skillId);
    }
}
