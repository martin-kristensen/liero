namespace Liero.Core.Tests;

public class CrateTests
{
    private const int FloorY = 80;

    [Fact]
    public void A_crate_drops_and_lands_on_the_floor()
    {
        var world = WorldWithCrate();

        for (var tick = 0; tick < 200; tick++)
        {
            world.Step(PlayerInput.None);
        }

        Assert.Equal(FloorY * Units.PerCell, Assert.Single(world.Crates).Position.Y);
    }

    [Fact]
    public void Touching_a_crate_gives_its_weapon()
    {
        var world = WorldWithCrate();
        var worm = world.Worms[0];
        var crate = Assert.Single(world.Crates);
        Assert.Equal(Weapon.MachineGun, worm.Weapon);

        for (var tick = 0; tick < 400 && world.Crates.Contains(crate); tick++)
        {
            world.Step(crate.Position.X > worm.Position.X ? PlayerInput.Right : PlayerInput.Left);
        }

        Assert.DoesNotContain(crate, world.Crates);
        Assert.Equal(crate.Weapon, worm.Weapon);
    }

    [Fact]
    public void Picking_up_a_weapon_you_have_reloads_it()
    {
        var world = CreateWorld();
        var worm = world.Worms[0];
        worm.PickUp(Weapon.Bazooka);
        world.Step(PlayerInput.Fire);
        Assert.True(worm.HeldWeapon!.CooldownLeft > 0);

        worm.PickUp(Weapon.Bazooka);

        Assert.Equal(1, worm.HeldWeapon!.Ammo);
        Assert.Equal(0, worm.HeldWeapon!.CooldownLeft);
    }

    [Fact]
    public void Weapons_from_crates_are_lost_when_the_worm_dies()
    {
        var world = CreateWorld();
        var worm = world.Worms[0];
        worm.PickUp(Weapon.Bazooka);

        // Shoot at the floor until it kills itself, then wait for it to come back.
        for (var tick = 0; tick < 280 && worm.IsAlive; tick++)
        {
            world.Step(PlayerInput.AimDown | PlayerInput.Fire);
        }

        Assert.False(worm.IsAlive);
        while (!worm.IsAlive)
        {
            world.Step(PlayerInput.None);
        }

        Assert.Equal(Weapon.MachineGun, worm.Weapon);
        world.Step(PlayerInput.NextWeapon);
        Assert.Equal(Weapon.MachineGun, worm.Weapon);
    }

    [Fact]
    public void Starting_weapons_can_be_chosen_and_come_back_after_dying()
    {
        var world = new World(seed: 1, playerCount: 1, startingWeapons: [Weapon.MachineGun, Weapon.Bazooka]);
        var worm = world.Worms[0];
        world.Step(PlayerInput.NextWeapon);
        Assert.Equal(Weapon.Bazooka, worm.Weapon);

        for (var tick = 0; tick < 2000 && worm.IsAlive; tick++)
        {
            world.Step(PlayerInput.AimDown | PlayerInput.Fire);
        }

        Assert.False(worm.IsAlive);
        while (!worm.IsAlive)
        {
            world.Step(PlayerInput.None);
        }

        Assert.Equal(Weapon.MachineGun, worm.Weapon);
        world.Step(PlayerInput.NextWeapon);
        Assert.Equal(Weapon.Bazooka, worm.Weapon);
    }

    [Fact]
    public void There_are_never_more_than_three_weapon_crates()
    {
        // The worm stands still in its cave, so crates pile up elsewhere.
        var world = new World(seed: 5, playerCount: 1);
        var most = 0;

        for (var tick = 0; tick < 6000; tick++)
        {
            world.Step(PlayerInput.None);
            most = Math.Max(most, world.Crates.Count(crate => crate.Weapon != null));
        }

        Assert.Equal(3, most);
    }

    private static World WorldWithCrate()
    {
        var world = CreateWorld();
        for (var tick = 0; tick < 1000 && world.Crates.Count == 0; tick++)
        {
            world.Step(PlayerInput.None);
        }

        return world;
    }

    private static World CreateWorld()
    {
        var terrain = new Terrain(200, 100);
        for (var y = FloorY; y < terrain.Height; y++)
        {
            for (var x = 0; x < terrain.Width; x++)
            {
                terrain[x, y] = Cell.Rock;
            }
        }

        return new World(terrain, playerCount: 1);
    }
}
