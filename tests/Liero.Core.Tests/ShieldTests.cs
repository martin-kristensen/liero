namespace Liero.Core.Tests;

public class ShieldTests
{
    [Fact]
    public void It_is_bigger_at_each_level_and_full_from_the_start()
    {
        var worm = CreateWorld(level: 1).Worms[0];
        Assert.Equal(0, worm.Shield);

        worm.Take(PowerUp.Shield);
        Assert.Equal(15, worm.Shield);
        worm.Take(PowerUp.Shield);
        Assert.Equal(30, worm.Shield);
    }

    [Fact]
    public void It_takes_damage_before_the_health_does()
    {
        var worm = CreateWorld(level: 3).Worms[0];

        Assert.Equal(20, worm.TakeDamage(20));
        Assert.Equal((10, Worm.StartHealth), (worm.Shield, worm.Health));

        Assert.Equal(10, worm.TakeDamage(30));
        Assert.Equal((0, Worm.StartHealth - 20), (worm.Shield, worm.Health));
    }

    [Fact]
    public void It_comes_back_five_points_per_second_when_the_worm_is_left_alone()
    {
        var world = CreateWorld(level: 3);
        var worm = world.Worms[0];
        worm.TakeDamage(30);

        Assert.Equal(0, Run(world, Worm.ShieldDelay - 1));
        Assert.Equal(0, worm.Shield);
        Assert.Equal(1, Run(world, World.TicksPerSecond + 1));
        Assert.Equal(5, worm.Shield);
        Run(world, 10 * World.TicksPerSecond);
        Assert.Equal(30, worm.Shield);
        Assert.Equal(Worm.StartHealth, worm.Health);
    }

    [Fact]
    public void Being_hurt_starts_the_wait_over()
    {
        var world = CreateWorld(level: 2);
        var worm = world.Worms[0];
        worm.TakeDamage(15);
        Run(world, Worm.ShieldDelay - 10);

        worm.TakeDamage(1);
        Run(world, Worm.ShieldDelay - 10);

        Assert.Equal(0, worm.Shield);
    }

    [Fact]
    public void There_is_only_blood_when_the_damage_gets_through()
    {
        var world = CreateWorld(level: 2, Weapon.MachineGun);
        world.Worms[1].Take(PowerUp.Shield);
        var kinds = new List<GameEventKind>();
        var damage = 0;
        for (var tick = 0; tick < 200 && !kinds.Contains(GameEventKind.WormHurt); tick++)
        {
            world.Step(PlayerInput.Fire, PlayerInput.None);
            foreach (var hit in world.Events.Where(e => e.Kind
                is GameEventKind.ShieldHit or GameEventKind.ShieldBroken or GameEventKind.WormHurt))
            {
                Assert.Equal(world.Worms[1], hit.Worm);
                kinds.Add(hit.Kind);
                damage += hit.Amount;
            }
        }

        Assert.Equal(GameEventKind.ShieldHit, kinds[0]);
        Assert.Single(kinds, GameEventKind.ShieldBroken);
        Assert.Equal(GameEventKind.WormHurt, kinds[^1]);
        Assert.Equal(15 + Worm.StartHealth - world.Worms[1].Health, damage);
    }

    [Fact]
    public void It_is_lost_when_the_worm_dies()
    {
        var world = CreateWorld(level: 3);
        var worm = world.Worms[0];
        worm.TakeDamage(1000);
        Run(world, 200);

        Assert.True(worm.IsAlive);
        Assert.Equal((0, 0), (worm.Shield, worm.MaxShield));
    }

    [Fact]
    public void It_is_part_of_the_checksum()
    {
        var full = CreateWorld(level: 2);
        var hit = CreateWorld(level: 2);
        Assert.Equal(full.GetChecksum(), hit.GetChecksum());

        hit.Worms[0].TakeDamage(1);

        Assert.NotEqual(full.GetChecksum(), hit.GetChecksum());
    }

    /// <summary>Returns how many times a shield started to come back.</summary>
    private static int Run(World world, int ticks)
    {
        var starts = 0;
        for (var tick = 0; tick < ticks; tick++)
        {
            world.Step(PlayerInput.None, PlayerInput.None);
            starts += world.Events.Count(e => e.Kind == GameEventKind.ShieldRefilling);
        }

        return starts;
    }

    /// <summary>Two worms close to each other. The first has a shield of this level, and faces the other.</summary>
    private static World CreateWorld(int level, Weapon? weapon = null)
    {
        var world = new World(
            TestMaps.RockFloor(width: 600, height: 100, floorY: 80),
            playerCount: 2,
            startingWeapons: weapon == null ? [] : [weapon],
            weaponCrates: CrateDrops.None,
            healthCrates: CrateDrops.None,
            powerUpCrates: CrateDrops.None);
        Run(world, 200);
        var first = world.Worms[0].Position;
        world.Worms[1].Respawn(first with { X = first.X + 30 * Units.PerCell });
        for (var i = 1; i < level; i++)
        {
            world.Worms[0].Take(PowerUp.Shield);
        }

        return world;
    }
}
