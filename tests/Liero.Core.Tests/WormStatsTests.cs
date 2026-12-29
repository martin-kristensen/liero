namespace Liero.Core.Tests;

public class WormStatsTests
{
    [Theory]
    [InlineData(nameof(Weapon.MachineGun))]
    [InlineData(nameof(Weapon.Shotgun))]
    [InlineData(nameof(Weapon.RailGun))]
    public void Killing_a_worm_counts_its_health_as_damage_and_each_shot_once(string weaponName)
    {
        var weapon = (Weapon)typeof(Weapon).GetField(weaponName)!.GetValue(null)!;
        var world = CreateWorld(weapon);
        var (first, second) = (world.Worms[0], world.Worms[1]);

        FireUntil(world, () => !second.IsAlive);

        Assert.Equal(Worm.StartHealth, first.Stats.DamageDealt);
        Assert.Equal(Worm.StartHealth, first.Stats.DamageWith(weapon));
        Assert.Equal(1, first.Stats.BestStreak);
        Assert.Equal(1, second.Stats.Deaths);
        Assert.InRange(first.Stats.Hits, 1, first.Stats.Shots);
        Assert.Same(weapon, first.Stats.MostUsedWeapon);
        Assert.Same(weapon, first.Stats.BestWeapon);
        Assert.Equal(0, second.Stats.DamageDealt);
        Assert.Null(second.Stats.MostUsedWeapon);
        Assert.Null(second.Stats.BestWeapon);
    }

    [Fact]
    public void A_shot_that_misses_is_not_a_hit()
    {
        var world = CreateWorld(Weapon.MachineGun);
        Step(world, PlayerInput.AimUp, ticks: 90);

        Step(world, PlayerInput.Fire, ticks: 60);

        Assert.True(world.Worms[0].Stats.Shots > 1);
        Assert.Equal(0, world.Worms[0].Stats.Hits);
    }

    [Fact]
    public void Hurting_yourself_is_a_death_but_no_damage_or_hit()
    {
        var world = CreateWorld(Weapon.Bazooka, width: 2000);
        var worm = world.Worms[0];
        Step(world, PlayerInput.AimDown, ticks: 90);

        FireUntil(world, () => !worm.IsAlive);

        Assert.Equal(1, worm.Stats.Deaths);
        Assert.Equal(0, worm.Stats.DamageDealt);
        Assert.Equal(0, worm.Stats.Hits);
        Assert.Equal(0, worm.Stats.BestStreak);
    }

    [Fact]
    public void A_death_ends_the_streak_but_the_best_one_is_kept()
    {
        var stats = new WormStats();
        stats.AddKill();
        stats.AddKill();
        stats.AddDeath();
        stats.AddKill();

        Assert.Equal(2, stats.BestStreak);
        Assert.Equal(1, stats.Deaths);
    }

    [Fact]
    public void The_most_used_weapon_goes_by_time_and_not_by_shots()
    {
        var stats = new WormStats();
        for (var shot = 0; shot < 10; shot++)
        {
            stats.AddShot(Weapon.Bazooka);
            stats.AddShot(Weapon.MachineGun);
            stats.AddShot(Weapon.MachineGun);
        }

        Assert.Same(Weapon.Bazooka, stats.MostUsedWeapon);
    }

    [Fact]
    public void All_grenades_of_a_cluster_count_as_one_hit_with_the_launcher()
    {
        var world = CreateWorld(Weapon.ClusterLauncher);
        var worm = world.Worms[0];
        FireUntil(world, () => worm.Stats.DamageDealt > 0);
        Step(world, PlayerInput.None, ticks: 200);

        Assert.InRange(worm.Stats.Hits, 1, worm.Stats.Shots);
        Assert.Same(Weapon.ClusterLauncher, worm.Stats.BestWeapon);
    }

    [Fact]
    public void Dirt_removed_by_digging_and_shooting_is_counted_but_dirt_shots_are_not_misses()
    {
        var world = new World(
            new Terrain(400, 200, Cell.Dirt), playerCount: 2, startingWeapons: [Weapon.MachineGun, Weapon.DirtGun], crateWeapons: []);
        var stats = world.Worms[0].Stats;

        Step(world, PlayerInput.Dig, ticks: 120);
        var dug = stats.DirtRemoved;
        Assert.True(dug > 0);

        Step(world, PlayerInput.Fire, ticks: 120);
        Assert.True(stats.DirtRemoved > dug);

        var shots = stats.Shots;
        Step(world, PlayerInput.NextWeapon, ticks: 1);
        Step(world, PlayerInput.Fire, ticks: 60);
        Assert.Equal(shots, stats.Shots);
    }

    private static World CreateWorld(Weapon weapon, int width = 200) =>
        new(
            TestMaps.RockFloor(width, height: 120, floorY: 80),
            playerCount: 2,
            startingWeapons: [weapon],
            crateWeapons: [],
            healthCrates: CrateDrops.None,
            powerUpCrates: CrateDrops.None);

    /// <summary>Presses the button again and again, for weapons that do not fire by holding it.</summary>
    private static void FireUntil(World world, Func<bool> isDone)
    {
        for (var tick = 0; tick < 3000 && !isDone(); tick++)
        {
            world.Step(tick % 2 == 0 ? PlayerInput.Fire : PlayerInput.None, PlayerInput.None);
        }

        Assert.True(isDone());
    }

    private static void Step(World world, PlayerInput input, int ticks)
    {
        for (var tick = 0; tick < ticks; tick++)
        {
            world.Step(input, PlayerInput.None);
        }
    }
}
