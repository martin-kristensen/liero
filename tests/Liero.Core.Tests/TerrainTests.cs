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

    [Theory]
    [InlineData(5, false)]
    [InlineData(10, true)]
    public void A_blast_removes_small_pieces_it_cuts_loose(int pieceSize, bool expectedToStay)
    {
        // A square of dirt hanging in a thin thread of dirt, which the blast cuts.
        var terrain = new Terrain(60, 60);
        FillBox(terrain, 20, 30, pieceSize, pieceSize, Cell.Dirt);
        FillBox(terrain, 20, 0, 1, 30, Cell.Dirt);

        terrain.Blast(20, 26, radius: 3);

        Assert.Equal(expectedToStay, terrain.IsSolid(22, 32));
    }

    [Fact]
    public void Small_pieces_attached_to_rock_stay()
    {
        var terrain = new Terrain(60, 60);
        FillBox(terrain, 20, 30, 3, 3, Cell.Dirt);
        terrain[23, 31] = Cell.Rock;

        terrain.Blast(20, 26, radius: 3);

        Assert.Equal(Cell.Dirt, terrain[21, 31]);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void No_small_loose_pieces_are_left_after_a_long_fight(uint seed)
    {
        var world = new World(seed, playerCount: 2);
        var random = new SeededRandom(seed);
        var inputs = new PlayerInput[2];

        for (var tick = 0; tick < 3600 && world.Winner == null; tick++)
        {
            if (tick % 600 == 0)
            {
                foreach (var worm in world.Worms.Where(worm => worm.IsAlive))
                {
                    worm.PickUp(Weapon.HeavyMachineGun);
                }
            }

            if (tick % 20 == 0)
            {
                inputs[0] = (PlayerInput)random.Next(0, 512) | PlayerInput.Fire;
                inputs[1] = (PlayerInput)random.Next(0, 512) | PlayerInput.Fire;
            }

            world.Step(inputs);
        }

        Assert.DoesNotContain(FindPieces(world.Terrain), piece => !piece.HasRock && piece.Size < Terrain.MinLoosePiece);
    }

    private static void FillBox(Terrain terrain, int left, int top, int width, int height, Cell cell)
    {
        for (var y = top; y < top + height; y++)
        {
            for (var x = left; x < left + width; x++)
            {
                terrain[x, y] = cell;
            }
        }
    }

    /// <summary>Every connected piece of ground on the whole map.</summary>
    private static List<(int Size, bool HasRock)> FindPieces(Terrain terrain)
    {
        var pieces = new List<(int, bool)>();
        var seen = new bool[terrain.Width, terrain.Height];

        for (var startY = 0; startY < terrain.Height; startY++)
        {
            for (var startX = 0; startX < terrain.Width; startX++)
            {
                var size = 0;
                var hasRock = false;
                var toVisit = new Stack<(int X, int Y)>([(startX, startY)]);

                while (toVisit.TryPop(out var cell))
                {
                    var (x, y) = cell;
                    if (x < 0 || y < 0 || x >= terrain.Width || y >= terrain.Height || seen[x, y] || !terrain.IsSolid(x, y))
                    {
                        continue;
                    }

                    seen[x, y] = true;
                    size++;
                    hasRock |= terrain[x, y] == Cell.Rock;
                    toVisit.Push((x - 1, y));
                    toVisit.Push((x + 1, y));
                    toVisit.Push((x, y - 1));
                    toVisit.Push((x, y + 1));
                }

                if (size > 0)
                {
                    pieces.Add((size, hasRock));
                }
            }
        }

        return pieces;
    }
}
