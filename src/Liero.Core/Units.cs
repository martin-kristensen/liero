namespace Liero.Core;

/// <summary>
/// Positions and speeds are whole numbers, counted in thousandths of a terrain cell.
/// Decimals (float/double) can round differently on different computers, which would make
/// two online players slowly drift apart. Whole numbers never do.
/// </summary>
public static class Units
{
    public const int PerCell = 1000;

    /// <summary>The cell that contains this position. Also correct for negative positions.</summary>
    public static int ToCell(int position) =>
        position >= 0 ? position / PerCell : (position - PerCell + 1) / PerCell;

    /// <summary>Moves a position down to the nearest cell edge (left or up on the map).</summary>
    public static int SnapDown(int position) => ToCell(position) * PerCell;

    /// <summary>Moves a position up to the nearest cell edge (right or down on the map).</summary>
    public static int SnapUp(int position) => -SnapDown(-position);
}
