namespace Liero.Core.Tests;

public class HeavyMachineGunTests
{
    private static readonly Weapon Gun = Weapon.HeavyMachineGun;

    [Fact]
    public void Comes_from_crates_and_makes_the_same_holes_as_the_light_one()
    {
        Assert.Contains(Gun, Weapon.InCrates);
        Assert.Equal(Weapon.MachineGun.BlastRadius, Gun.BlastRadius);
    }

    [Fact]
    public void The_light_one_fires_slower_but_is_ready_again_sooner()
    {
        Assert.True(Weapon.MachineGun.FireDelay > Gun.FireDelay);
        Assert.InRange(Weapon.MachineGun.Cooldown, 1, Gun.Cooldown / 2);
    }

    [Fact]
    public void Sprays_one_magazine_then_cools_down_before_it_fires_again()
    {
        var world = WorldWithGun();
        var held = world.Worms[0].HeldWeapon!;

        // Three seconds of fire empties it.
        Assert.Equal(3 * World.TicksPerSecond, Gun.MagazineSize * Gun.FireDelay);
        Assert.Equal(Gun.MagazineSize, CountShots(world, PlayerInput.Fire, Gun.MagazineSize * Gun.FireDelay));
        Assert.Equal(0, held.Ammo);

        // Holding the button does nothing until it is full again.
        Assert.Equal(0, CountShots(world, PlayerInput.Fire, Gun.Cooldown - 2));
        Assert.True(held.CooldownLeft > 0);

        Assert.True(CountShots(world, PlayerInput.Fire, 20) > 0);
    }

    [Fact]
    public void Keeps_the_shots_that_are_left_when_you_stop_firing()
    {
        var world = WorldWithGun();
        CountShots(world, PlayerInput.Fire, 20);
        var ammo = world.Worms[0].HeldWeapon!.Ammo;
        Assert.InRange(ammo, 1, Gun.MagazineSize - 1);

        CountShots(world, PlayerInput.None, 100);

        Assert.Equal(ammo, world.Worms[0].HeldWeapon!.Ammo);
    }

    [Fact]
    public void Only_cools_down_while_the_worm_holds_it()
    {
        var world = WorldWithGun();
        var heavy = world.Worms[0].HeldWeapon!;
        CountShots(world, PlayerInput.Fire, Gun.MagazineSize * Gun.FireDelay);

        CountShots(world, PlayerInput.NextWeapon, 1);
        Assert.Equal(Weapon.MachineGun, world.Worms[0].Weapon);
        var left = heavy.CooldownLeft;
        Assert.True(left > 0);
        Assert.True(CountShots(world, PlayerInput.Fire, Gun.Cooldown * 2) > 0);
        Assert.Equal(left, heavy.CooldownLeft);

        // It goes on where it stopped when the worm takes it out again.
        CountShots(world, PlayerInput.NextWeapon, 1);
        CountShots(world, PlayerInput.None, left);
        Assert.Equal(0, heavy.CooldownLeft);
        Assert.Equal(Gun.MagazineSize, heavy.Ammo);
    }

    [Fact]
    public void Sprays_in_a_cone()
    {
        var world = WorldWithGun();
        var steepest = 0;

        for (var tick = 0; tick < 100; tick++)
        {
            world.Step(PlayerInput.Fire);
            steepest = Math.Max(steepest, world.Projectiles.Max(bullet => Math.Abs(bullet.Velocity.Y)));
        }

        // Six degrees at this speed is about 520, plus a little gravity.
        Assert.InRange(steepest, 350, 700);
    }

    private static World WorldWithGun()
    {
        var world = new World(new Terrain(200, 100), playerCount: 1, crateWeapons: [], healthCrates: CrateDrops.None);
        world.Worms[0].PickUp(Gun);
        return world;
    }

    private static int CountShots(World world, PlayerInput input, int ticks)
    {
        var before = world.Projectiles.Select(projectile => projectile.Id).ToHashSet();
        var ids = new HashSet<int>();
        for (var tick = 0; tick < ticks; tick++)
        {
            world.Step(input);
            ids.UnionWith(world.Projectiles.Select(projectile => projectile.Id));
        }

        ids.ExceptWith(before);
        return ids.Count;
    }
}
