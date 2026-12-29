namespace Liero.Core;

/// <summary>Creates a map from a seed. The same seed and settings always give the same map.</summary>
public static class MapGenerator
{
    /// <summary>All maps have a frame of rock this thick.</summary>
    internal const int BorderThickness = 3;

    private const int CaveLength = 45;

    public static Terrain Create(uint seed, MapSettings settings)
    {
        var random = new SeededRandom(seed);
        var (width, height) = (settings.Size.Width, settings.Size.Height);
        var terrain = new Terrain(width, height, Cell.Dirt);

        var rock = 0;
        while (rock < width * height * settings.RockPercent / 100)
        {
            rock += terrain.Replace(
                random.Next(0, width), random.Next(0, height), random.Next(4, 11), Cell.Dirt, Cell.Rock);
        }

        var ground = width * height - rock;
        var open = 0;
        while (open < ground * (100 - settings.DirtPercent) / 100)
        {
            open += DigCave(terrain, random);
        }

        terrain.RemoveLoosePieces();
        AddBorder(terrain);
        return terrain;
    }

    /// <summary>Returns the number of cells it removed.</summary>
    private static int DigCave(Terrain terrain, SeededRandom random)
    {
        var x = random.Next(0, terrain.Width);
        var y = random.Next(0, terrain.Height);
        var removed = 0;

        for (var step = 0; step < CaveLength; step++)
        {
            removed += terrain.Replace(x, y, random.Next(5, 10), Cell.Dirt, Cell.Air);
            x += random.Next(-6, 7);
            y += random.Next(-4, 5);
        }

        return removed;
    }

    internal static void AddBorder(Terrain terrain)
    {
        for (var y = 0; y < terrain.Height; y++)
        {
            for (var x = 0; x < terrain.Width; x++)
            {
                if (x < BorderThickness || x >= terrain.Width - BorderThickness
                    || y < BorderThickness || y >= terrain.Height - BorderThickness)
                {
                    terrain[x, y] = Cell.Rock;
                }
            }
        }
    }
}
