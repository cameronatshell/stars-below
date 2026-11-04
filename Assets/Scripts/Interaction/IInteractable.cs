using UnityEngine;

/// <summary>
/// Contract for anything a player can interact with via <see cref="Interactor"/> — talk
/// to, pick up, open, etc. Interactors only ever need to know about this interface,
/// never the concrete component behind it.
/// </summary>
public interface IInteractable
{
    /// <summary>Player-facing verb shown in the interact prompt (e.g. "Talk", "Pick up").</summary>
    string Prompt { get; }

    /// <summary>Invoked when the player interacts with this object.</summary>
    void Interact(GameObject interactor);
}
