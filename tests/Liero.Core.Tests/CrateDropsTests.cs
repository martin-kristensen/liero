namespace Liero.Core.Tests;

public class CrateDropsTests
{
    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(1, 3, 1)]
    [InlineData(4, 2, 0)]
    [InlineData(10, 5, 3)]
    public void Each_kind_has_its_own_most_crates(int weapons, int health, int powerUps)
    {
        var world = CreateWorld(new CrateDrops(weapons, Seconds: 5), new CrateDrops(health, Seconds: 5), new CrateDrops(powerUps, Seconds: 5));
        var most = new Dictionary<CrateKind, int>();
        for (var tick = 0; tick < 6000; tick++)
        {
            world.Step(PlayerInput.None);
            foreach (var kind in Enum.GetValues<CrateKind>())
            {
                most[kind] = Math.Max(most.GetValueOrDefault(kind), world.Crates.Count(crate => crate.Kind == kind));
            }
        }

        Assert.Equal(weapons, most[CrateKind.Weapon]);
        Assert.Equal(health, most[CrateKind.Health]);
        Assert.Equal(powerUps, most[CrateKind.PowerUp]);
    }

    [Theory]
    [InlineData(20, 10)]
    [InlineData(60, 30)]
    public void All_kinds_come_at_the_chosen_pace_and_the_first_one_sooner(int seconds, int firstSeconds)
    {
        var drops = new CrateDrops(Max: 5, seconds);
        var none = CrateDrops.None;
        foreach (var world in new[] { CreateWorld(drops, none), CreateWorld(none, drops), CreateWorld(none, none, drops) })
        {
            AssertNextCrateAfter(world, firstSeconds);
            AssertNextCrateAfter(world, seconds);
            AssertNextCrateAfter(world, seconds);
        }
    }

    [Fact]
    public void The_clock_stands_still_while_the_map_is_full()
    {
        var world = CreateWorld(CrateDrops.None, new CrateDrops(Max: 1, Seconds: 10));
        Step(world, 60 * World.TicksPerSecond);
        var crate = Assert.Single(world.Crates);
        var worm = world.Worms[0];

        // The time while the crate lay there does not count, so the next one takes the full time.
        worm.TakeDamage(10);
        while (world.Crates.Contains(crate))
        {
            world.Step(crate.Position.X > worm.Position.X ? PlayerInput.Right : PlayerInput.Left);
        }

        Step(world, 10 * World.TicksPerSecond - 2);
        Assert.Empty(world.Crates);
        world.Step(PlayerInput.None);
        Assert.Single(world.Crates);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    public void Worms_without_weapons_find_all_the_weapon_crates_from_the_start(int max)
    {
        var world = new World(OpenMap(), playerCount: 1, startingWeapons: [], weaponCrates: new CrateDrops(max, Seconds: 20));

        Assert.Equal(max, world.Crates.Count);
        Assert.All(world.Crates, crate => Assert.NotNull(crate.Weapon));
    }

    private static void AssertNextCrateAfter(World world, int seconds)
    {
        var before = world.Crates.Count;
        Step(world, seconds * World.TicksPerSecond - 1);
        Assert.Equal(before, world.Crates.Count);
        world.Step(PlayerInput.None);
        Assert.Equal(before + 1, world.Crates.Count);
    }

    private static void Step(World world, int ticks)
    {
        for (var tick = 0; tick < ticks; tick++)
        {
            world.Step(PlayerInput.None);
        }
    }

    private static World CreateWorld(CrateDrops weaponCrates, CrateDrops healthCrates, CrateDrops? powerUpCrates = null) =>
        new(
            OpenMap(),
            playerCount: 1,
            seed: 7,
            weaponCrates: weaponCrates,
            healthCrates: healthCrates,
            powerUpCrates: powerUpCrates ?? CrateDrops.None);

    /// <summary>Open air above a floor, where every crate finds a place. The worm stands still in the middle.</summary>
    private static Terrain OpenMap() => TestMaps.RockFloor(width: 1000, height: 100, floorY: 99);
}
