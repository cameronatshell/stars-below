using UnityEngine;

/// <summary>
/// A single discoverable codex/bestiary entry (creature writeup, lore snippet, etc.).
/// </summary>
[CreateAssetMenu(fileName = "CodexEntry", menuName = "Devolve/Codex Entry")]
public class CodexEntry : ScriptableObject
{
    [Tooltip("Stable unique identifier for this entry (e.g. 'bestiary_tick'). Referenced by CodexService discovery tracking.")]
    public string entryId;

    [Tooltip("Player-facing entry title.")]
    public string title;

    [TextArea]
    [Tooltip("Player-facing entry body text.")]
    public string body;

    [Tooltip("Grouping shown in the codex reader (e.g. 'Bestiary', 'Lore').")]
    public string category;
}
