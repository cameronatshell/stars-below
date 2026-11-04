using UnityEngine;

/// <summary>
/// Static identity data for a single faction: stable id, display name, and flavor text.
/// Referenced by <see cref="FactionDatabase"/> and looked up by id from
/// <see cref="ReputationSystem"/> and narrative/quest systems.
/// </summary>
[CreateAssetMenu(fileName = "Faction", menuName = "Devolve/Faction Definition")]
public class FactionDefinition : ScriptableObject
{
    [Tooltip("Stable unique identifier for this faction (e.g. 'ash_nomads'). Referenced by ReputationSystem and quest/narrative systems.")]
    public string factionId;

    [Tooltip("Player-facing faction name.")]
    public string displayName;

    [TextArea]
    [Tooltip("Player-facing faction description / flavor text.")]
    public string description;
}
