namespace Liero.Core.Tests;

public class WeaponSwapTests
{
    [Fact]
    public void Switching_while_holding_fire_does_not_fire_the_new_weapon()
    {
        var world = CreateWorld(Weapon.Uzi, Weapon.Zapper);
        world.Step(PlayerInput.Fire);
        world.Step(PlayerInput.Fire | PlayerInput.NextWeapon);

        AssertFiresOnlyAfterANewPress(world, Weapon.Zapper);
    }

    [Fact]
    public void A_weapon_from_a_crate_does_not_go_off_while_holding_fire()
    {
        var world = CreateWorld(Weapon.Uzi);
        world.Step(PlayerInput.Fire);
        world.Worms[0].PickUp(Weapon.Bazooka);

        AssertFiresOnlyAfterANewPress(world, Weapon.Bazooka);
    }

    [Fact]
    public void Digging_with_the_fire_button_does_not_set_off_the_first_weapon_it_finds()
    {
        var world = CreateWorld();
        world.Step(PlayerInput.Fire);
        world.Worms[0].PickUp(Weapon.Bazooka);

        AssertFiresOnlyAfterANewPress(world, Weapon.Bazooka);
    }

    [Fact]
    public void Pressing_fire_right_after_switching_fires_at_once()
    {
        var world = CreateWorld(Weapon.Uzi, Weapon.Zapper);
        world.Step(PlayerInput.NextWeapon);
        world.Step(PlayerInput.Fire);

        Assert.Contains(world.Events, e => e.Kind == GameEventKind.ShotFired && e.Weapon == Weapon.Zapper);
    }

    [Fact]
    public void A_crate_with_another_weapon_does_not_stop_the_one_in_its_hands()
    {
        var world = new World(
            TestMaps.RockFloor(width: 400, height: 100, floorY: 80),
            playerCount: 1,
            startingWeapons: [Weapon.Uzi],
            switchesToPickups: [false]);
        world.Step(PlayerInput.Fire);
        world.Worms[0].PickUp(Weapon.Bazooka);

        world.Step(PlayerInput.Fire);

        Assert.False(world.Worms[0].MustReleaseFire);
    }

    [Fact]
    public void Letting_go_while_dead_counts()
    {
        var world = CreateWorld(Weapon.Uzi, Weapon.Zapper);
        world.Step(PlayerInput.NextWeapon);
        world.Step(PlayerInput.Fire);
        world.Worms[0].TakeDamage(1000);
        while (!world.Worms[0].IsAlive)
        {
            world.Step(PlayerInput.None);
        }

        world.Step(PlayerInput.Fire);

        Assert.Contains(world.Events, e => e.Kind == GameEventKind.ShotFired && e.Weapon == Weapon.Uzi);
    }

    private static void AssertFiresOnlyAfterANewPress(World world, Weapon weapon)
    {
        Assert.Equal(weapon, world.Worms[0].Weapon);
        for (var tick = 0; tick < 60; tick++)
        {
            world.Step(PlayerInput.Fire);
            Assert.DoesNotContain(world.Events, e => e.Kind is GameEventKind.ShotFired or GameEventKind.TriedToFire);
        }

        world.Step(PlayerInput.None);
        world.Step(PlayerInput.Fire);

        Assert.Contains(world.Events, e => e.Kind == GameEventKind.ShotFired && e.Weapon == weapon);
    }

    private static World CreateWorld(params Weapon[] weapons) => new(
        TestMaps.RockFloor(width: 400, height: 100, floorY: 80),
        playerCount: 1,
        startingWeapons: [.. weapons],
        weaponCrates: CrateDrops.None);
}
