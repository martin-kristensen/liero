namespace Liero.Core.Tests;

public class RailGunTests
{
    private const int FloorY = 80;

    // The worm starts in the middle of the map, and falls to the floor.
    private const int StartX = 200;
    private const int BeamY = FloorY - 5;

    [Fact]
    public void In_the_open_the_beam_goes_straight_to_the_edge_of_the_map()
    {
        var world = CreateWorld();

        var shot = Fire(world);

        Assert.Equal(world.Terrain.Width - 1, Units.ToCell(shot.BeamEnd!.Value.X));
        Assert.Equal(shot.Position.Y, shot.BeamEnd.Value.Y);
        Assert.Empty(world.Projectiles);
    }

    [Fact]
    public void It_drills_a_thin_tunnel_without_gaps_through_a_wall()
    {
        var world = CreateWorld();
        FillWall(world, Cell.Dirt, fromX: 230, toX: 290);

        var shot = Fire(world);

        Assert.Equal(world.Terrain.Width - 1, Units.ToCell(shot.BeamEnd!.Value.X));
        for (var x = 230; x < 290; x++)
        {
            Assert.Equal(3, Enumerable.Range(0, FloorY).Count(y => !world.Terrain.IsSolid(x, y)));
        }
    }

    [Fact]
    public void It_stops_after_a_certain_amount_of_dirt_in_total()
    {
        var world = CreateWorld();
        FillWall(world, Cell.Dirt, fromX: 220, toX: 250);
        FillWall(world, Cell.Dirt, fromX: 280, toX: 380);

        var shot = Fire(world);

        // 30 cells in the first wall, and the rest in the second one.
        Assert.Equal(280 + Weapon.RailGun.BeamDepth - 30 - 1, Units.ToCell(shot.BeamEnd!.Value.X));
        Assert.True(world.Terrain.IsSolid(280 + Weapon.RailGun.BeamDepth - 30 + 1, BeamY));
    }

    [Fact]
    public void Rock_stops_it()
    {
        var world = CreateWorld();
        FillWall(world, Cell.Rock, fromX: 250, toX: 253);

        Assert.Equal(249, Units.ToCell(Fire(world).BeamEnd!.Value.X));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(13)]
    [InlineData(22)]
    [InlineData(30)]
    public void The_tunnel_has_no_gaps_at_an_angle(int ticksAimingUp)
    {
        var world = CreateWorld(Cell.Dirt);
        for (var tick = 0; tick < ticksAimingUp; tick++)
        {
            world.Step(PlayerInput.AimUp);
        }

        var shot = Fire(world);

        var end = shot.BeamEnd!.Value;
        for (var i = 0; i <= 1000; i++)
        {
            var x = shot.Position.X + (end.X - shot.Position.X) * i / 1000;
            var y = shot.Position.Y + (end.Y - shot.Position.Y) * i / 1000;
            Assert.False(world.Terrain.IsSolid(Units.ToCell(x), Units.ToCell(y)));
        }

        Assert.InRange(shot.Position.DistanceTo(end), Weapon.RailGun.BeamDepth * Units.PerCell, 110 * Units.PerCell);
    }

    [Fact]
    public void It_hits_a_worm_behind_a_wall_at_once_but_not_the_one_who_fires()
    {
        var world = CreateDuel();
        FillWall(world, Cell.Dirt, fromX: 180, toX: 220);

        world.Step(PlayerInput.Fire, PlayerInput.None);

        Assert.Equal(Worm.StartHealth, world.Worms[0].Health);
        Assert.Equal(Worm.StartHealth - Weapon.RailGun.HitDamage, world.Worms[1].Health);
    }

    [Fact]
    public void Two_worms_that_fire_at_once_hit_each_other()
    {
        var world = CreateDuel();
        world.Step(PlayerInput.None, PlayerInput.Left);
        world.Step(PlayerInput.Fire, PlayerInput.Fire);
        for (var tick = 0; tick < Weapon.RailGun.Cooldown; tick++)
        {
            world.Step(PlayerInput.None, PlayerInput.None);
        }

        world.Step(PlayerInput.Fire, PlayerInput.Fire);

        Assert.All(world.Worms, worm => Assert.False(worm.IsAlive));
        Assert.All(world.Worms, worm => Assert.Equal(1, worm.Kills));
    }

    [Fact]
    public void It_sets_off_a_mine_in_its_way()
    {
        var world = CreateWorld();
        world.Worms[0].PickUp(Weapon.Mine);
        world.Step(PlayerInput.Fire);
        for (var tick = 0; tick < 50; tick++)
        {
            world.Step(PlayerInput.None);
        }

        var mine = Assert.Single(world.Projectiles);
        world.Worms[0].PickUp(Weapon.RailGun);
        for (var tick = 0; tick < 200 && AimPoint(world, mine.Position.X).Y < mine.Position.Y; tick++)
        {
            world.Step(PlayerInput.AimDown);
        }

        world.Step(PlayerInput.Fire);

        Assert.Empty(world.Projectiles);
        Assert.Contains(world.Events, e => e.Kind == GameEventKind.Exploded && e.Weapon == Weapon.Mine);
    }

    [Fact]
    public void It_takes_three_seconds_to_reload()
    {
        var world = CreateWorld();
        Fire(world);

        var ticks = 0;
        do
        {
            world.Step(PlayerInput.Fire);
            ticks++;
        }
        while (world.Events.All(e => e.Kind != GameEventKind.ShotFired));

        Assert.Equal(3 * World.TicksPerSecond, ticks);
    }

    /// <summary>Where the worm's aim meets this place on the map.</summary>
    private static Vector AimPoint(World world, int x)
    {
        var worm = world.Worms[0];
        var direction = worm.ShotVelocity(spread: 0, speed: 1000);
        return new Vector(x, worm.Center.Y + direction.Y * (x - worm.Center.X) / direction.X);
    }

    private static World CreateWorld(Cell fill = Cell.Air)
    {
        var world = new World(
            TestMaps.RockFloor(width: 400, height: 120, FloorY),
            playerCount: 1,
            startingWeapons: [Weapon.RailGun],
            healthCrates: CrateDrops.None);
        LetFall(world, PlayerInput.None);
        if (fill != Cell.Air)
        {
            FillWall(world, fill, fromX: StartX + 8, toX: 400);
        }

        return world;
    }

    /// <summary>Two worms on the same floor, at 133 and 266, both facing right.</summary>
    private static World CreateDuel()
    {
        var world = new World(
            TestMaps.RockFloor(width: 400, height: 120, FloorY),
            playerCount: 2,
            startingWeapons: [Weapon.RailGun],
            healthCrates: CrateDrops.None);
        LetFall(world, PlayerInput.None, PlayerInput.None);
        return world;
    }

    private static void LetFall(World world, params PlayerInput[] inputs)
    {
        for (var tick = 0; tick < 120; tick++)
        {
            world.Step(inputs);
        }
    }

    private static void FillWall(World world, Cell cell, int fromX, int toX)
    {
        for (var x = fromX; x < toX; x++)
        {
            for (var y = 0; y < FloorY; y++)
            {
                world.Terrain[x, y] = cell;
            }
        }
    }

    private static GameEvent Fire(World world)
    {
        world.Step(PlayerInput.Fire);
        return Assert.Single(world.Events, e => e.Kind == GameEventKind.ShotFired);
    }
}
