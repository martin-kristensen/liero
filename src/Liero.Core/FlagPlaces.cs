namespace Liero.Core;

/// <summary>Finds a place for each flag: far out on its team's side of the map, but never behind a wall of rock.</summary>
internal static class FlagPlaces
{
    internal const int CaveRadius = 14;

    /// <summary>How far below the middle of its cave the platform is.</summary>
    internal const int FloorDepth = 9;

    // In percent of the width and height of the map.
    private const int ClosestToSide = 8;
    private const int FurthestFromSide = 18;
    private const int ClosestToTop = 15;
    private const int ClosestToBottom = 85;

    private const int PlacesToTry = 40;

    /// <summary>The distance between the places that it looks at, to see where a worm can go.</summary>
    private const int Stride = 4;

    /// <summary>Digs a small cave with a platform, and returns where the flag stands.</summary>
    /// <param name="start">Where a worm starts. It must be able to get from there to the flag.</param>
    public static Vector Create(Terrain terrain, SeededRandom random, bool isLeft, Vector start)
    {
        var reachable = FindReachable(terrain, start);
        var (x, y) = PickPlace(terrain, random, isLeft);
        for (var i = 1; i < PlacesToTry && !reachable[x / Stride, y / Stride]; i++)
        {
            (x, y) = PickPlace(terrain, random, isLeft);
        }

        terrain.Fill(x, y, CaveRadius, Cell.Air);
        const int HalfWidth = Flag.PlatformWidth / Units.PerCell / 2;
        for (var below = FloorDepth; below <= CaveRadius; below++)
        {
            for (var side = -CaveRadius; side <= CaveRadius; side++)
            {
                if (side * side + below * below <= CaveRadius * CaveRadius || Math.Abs(side) <= HalfWidth)
                {
                    // Nothing destroys rock, so there is always something to stand on.
                    terrain[x + side, y + below] = Math.Abs(side) <= HalfWidth ? Cell.Rock : Cell.Dirt;
                }
            }
        }

        terrain.RemoveLoosePieces(x, y, CaveRadius);
        return new Vector(x * Units.PerCell + Units.PerCell / 2, (y + FloorDepth) * Units.PerCell);
    }

    private static (int X, int Y) PickPlace(Terrain terrain, SeededRandom random, bool isLeft)
    {
        var fromSide = Math.Max(
            CaveRadius + 2,
            terrain.Width * random.Next(ClosestToSide, FurthestFromSide + 1) / 100);
        var y = terrain.Height * random.Next(ClosestToTop, ClosestToBottom + 1) / 100;
        return (
            isLeft ? fromSide : terrain.Width - 1 - fromSide,
            Math.Clamp(y, CaveRadius + 2, terrain.Height - CaveRadius - 2));
    }

    /// <summary>Spreads out from the start to everywhere a worm can go, since it can dig dirt but not rock.</summary>
    private static bool[,] FindReachable(Terrain terrain, Vector start)
    {
        var reachable = new bool[terrain.Width / Stride + 1, terrain.Height / Stride + 1];
        var toVisit = new Queue<(int X, int Y)>();
        Visit(Units.ToCell(start.X) / Stride, Units.ToCell(start.Y) / Stride);
        while (toVisit.TryDequeue(out var place))
        {
            Visit(place.X - 1, place.Y);
            Visit(place.X + 1, place.Y);
            Visit(place.X, place.Y - 1);
            Visit(place.X, place.Y + 1);
        }

        return reachable;

        void Visit(int x, int y)
        {
            if (x >= 0 && y >= 0 && x < reachable.GetLength(0) && y < reachable.GetLength(1)
                && !reachable[x, y] && !HasRock(terrain, x * Stride, y * Stride))
            {
                reachable[x, y] = true;
                toVisit.Enqueue((x, y));
            }
        }
    }

    /// <summary>Whether a worm with its middle here would touch rock.</summary>
    private static bool HasRock(Terrain terrain, int middleX, int middleY)
    {
        const int HalfWidth = Worm.Width / Units.PerCell / 2;
        const int HalfHeight = Worm.Height / Units.PerCell / 2;
        for (var y = middleY - HalfHeight; y <= middleY + HalfHeight; y++)
        {
            for (var x = middleX - HalfWidth; x <= middleX + HalfWidth; x++)
            {
                if (terrain[x, y] == Cell.Rock)
                {
                    return true;
                }
            }
        }

        return false;
    }
}
