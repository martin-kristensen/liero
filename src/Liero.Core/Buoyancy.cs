namespace Liero.Core;

/// <summary>Lets things float in water and lava.</summary>
internal static class Buoyancy
{
    /// <summary>How much of its speed something loses each tick, when all of it is in the water.</summary>
    private const int DragPercent = 9;

    /// <summary>How many of the cells from its bottom up are in water or lava, in the middle of it.</summary>
    public static int DepthOf(Terrain terrain, Vector bottom, int height) =>
        DepthIn(Cell.Water, terrain, bottom, height) + DepthIn(Cell.Lava, terrain, bottom, height);

    public static int DepthIn(Cell liquid, Terrain terrain, Vector bottom, int height)
    {
        var x = Units.ToCell(bottom.X);
        var lowest = Units.ToCell(bottom.Y - 1);
        var depth = 0;
        for (var y = lowest; y > lowest - height / Units.PerCell; y--)
        {
            depth += terrain[x, y] == liquid ? 1 : 0;
        }

        return depth;
    }

    /// <summary>How much slower it is in the next tick, when it is this deep in it.</summary>
    public static int Slow(int speed, int depth, int height) =>
        speed - speed * DragPercent * depth / (100 * (height / Units.PerCell));

    /// <summary>The next speed of something that floats with its lower half below the surface.</summary>
    public static int FallSpeed(Terrain terrain, Vector bottom, int height, int speed, int gravity, int maxSpeed)
    {
        var depth = DepthOf(terrain, bottom, height);
        var lift = gravity * 2 * depth * Units.PerCell / height;
        return Math.Clamp(Slow(speed + gravity - lift, depth, height), -maxSpeed, maxSpeed);
    }
}
