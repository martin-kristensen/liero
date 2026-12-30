namespace Liero.Core.Tests;

public class PowerUpTests
{
    [Fact]
    public void Everyone_starts_at_level_one_and_can_reach_level_three()
    {
        var worm = CreateWorld().Worms[0];

        foreach (var powerUp in PowerUp.All)
        {
            Assert.Equal(1, worm.LevelOf(powerUp));
            worm.Take(powerUp);
            Assert.Equal(2, worm.LevelOf(powerUp));
            worm.Take(powerUp);
            worm.Take(powerUp);
            Assert.Equal(3, worm.LevelOf(powerUp));
            Assert.False(worm.CanUse(powerUp));
        }
    }

    [Fact]
    public void Each_death_costs_one_level_of_everything()
    {
        var world = CreateWorld();
        var worm = world.Worms[0];
        worm.Take(PowerUp.MoreHealth);
        worm.Take(PowerUp.MoreHealth);
        worm.Take(PowerUp.HigherJumps);

        Die(world);
        Assert.Equal(2, worm.LevelOf(PowerUp.MoreHealth));
        Assert.Equal(125, worm.Health);
        Assert.Equal(1, worm.LevelOf(PowerUp.HigherJumps));

        Die(world);
        Assert.Equal(1, worm.LevelOf(PowerUp.MoreHealth));
        Assert.Equal(100, worm.Health);

        Die(world);
        Assert.All(PowerUp.All, powerUp => Assert.Equal(1, worm.LevelOf(powerUp)));
    }

    [Fact]
    public void More_health_also_heals_even_at_the_highest_level()
    {
        var worm = CreateWorld().Worms[0];
        worm.TakeDamage(60);
        worm.Take(PowerUp.MoreHealth);
        Assert.Equal(125, worm.Health);
        worm.Take(PowerUp.MoreHealth);
        Assert.Equal(150, worm.Health);

        worm.TakeDamage(100);
        Assert.True(worm.CanUse(PowerUp.MoreHealth));
        worm.Take(PowerUp.MoreHealth);
        Assert.Equal(150, worm.Health);
    }

    [Fact]
    public void Cooldowns_get_shorter_whether_the_weapon_is_empty_or_reloaded()
    {
        var world = CreateWorld();
        var worm = world.Worms[0];
        worm.PickUp(Weapon.Bazooka);
        worm.Take(PowerUp.FasterReload);
        world.Step(PlayerInput.Fire);
        Assert.Equal(51, worm.HeldWeapon!.CooldownLeft);

        worm.PickUp(Weapon.HeavyMachineGun);
        world.Step(PlayerInput.None);
        worm.Take(PowerUp.FasterReload);
        Run(world, PlayerInput.Fire, 10);
        world.Step(PlayerInput.Reload);
        Assert.Equal(126, worm.HeldWeapon!.CooldownLeft);
        Assert.Equal(126, worm.HeldWeapon.CooldownLength);
    }

    [Fact]
    public void Each_level_jumps_higher()
    {
        var heights = MeasureLevels(PowerUp.HigherJumps, world =>
        {
            var worm = world.Worms[0];
            var start = worm.Position.Y;
            var highest = start;
            world.Step(PlayerInput.Jump);
            for (var tick = 0; tick < 100; tick++)
            {
                world.Step(PlayerInput.None);
                highest = Math.Min(highest, worm.Position.Y);
            }

            return start - highest;
        });

        AssertRises(heights, atLeastPercent: 25);
    }

    [Fact]
    public void Each_level_runs_faster()
    {
        var speeds = MeasureLevels(PowerUp.FasterRunning, world =>
        {
            Run(world, PlayerInput.Right, 60);
            return world.Worms[0].Velocity.X;
        });

        Assert.Equal([1000, 1250, 1500], speeds);
    }

    [Fact]
    public void Each_level_throws_the_rope_further_up()
    {
        var reaches = MeasureLevels(PowerUp.LongerRope, world =>
        {
            var worm = world.Worms[0];
            Run(world, PlayerInput.AimUp, 100);
            worm.ThrowRope();
            var longest = 0;
            while (worm.Rope is { IsAttached: false } rope)
            {
                longest = Math.Max(longest, rope.Position.DistanceTo(worm.Center));
                world.Step(PlayerInput.None);
            }

            return longest;
        });

        AssertRises(reaches, atLeastPercent: 20);
    }

    [Fact]
    public void A_crate_gives_something_the_worm_can_use()
    {
        var world = CreateWorld(new CrateDrops(Max: 1, Seconds: 1));
        var worm = world.Worms[0];
        var taken = new List<PowerUp>();

        for (var tick = 0; tick < 60000 && PowerUp.All.Any(worm.CanUse); tick++)
        {
            var crate = world.Crates.FirstOrDefault();
            world.Step(
                crate == null ? PlayerInput.None
                : crate.Position.X > worm.Position.X ? PlayerInput.Right
                : PlayerInput.Left);
            Assert.True(world.Crates.Count <= 1);
            foreach (var pickup in world.Events.Where(e => e.Kind == GameEventKind.PowerUpPickedUp))
            {
                taken.Add(pickup.PowerUp!);
                Assert.Equal(worm, pickup.Worm);
                Assert.Equal(worm.LevelOf(pickup.PowerUp!), pickup.Amount);
            }
        }

        // Two of each, and never one that would have been wasted.
        Assert.Equal(2 * PowerUp.All.Length, taken.Count);
        Assert.All(PowerUp.All, powerUp => Assert.Equal(3, worm.LevelOf(powerUp)));

        // With everything at the highest level, the worm leaves the next one alone.
        Run(world, PlayerInput.None, 200);
        var last = Assert.Single(world.Crates);
        for (var tick = 0; tick < 1500 && !last.Touches(worm); tick++)
        {
            world.Step(last.Position.X > worm.Position.X ? PlayerInput.Right : PlayerInput.Left);
        }

        Assert.True(last.Touches(worm));
        Assert.Contains(last, world.Crates);
    }

    [Fact]
    public void Levels_are_part_of_the_checksum()
    {
        var first = CreateWorld();
        var second = CreateWorld();
        Assert.Equal(first.GetChecksum(), second.GetChecksum());

        first.Worms[0].Take(PowerUp.LongerRope);

        Assert.NotEqual(first.GetChecksum(), second.GetChecksum());
    }

    /// <summary>Measures the same thing at level 1, 2 and 3.</summary>
    private static List<int> MeasureLevels(PowerUp powerUp, Func<World, int> measure)
    {
        var results = new List<int>();
        for (var level = 1; level <= PowerUp.MaxLevel; level++)
        {
            var world = CreateWorld();
            for (var i = 1; i < level; i++)
            {
                world.Worms[0].Take(powerUp);
            }

            results.Add(measure(world));
        }

        return results;
    }

    private static void AssertRises(List<int> results, int atLeastPercent)
    {
        for (var i = 1; i < results.Count; i++)
        {
            Assert.True(results[i] * 100L >= results[i - 1] * (100L + atLeastPercent), string.Join(", ", results));
        }
    }

    private static void Die(World world)
    {
        var worm = world.Worms[0];
        worm.TakeDamage(1000);
        while (!worm.IsAlive)
        {
            world.Step(PlayerInput.None);
        }
    }

    private static World CreateWorld(CrateDrops? powerUps = null)
    {
        var world = new World(
            TestMaps.RockFloor(width: 600, height: 420, floorY: 400),
            playerCount: 1,
            crateWeapons: [],
            healthCrates: CrateDrops.None,
            powerUpCrates: powerUps ?? CrateDrops.None);
        Run(world, PlayerInput.None, 200);
        return world;
    }

    private static void Run(World world, PlayerInput input, int ticks)
    {
        for (var tick = 0; tick < ticks; tick++)
        {
            world.Step(input);
        }
    }
}
