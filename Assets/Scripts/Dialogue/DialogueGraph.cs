using UnityEngine;

/// <summary>
/// Authored data for a single conversation: a stable id plus an ordered sequence of
/// <see cref="DialogueLine"/>s. This POC is strictly linear — <see cref="DialogueRunner"/>
/// plays every line in order with no choices. Branching could extend this later by
/// replacing the flat <see cref="lines"/> array with graph nodes (each line paired with
/// player choices and the next node id they lead to) without changing the runner's basic
/// "show current line, advance on input" contract.
/// </summary>
[CreateAssetMenu(fileName = "DialogueGraph", menuName = "Devolve/Dialogue Graph")]
public class DialogueGraph : ScriptableObject
{
    [Tooltip("Stable unique identifier for this dialogue (e.g. 'npc_miner_intro').")]
    public string dialogueId;

    [Tooltip("Lines played in order, start to finish. Linear POC — see class summary for how branching could extend this.")]
    public DialogueLine[] lines;
}
