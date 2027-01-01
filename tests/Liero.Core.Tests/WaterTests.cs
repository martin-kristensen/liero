namespace Liero.Core.Tests;

public class WaterTests
{
    private const int FloorY = 80;

    [Fact]
    public void Water_falls_and_becomes_level()
    {
        var terrain = TestMaps.RockFloor(width: 101, height: 90, FloorY);
        Fill(terrain, 45, 20, 10, 40, Cell.Water);

        Flow(terrain, 1200);

        Assert.Equal(400, terrain.Cells.Count(Cell.Water));
        Assert.All(Enumerable.Range(0, 101), x => Assert.InRange(DepthAt(terrain, x), 2, 5));
    }

    [Fact]
    public void A_pool_runs_out_through_a_hole_in_its_bottom()
    {
        var terrain = TestMaps.RockFloor(width: 101, height: 90, FloorY);
        Fill(terrain, 20, 30, 40, 20, Cell.Dirt);
        Fill(terrain, 25, 30, 30, 15, Cell.Water);
        Flow(terrain, 60);
        Assert.Equal(Cell.Water, terrain[40, 35]);

        Fill(terrain, 38, 45, 4, 5, Cell.Air);
        Flow(terrain, 900);

        Assert.Equal(Cell.Air, terrain[30, 44]);
        Assert.Equal(450, terrain.Cells.Count(Cell.Water));
        Assert.True(DepthAt(terrain, 90) >= 3);
    }

    [Fact]
    public void Water_rises_on_the_other_side_of_a_wall()
    {
        var terrain = TestMaps.RockFloor(width: 101, height: 90, FloorY);
        Fill(terrain, 48, 0, 5, 74, Cell.Rock);
        Fill(terrain, 0, 40, 48, 40, Cell.Water);

        Flow(terrain, 2400);

        Assert.InRange(DepthAt(terrain, 20) - DepthAt(terrain, 80), -2, 2);
    }

    [Fact]
    public void Sand_sinks_and_pushes_the_water_up()
    {
        var terrain = TestMaps.RockFloor(width: 101, height: 90, FloorY);
        Fill(terrain, 0, 60, 101, 20, Cell.Water);
        Fill(terrain, 40, 20, 20, 20, Cell.Sand);
        var sand = new Sand(terrain);
        var water = new Liquid(terrain, Cell.Water, delay: 1);
        for (var tick = 0; tick < 2500; tick++)
        {
            sand.Step(tick, (_, _) => false);
            water.Step(tick);
        }

        Assert.Equal(Cell.Sand, terrain[50, 79]);
        Assert.Equal(400, terrain.Cells.Count(Cell.Sand));
        Assert.Equal(2020, terrain.Cells.Count(Cell.Water));
        Assert.Equal(Cell.Water, terrain[5, 57]);
        Assert.True(water.IsStill);
    }

    [Theory]
    [InlineData(1u)]
    [InlineData(2u)]
    [InlineData(3u)]
    public void Random_maps_have_as_much_water_as_was_asked_for_and_it_hardly_moves(uint seed)
    {
        var terrain = MapGenerator.Create(seed, MapSettings.Default with { WaterPercent = 5, LavaPercent = 0 });

        Assert.InRange(100.0 * terrain.Cells.Count(Cell.Water) / terrain.Cells.Length, 4.9, 6.1);
        var still = terrain.Copy();
        MapGenerator.SettleLiquids(still);
        var moved = Enumerable.Range(0, terrain.Cells.Length).Count(i => still.Cells[i] != terrain.Cells[i]);
        Assert.InRange(moved, 0, 40);
    }

    [Fact]
    public void A_worm_floats_with_its_head_above_the_water_and_swims_slowly()
    {
        var (world, worm) = CreatePool();
        Step(world, 400);

        Assert.False(world.Terrain.IsWater(worm.Position with { Y = worm.Position.Y - 9500 }));
        Assert.True(world.Terrain.IsWater(worm.Center));
        Assert.Equal(Worm.StartHealth, worm.Health);
        var start = worm.Position.X;
        Step(world, 60, PlayerInput.Right);
        Assert.InRange((worm.Position.X - start) / Units.PerCell, 20, 40);
    }

    [Fact]
    public void A_worm_dives_while_it_climbs_down_and_comes_up_again()
    {
        var (world, worm) = CreatePool();
        Step(world, 400);
        var surface = worm.Position.Y;

        Step(world, 30, PlayerInput.AimDown);
        Assert.InRange(worm.Position.Y, surface - 2 * Units.PerCell, surface + 2 * Units.PerCell);

        var aim = worm.Aim;
        Step(world, 60, PlayerInput.Climb | PlayerInput.AimDown);
        Assert.True(worm.Position.Y > surface + 15 * Units.PerCell);
        Assert.Equal(aim, worm.Aim);

        Step(world, 300);
        Assert.InRange(worm.Position.Y, surface - 2 * Units.PerCell, surface + 2 * Units.PerCell);
    }

    [Fact]
    public void A_worm_can_jump_out_of_the_water()
    {
        var (world, worm) = CreatePool();
        Step(world, 400);
        var surface = worm.Position.Y;
        world.Step(PlayerInput.Jump);
        var top = surface;
        for (var i = 0; i < 40; i++)
        {
            world.Step(PlayerInput.Jump);
            top = Math.Min(top, worm.Position.Y);
        }

        Assert.Null(worm.Rope);
        Assert.True(top < surface - 10 * Units.PerCell, $"{(surface - top) / Units.PerCell}");
    }

    [Fact]
    public void Water_puts_out_a_burning_worm()
    {
        var (world, worm) = CreatePool();
        worm.Burn = LastingHurt.Burn(worm, Weapon.Flamethrower, new Shot(Weapon.Flamethrower, 100));
        Step(world, 200);
        Assert.False(worm.IsBurning);
    }

    [Fact]
    public void Bullets_slow_down_and_splash()
    {
        var (world, worm) = CreatePool();
        Step(world, 400);
        Step(world, 30, PlayerInput.Climb | PlayerInput.AimDown);
        Step(world, 30, PlayerInput.AimDown);
        world.Step(PlayerInput.Fire);
        var shot = Assert.Single(world.Projectiles);
        var speed = shot.Velocity.DistanceTo(default);
        Step(world, 10);
        Assert.True(shot.Velocity.DistanceTo(default) < speed / 2);
    }

    [Fact]
    public void Crates_float()
    {
        var (world, _) = CreatePool();
        var crate = world.AddCrate(CrateKind.Weapon, Weapon.Uzi, new Vector(20 * Units.PerCell, 75 * Units.PerCell));
        Step(world, 600);
        Assert.True(world.Terrain.IsWater(crate.Position with { Y = crate.Position.Y - 1500 }));
        Assert.False(world.Terrain.IsWater(crate.Position with { Y = crate.Position.Y - 6500 }));
    }

    [Fact]
    public void Bots_dive_to_get_through_the_bottom_of_a_pool()
    {
        var (world, worm) = CreatePool();
        Fill(world.Terrain, 0, 60, 201, 20, Cell.Dirt);
        var legs = new BotLegs(world.Terrain, new SeededRandom(1));
        var goal = new Vector(worm.Center.X, 72 * Units.PerCell);
        var input = PlayerInput.None;
        for (var tick = 0; tick < 1200 && worm.Center.DistanceTo(goal) > 8 * Units.PerCell; tick++)
        {
            input = legs.GoTo(worm, goal, input);
            world.Step(input);
        }

        Assert.InRange(worm.Center.DistanceTo(goal), 0, 8 * Units.PerCell);
    }

    /// <summary>Forty cells deep, with a worm above it.</summary>
    private static (World World, Worm Worm) CreatePool()
    {
        var none = new CrateDrops(Max: 0, Seconds: 20);
        var world = new World(
            TestMaps.RockFloor(width: 201, height: 90, FloorY),
            playerCount: 1,
            healthCrates: none,
            weaponCrates: none,
            powerUpCrates: none);
        Fill(world.Terrain, 0, 40, 201, 40, Cell.Water);
        return (world, world.Worms[0]);
    }

    private static void Step(World world, int ticks, PlayerInput input = PlayerInput.None)
    {
        for (var i = 0; i < ticks; i++)
        {
            world.Step(input);
        }
    }

    private static void Flow(Terrain terrain, int ticks)
    {
        var water = new Liquid(terrain, Cell.Water, delay: 1);
        for (var tick = 0; tick < ticks; tick++)
        {
            water.Step(tick);
        }

        Assert.True(water.IsStill);
    }

    private static int DepthAt(Terrain terrain, int x) =>
        Enumerable.Range(0, terrain.Height).Count(y => terrain[x, y] == Cell.Water);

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
}
