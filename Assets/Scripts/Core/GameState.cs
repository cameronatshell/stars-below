/// <summary>
/// Top-level game-flow state. Owned and transitioned by <see cref="GameStateManager"/>.
/// </summary>
public enum GameState
{
    /// <summary>Initial engine/bootstrap state before any menu or gameplay exists.</summary>
    Boot,

    /// <summary>Front-end/main menu is active; gameplay is not running.</summary>
    MainMenu,

    /// <summary>Gameplay is active and running at normal (unpaused) speed.</summary>
    Playing,

    /// <summary>Gameplay is hard-paused via a menu; see <see cref="GameStateManager"/> for the
    /// distinction between this and <c>WorldClock</c>'s gameplay-tempo time dilation.</summary>
    Paused,

    /// <summary>The run has ended (e.g. player death); gameplay is not running.</summary>
    GameOver,
}
