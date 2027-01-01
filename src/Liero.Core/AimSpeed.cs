using System.Collections.Immutable;

namespace Liero.Core;

/// <summary>How fast a player aims up and down, in tenths of a degree per tick.</summary>
/// <param name="Top">The speed after holding the button for a moment.</param>
public sealed record AimSpeed(string Name, int Top)
{
    private const int TapLength = 6;
    private const int Acceleration = 3;

    public static readonly AimSpeed Slow = new("Slow", Top: 10);
    public static readonly AimSpeed Normal = new("Normal", Top: 15);
    public static readonly AimSpeed Fast = new("Fast", Top: 22);
    public static readonly AimSpeed VeryFast = new("Very fast", Top: 30);

    public static readonly ImmutableArray<AimSpeed> All = [Slow, Normal, Fast, VeryFast];

    /// <summary>It is never faster than normal at first, so a short tap is still a small correction.</summary>
    internal int After(int ticksHeld) =>
        Math.Min(Top, Normal.Top + Math.Max(0, ticksHeld - TapLength) * Acceleration);
}
