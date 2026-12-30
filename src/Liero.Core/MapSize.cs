using System.Collections.Immutable;

namespace Liero.Core;

/// <summary>How big a map is, in cells.</summary>
public sealed record MapSize(string Name, int Width, int Height)
{
    /// <summary>About half the area of the small map.</summary>
    public static readonly MapSize ExtraSmall = new("Extra small", Width: 280, Height: 175);

    public static readonly MapSize Small = new("Small", Width: 400, Height: 250);

    /// <summary>About twice the area of the small map.</summary>
    public static readonly MapSize Medium = new("Medium", Width: 560, Height: 350);

    /// <summary>Four times the area of the small map.</summary>
    public static readonly MapSize Large = new("Large", Width: 800, Height: 500);

    /// <summary>About eight times the area of the small map.</summary>
    public static readonly MapSize Massive = new("Massive", Width: 1120, Height: 700);

    public static readonly ImmutableArray<MapSize> All = [ExtraSmall, Small, Medium, Large, Massive];
}
