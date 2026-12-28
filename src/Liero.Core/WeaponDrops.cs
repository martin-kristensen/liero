using System.Collections.Immutable;

namespace Liero.Core;

/// <summary>How often crates with weapons drop.</summary>
/// <param name="MaxCrates">No more drop while this many are on the map. Worms without weapons start with this many.</param>
/// <param name="Delay">Ticks between two crates. The first one takes half as long.</param>
public sealed record WeaponDrops(string Name, int MaxCrates, int Delay)
{
    public static readonly WeaponDrops None = new("None", MaxCrates: 0, Delay: 0);
    public static readonly WeaponDrops Rare = new("Rare", MaxCrates: 2, Delay: 20 * World.TicksPerSecond);
    public static readonly WeaponDrops Normal = new("Normal", MaxCrates: 3, Delay: 10 * World.TicksPerSecond);
    public static readonly WeaponDrops Many = new("Many", MaxCrates: 6, Delay: 4 * World.TicksPerSecond);

    public static readonly ImmutableArray<WeaponDrops> All = [None, Rare, Normal, Many];
}
