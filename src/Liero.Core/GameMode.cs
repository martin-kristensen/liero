namespace Liero.Core;

/// <summary>What it takes to win.</summary>
public enum GameMode
{
    /// <summary>The first to a number of kills wins.</summary>
    Normal,

    /// <summary>
    /// Worms lose each weapon they get a kill with, and the first without weapons wins. The shovel does not count.
    /// </summary>
    GunGame,

    /// <summary>Worms take each other's flags. The first to bring home a number of them wins.</summary>
    CaptureTheFlag,
}
