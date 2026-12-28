namespace Liero.Core.Tests;

public class TerrainTests
{
    [Fact]
    public void Blast_removes_dirt_in_a_circle_but_leaves_rock()
    {
        var terrain = new Terrain(50, 50, Cell.Dirt);
        terrain[26, 25] = Cell.Rock;

        terrain.Blast(25, 25, radius: 5);

        Assert.Equal(Cell.Air, terrain[25, 25]);
        Assert.Equal(Cell.Air, terrain[30, 25]);
        Assert.Equal(Cell.Dirt, terrain[31, 25]);
        Assert.Equal(Cell.Dirt, terrain[29, 29]);
        Assert.Equal(Cell.Rock, terrain[26, 25]);
    }

    [Fact]
    public void Outside_the_map_is_rock()
    {
        var terrain = new Terrain(10, 10);

        Assert.Equal(Cell.Rock, terrain[-1, 5]);
        Assert.Equal(Cell.Rock, terrain[5, 10]);
    }

    [Fact]
    public void Changing_a_cell_marks_only_the_chunks_that_look_different()
    {
        var terrain = new Terrain(3 * Terrain.ChunkSize, Terrain.ChunkSize, Cell.Dirt);

        terrain[Terrain.ChunkSize - 1, 10] = Cell.Air;

        Assert.Equal(1, terrain.ChunkRevision(0, 0));
        Assert.Equal(1, terrain.ChunkRevision(1, 0));
        Assert.Equal(0, terrain.ChunkRevision(2, 0));
    }
}
