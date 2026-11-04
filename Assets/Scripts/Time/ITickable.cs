/// <summary>
/// Implemented by world actors (AI, status effects, sim systems) that advance on the
/// discrete tick economy driven by <see cref="TickDirector"/> instead of every frame.
/// </summary>
public interface ITickable
{
    /// <summary>
    /// Called by <see cref="TickDirector"/> when one or more ticks have elapsed.
    /// </summary>
    /// <param name="ticks">
    /// Number of discrete ticks elapsed since the last call. Usually 1, but may be
    /// greater than 1 if a committed action or a frame hitch consumed more than one
    /// tick's worth of world-time before <see cref="ITickable.OnTick"/> could be raised.
    /// </param>
    void OnTick(int ticks);
}
