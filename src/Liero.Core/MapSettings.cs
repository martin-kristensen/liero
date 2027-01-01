namespace Liero.Core;

/// <summary>What a generated map should be like.</summary>
/// <param name="Size">How big it is.</param>
/// <param name="DirtPercent">How much of the ground is dirt. The rest is open caves. Rock does not count.</param>
/// <param name="RockPercent">How much of the map is rock.</param>
/// <param name="SandPercent">How much of the dirt is sand instead.</param>
/// <param name="WaterPercent">How much of the map is water, if there is room for it in the caves.</param>
/// <param name="LavaPercent">The same for lava.</param>
public sealed record MapSettings(MapSize Size, int DirtPercent, int RockPercent, int SandPercent = 0, int WaterPercent = 0, int LavaPercent = 0)
{
    /// <summary>With less than this there is hardly anything to stand on.</summary>
    public const int LeastDirt = 20;

    /// <summary>Crates need some caves to land in.</summary>
    public const int MostDirt = 95;

    /// <summary>With much more than this, rocks can wall a worm in.</summary>
    public const int MostRock = 15;

    /// <summary>With more, there is not enough left to hold the caves up.</summary>
    public const int MostSand = 50;

    public const int MostWater = 30;

    /// <summary>With more, there are hardly any safe ways left.</summary>
    public const int MostLava = 15;

    public static readonly MapSettings Default = new(
        MapSize.Small, DirtPercent: 85, RockPercent: 3, SandPercent: 15, WaterPercent: 5, LavaPercent: 2);
}
