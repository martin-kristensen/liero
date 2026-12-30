namespace Liero.Core.Tests;

public class PoisonTests
{
    private const int FloorY = 150;

    [Fact]
    public void A_dart_hurts_a_little_and_the_poison_does_the_rest()
    {
        var world = CreateWorld(Weapon.PoisonDarts, distance: 40);
        var worm = world.Worms[1];
        Hit(world);
        Assert.Equal(Worm.StartHealth - 10, worm.Health);

        Run(world, World.TicksPerSecond);
        Assert.Equal(Worm.StartHealth - 10 - 3, worm.Health);
        Run(world, 10 * World.TicksPerSecond);

        Assert.Equal(Worm.StartHealth - 10 - 24, worm.Health);
        Assert.False(worm.IsPoisoned);
    }

    [Fact]
    public void Another_dart_only_starts_the_time_over()
    {
        var world = CreateWorld(Weapon.PoisonDarts, distance: 40);
        var worm = world.Worms[1];
        Hit(world);
        Run(world, 200);
        Hit(world);
        Assert.Equal(Weapon.PoisonDarts.PoisonTime, worm.Poison!.TicksLeft, tolerance: 1);
        var health = worm.Health;

        Run(world, World.TicksPerSecond);

        Assert.Equal(health - 3, worm.Health);
    }

    [Fact]
    public void The_one_who_fired_gets_the_kill()
    {
        var world = CreateWorld(Weapon.PoisonDarts, distance: 40);
        world.Worms[1].TakeDamage(Worm.StartHealth - 15);
        Hit(world);
        Assert.True(world.Worms[1].IsAlive);

        Run(world, 200);

        Assert.Equal(1, world.Worms[0].Kills);
        Assert.False(world.Worms[1].IsPoisoned);
    }

    [Fact]
    public void A_health_crate_cures_it_even_at_full_health()
    {
        var world = CreateWorld(Weapon.PoisonDarts, distance: 40);
        var worm = world.Worms[1];
        Hit(world);
        worm.Heal(1000);
        world.AddCrate(CrateKind.Health, null, worm.Position);

        Run(world, 2);

        Assert.False(worm.IsPoisoned);
        Assert.Empty(world.Crates);
    }

    [Fact]
    public void Poison_keeps_a_shield_from_coming_back()
    {
        var world = CreateWorld(Weapon.PoisonDarts, distance: 40);
        var worm = world.Worms[1];
        worm.Take(PowerUp.Shield);
        Hit(world);

        Run(world, Worm.ShieldDelay + 60);

        Assert.Equal(0, worm.Shield);
    }

    [Fact]
    public void The_grenade_leaves_a_cloud_that_hurts_everyone_in_it()
    {
        var world = CreateWorld(Weapon.PoisonGrenade, distance: 10);
        AddCloud(world, world.Worms[0].Center);
        var health = world.Worms.Select(worm => worm.Health).ToList();

        Run(world, 2 * World.TicksPerSecond);

        Assert.All(world.Worms.Zip(health), pair => Assert.Equal(pair.Second - 32, pair.First.Health));
        Run(world, 5 * World.TicksPerSecond);
        Assert.Empty(world.Clouds);
    }

    [Fact]
    public void Outside_the_cloud_it_does_not_hurt()
    {
        var world = CreateWorld(Weapon.PoisonGrenade, distance: 40);
        AddCloud(world, world.Worms[0].Center);

        Run(world, 120);

        Assert.Equal(Worm.StartHealth, world.Worms[1].Health);
    }

    [Fact]
    public void Two_clouds_hurt_as_much_as_one()
    {
        var world = CreateWorld(Weapon.PoisonGrenade, distance: 200);
        AddCloud(world, world.Worms[0].Center);
        AddCloud(world, world.Worms[0].Center);

        Run(world, World.TicksPerSecond);

        Assert.InRange(world.Worms[0].Health, Worm.StartHealth - 20, Worm.StartHealth - 16);
    }

    [Fact]
    public void A_wall_stops_the_cloud_until_there_is_a_hole_in_it()
    {
        var world = CreateWorld(Weapon.PoisonGrenade, distance: 14);
        var wall = Units.ToCell(world.Worms[0].Position.X) + 6;
        for (var y = 0; y < FloorY; y++)
        {
            world.Terrain[wall, y] = world.Terrain[wall + 1, y] = Cell.Dirt;
        }

        AddCloud(world, world.Worms[0].Center);
        Run(world, 60);
        Assert.True(world.Worms[0].Health < Worm.StartHealth);
        Assert.Equal(Worm.StartHealth, world.Worms[1].Health);

        world.Terrain.Blast(wall, FloorY - 5, 4);
        Run(world, 60);
        Assert.True(world.Worms[1].Health < Worm.StartHealth);
    }

    [Fact]
    public void Clouds_are_part_of_the_checksum()
    {
        var with = CreateWorld(Weapon.PoisonGrenade, distance: 40);
        var without = CreateWorld(Weapon.PoisonGrenade, distance: 40);
        Assert.Equal(with.GetChecksum(), without.GetChecksum());

        AddCloud(with, with.Worms[0].Center);

        Assert.NotEqual(with.GetChecksum(), without.GetChecksum());
    }

    [Fact]
    public void A_thrown_grenade_ends_as_a_cloud()
    {
        var world = CreateWorld(Weapon.PoisonGrenade, distance: 200);
        world.Step(PlayerInput.Fire, PlayerInput.None);
        Run(world, Weapon.PoisonGrenade.Fuse - 5);
        Assert.Empty(world.Clouds);

        Run(world, 10);

        Assert.Single(world.Clouds);
    }

    [Fact]
    public void A_bot_walks_out_of_a_cloud_and_waits_outside()
    {
        var world = CreateWorld(Weapon.PoisonDarts, distance: 200);
        var bot = new Bot(world, 0, BotLevel.All[2], 1);
        AddCloud(world, world.Worms[0].Center);
        var ticksInside = 0;
        while (world.Clouds.Count > 0)
        {
            world.Step(bot.Think(), PlayerInput.None);
            ticksInside += world.Clouds.Any(cloud => cloud.Touches(world.Worms[0])) ? 1 : 0;
        }

        Assert.InRange(ticksInside, 1, 90);
    }

    private static void AddCloud(World world, Vector place) =>
        world.AddCloud(place, world.Worms[0], Weapon.PoisonGrenade, new Shot(Weapon.PoisonGrenade, damagePercent: 100));

    /// <summary>Fires once and waits for the hit.</summary>
    private static void Hit(World world)
    {
        world.Step(PlayerInput.Fire, PlayerInput.None);
        while (world.Projectiles.Count > 0)
        {
            Run(world, 1);
        }
    }

    private static void Run(World world, int ticks)
    {
        for (var tick = 0; tick < ticks; tick++)
        {
            world.Step(PlayerInput.None, PlayerInput.None);
        }
    }

    /// <summary>The first worm faces the second, which stands some cells to the right.</summary>
    private static World CreateWorld(Weapon weapon, int distance)
    {
        var world = new World(
            TestMaps.RockFloor(width: 600, height: 180, FloorY),
            playerCount: 2,
            startingWeapons: [weapon],
            weaponCrates: CrateDrops.None,
            healthCrates: CrateDrops.None,
            powerUpCrates: CrateDrops.None);
        Run(world, 200);
        var first = world.Worms[0].Position;
        world.Worms[1].Respawn(first with { X = first.X + distance * Units.PerCell });
        return world;
    }
}
