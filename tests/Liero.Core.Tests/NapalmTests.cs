namespace Liero.Core.Tests;

public class NapalmTests
{
    private const int FloorY = 180;

    [Fact]
    public void It_bursts_into_flames_that_spread_and_go_out()
    {
        var world = CreateWorld(distance: 300);
        ThrowAt(world);
        Assert.Equal(Weapon.Napalm.ClusterSize, FlamesIn(world).Count);

        Run(world, 120);
        var places = FlamesIn(world).Select(flame => flame.Position.X).ToList();
        Assert.Equal(Weapon.Napalm.ClusterSize, places.Count);
        Assert.InRange(places.Max() - places.Min(), 35 * Units.PerCell, 70 * Units.PerCell);
        Assert.All(FlamesIn(world), flame => Assert.Equal(FloorY - 1, Units.ToCell(flame.Position.Y)));

        Run(world, 260);
        Assert.Empty(world.Projectiles);
    }

    [Fact]
    public void Touching_a_flame_keeps_burning_for_a_while()
    {
        var world = CreateWorld(distance: 300);
        ThrowAt(world);
        Run(world, 60);
        var worm = world.Worms[1];
        worm.Respawn(FlamesIn(world)[0].Position with { Y = worm.Position.Y });
        Run(world, 1);
        Assert.True(worm.IsBurning);

        worm.Respawn(worm.Position with { X = worm.Position.X + 200 * Units.PerCell });
        SetOnFireAgain(world, worm);
        Run(world, 300);

        Assert.InRange(Worm.StartHealth - worm.Health, 20, 35);
        Assert.False(worm.IsBurning);
    }

    [Fact]
    public void Standing_in_it_hurts_more_and_its_owner_is_not_safe()
    {
        var world = CreateWorld(distance: 300);
        ThrowAt(world);
        Run(world, 60);
        var owner = world.Worms[0];
        owner.Respawn(FlamesIn(world)[0].Position with { Y = owner.Position.Y });

        Run(world, 120);

        Assert.InRange(Worm.StartHealth - owner.Health, 28, 40);
    }

    [Fact]
    public void It_flows_down_into_a_pit()
    {
        var world = CreateWorld(distance: 300);
        ThrowAt(world);
        Run(world, 60);
        var middle = Units.ToCell((int)FlamesIn(world).Average(flame => flame.Position.X));

        // One step down for each cell towards the middle.
        for (var side = -18; side <= 18; side++)
        {
            for (var y = FloorY; y < FloorY + 18 - Math.Abs(side); y++)
            {
                world.Terrain[middle + side, y] = Cell.Air;
            }
        }

        Run(world, 120);

        Assert.True(FlamesIn(world).Max(flame => Units.ToCell(flame.Position.Y)) >= FloorY + 12);
        Assert.True(FlamesIn(world).Select(flame => Units.ToCell(flame.Position.X)).Distinct().Count() > 5);
    }

    [Fact]
    public void Dirt_puts_it_out()
    {
        var world = CreateWorld(distance: 300);
        ThrowAt(world);
        Run(world, 60);
        foreach (var flame in FlamesIn(world))
        {
            world.Terrain[Units.ToCell(flame.Position.X), Units.ToCell(flame.Position.Y)] = Cell.Dirt;
        }

        Run(world, 1);

        Assert.Empty(FlamesIn(world));
    }

    [Fact]
    public void A_bot_leaves_the_fire_and_stays_out()
    {
        var world = CreateWorld(distance: 300);
        ThrowAt(world);
        Run(world, 60);
        var worm = world.Worms[1];
        worm.Respawn(FlamesIn(world)[0].Position with { Y = worm.Position.Y });
        var bot = new Bot(world, 1, BotLevel.Hard, seed: 1);
        var ticksInFire = 0;
        for (var tick = 0; tick < 180; tick++)
        {
            world.Step(PlayerInput.None, bot.Think());
            ticksInFire += FlamesIn(world).Any(flame => flame.Burns(worm.Position)) ? 1 : 0;
        }

        Assert.True(worm.IsAlive);
        Assert.InRange(ticksInFire, 0, 75);
    }

    /// <summary>The respawn put out the fire, so this lights it once more without any flame nearby.</summary>
    private static void SetOnFireAgain(World world, Worm worm)
    {
        if (!worm.IsBurning)
        {
            worm.Burn = LastingHurt.Burn(world.Worms[0], Weapon.NapalmFlame, new Shot(Weapon.Napalm, 100));
        }
    }

    private static List<Projectile> FlamesIn(World world) =>
        [.. world.Projectiles.Where(projectile => projectile.Weapon == Weapon.NapalmFlame)];

    /// <summary>Throws it, and stops when it bursts.</summary>
    private static void ThrowAt(World world)
    {
        world.Step(PlayerInput.Fire, PlayerInput.None);
        for (var tick = 0; tick < 200 && FlamesIn(world).Count == 0; tick++)
        {
            Run(world, 1);
        }
    }

    private static World CreateWorld(int distance)
    {
        var world = new World(
            TestMaps.RockFloor(width: 900, height: 200, FloorY),
            playerCount: 2,
            startingWeapons: [Weapon.Napalm],
            crateWeapons: []);
        Run(world, 120);
        var worm = world.Worms[0];
        world.Worms[1].Respawn(worm.Position with { X = worm.Position.X + distance * Units.PerCell });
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
