namespace Liero.Core.Tests;

public class SandTests
{
    private const int FloorY = 80;

    [Fact]
    public void A_block_of_sand_turns_into_a_heap_with_slopes()
    {
        var world = CreateWorld();
        Fill(world.Terrain, 50, 40, 10, 40, Cell.Sand);

        Step(world, 1500);

        Assert.Empty(world.Sand.Falling);
        Assert.Equal(400, Count(world.Terrain, Cell.Sand));
        for (var x = 1; x < 99; x++)
        {
            Assert.InRange(HeightAt(world.Terrain, x) - HeightAt(world.Terrain, x + 1), -2, 2);
        }
    }

    [Fact]
    public void A_tunnel_through_sand_fills_up_but_not_at_once()
    {
        var terrain = TestMaps.RockFloor(width: 101, height: 90, FloorY);
        Fill(terrain, 0, 30, 101, 50, Cell.Sand);
        var sand = new Sand(terrain);
        StepSand(0, 5);
        Assert.Empty(sand.Falling);

        terrain.Fill(50, 65, 6, Cell.Air);

        StepSand(5, 20);
        Assert.Equal(Cell.Air, terrain[50, 67]);
        StepSand(25, 2500);
        Assert.Equal(Cell.Sand, terrain[50, 67]);
        Assert.Empty(sand.Falling);

        void StepSand(int start, int ticks)
        {
            for (var tick = start; tick < start + ticks; tick++)
            {
                sand.Step(tick, (_, _) => false);
            }
        }
    }

    [Fact]
    public void Sand_that_lands_on_a_worm_pushes_it_up_and_does_not_hurt()
    {
        var world = CreateWorld();
        var worm = world.Worms[0];
        var x = Units.ToCell(worm.Position.X);
        Step(world, 60);
        Fill(world.Terrain, x - 8, 5, 17, 30, Cell.Sand);
        Step(world, 900);

        Assert.Equal(Worm.StartHealth, worm.Health);
        Assert.True(Units.ToCell(worm.Position.Y) < FloorY - 10, $"{Units.ToCell(worm.Position.Y)}");
        Assert.False(world.Terrain.IsSolid(Units.ToCell(worm.Center.X), Units.ToCell(worm.Center.Y)));
    }

    [Fact]
    public void A_worm_under_a_roof_is_buried_and_can_dig_itself_out()
    {
        var world = CreateWorld();
        var worm = world.Worms[0];
        var x = Units.ToCell(worm.Position.X);
        Step(world, 60);
        Fill(world.Terrain, x - 7, FloorY - 12, 14, 1, Cell.Rock);
        Fill(world.Terrain, x + 8, 20, 30, FloorY - 20, Cell.Sand);
        Fill(world.Terrain, x - 38, 20, 30, FloorY - 20, Cell.Sand);
        Step(world, 1500);
        var start = worm.Position.X;
        for (var i = 0; i < 120; i++)
        {
            world.Step(PlayerInput.Right);
        }

        Assert.InRange(worm.Position.X - start, -3 * Units.PerCell, 3 * Units.PerCell);

        for (var i = 0; i < 1200; i++)
        {
            world.Step(PlayerInput.Right | PlayerInput.Dig);
        }

        Assert.True(worm.Position.X - start > 20 * Units.PerCell, $"{(worm.Position.X - start) / Units.PerCell}");
    }

    [Fact]
    public void The_rope_lets_go_when_the_sand_it_holds_on_to_falls()
    {
        var world = CreateWorld();
        Fill(world.Terrain, 0, 0, 101, 8, Cell.Rock);
        Fill(world.Terrain, 0, 8, 101, 4, Cell.Sand);
        var worm = world.Worms[0];
        world.Step(PlayerInput.Jump);
        world.Step(PlayerInput.None);
        for (var i = 0; i < 90 && worm.Rope?.IsAttached != true; i++)
        {
            world.Step(i == 0 ? PlayerInput.Jump | PlayerInput.AimUp : PlayerInput.AimUp);
        }

        Step(world, 300);
        Assert.NotEqual(true, worm.Rope?.IsAttached);
    }

    [Fact]
    public void Crates_stay_on_top()
    {
        var world = CreateWorld();
        var crate = world.AddCrate(CrateKind.Health, null, new Vector(20 * Units.PerCell, FloorY * Units.PerCell));
        Fill(world.Terrain, 10, 20, 20, 30, Cell.Sand);

        Step(world, 1000);

        Assert.True(Units.ToCell(crate.Position.Y) < FloorY - 8);
        Assert.True(world.Terrain.HasRoom(crate.Position, Crate.Size, Crate.Size));
    }

    [Theory]
    [InlineData(1u)]
    [InlineData(2u)]
    [InlineData(3u)]
    public void Random_maps_have_as_much_sand_as_was_asked_for_and_it_lies_still(uint seed)
    {
        var settings = MapSettings.Default with { SandPercent = 30 };
        var terrain = MapGenerator.Create(seed, settings);
        var sand = Count(terrain, Cell.Sand);

        Assert.InRange(100 * sand / (sand + Count(terrain, Cell.Dirt)), 27, 34);
        Assert.Equal(0, Count(terrain, Cell.FallingSand));
        var still = terrain.Copy();
        Sand.Settle(still);
        Assert.True(still.LooksLike(terrain));
    }

    [Fact]
    public void Two_games_with_sand_stay_identical()
    {
        var (one, other) = (CreateFight(), CreateFight());
        for (var tick = 0; tick < 1500; tick++)
        {
            one.World.Step(one.Bots.Select(bot => bot.Think()).ToArray());
            other.World.Step(other.Bots.Select(bot => bot.Think()).ToArray());
        }

        Assert.Equal(one.World.GetChecksum(), other.World.GetChecksum());
        Assert.Contains(one.World.Worms, worm => worm.Stats.DirtRemoved > 0);
    }

    private static (World World, List<Bot> Bots) CreateFight()
    {
        var world = new World(
            seed: 5, playerCount: 3, startingWeapons: Weapon.All, map: MapSettings.Default with { SandPercent = 50 });
        return (world, [.. Enumerable.Range(0, 3).Select(player => new Bot(world, player, BotLevel.Hard, (uint)player))]);
    }

    private static World CreateWorld() => new(
        TestMaps.RockFloor(width: 101, height: 90, FloorY),
        playerCount: 1,
        healthCrates: new CrateDrops(Max: 0, Seconds: 20),
        weaponCrates: new CrateDrops(Max: 0, Seconds: 20),
        powerUpCrates: new CrateDrops(Max: 0, Seconds: 20));

    private static void Step(World world, int ticks)
    {
        for (var i = 0; i < ticks; i++)
        {
            world.Step(PlayerInput.None);
        }
    }

    private static void Fill(Terrain terrain, int left, int top, int width, int height, Cell cell)
    {
        for (var y = top; y < top + height; y++)
        {
            for (var x = left; x < left + width; x++)
            {
                terrain[x, y] = cell;
            }
        }
    }

    private static int Count(Terrain terrain, Cell kind)
    {
        var count = 0;
        foreach (var cell in terrain.Cells)
        {
            count += cell == kind ? 1 : 0;
        }

        return count;
    }

    private static int HeightAt(Terrain terrain, int x) =>
        Enumerable.Range(0, terrain.Height).First(y => terrain.IsSolid(x, y));
}
