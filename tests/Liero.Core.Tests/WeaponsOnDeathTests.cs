namespace Liero.Core.Tests;

public class WeaponsOnDeathTests
{
    [Fact]
    public void Losing_all_leaves_only_the_weapons_it_starts_with()
    {
        var world = CreateWorld(WeaponsOnDeath.LoseAll);

        DieAndComeBack(world);

        Assert.Equal([Weapon.MachineGun], Carried(world));
        Assert.DoesNotContain(world.Events, e => e.Kind == GameEventKind.WeaponLost);
    }

    [Fact]
    public void Keeping_all_keeps_the_order_and_the_weapon_in_its_hands_fully_loaded()
    {
        var world = CreateWorld(WeaponsOnDeath.KeepAll);
        var worm = world.Worms[0];
        world.Step(PlayerInput.Fire);
        Assert.False(worm.HeldWeapon!.IsReady);

        DieAndComeBack(world);

        Assert.Equal([Weapon.MachineGun, Weapon.Shotgun, Weapon.Uzi, Weapon.Bazooka], Carried(world));
        Assert.Equal(Weapon.Bazooka, worm.Weapon);
        Assert.True(worm.HeldWeapon!.IsReady);
        Assert.DoesNotContain(world.Events, e => e.Kind == GameEventKind.WeaponLost);
    }

    [Fact]
    public void Losing_one_takes_a_random_weapon_from_a_crate_each_time()
    {
        var firstLost = new HashSet<Weapon>();
        for (uint seed = 1; seed <= 20; seed++)
        {
            var world = CreateWorld(WeaponsOnDeath.LoseOne, seed * 2_654_435_761);
            for (var left = 2; left >= 0; left--)
            {
                var before = Carried(world);
                DieAndComeBack(world);

                var lost = Assert.Single(world.Events, e => e.Kind == GameEventKind.WeaponLost);
                Assert.Equal(world.Worms[0], lost.Worm);
                Assert.Equal(before.Where(weapon => weapon != lost.Weapon), Carried(world));
                Assert.Equal(left + 1, Carried(world).Count);
                if (left == 2)
                {
                    firstLost.Add(lost.Weapon!);
                }
            }

            DieAndComeBack(world);
            Assert.Equal([Weapon.MachineGun], Carried(world));
            Assert.DoesNotContain(world.Events, e => e.Kind == GameEventKind.WeaponLost);
        }

        Assert.Equal(3, firstLost.Count);
    }

    [Fact]
    public void Without_the_weapon_it_held_it_takes_the_first_one()
    {
        for (uint seed = 1; seed <= 20; seed++)
        {
            var world = CreateWorld(WeaponsOnDeath.LoseOne, seed * 2_654_435_761);
            DieAndComeBack(world);

            var expected = Carried(world).Contains(Weapon.Bazooka) ? Weapon.Bazooka : Weapon.MachineGun;
            Assert.Equal(expected, world.Worms[0].Weapon);
        }
    }

    [Fact]
    public void Finished_weapons_stay_gone_in_a_gun_game()
    {
        var world = new World(
            TestMaps.RockFloor(width: 400, height: 100, floorY: 80),
            playerCount: 1,
            startingWeapons: [Weapon.Magnum, Weapon.Uzi],
            mode: GameMode.GunGame,
            weaponsOnDeath: WeaponsOnDeath.KeepAll);
        world.Worms[0].Finish(Weapon.Magnum);

        DieAndComeBack(world);

        Assert.Equal([Weapon.Uzi], Carried(world));
    }

    private static List<Weapon> Carried(World world) => [.. world.Worms[0].Weapons.Select(carried => carried.Weapon)];

    private static void DieAndComeBack(World world)
    {
        world.Worms[0].TakeDamage(1000);
        while (!world.Worms[0].IsAlive)
        {
            world.Step(PlayerInput.None);
        }
    }

    /// <summary>With a worm that has found three weapons, and holds the last one.</summary>
    private static World CreateWorld(WeaponsOnDeath rule, uint seed = 1)
    {
        var world = new World(
            TestMaps.RockFloor(width: 400, height: 100, floorY: 80),
            playerCount: 1,
            seed,
            startingWeapons: [Weapon.MachineGun],
            weaponCrates: CrateDrops.None,
            weaponsOnDeath: rule);
        world.Worms[0].PickUp(Weapon.Shotgun);
        world.Worms[0].PickUp(Weapon.Uzi);
        world.Worms[0].PickUp(Weapon.Bazooka);
        return world;
    }
}
