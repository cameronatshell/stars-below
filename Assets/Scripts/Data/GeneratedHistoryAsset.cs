using UnityEngine;

/// <summary>
/// Persisted wrapper around a single <see cref="GeneratedHistory"/>, so a
/// deterministically generated timeline can be saved, inspected, and referenced
/// by other systems (books, ruins, gossip, quests) without regenerating it.
/// </summary>
[CreateAssetMenu(fileName = "GeneratedHistory", menuName = "Devolve/Generated History")]
public class GeneratedHistoryAsset : ScriptableObject
{
    [Tooltip("Seed used to generate the history stored below. Regenerating with this seed reproduces it exactly.")]
    public int seed;

    [Tooltip("The full generated timeline: eras, events, and figures.")]
    public GeneratedHistory history;
}
