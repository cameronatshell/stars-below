/// <summary>
/// Example payload published on <see cref="EventBus"/> whenever <see cref="GameStateManager"/>
/// changes state. Mirrors the same data carried by <see cref="GameStateManager.OnStateChanged"/>,
/// but as a bus event so systems that don't want a direct reference to
/// <see cref="GameStateManager"/> can still react to state changes.
/// </summary>
public struct GameStateChangedEvent
{
    public GameState previous;
    public GameState current;
}

/// <summary>
/// Example payload published on <see cref="EventBus"/> when the player dies. Intentionally
/// empty — it exists to demonstrate a zero-data bus event and give gameplay systems a common
/// signal to subscribe to (e.g. death VFX, GameOver transition) without coupling to the source.
/// </summary>
public struct PlayerDiedEvent
{
}
