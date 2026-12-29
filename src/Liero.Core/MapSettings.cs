namespace Liero.Core;

/// <summary>What a generated map should be like.</summary>
/// <param name="Size">How big it is.</param>
/// <param name="DirtPercent">How much of the ground is dirt. The rest is open caves. Rock does not count.</param>
/// <param name="RockPercent">How much of the map is rock.</param>
public sealed record MapSettings(MapSize Size, int DirtPercent, int RockPercent)
{
    /// <summary>With less than this there is hardly anything to stand on.</summary>
    public const int LeastDirt = 20;

    /// <summary>Crates need some caves to land in.</summary>
    public const int MostDirt = 95;

    /// <summary>With much more than this, rocks can wall a worm in.</summary>
    public const int MostRock = 15;

    public static readonly MapSettings Default = new(MapSize.Small, DirtPercent: 85, RockPercent: 3);
}
