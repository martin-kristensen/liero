namespace Liero.Core.Tests;

public class MoreDamageTests
{
    private const int FloorY = 150;

    [Fact]
    public void Each_level_makes_a_beam_and_the_shovel_hurt_more()
    {
        Assert.Equal(PercentOf(Weapon.RailGun.HitDamage), Enumerable.Range(1, 3).Select(level => DamageOf(Weapon.RailGun, level, 20)));
        Assert.Equal(PercentOf(Weapon.Shovel.HitDamage), Enumerable.Range(1, 3).Select(level => DamageOf(null, level, 8)));
    }

    [Fact]
    public void Weak_hits_get_stronger_too_although_each_one_is_rounded()
    {
        var normal = DamageOf(Weapon.Flamethrower, level: 1, distance: 15, ticks: 400);
        var strong = DamageOf(Weapon.Flamethrower, level: 3, distance: 15, ticks: 400);

        Assert.InRange(strong * 100 / normal, 123, 133);
    }

    [Fact]
    public void Its_own_shots_hurt_it_more_too()
    {
        Assert.True(DamageToItself(level: 3) > DamageToItself(level: 1));
    }

    [Fact]
    public void A_shot_stays_as_strong_as_when_it_was_fired()
    {
        var world = CreateWorld(Weapon.Bazooka, level: 3, distance: 60);
        world.Step(PlayerInput.Fire, PlayerInput.None);
        var shot = Assert.Single(world.Projectiles);

        world.Worms[0].TakeDamage(1000);

        Assert.Equal(130, shot.Shot.DamagePercent);
    }

    [Fact]
    public void Shots_do_not_dig_more()
    {
        Assert.Equal(DirtRemoved(level: 1), DirtRemoved(level: 3));
    }

    [Fact]
    public void Falls_do_not_hurt_more()
    {
        Assert.Equal(FallDamage(level: 1), FallDamage(level: 3));
    }

    private static int[] PercentOf(int damage) => [damage, damage * 115 / 100, damage * 130 / 100];

    /// <summary>What one press of the fire button does to the other worm.</summary>
    private static int DamageOf(Weapon? weapon, int level, int distance, int ticks = 60)
    {
        var world = CreateWorld(weapon, level, distance);
        world.Worms[1].Take(PowerUp.MoreHealth);
        world.Worms[1].Take(PowerUp.MoreHealth);
        world.Step(weapon == null ? PlayerInput.None : PlayerInput.Fire, PlayerInput.None);
        if (weapon == null)
        {
            // Without weapons it has only the shovel.
            world.Step(PlayerInput.Fire, PlayerInput.None);
        }

        Run(world, ticks);
        return world.Worms[1].MaxHealth - world.Worms[1].Health;
    }

    private static int DamageToItself(int level)
    {
        var world = CreateWorld(Weapon.Bazooka, level, distance: 200);
        for (var tick = 0; tick < 200 && world.Worms[0].Aim > -700; tick++)
        {
            world.Step(PlayerInput.AimDown, PlayerInput.None);
        }

        world.Step(PlayerInput.Fire, PlayerInput.None);
        Run(world, 60);
        return Worm.StartHealth - world.Worms[0].Health;
    }

    private static int DirtRemoved(int level)
    {
        var world = CreateWorld(Weapon.Bazooka, level, distance: 250, Cell.Dirt);
        for (var tick = 0; tick < 200 && world.Worms[0].Aim > -300; tick++)
        {
            world.Step(PlayerInput.AimDown, PlayerInput.None);
        }

        world.Step(PlayerInput.Fire, PlayerInput.None);
        Run(world, 60);
        Assert.True(world.Worms[0].Stats.DirtRemoved > 0);
        return world.Worms[0].Stats.DirtRemoved;
    }

    private static int FallDamage(int level)
    {
        var world = CreateWorld(Weapon.Bazooka, level, distance: 200);
        var worm = world.Worms[0];
        worm.Respawn(worm.Position with { Y = worm.Position.Y - 120 * Units.PerCell });
        while (worm.LevelOf(PowerUp.MoreDamage) < level)
        {
            worm.Take(PowerUp.MoreDamage);
        }

        Run(world, 120);
        Assert.True(worm.Health < Worm.StartHealth);
        return Worm.StartHealth - worm.Health;
    }

    private static void Run(World world, int ticks)
    {
        for (var tick = 0; tick < ticks; tick++)
        {
            world.Step(PlayerInput.None, PlayerInput.None);
        }
    }

    /// <summary>The first worm has the level and faces the second, which stands some cells to the right.</summary>
    private static World CreateWorld(Weapon? weapon, int level, int distance, Cell ground = Cell.Rock)
    {
        var world = new World(
            TestMaps.RockFloor(width: 600, height: 180, FloorY, ground),
            playerCount: 2,
            startingWeapons: weapon == null ? [] : [weapon],
            weaponCrates: CrateDrops.None,
            crateWeapons: [],
            healthCrates: CrateDrops.None,
            powerUpCrates: CrateDrops.None,
            fallsHurt: true);
        Run(world, 200);
        var first = world.Worms[0].Position;
        world.Worms[1].Respawn(first with { X = first.X + distance * Units.PerCell });
        for (var i = 1; i < level; i++)
        {
            world.Worms[0].Take(PowerUp.MoreDamage);
        }

        return world;
    }
}
