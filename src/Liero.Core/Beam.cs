namespace Liero.Core;

/// <summary>The straight, instant shot of a rail gun.</summary>
internal static class Beam
{
    /// <summary>Longer than any map is wide or high, since a beam only stops at the ground or the edge.</summary>
    private const int MaxLength = 2000;

    /// <summary>
    /// The points a beam passes, one cell apart. It goes on through open air, but stops at rock and after
    /// this many cells of dirt in total.
    /// </summary>
    public static List<Vector> Trace(Terrain terrain, Worm worm, int maxDirt) =>
        Trace(terrain, worm.Center, worm.AimAngle, maxDirt);

    /// <param name="angle">A full circle angle in tenths of a degree.</param>
    public static List<Vector> Trace(Terrain terrain, Vector start, int angle, int maxDirt)
    {
        var points = new List<Vector>();
        var whole = Vector.FromAngle(angle, MaxLength * Units.PerCell);
        var dirt = 0;

        for (var i = 0; i < MaxLength; i++)
        {
            // Measured from the start each time, so rounding never bends the beam.
            var point = new Vector(
                start.X + (int)((long)whole.X * i / MaxLength),
                start.Y + (int)((long)whole.Y * i / MaxLength));
            var cell = terrain[Units.ToCell(point.X), Units.ToCell(point.Y)];
            if (cell == Cell.Rock || (cell is Cell.Dirt or Cell.Sand && ++dirt > maxDirt))
            {
                break;
            }

            points.Add(point);
        }

        return points;
    }
}
