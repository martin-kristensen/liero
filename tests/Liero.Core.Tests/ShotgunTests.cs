namespace Liero.Core.Tests;

public class ShotgunTests
{
    [Fact]
    public void One_shot_sends_out_a_cone_of_pellets_with_one_bang()
    {
        var world = CreateWorld(distance: 60);

        world.Step(PlayerInput.Fire, PlayerInput.None);

        Assert.Equal(Weapon.Shotgun.Pellets, world.Projectiles.Count);
        Assert.True(world.Projectiles.Select(pellet => pellet.Velocity.Y).Distinct().Count() > 4);
        Assert.Single(world.Events, e => e.Kind == GameEventKind.ShotFired);
    }

    [Fact]
    public void It_hurts_much_more_up_close()
    {
        var near = DamageAt(distance: 10);
        var far = DamageAt(distance: 90);

        Assert.InRange(near, 40, Worm.StartHealth - 1);
        Assert.True(far < near / 2, $"Near {near}, far {far}");
    }

    [Fact]
    public void The_heavy_one_kills_a_healthy_worm_with_one_shot_up_close_but_not_far_away()
    {
        Assert.Equal(Worm.StartHealth, DamageAt(distance: 15, Weapon.HeavyShotgun));
        Assert.InRange(DamageAt(distance: 100, Weapon.HeavyShotgun), 0, Worm.StartHealth - 1);
    }

    [Fact]
    public void The_heavy_one_may_miss_with_a_pellet_or_two_and_reloads_slower()
    {
        var heavy = Weapon.HeavyShotgun;

        Assert.True((heavy.Pellets - 2) * heavy.HitDamage >= Worm.StartHealth);
        Assert.True((heavy.Pellets - 3) * heavy.HitDamage < Worm.StartHealth);
        Assert.True(heavy.Cooldown > 2 * Weapon.Shotgun.FireDelay);
    }

    private static int DamageAt(int distance, Weapon? weapon = null)
    {
        var world = CreateWorld(distance, weapon);
        world.Step(PlayerInput.Fire, PlayerInput.None);
        for (var tick = 0; tick < 40; tick++)
        {
            world.Step(PlayerInput.None, PlayerInput.None);
        }

        return Worm.StartHealth - world.Worms[1].Health;
    }

    /// <summary>Two worms on a rock floor. They start a third of the map apart.</summary>
    private static World CreateWorld(int distance, Weapon? weapon = null)
    {
        var world = new World(TestMaps.RockFloor(width: distance * 3, height: 100, floorY: 80), playerCount: 2);
        world.Worms[0].PickUp(weapon ?? Weapon.Shotgun);
        for (var tick = 0; tick < 120; tick++)
        {
            world.Step(PlayerInput.None, PlayerInput.None);
        }

        return world;
    }
}
