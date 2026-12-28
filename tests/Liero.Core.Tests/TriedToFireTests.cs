namespace Liero.Core.Tests;

public class TriedToFireTests
{
    [Fact]
    public void Each_press_while_cooling_down_counts_at_once()
    {
        var world = CreateWorld(Weapon.Bazooka);
        Assert.Equal(0, CountAttempts(world, PlayerInput.Fire, 1));

        // Still holding the button right after the shot does not count yet.
        Assert.Equal(0, CountAttempts(world, PlayerInput.Fire, 10));

        CountAttempts(world, PlayerInput.None, 1);
        Assert.Equal(1, CountAttempts(world, PlayerInput.Fire, 10));
        CountAttempts(world, PlayerInput.None, 1);
        Assert.Equal(1, CountAttempts(world, PlayerInput.Fire, 10));
    }

    [Fact]
    public void A_full_auto_weapon_counts_as_soon_as_it_is_empty_and_then_again_and_again()
    {
        var world = CreateWorld(Weapon.HeavyMachineGun);
        while (world.Worms[0].HeldWeapon!.Ammo > 0)
        {
            Assert.Equal(0, CountAttempts(world, PlayerInput.Fire, 1));
        }

        // The first one comes when the next shot would have.
        Assert.Equal(1, CountAttempts(world, PlayerInput.Fire, Weapon.HeavyMachineGun.FireDelay));

        // Then five times a second, until the weapon is ready and fires again.
        Assert.Equal(0, CountAttempts(world, PlayerInput.Fire, 11));
        Assert.Equal(1, CountAttempts(world, PlayerInput.Fire, 1));
        Assert.Equal(13, CountAttempts(world, PlayerInput.Fire, Weapon.HeavyMachineGun.Cooldown - 15));

        Assert.Equal(0, CountAttempts(world, PlayerInput.Fire, 1));
        Assert.Contains(world.Events, e => e.Kind == GameEventKind.ShotFired);
    }

    [Fact]
    public void A_single_shot_weapon_waits_before_it_counts()
    {
        var world = CreateWorld(Weapon.Bazooka);
        world.Step(PlayerInput.Fire);

        Assert.Equal(0, CountAttempts(world, PlayerInput.Fire, 11));
        Assert.Equal(1, CountAttempts(world, PlayerInput.Fire, 1));
    }

    [Fact]
    public void A_ready_weapon_fires_instead()
    {
        var world = CreateWorld(Weapon.Bazooka);
        world.Step(PlayerInput.Fire);
        CountAttempts(world, PlayerInput.None, Weapon.Bazooka.Cooldown);

        Assert.Equal(0, CountAttempts(world, PlayerInput.Fire, 1));
        Assert.Contains(world.Events, e => e.Kind == GameEventKind.ShotFired);
    }

    [Fact]
    public void The_short_wait_between_two_shots_does_not_count()
    {
        var world = CreateWorld(Weapon.Shotgun);
        var attempts = 0;
        for (var tick = 0; tick < 100; tick++)
        {
            attempts += CountAttempts(world, tick % 2 == 0 ? PlayerInput.Fire : PlayerInput.None, 1);
        }

        Assert.Equal(0, attempts);
    }

    [Fact]
    public void Digging_does_not_count()
    {
        var world = CreateWorld(Weapon.Bazooka);
        world.Step(PlayerInput.Fire);
        world.Step(PlayerInput.None);

        Assert.Equal(0, CountAttempts(world, PlayerInput.Fire | PlayerInput.Dig, 5));
    }

    private static World CreateWorld(Weapon weapon)
    {
        var world = new World(TestMaps.RockFloor(width: 300, height: 100, floorY: 80), playerCount: 1);
        world.Worms[0].PickUp(weapon);
        return world;
    }

    private static int CountAttempts(World world, PlayerInput input, int ticks)
    {
        var attempts = 0;
        for (var tick = 0; tick < ticks; tick++)
        {
            world.Step(input);
            attempts += world.Events.Count(e => e.Kind == GameEventKind.TriedToFire);
        }

        return attempts;
    }
}
