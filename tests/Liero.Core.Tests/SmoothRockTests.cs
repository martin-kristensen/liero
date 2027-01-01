namespace Liero.Core.Tests;

public class SmoothRockTests
{
    [Theory]
    [InlineData(3)]
    [InlineData(7)]
    [InlineData(10)]
    [InlineData(25)]
    public void Round_rocks_have_no_single_cells_that_stick_out(int radius)
    {
        var terrain = new Terrain(80, 80);
        terrain.Replace(40, 40, radius, Cell.Air, Cell.Rock);

        Assert.True(terrain.Cells.Count(Cell.Rock) > 0);
        for (var y = 1; y < 79; y++)
        {
            for (var x = 1; x < 79; x++)
            {
                var neighbors = (terrain.IsSolid(x - 1, y) ? 1 : 0) + (terrain.IsSolid(x + 1, y) ? 1 : 0)
                    + (terrain.IsSolid(x, y - 1) ? 1 : 0) + (terrain.IsSolid(x, y + 1) ? 1 : 0);
                Assert.False(terrain[x, y] == Cell.Rock && neighbors < 2, $"{x},{y}");
            }
        }
    }
}
