namespace Liero.Core.Tests;

public class ReloadTests
{
    [Fact]
    public void Takes_the_whole_cooldown_even_after_one_shot()
    {
        var world = CreateWorld(Weapon.HeavyMachineGun);
        var worm = world.Worms[0];
        world.Step(PlayerInput.Fire);
        Assert.Equal(Weapon.HeavyMachineGun.MagazineSize - 1, worm.HeldWeapon!.Ammo);

        world.Step(PlayerInput.Reload);
        Assert.Contains(world.Events, e => e.Kind == GameEventKind.Reloading);

        // No shots until the cooldown is over, and then a full magazine.
        var ticks = 0;
        while (worm.HeldWeapon!.CooldownLeft > 0)
        {
            world.Step(PlayerInput.None);
            ticks++;
        }

        Assert.Equal(Weapon.HeavyMachineGun.Cooldown, ticks);
        Assert.Equal(Weapon.HeavyMachineGun.MagazineSize, worm.HeldWeapon.Ammo);
    }

    [Fact]
    public void Cannot_fire_while_reloading()
    {
        var world = CreateWorld(Weapon.HeavyMachineGun);
        world.Step(PlayerInput.Fire);
        world.Step(PlayerInput.Reload);

        for (var tick = 0; tick < Weapon.HeavyMachineGun.Cooldown - 1; tick++)
        {
            world.Step(PlayerInput.Fire);
            Assert.DoesNotContain(world.Events, e => e.Kind == GameEventKind.ShotFired);
        }

        world.Step(PlayerInput.Fire);
        Assert.Contains(world.Events, e => e.Kind == GameEventKind.ShotFired);
    }

    [Fact]
    public void Does_nothing_with_a_full_magazine_or_a_weapon_without_one()
    {
        foreach (var weapon in new[] { Weapon.HeavyMachineGun, Weapon.Shotgun })
        {
            var world = CreateWorld(weapon);
            world.Step(PlayerInput.Reload);

            Assert.Empty(world.Events);
            Assert.Equal(0, world.Worms[0].HeldWeapon!.CooldownLeft);
        }
    }

    [Fact]
    public void Does_not_start_over_when_pressed_again()
    {
        var world = CreateWorld(Weapon.HeavyMachineGun);
        world.Step(PlayerInput.Fire);
        world.Step(PlayerInput.Reload);
        world.Step(PlayerInput.None);
        var left = world.Worms[0].HeldWeapon!.CooldownLeft;

        world.Step(PlayerInput.Reload);

        Assert.Empty(world.Events);
        Assert.Equal(left - 1, world.Worms[0].HeldWeapon!.CooldownLeft);
    }

    private static World CreateWorld(Weapon weapon)
    {
        var world = new World(TestMaps.RockFloor(width: 300, height: 100, floorY: 80), playerCount: 1);
        world.Worms[0].PickUp(weapon);
        for (var tick = 0; tick < 60; tick++)
        {
            world.Step(PlayerInput.None);
        }

        return world;
    }
}
