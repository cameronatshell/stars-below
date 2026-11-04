using UnityEngine;

/// <summary>
/// Authorable definition of a learnable skill: identity, cost, and an optional
/// attribute gate. Runtime learning and tracking is handled by <see cref="CharacterSkills"/>.
/// </summary>
[CreateAssetMenu(fileName = "Skill", menuName = "Devolve/Skill Definition")]
public class SkillDefinition : ScriptableObject
{
    [Tooltip("Unique identifier used for lookups and save data (e.g. \"double_jump\").")]
    public string skillId;

    [Tooltip("Name shown in the skill UI.")]
    public string displayName;

    [Tooltip("Flavor and/or mechanical description shown in the skill UI.")]
    [TextArea]
    public string description;

    [Tooltip("Skill points required to learn this skill.")]
    public int cost = 1;

    [Tooltip("Attribute checked against Required Value before this skill can be learned.")]
    public AttributeType requiredAttribute;

    [Tooltip("Minimum value of Required Attribute needed to learn this skill. 0 means no gate.")]
    public int requiredValue;
}
