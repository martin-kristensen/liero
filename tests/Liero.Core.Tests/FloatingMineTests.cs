namespace Liero.Core.Tests;

public class FloatingMineTests
{
    [Fact]
    public void Stops_and_hangs_in_the_air()
    {
        var world = CreateWorld();
        var mine = Throw(world);
        Run(world, 200);
        var place = mine.Position;
        Run(world, 300);

        Assert.Contains(mine, world.Projectiles);
        Assert.Equal(place, mine.Position);
        Assert.InRange(place.X - world.Worms[0].Center.X, 20 * Units.PerCell, 40 * Units.PerCell);
        Assert.False(world.Terrain.IsSolid(Units.ToCell(place.X), Units.ToCell(place.Y) + 3));
    }

    [Fact]
    public void Arms_after_a_second_and_then_hurts_a_worm_that_comes_near()
    {
        var world = CreateWorld();
        var mine = Throw(world);
        var ticks = 1;
        while (!mine.IsArmed)
        {
            world.Step(PlayerInput.None, PlayerInput.None);
            ticks++;
        }

        Assert.InRange(ticks, World.TicksPerSecond - 2, World.TicksPerSecond + 2);
        Assert.Contains(world.Events, e => e.Kind == GameEventKind.MineArmed);

        // Its owner is in danger too.
        for (var tick = 0; tick < 200 && world.Projectiles.Contains(mine); tick++)
        {
            world.Step(PlayerInput.Right, PlayerInput.None);
        }

        Assert.DoesNotContain(mine, world.Projectiles);
        Assert.True(world.Worms[0].Health < Worm.StartHealth);
    }

    [Fact]
    public void Can_be_shot_in_the_air()
    {
        var world = CreateWorld();
        var mine = Throw(world);
        Run(world, 100);
        world.Step(PlayerInput.NextWeapon, PlayerInput.None);
        Assert.Equal(Weapon.MachineGun, world.Worms[0].Weapon);

        for (var tick = 0; tick < 60 && world.Projectiles.Contains(mine); tick++)
        {
            world.Step(PlayerInput.Fire, PlayerInput.None);
        }

        Assert.DoesNotContain(mine, world.Projectiles);
        Assert.Equal(Worm.StartHealth, world.Worms[0].Health);
    }

    [Fact]
    public void A_wall_stops_it_but_does_not_hold_it()
    {
        var world = CreateWorld();
        var wall = Units.ToCell(world.Worms[0].Center.X) + 15;
        for (var y = 0; y < 180; y += 4)
        {
            world.Terrain.Fill(wall + 4, y, radius: 4, Cell.Rock);
        }

        var mine = Throw(world);
        Run(world, 100);

        Assert.InRange(Units.ToCell(mine.Position.X), wall - 15, wall - 1);
        Assert.True(mine.IsArmed || !world.Projectiles.Contains(mine));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_bot_shoots_its_own_mine_when_it_is_in_the_way(bool floats)
    {
        var world = CreateWorld();
        world.Worms[0].PickUp(floats ? Weapon.FloatingMine : Weapon.Mine);
        while (world.Worms[0].Weapon is not { TriggerRadius: > 0 } weapon || weapon.Floats != floats)
        {
            world.Step(PlayerInput.NextWeapon, PlayerInput.None);
            Run(world, 1);
        }

        var mine = Throw(world);
        Run(world, 120);
        var mines = new BotMines(world, player: 0);
        var input = PlayerInput.None;
        for (var tick = 0; tick < 600 && world.Projectiles.Contains(mine); tick++)
        {
            input = mines.Avoid(world.Worms[0], PlayerInput.Right, input);
            world.Step(input, PlayerInput.None);
        }

        Assert.DoesNotContain(mine, world.Projectiles);
        Assert.Equal(Worm.StartHealth, world.Worms[0].Health);
    }

    [Theory]
    [InlineData(5, 3, 3)]
    [InlineData(-4, 3, 5)]
    [InlineData(13, 4, 5)]
    public void The_distance_to_a_path_is_the_shortest_one(int x, int y, int distance) =>
        Assert.Equal(distance, new Vector(x, y).DistanceToPath(new Vector(0, 0), new Vector(10, 0)));

    private static Projectile Throw(World world)
    {
        world.Step(PlayerInput.Fire, PlayerInput.None);
        return world.Projectiles[^1];
    }

    private static World CreateWorld()
    {
        var world = new World(TestMaps.RockFloor(width: 600, height: 200, floorY: 180), playerCount: 2);
        world.Worms[0].PickUp(Weapon.FloatingMine);
        Run(world, 120);
        return world;
    }

    private static void Run(World world, int ticks)
    {
        for (var tick = 0; tick < ticks; tick++)
        {
            world.Step(PlayerInput.None, PlayerInput.None);
        }
    }
}
