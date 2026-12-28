namespace Liero.Game;

/// <summary>How a worm sounds when it jumps, gets hurt and dies. A higher pitch sounds smaller.</summary>
public sealed record Voice(string Name, float Pitch)
{
    public static readonly Voice[] All = [new("Big", 0.75f), new("Normal", 1), new("Small", 1.25f), new("Tiny", 1.5f)];
}
