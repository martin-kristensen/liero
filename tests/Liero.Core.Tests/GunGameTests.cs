namespace Liero.Core.Tests;

public class GunGameTests
{
    private const int FloorY = 80;

    [Fact]
    public void A_kill_takes_the_weapon_away_and_the_next_one_comes_up()
    {
        var world = CreateWorld(Weapon.Magnum, Weapon.Uzi, Weapon.Shotgun);

        KillWithHeldWeapon(world);

        var worm = world.Worms[0];
        Assert.Equal(1, worm.WeaponsFinished);
        Assert.Equal(3, worm.WeaponsToFinish);
        Assert.Equal(Weapon.Uzi, worm.Weapon);
        Assert.Equal([Weapon.Uzi, Weapon.Shotgun], worm.Weapons.Select(carried => carried.Weapon));
        Assert.Equal(3, world.Worms[1].Weapons.Count);
        Assert.Null(world.Winner);
    }

    [Fact]
    public void The_first_with_a_kill_for_each_weapon_wins()
    {
        var world = CreateWorld(Weapon.Magnum, Weapon.Uzi);

        KillWithHeldWeapon(world);
        Assert.Null(world.Winner);
        KillWithHeldWeapon(world);

        Assert.Equal(world.Worms[0], world.Winner);
        Assert.Null(world.Worms[0].Weapon);
    }

    [Fact]
    public void Finished_weapons_do_not_come_back_after_dying()
    {
        var world = CreateWorld(Weapon.Magnum, Weapon.Uzi);
        KillWithHeldWeapon(world);

        world.Worms[0].TakeDamage(1000);
        world.Worms[0].Respawn(world.Worms[0].Position);

        Assert.Equal([Weapon.Uzi], world.Worms[0].Weapons.Select(carried => carried.Weapon));
        Assert.Equal(1, world.Worms[0].WeaponsFinished);
    }

    [Fact]
    public void Taking_away_an_earlier_weapon_keeps_the_one_it_holds()
    {
        var world = CreateWorld(Weapon.Magnum, Weapon.Uzi, Weapon.Shotgun);
        world.Step(PlayerInput.NextWeapon, PlayerInput.None);
        var worm = world.Worms[0];
        Assert.Equal(Weapon.Uzi, worm.Weapon);

        Assert.True(worm.Finish(Weapon.Magnum));
        Assert.False(worm.Finish(Weapon.Magnum));

        Assert.Equal(Weapon.Uzi, worm.Weapon);
    }

    [Fact]
    public void A_kill_with_the_shovel_is_only_a_kill()
    {
        var world = CreateWorld(Weapon.Magnum);
        PlaceEnemy(world, distance: 7);
        world.Worms[1].TakeDamage(Worm.StartHealth - 1);

        world.Step(PlayerInput.Dig, PlayerInput.None);

        Assert.False(world.Worms[1].IsAlive);
        Assert.Equal(1, world.Worms[0].Kills);
        Assert.Equal(0, world.Worms[0].WeaponsFinished);
        Assert.Null(world.Winner);
    }

    [Fact]
    public void A_small_grenade_from_a_cluster_finishes_the_launcher()
    {
        var world = CreateWorld(Weapon.ClusterLauncher, Weapon.Uzi);
        var worm = world.Worms[0];
        for (var tick = 0; tick < 20000 && worm.WeaponsFinished == 0; tick++)
        {
            // Out of reach of the first explosion, so only the small ones can do it.
            if (world.Worms[1].IsAlive && tick % 400 == 0)
            {
                PlaceEnemy(world, distance: 70);
                world.Worms[1].TakeDamage(world.Worms[1].Health - 1);
            }

            world.Step(PlayerInput.AimDown | PlayerInput.Fire, PlayerInput.None);
            if (!worm.IsAlive || worm.Aim < -200)
            {
                worm.Respawn(worm.Position);
            }
        }

        Assert.Equal([Weapon.Uzi], worm.Weapons.Select(carried => carried.Weapon));
    }

    [Fact]
    public void The_dirt_gun_is_not_needed()
    {
        Assert.Equal([Weapon.Uzi], CreateWorld(Weapon.DirtGun, Weapon.Uzi).Worms[0].Weapons.Select(w => w.Weapon));
        Assert.Equal(Weapon.AtStart, CreateWorld(Weapon.DirtGun).Worms[0].Weapons.Select(w => w.Weapon));
    }

    [Fact]
    public void There_are_no_weapons_in_crates()
    {
        var world = new World(seed: 1, playerCount: 2, mode: GameMode.GunGame);
        for (var tick = 0; tick < 60 * World.TicksPerSecond; tick++)
        {
            world.Step(PlayerInput.None, PlayerInput.None);
        }

        Assert.DoesNotContain(world.Crates, crate => crate.Kind == CrateKind.Weapon);
        Assert.Contains(world.Crates, crate => crate.Kind == CrateKind.Health);
    }

    [Fact]
    public void The_next_weapon_only_fires_when_the_button_is_pressed_again()
    {
        var world = CreateWorld(Weapon.Uzi, Weapon.Zapper);
        var worm = world.Worms[0];
        PlaceEnemy(world, distance: 20);
        world.Worms[1].TakeDamage(world.Worms[1].Health - 1);
        for (var tick = 0; tick < 60 && worm.WeaponsFinished == 0; tick++)
        {
            world.Step(PlayerInput.Fire, PlayerInput.None);
        }

        Assert.Equal(Weapon.Zapper, worm.Weapon);
        for (var tick = 0; tick < 120; tick++)
        {
            world.Step(PlayerInput.Fire, PlayerInput.None);
            Assert.DoesNotContain(world.Events, e => e.Kind is GameEventKind.ShotFired or GameEventKind.TriedToFire);
        }

        world.Step(PlayerInput.None, PlayerInput.None);
        world.Step(PlayerInput.Fire, PlayerInput.None);

        Assert.Contains(world.Events, e => e.Kind == GameEventKind.ShotFired && e.Weapon == Weapon.Zapper);
    }

    [Fact]
    public void Killing_itself_brings_back_the_weapon_it_finished_last()
    {
        var world = CreateWorld(Weapon.Magnum, Weapon.Uzi, Weapon.Bazooka);
        KillWithHeldWeapon(world);
        KillWithHeldWeapon(world);
        var worm = world.Worms[0];
        Assert.Equal(Weapon.Bazooka, worm.Weapon);

        KillItself(world);

        Assert.Contains(world.Events, e => e.Kind == GameEventKind.WeaponBroughtBack && e.Weapon == Weapon.Uzi && e.Worm == worm);
        Assert.Equal(1, worm.WeaponsFinished);
        RunUntilAlive(world);
        Assert.Equal([Weapon.Uzi, Weapon.Bazooka], worm.Weapons.Select(carried => carried.Weapon));
    }

    [Fact]
    public void Killing_itself_costs_nothing_without_finished_weapons()
    {
        var world = CreateWorld(Weapon.Bazooka, Weapon.Uzi);

        KillItself(world);

        Assert.DoesNotContain(world.Events, e => e.Kind == GameEventKind.WeaponBroughtBack);
        Assert.Equal(0, world.Worms[0].WeaponsFinished);
    }

    [Fact]
    public void Killing_both_with_the_same_shot_costs_nothing_and_counts()
    {
        var world = CreateWorld(Weapon.Magnum, Weapon.Bazooka, Weapon.Uzi);
        KillWithHeldWeapon(world);
        PlaceEnemy(world, distance: 8);
        world.Worms[1].TakeDamage(world.Worms[1].Health - 1);

        KillItself(world);

        Assert.False(world.Worms[1].IsAlive);
        Assert.Equal(2, world.Worms[0].WeaponsFinished);
        RunUntilAlive(world);
        Assert.Equal([Weapon.Uzi], world.Worms[0].Weapons.Select(carried => carried.Weapon));
    }

    [Fact]
    public void A_cluster_that_kills_the_other_worm_a_moment_later_gives_back_what_it_cost()
    {
        var world = CreateWorld(Weapon.Magnum, Weapon.ClusterLauncher, Weapon.Uzi);
        KillWithHeldWeapon(world);
        var worm = world.Worms[0];
        PlaceEnemy(world, distance: 30);

        KillItself(world);
        Assert.Equal(0, worm.WeaponsFinished);
        for (var tick = 0; tick < 110 && world.Worms[1].IsAlive; tick++)
        {
            if (world.Worms[1].Health > 1)
            {
                world.Worms[1].TakeDamage(world.Worms[1].Health - 1);
            }

            world.Step(PlayerInput.None, PlayerInput.None);
        }

        Assert.False(world.Worms[1].IsAlive);
        Assert.Equal(2, worm.WeaponsFinished);
        RunUntilAlive(world);
        Assert.False(worm.Carries(Weapon.Magnum));
        Assert.True(worm.Carries(Weapon.Uzi));
    }

    [Fact]
    public void Being_killed_by_the_other_worm_costs_nothing()
    {
        var world = CreateWorld(Weapon.Magnum, Weapon.Uzi);
        KillWithHeldWeapon(world);
        PlaceEnemy(world, distance: 20);
        world.Worms[0].TakeDamage(world.Worms[0].Health - 1);

        for (var tick = 0; tick < 60 && world.Worms[0].IsAlive; tick++)
        {
            world.Step(PlayerInput.None, PlayerInput.Fire | (world.Worms[1].FacesRight ? PlayerInput.Left : PlayerInput.None));
        }

        Assert.False(world.Worms[0].IsAlive);
        Assert.Equal(1, world.Worms[0].WeaponsFinished);
    }

    /// <summary>Fires at the ground in front of its own feet, with only a little health left.</summary>
    private static void KillItself(World world)
    {
        var worm = world.Worms[0];
        while (worm.Aim > -800)
        {
            world.Step(PlayerInput.AimDown, PlayerInput.None);
        }

        worm.TakeDamage(worm.Health - 1);
        for (var tick = 0; tick < 60 && worm.IsAlive; tick++)
        {
            world.Step(PlayerInput.Fire, PlayerInput.None);
        }

        Assert.False(worm.IsAlive);
    }

    private static void RunUntilAlive(World world)
    {
        for (var tick = 0; tick < 200 && !world.Worms[0].IsAlive; tick++)
        {
            world.Step(PlayerInput.None, PlayerInput.None);
        }

        Assert.True(world.Worms[0].IsAlive);
    }

    private static void KillWithHeldWeapon(World world)
    {
        PlaceEnemy(world, distance: 20);
        world.Worms[1].TakeDamage(world.Worms[1].Health - 1);
        for (var tick = 0; tick < 60 && world.Worms[1].IsAlive; tick++)
        {
            world.Step(PlayerInput.Fire, PlayerInput.None);
        }

        Assert.False(world.Worms[1].IsAlive);
        world.Step(PlayerInput.None, PlayerInput.None);
    }

    private static void PlaceEnemy(World world, int distance)
    {
        var position = world.Worms[0].Position;
        world.Worms[1].Respawn(position with { X = position.X + distance * Units.PerCell });
    }

    private static World CreateWorld(params Weapon[] weapons)
    {
        var world = new World(
            TestMaps.RockFloor(width: 600, height: 100, FloorY),
            playerCount: 2,
            startingWeapons: [.. weapons],
            healthCrates: new CrateDrops(Max: 0, Seconds: 20),
            powerUpCrates: new CrateDrops(Max: 0, Seconds: 20),
            mode: GameMode.GunGame);
        for (var tick = 0; tick < 120; tick++)
        {
            world.Step(PlayerInput.None, PlayerInput.None);
        }

        return world;
    }
}
