using UnityEngine;

/// <summary>
/// A single spoken line within a <see cref="DialogueGraph"/>: who is speaking and what
/// they say.
/// </summary>
[System.Serializable]
public struct DialogueLine
{
    [Tooltip("Display name of the speaker for this line.")]
    public string speaker;

    [TextArea]
    [Tooltip("The line of dialogue text shown to the player.")]
    public string text;
}
