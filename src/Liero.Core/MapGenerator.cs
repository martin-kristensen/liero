namespace Liero.Core;

/// <summary>Creates a map from a seed. The same seed always gives the same map.</summary>
public static class MapGenerator
{
    public const int Width = 400;
    public const int Height = 250;

    private const int BorderThickness = 3;
    private const int RockCount = 16;
    private const int CaveCount = 12;
    private const int CaveLength = 45;

    public static Terrain Create(uint seed)
    {
        var random = new SeededRandom(seed);
        var terrain = new Terrain(Width, Height, Cell.Dirt);

        for (var i = 0; i < RockCount; i++)
        {
            terrain.Fill(random.Next(0, Width), random.Next(0, Height), random.Next(4, 11), Cell.Rock);
        }

        for (var i = 0; i < CaveCount; i++)
        {
            DigCave(terrain, random);
        }

        AddBorder(terrain);
        return terrain;
    }

    private static void DigCave(Terrain terrain, SeededRandom random)
    {
        var x = random.Next(0, Width);
        var y = random.Next(0, Height);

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
