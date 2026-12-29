namespace Liero.Core.Tests;

public class HealthCrateTests
{
    private const int FloorY = 80;

    [Theory]
    [InlineData(50, 70, 80, 50)]
    [InlineData(25, 70, 55, 25)]
    [InlineData(100, 70, 100, 70)]
    [InlineData(50, 20, 100, 20)]
    public void A_health_crate_heals_but_never_above_the_maximum(int perCrate, int damage, int healthAfter, int healed)
    {
        var world = WorldWithHealthCrate(perCrate);
        var worm = world.Worms[0];
        worm.TakeDamage(damage);

        WalkToCrate(world);

        Assert.Empty(world.Crates);
        Assert.Equal(healthAfter, worm.Health);
        var pickup = Assert.Single(world.Events, e => e.Kind == GameEventKind.HealthPickedUp);
        Assert.Equal(healed, pickup.Amount);
        Assert.Equal(worm, pickup.Worm);
    }

    [Fact]
    public void A_healthy_worm_leaves_the_crate_until_it_gets_hurt()
    {
        var world = WorldWithHealthCrate();
        var worm = world.Worms[0];
        var crate = Assert.Single(world.Crates);

        WalkToCrate(world);
        Assert.True(crate.Touches(worm));
        Assert.Contains(crate, world.Crates);

        worm.TakeDamage(10);
        world.Step(PlayerInput.None);
        Assert.Empty(world.Crates);
        Assert.Equal(Worm.StartHealth, worm.Health);
    }

    /// <summary>Walks until the worm touches the crate, whether it takes it or not.</summary>
    private static void WalkToCrate(World world)
    {
        var worm = world.Worms[0];
        var crate = Assert.Single(world.Crates);
        Step(world, 200);
        for (var tick = 0; tick < 600 && !crate.Touches(worm); tick++)
        {
            world.Step(crate.Position.X > worm.Position.X ? PlayerInput.Right : PlayerInput.Left);
        }
    }

    private static World WorldWithHealthCrate(int healthPerCrate = World.DefaultHealthPerCrate)
    {
        var world = new World(
            FlatMap(),
            playerCount: 1,
            crateWeapons: [],
            healthPerCrate: healthPerCrate,
            healthCrates: new CrateDrops(Max: 1, Seconds: 30));
        Step(world, 15 * World.TicksPerSecond);
        return world;
    }

    private static void Step(World world, int ticks)
    {
        for (var tick = 0; tick < ticks; tick++)
        {
            world.Step(PlayerInput.None);
        }
    }

    private static Terrain FlatMap()
    {
        var terrain = new Terrain(200, 100);
        for (var y = FloorY; y < terrain.Height; y++)
        {
            for (var x = 0; x < terrain.Width; x++)
            {
                terrain[x, y] = Cell.Rock;
            }
        }

        return terrain;
    }
}
