namespace Liero.Core.Tests;

public class LavaTests
{
    private const int FloorY = 80;
    private const int SurfaceY = 50;

    [Fact]
    public void Lava_flows_like_water_but_slower()
    {
        var (lava, water) = (CreateTerrain(Cell.Lava), CreateTerrain(Cell.Water));
        var (lavaFlow, waterFlow) = (new Liquid(lava, Cell.Lava, delay: 4), new Liquid(water, Cell.Water, delay: 1));
        for (var tick = 0; tick < 40; tick++)
        {
            lavaFlow.Step(tick);
            waterFlow.Step(tick);
        }

        Assert.Equal(Cell.Water, water[50, FloorY - 1]);
        Assert.Equal(Cell.Air, lava[50, FloorY - 1]);

        for (var tick = 40; tick < 6000; tick++)
        {
            lavaFlow.Step(tick);
        }

        Assert.True(lavaFlow.IsStill);
        Assert.Equal(200, lava.Cells.Count(Cell.Lava));
        Assert.Equal(Cell.Lava, lava[5, FloorY - 1]);

        static Terrain CreateTerrain(Cell liquid)
        {
            var terrain = TestMaps.RockFloor(width: 101, height: 90, FloorY);
            Fill(terrain, 45, 20, 10, 20, liquid);
            return terrain;
        }
    }

    [Fact]
    public void Water_boils_away_on_lava_and_makes_no_rock()
    {
        var world = CreateWorld();
        Fill(world.Terrain, 115, 0, 5, FloorY, Cell.Rock);
        Fill(world.Terrain, 120, SurfaceY, 81, 30, Cell.Lava);
        Fill(world.Terrain, 150, 20, 20, 10, Cell.Water);
        var rock = world.Terrain.Cells.Count(Cell.Rock);
        var steam = 0;
        for (var i = 0; i < 1500; i++)
        {
            world.Step(PlayerInput.None);
            steam += world.Events.Where(e => e.Kind == GameEventKind.Evaporated).Sum(e => e.Amount);
        }

        Assert.Equal(200, steam);
        Assert.Equal(0, world.Terrain.Cells.Count(Cell.Water));
        Assert.Equal(81 * 30, world.Terrain.Cells.Count(Cell.Lava));
        Assert.Equal(rock, world.Terrain.Cells.Count(Cell.Rock));
    }

    [Fact]
    public void Lava_hurts_and_kills_a_worm_that_stays_in_it()
    {
        var world = CreateWorld();
        Fill(world.Terrain, 0, SurfaceY, 201, 30, Cell.Lava);
        var worm = world.Worms[0];
        Step(world, 60);
        var before = worm.Health;
        Step(world, 90);

        Assert.InRange(before - worm.Health, 24, 36);
        Assert.True(worm.IsBurning);

        Step(world, 300);
        Assert.Equal(1, worm.Stats.Deaths);
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(2, true)]
    public void Single_drops_do_not_hurt(int height, bool hurts)
    {
        var world = CreateWorld();
        var worm = world.Worms[0];
        Step(world, 120);
        var (x, y) = (Units.ToCell(worm.Position.X), Units.ToCell(worm.Center.Y));
        for (var drop = 0; drop < 2; drop++)
        {
            Fill(world.Terrain, x, y - 10, 1, height, Cell.Lava);
            Step(world, 30);
            Assert.True(world.Terrain.HasNear(x, y, Worm.Height / Units.PerCell / 2, Cell.Lava));
            Step(world, 40);

            // Or they would collect into a puddle at its feet, which does hurt.
            world.Terrain.Replace(x, FloorY, 20, Cell.Lava, Cell.Air);
        }

        Assert.Equal(hurts, worm.Health < 100);
        Assert.Equal(hurts, worm.IsBurning);
    }

    [Fact]
    public void A_worm_can_jump_out_of_lava()
    {
        var world = CreateWorld();
        Fill(world.Terrain, 95, SurfaceY, 106, 30, Cell.Rock);
        Fill(world.Terrain, 105, SurfaceY, 20, 30, Cell.Lava);
        var worm = PlaceWorm(world, 110, SurfaceY + 6);
        for (var i = 0; i < 90; i++)
        {
            world.Step(i % 20 == 0 ? PlayerInput.Left | PlayerInput.Jump : PlayerInput.Left);
        }

        Assert.True(worm.IsAlive);
        Assert.False(worm.IsInLava(world.Terrain));
    }

    [Theory]
    [InlineData(true, 1, 0)]
    [InlineData(false, 0, 1)]
    public void The_kill_goes_to_the_one_who_hit_it_last_or_is_an_accident(bool isHit, int kills, int accidents)
    {
        var world = CreateWorld(playerCount: 2);
        var (attacker, victim) = (world.Worms[0], world.Worms[1]);
        victim.Kills = 1;
        Fill(world.Terrain, 120, SurfaceY, 30, 30, Cell.Lava);
        Fill(world.Terrain, 110, 20, 10, 60, Cell.Rock);
        Fill(world.Terrain, 150, 20, 51, 60, Cell.Rock);
        Assert.InRange(victim.Position.X / Units.PerCell, 121, 149);
        for (var i = 0; i < 600 && victim.Stats.Deaths == 0; i++)
        {
            if (isHit && victim.Health < 20)
            {
                victim.RememberHit(attacker);
            }

            world.Step(PlayerInput.None, PlayerInput.None);
        }

        Assert.Equal(1, victim.Stats.Deaths);
        Assert.Equal(kills, attacker.Kills);
        Assert.Equal(1 - accidents, victim.Kills);
    }

    [Fact]
    public void Crates_burn_up_after_a_while()
    {
        var world = CreateWorld();
        Fill(world.Terrain, 0, SurfaceY, 201, 30, Cell.Lava);
        world.AddCrate(CrateKind.Weapon, Weapon.Uzi, new Vector(20 * Units.PerCell, 48 * Units.PerCell));
        Step(world, 240);
        Assert.Single(world.Crates);
        Step(world, 120);
        Assert.Empty(world.Crates);
    }

    [Fact]
    public void Gas_explodes_when_it_touches_lava()
    {
        var world = CreateWorld();
        Fill(world.Terrain, 0, SurfaceY, 201, 30, Cell.Lava);
        var shot = new Shot(Weapon.PoisonGrenade, 100);
        world.AddCloud(new Vector(30 * Units.PerCell, 45 * Units.PerCell), world.Worms[0], Weapon.PoisonGrenade, shot);
        world.Step(PlayerInput.None);
        Assert.Contains(world.Events, e => e.Kind == GameEventKind.GasExploded);
    }

    [Fact]
    public void A_dropped_flag_goes_home_and_the_flags_stay_free_of_lava()
    {
        var world = new World(seed: 3, playerCount: 2, mode: GameMode.CaptureTheFlag, map: MapSettings.Default with { LavaPercent = 15 });
        var flag = world.Flags[0];
        Step(world, 600, PlayerInput.None, PlayerInput.None);
        foreach (var home in world.Flags.Select(each => each.Home))
        {
            Assert.False(world.Terrain.HasNear(home.X / Units.PerCell, home.Y / Units.PerCell - 6, 8, Cell.Lava));
        }

        var thief = world.Worms[1];
        flag.GiveTo(thief);
        flag.Drop();
        Assert.False(flag.IsHome);
        var (x, y) = (flag.Position.X / Units.PerCell, flag.Position.Y / Units.PerCell);
        world.Terrain.Fill(x, y - 10, 40, Cell.Air);
        world.Terrain.Fill(x, y, 12, Cell.Lava);
        flag.Step(world.Terrain);
        Assert.True(flag.IsInLava(world.Terrain));
    }

    [Theory]
    [InlineData(1u)]
    [InlineData(2u)]
    [InlineData(3u)]
    public void Random_maps_have_lava_but_not_where_worms_start(uint seed)
    {
        var map = MapSettings.Default with { LavaPercent = 5 };
        var terrain = MapGenerator.Create(seed, map);
        Assert.InRange(100.0 * terrain.Cells.Count(Cell.Lava) / terrain.Cells.Length, 4.7, 6.3);
        Assert.True(terrain.Cells.Count(Cell.Water) > 0);

        var world = new World(seed, playerCount: 4, map: map);
        foreach (var worm in world.Worms)
        {
            Assert.False(world.Terrain.HasNear(worm.Position.X / Units.PerCell, worm.Position.Y / Units.PerCell, 30, Cell.Lava));
        }
    }

    [Theory]
    [InlineData(10, 5, true)]
    [InlineData(90, 3, true)]
    [InlineData(40, 5, false)]
    public void Small_and_thin_pools_turn_into_dirt_after_five_seconds(int width, int depth, bool isSmall)
    {
        var world = CreateWorld();
        Fill(world.Terrain, 102, SurfaceY, 98, 30, Cell.Rock);
        Fill(world.Terrain, 105, SurfaceY, width, depth, Cell.Lava);
        Step(world, 290);
        Assert.Equal(width * depth, world.Terrain.Cells.Count(Cell.Lava));

        Step(world, 20);
        Assert.Equal(isSmall ? 0 : width * depth, world.Terrain.Cells.Count(Cell.Lava));
        Assert.Equal(isSmall ? width * depth : 0, world.Terrain.Cells.Count(Cell.Dirt));
    }

    [Fact]
    public void A_pool_does_not_turn_into_dirt_around_a_worm()
    {
        var world = CreateWorld();
        Fill(world.Terrain, 105, SurfaceY, 90, 30, Cell.Rock);
        Fill(world.Terrain, 110, SurfaceY, 10, 5, Cell.Lava);
        Step(world, 250);
        var worm = PlaceWorm(world, 115, SurfaceY + 5);
        Step(world, 80);

        Assert.True(world.Terrain.Cells.Count(Cell.Dirt) > 0);
        Assert.True(world.Terrain.HasRoom(worm.Position, Worm.Width, Worm.Height));

        worm.Respawn(new Vector(20 * Units.PerCell, 40 * Units.PerCell));
        Step(world, 320);
        Assert.Equal(0, world.Terrain.Cells.Count(Cell.Lava));
    }

    [Fact]
    public void Nothing_hisses_when_a_round_starts()
    {
        var world = new World(seed: 2, playerCount: 1, map: MapSettings.Default with { LavaPercent = 5 });
        world.Step(PlayerInput.None);
        Assert.DoesNotContain(world.Events, e => e.Kind == GameEventKind.Evaporated);
    }

    [Fact]
    public void Lava_is_on_by_default() => Assert.True(MapSettings.Default.LavaPercent > 0);

    [Fact]
    public void Bots_get_out_of_lava()
    {
        var world = CreateWorld();
        Fill(world.Terrain, 0, SurfaceY, 201, 30, Cell.Rock);
        Fill(world.Terrain, 90, SurfaceY, 20, 30, Cell.Lava);
        var bot = new Bot(world, 0, BotLevel.Hard, seed: 1);
        var worm = PlaceWorm(world, 100, SurfaceY + 6);
        for (var i = 0; i < 180; i++)
        {
            world.Step(bot.Think());
        }

        Assert.Equal(0, worm.Stats.Deaths);
        Assert.False(worm.IsInLava(world.Terrain));
    }

    private static World CreateWorld(int playerCount = 1)
    {
        var none = new CrateDrops(Max: 0, Seconds: 20);
        return new World(
            TestMaps.RockFloor(width: 201, height: 90, FloorY),
            playerCount,
            healthCrates: none,
            weaponCrates: none,
            powerUpCrates: none);
    }

    private static Worm PlaceWorm(World world, int x, int y)
    {
        world.Worms[0].Respawn(new Vector(x * Units.PerCell, y * Units.PerCell));
        return world.Worms[0];
    }

    private static void Step(World world, int ticks, params PlayerInput[] inputs)
    {
        for (var i = 0; i < ticks; i++)
        {
            world.Step(inputs.Length == 0 ? [PlayerInput.None] : inputs);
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
}
