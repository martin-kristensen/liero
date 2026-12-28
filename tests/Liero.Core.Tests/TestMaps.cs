namespace Liero.Core.Tests;

internal static class TestMaps
{
    /// <summary>An open map with a flat floor of rock, or another kind of ground.</summary>
    public static Terrain RockFloor(int width, int height, int floorY, Cell ground = Cell.Rock)
    {
        var terrain = new Terrain(width, height);
        for (var y = floorY; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                terrain[x, y] = ground;
            }
        }

        return terrain;
    }
}
