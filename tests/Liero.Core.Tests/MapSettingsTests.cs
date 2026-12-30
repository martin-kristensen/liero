namespace Liero.Core.Tests;

public class MapSettingsTests
{
    public static TheoryData<int, int> Extremes => new()
    {
        { MapSettings.LeastDirt, 0 },
        { MapSettings.LeastDirt, MapSettings.MostRock },
        { MapSettings.MostDirt, 0 },
        { MapSettings.MostDirt, MapSettings.MostRock },
        { MapSettings.Default.DirtPercent, MapSettings.Default.RockPercent },
    };

    [Theory]
    [MemberData(nameof(Extremes))]
    public void Maps_have_about_as_much_dirt_and_rock_as_chosen(int dirt, int rock)
    {
        foreach (var size in MapSize.All)
        {
            var shares = Enumerable.Range(1, 5).Select(seed => Measure(Create(seed, size, dirt, rock))).ToList();

            Assert.InRange(shares.Average(share => share.Dirt), dirt - 4, dirt + 1);
            Assert.InRange(shares.Average(share => share.Rock), rock - 1, rock + 1);
        }
    }

    [Theory]
    [MemberData(nameof(Extremes))]
    public void Worms_can_always_dig_to_each_other(int dirt, int rock)
    {
        foreach (var size in new[] { MapSize.ExtraSmall, MapSize.Small })
        for (var seed = 1u; seed <= 10; seed++)
        {
            var world = new World(seed, playerCount: 2, map: new MapSettings(size, dirt, rock));

            Assert.True(CanReach(world.Terrain, world.Worms[0].Position, world.Worms[1].Position), $"Seed {seed}");
        }
    }

    [Theory]
    [MemberData(nameof(Extremes))]
    public void Crates_find_a_place(int dirt, int rock)
    {
        foreach (var size in new[] { MapSize.ExtraSmall, MapSize.Small })
        for (var seed = 1u; seed <= 10; seed++)
        {
            var world = new World(
                seed,
                playerCount: 2,
                healthCrates: new CrateDrops(Max: 1, Seconds: 5),
                map: new MapSettings(size, dirt, rock));
            for (var tick = 0; tick < 10 * World.TicksPerSecond && world.Crates.Count == 0; tick++)
            {
                world.Step(PlayerInput.None, PlayerInput.None);
            }

            Assert.NotEmpty(world.Crates);
        }
    }

    [Fact]
    public void The_same_seed_and_settings_give_the_same_map()
    {
        var settings = new MapSettings(MapSize.Medium, DirtPercent: 50, RockPercent: 10);

        var first = MapGenerator.Create(5, settings);
        var second = MapGenerator.Create(5, settings);

        Assert.True(first.Cells.SequenceEqual(second.Cells));
    }

    [Fact]
    public void Loose_pieces_are_the_same_for_the_whole_map_as_for_a_circle()
    {
        var whole = new Terrain(200, 200);
        var circle = new Terrain(200, 200);
        var random = new SeededRandom(1);
        for (var i = 0; i < 150; i++)
        {
            var (x, y, radius) = (random.Next(0, 200), random.Next(0, 200), random.Next(2, 6));
            var cell = i % 15 == 0 ? Cell.Rock : Cell.Dirt;
            whole.Fill(x, y, radius, cell);
            circle.Fill(x, y, radius, cell);
        }

        var before = whole.Cells.ToArray();
        whole.RemoveLoosePieces();
        circle.RemoveLoosePieces(100, 100, 100);

        Assert.False(whole.Cells.SequenceEqual(before));
        Assert.True(whole.Cells.SequenceEqual(circle.Cells));
    }

    private static Terrain Create(int seed, MapSize size, int dirt, int rock) =>
        MapGenerator.Create((uint)seed, new MapSettings(size, dirt, rock));

    /// <summary>In percent, without the border.</summary>
    private static (double Dirt, double Rock) Measure(Terrain terrain)
    {
        const int Border = 3;
        var count = new Dictionary<Cell, double> { [Cell.Air] = 0, [Cell.Dirt] = 0, [Cell.Rock] = 0 };
        for (var y = Border; y < terrain.Height - Border; y++)
        {
            for (var x = Border; x < terrain.Width - Border; x++)
            {
                count[terrain[x, y]]++;
            }
        }

        var ground = count[Cell.Dirt] + count[Cell.Air];
        return (100 * count[Cell.Dirt] / ground, 100 * count[Cell.Rock] / (ground + count[Cell.Rock]));
    }

    /// <summary>Whether a worm fits all the way from one place to the other, when it digs through all dirt.</summary>
    private static bool CanReach(Terrain terrain, Vector from, Vector to)
    {
        var rocks = new Terrain(terrain.Width, terrain.Height);
        for (var y = 0; y < terrain.Height; y++)
        {
            for (var x = 0; x < terrain.Width; x++)
            {
                rocks[x, y] = terrain[x, y] == Cell.Rock ? Cell.Rock : Cell.Air;
            }
        }

        // The map ends in rock, so the way never leads outside of it.
        var seen = new bool[terrain.Width, terrain.Height];
        var next = new Queue<Vector>([from]);
        while (next.TryDequeue(out var place))
        {
            if (place == to)
            {
                return true;
            }

            foreach (var (x, y) in new[] { (-1, 0), (1, 0), (0, -1), (0, 1) })
            {
                var neighbour = new Vector(place.X + x * Units.PerCell, place.Y + y * Units.PerCell);
                ref var isSeen = ref seen[Units.ToCell(neighbour.X), Units.ToCell(neighbour.Y)];
                if (!isSeen && rocks.HasRoom(neighbour, Worm.Width, Worm.Height))
                {
                    next.Enqueue(neighbour);
                }

                isSeen = true;
            }
        }

        return false;
    }
}
