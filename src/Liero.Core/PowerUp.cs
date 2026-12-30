using System.Collections.Immutable;

namespace Liero.Core;

/// <summary>
/// Something from a crate that makes a worm better. Each one lifts the worm one level, and it loses them all
/// when it dies. What a level gives is in <see cref="Worm"/>.
/// </summary>
public sealed record PowerUp(string Name)
{
    /// <summary>Worms start at level 1 of everything, or at this level if the players choose so.</summary>
    public const int MaxLevel = 3;

    /// <summary>Also gives all health back.</summary>
    public static readonly PowerUp MoreHealth = new("More health");

    /// <summary>Weapons cool down and reload in a shorter time.</summary>
    public static readonly PowerUp FasterReload = new("Faster reload");

    public static readonly PowerUp HigherJumps = new("Higher jumps");

    public static readonly PowerUp FasterRunning = new("Faster running");

    public static readonly PowerUp LongerRope = new("Longer rope");

    /// <summary>Takes damage before the worm's health does, and comes back when the worm is left alone.</summary>
    public static readonly PowerUp Shield = new("Shield");

    /// <summary>For everything the worm fires and its shovel, also when it hurts itself.</summary>
    public static readonly PowerUp MoreDamage = new("More damage");

    public static readonly ImmutableArray<PowerUp> All =
        [MoreHealth, Shield, MoreDamage, FasterReload, HigherJumps, FasterRunning, LongerRope];
}
