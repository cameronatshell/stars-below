/// <summary>
/// Contract for any runtime component that wants its state persisted through
/// <see cref="SaveManager"/>. <see cref="SaveKey"/> must be stable and unique
/// across every saveable registered at once, since <see cref="SaveManager"/> uses
/// it to match a save file's entries back to the currently registered instances
/// on load.
/// </summary>
public interface ISaveable
{
    /// <summary>Stable, unique identifier used to match this saveable's entry across save/load.</summary>
    string SaveKey { get; }

    /// <summary>Serializes this saveable's current state to a JSON string.</summary>
    string CaptureState();

    /// <summary>Restores this saveable's state from a JSON string previously returned by <see cref="CaptureState"/>.</summary>
    void RestoreState(string state);
}
