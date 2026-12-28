namespace Liero.Core;

/// <summary>Creates a map from a seed. The same seed and size always give the same map.</summary>
public static class MapGenerator
{
    private const int BorderThickness = 3;

    /// <summary>Bigger maps get more rocks and caves, so there is one for each this many cells.</summary>
    private const int CellsPerRock = 6250;
    private const int CellsPerCave = 8333;
    private const int CaveLength = 45;

    public static Terrain Create(uint seed, MapSize size)
    {
        var random = new SeededRandom(seed);
        var terrain = new Terrain(size.Width, size.Height, Cell.Dirt);
        var cells = size.Width * size.Height;

        for (var i = 0; i < cells / CellsPerRock; i++)
        {
            terrain.Fill(random.Next(0, size.Width), random.Next(0, size.Height), random.Next(4, 11), Cell.Rock);
        }

        for (var i = 0; i < cells / CellsPerCave; i++)
        {
            DigCave(terrain, random);
        }

        AddBorder(terrain);
        return terrain;
    }

    private static void DigCave(Terrain terrain, SeededRandom random)
    {
        var x = random.Next(0, terrain.Width);
        var y = random.Next(0, terrain.Height);

        for (var step = 0; step < CaveLength; step++)
        {
            terrain.Blast(x, y, random.Next(5, 10));
            x += random.Next(-6, 7);
            y += random.Next(-4, 5);
        }
    }

    private static void AddBorder(Terrain terrain)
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
