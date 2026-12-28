using System.Collections.Immutable;

namespace Liero.Core;

/// <summary>How big a map is, in cells.</summary>
public sealed record MapSize(string Name, int Width, int Height)
{
    public static readonly MapSize Small = new("Small", Width: 400, Height: 250);

    /// <summary>About twice the area of the small map.</summary>
    public static readonly MapSize Medium = new("Medium", Width: 560, Height: 350);

    /// <summary>Four times the area of the small map.</summary>
    public static readonly MapSize Large = new("Large", Width: 800, Height: 500);

    public static readonly ImmutableArray<MapSize> All = [Small, Medium, Large];
}
