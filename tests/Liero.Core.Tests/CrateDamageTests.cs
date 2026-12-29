namespace Liero.Core.Tests;

public class CrateDamageTests
{
    private const int FloorY = 80;

    // The worm starts in the middle of the map, and falls to the floor.
    private const int StartX = 100;

    [Fact]
    public void Bullets_stop_at_a_crate_until_it_breaks()
    {
        var (world, crate) = CreateWorld(Weapon.MachineGun, crateX: StartX + 30);

        var hits = 0;
        var events = new List<GameEventKind>();
        for (var tick = 0; tick < 3000 && world.Crates.Count > 0; tick++)
        {
            world.Step(PlayerInput.Fire);
            events.AddRange(world.Events.Select(gameEvent => gameEvent.Kind));
            hits += world.Events.Count(gameEvent => gameEvent.Kind == GameEventKind.CrateHit);
            Assert.All(world.Projectiles, projectile => Assert.True(projectile.Position.X < crate.Position.X));
        }

        Assert.Empty(world.Crates);
        Assert.Equal((Crate.StartHealth + Weapon.MachineGun.HitDamage - 1) / Weapon.MachineGun.HitDamage, hits);
        Assert.Single(events, GameEventKind.CrateDestroyed);
        Assert.DoesNotContain(GameEventKind.HealthPickedUp, events);
    }

    [Fact]
    public void Nothing_happens_to_crates_when_it_is_turned_off()
    {
        var (world, crate) = CreateWorld(Weapon.MachineGun, crateX: StartX + 30, cratesCanBreak: false);
        var flewPast = false;

        for (var tick = 0; tick < 300; tick++)
        {
            world.Step(PlayerInput.Fire);
            flewPast |= world.Projectiles.Any(projectile => projectile.Position.X > crate.Position.X + Crate.Size);
        }

        Assert.True(flewPast);
        Assert.Equal(Crate.StartHealth, crate.Health);
    }

    [Fact]
    public void Explosions_hurt_crates_and_less_so_far_away()
    {
        var (world, near) = CreateWorld(Weapon.Bazooka, crateX: StartX + 40);
        var far = world.AddCrate(CrateKind.Health, null, near.Position with { X = near.Position.X + Crate.Size });

        Run(world, PlayerInput.Fire, 60);

        Assert.InRange(near.Health, 1, Crate.StartHealth - 1);
        Assert.InRange(far.Health, near.Health + 1, Crate.StartHealth - 1);
    }

    [Fact]
    public void A_beam_goes_through_crates_and_hurts_them()
    {
        var (world, near) = CreateWorld(Weapon.RailGun, crateX: StartX + 30);
        var far = world.AddCrate(CrateKind.Health, null, near.Position with { X = near.Position.X + 30 * Units.PerCell });

        world.Step(PlayerInput.Fire);

        Assert.Equal(Crate.StartHealth - Weapon.RailGun.HitDamage, near.Health);
        Assert.Equal(near.Health, far.Health);
    }

    [Fact]
    public void The_shovel_hurts_a_crate_in_front()
    {
        var (world, crate) = CreateWorld(Weapon.MachineGun, crateX: StartX + 9);

        world.Step(PlayerInput.Dig);

        Assert.Equal(Crate.StartHealth - Weapon.Shovel.HitDamage, crate.Health);
    }

    /// <summary>It has full health, so it does not take the crate. The rocket must not blow up in its face.</summary>
    [Fact]
    public void Shots_fly_out_of_a_crate_the_worm_stands_in_front_of()
    {
        var (world, crate) = CreateWorld(Weapon.Bazooka, crateX: StartX);

        Run(world, PlayerInput.Fire, 5);

        Assert.Single(world.Projectiles);
        Assert.Equal(Worm.StartHealth, world.Worms[0].Health);
        Assert.Equal(Crate.StartHealth, crate.Health);
    }

    [Fact]
    public void Damage_is_part_of_the_checksum()
    {
        var (hurt, crate) = CreateWorld(Weapon.MachineGun, crateX: StartX + 30);
        var (whole, _) = CreateWorld(Weapon.MachineGun, crateX: StartX + 30);
        Assert.Equal(whole.GetChecksum(), hurt.GetChecksum());

        crate.TakeDamage(1);

        Assert.NotEqual(whole.GetChecksum(), hurt.GetChecksum());
    }

    private static (World World, Crate Crate) CreateWorld(Weapon weapon, int crateX, bool cratesCanBreak = true)
    {
        var world = new World(
            TestMaps.RockFloor(200, 100, FloorY),
            playerCount: 1,
            startingWeapons: [weapon],
            weaponCrates: CrateDrops.None,
            healthCrates: CrateDrops.None,
            powerUpCrates: CrateDrops.None,
            cratesCanBreak: cratesCanBreak);
        Run(world, PlayerInput.None, 120);
        var crate = world.AddCrate(CrateKind.Health, null, new Vector(crateX * Units.PerCell, FloorY * Units.PerCell));
        return (world, crate);
    }

    private static void Run(World world, PlayerInput input, int ticks)
    {
        for (var tick = 0; tick < ticks; tick++)
        {
            world.Step(input);
        }
    }
}
