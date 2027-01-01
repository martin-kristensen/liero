using System.Collections.Immutable;

namespace Liero.Core;

/// <summary>How good a bot is. All levels play by the same rules and only press buttons.</summary>
/// <param name="Reaction">Ticks before it notices where the other worm has gone.</param>
/// <param name="AimError">How many cells it can aim beside a worm that is 100 cells away.</param>
/// <param name="Patience">Ticks before it thinks of switching to a better weapon again.</param>
/// <param name="Eagerness">How much of the time it shoots when it can, in percent.</param>
/// <param name="Dodging">How often it jumps in a fight, in percent of the chances it gets.</param>
/// <param name="ReloadsAhead">Whether it loads its weapons while nobody is in sight.</param>
/// <param name="AimSpeed">How fast it turns its aim. Whoever adds the bot must give it to the world, like for other players.</param>
public sealed record BotLevel(
    string Name, int Reaction, int AimError, int Patience, int Eagerness, int Dodging, bool ReloadsAhead,
    AimSpeed AimSpeed)
{
    public static readonly BotLevel Easy =
        new("Easy", Reaction: 50, AimError: 30, Patience: 400, Eagerness: 45, Dodging: 0, ReloadsAhead: false,
            AimSpeed: AimSpeed.Slow);

    public static readonly BotLevel Normal =
        new("Normal", Reaction: 24, AimError: 12, Patience: 120, Eagerness: 80, Dodging: 20, ReloadsAhead: true,
            AimSpeed: AimSpeed.Normal);

    public static readonly BotLevel Hard =
        new("Hard", Reaction: 8, AimError: 3, Patience: 30, Eagerness: 100, Dodging: 50, ReloadsAhead: true,
            AimSpeed: AimSpeed.VeryFast);

    public static readonly ImmutableArray<BotLevel> All = [Easy, Normal, Hard];
}
