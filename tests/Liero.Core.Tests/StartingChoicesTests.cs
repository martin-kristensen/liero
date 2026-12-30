using System.Collections.Immutable;

namespace Liero.Core.Tests;

public class StartingChoicesTests
{
    [Fact]
    public void Worms_can_start_with_all_power_ups_until_they_die()
    {
        var world = CreateWorld(startWithAllPowerUps: true);
        var worm = world.Worms[0];
        Assert.All(PowerUp.All, powerUp => Assert.Equal(PowerUp.MaxLevel, worm.LevelOf(powerUp)));
        Assert.Equal(150, worm.Health);
        Assert.Equal(30, worm.Shield);

        worm.TakeDamage(1000);
        while (!worm.IsAlive)
        {
            world.Step(PlayerInput.None, PlayerInput.None);
        }

        Assert.All(PowerUp.All, powerUp => Assert.Equal(1, worm.LevelOf(powerUp)));
        Assert.Equal(Worm.StartHealth, worm.Health);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Each_player_chooses_whether_to_switch_to_a_weapon_from_a_crate(bool firstSwitches)
    {
        var world = CreateWorld(switchesToPickups: [firstSwitches, !firstSwitches]);

        foreach (var worm in world.Worms)
        {
            worm.PickUp(Weapon.Bazooka);
        }

        Assert.Equal(firstSwitches ? Weapon.Bazooka : Weapon.MachineGun, world.Worms[0].Weapon);
        Assert.Equal(firstSwitches ? Weapon.MachineGun : Weapon.Bazooka, world.Worms[1].Weapon);
    }

    [Fact]
    public void Without_switching_the_weapon_is_still_there_to_switch_to()
    {
        var world = CreateWorld(switchesToPickups: [false, false]);
        world.Worms[0].PickUp(Weapon.Bazooka);

        world.Step(PlayerInput.NextWeapon, PlayerInput.None);

        Assert.Equal(Weapon.Bazooka, world.Worms[0].Weapon);
    }

    [Fact]
    public void Without_switching_a_weapon_the_worm_already_has_is_still_loaded()
    {
        var world = CreateWorld(switchesToPickups: [false, false]);
        var worm = world.Worms[0];
        worm.PickUp(Weapon.Bazooka);
        world.Step(PlayerInput.NextWeapon, PlayerInput.None);
        world.Step(PlayerInput.Fire, PlayerInput.None);
        Assert.True(worm.HeldWeapon!.CooldownLeft > 0);
        world.Step(PlayerInput.NextWeapon, PlayerInput.None);
        Assert.Equal(Weapon.MachineGun, worm.Weapon);

        worm.PickUp(Weapon.Bazooka);
        Assert.Equal(Weapon.MachineGun, worm.Weapon);
        world.Step(PlayerInput.None, PlayerInput.None);
        world.Step(PlayerInput.NextWeapon, PlayerInput.None);

        Assert.Equal(Weapon.Bazooka, worm.Weapon);
        Assert.Equal(0, worm.HeldWeapon.CooldownLeft);
    }

    [Fact]
    public void A_worm_without_weapons_always_takes_the_first_one_in_its_hands()
    {
        var world = CreateWorld(switchesToPickups: [false, false], startingWeapons: []);

        world.Worms[0].PickUp(Weapon.Bazooka);
        world.Worms[0].PickUp(Weapon.Shotgun);

        Assert.Equal(Weapon.Bazooka, world.Worms[0].Weapon);
    }

    private static World CreateWorld(
        bool startWithAllPowerUps = false,
        ImmutableArray<bool>? switchesToPickups = null,
        ImmutableArray<Weapon>? startingWeapons = null) =>
        new(
            TestMaps.RockFloor(width: 600, height: 300, floorY: 200),
            playerCount: 2,
            startingWeapons: startingWeapons,
            crateWeapons: [],
            healthCrates: CrateDrops.None,
            powerUpCrates: CrateDrops.None,
            startWithAllPowerUps: startWithAllPowerUps,
            switchesToPickups: switchesToPickups);
}
