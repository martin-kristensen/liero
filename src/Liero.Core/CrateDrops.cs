namespace Liero.Core;

/// <summary>How many crates of one kind there are, and how often they drop.</summary>
/// <param name="Max">No more drop while this many are on the map. 0 means that there are none at all.</param>
/// <param name="Seconds">The time between two crates. The first one takes half as long.</param>
public sealed record CrateDrops(int Max, int Seconds)
{
    public static readonly CrateDrops None = new(Max: 0, Seconds: 0);
    public static readonly CrateDrops Default = new(Max: 2, Seconds: 20);
    public static readonly CrateDrops DefaultPowerUps = new(Max: 1, Seconds: 60);
}
