namespace Liero.Core.Tests;

public class Ak47Tests
{
    private static readonly Weapon Gun = Weapon.Ak47;

    [Fact]
    public void Hits_almost_twice_as_hard_as_the_light_machine_gun()
    {
        Assert.Contains(Gun, Weapon.InCrates);
        Assert.InRange(Gun.HitDamage, Weapon.MachineGun.HitDamage * 3 / 2, Weapon.MachineGun.HitDamage * 2);
    }

    [Fact]
    public void The_first_shots_are_accurate_and_then_it_sprays()
    {
        var spreads = Fire(CreateWorld(), shots: 20);

        Assert.All(spreads.Take(Gun.SteadyShots), spread => Assert.InRange(spread, 0, Gun.Spread + 1));
        Assert.Contains(spreads.Skip(10), spread => spread > Weapon.HeavyMachineGun.Spread);
        Assert.All(spreads, spread => Assert.InRange(spread, 0, Gun.MaxSpread + 1));
    }

    [Fact]
    public void A_short_rest_makes_it_accurate_again()
    {
        var world = CreateWorld();
        Fire(world, shots: 15);
        for (var tick = 0; tick < World.TicksPerSecond / 2; tick++)
        {
            world.Step(PlayerInput.None, PlayerInput.None);
        }

        Assert.All(Fire(world, Gun.SteadyShots), spread => Assert.InRange(spread, 0, Gun.Spread + 1));
    }

    [Fact]
    public void Letting_go_for_a_moment_is_not_enough()
    {
        var world = CreateWorld();
        Fire(world, shots: 12);
        for (var tick = 0; tick < 10; tick++)
        {
            world.Step(PlayerInput.None, PlayerInput.None);
        }

        Assert.Contains(Fire(world, shots: 10), spread => spread > 3 * Gun.Spread);
    }

    /// <summary>Fires and returns how far each shot strayed from the aim, in tenths of a degree.</summary>
    private static List<int> Fire(World world, int shots)
    {
        var spreads = new List<int>();
        for (var tick = 0; spreads.Count < shots; tick++)
        {
            Assert.True(tick < 1000);
            var before = world.Projectiles.ToHashSet();
            world.Step(PlayerInput.Fire, PlayerInput.None);
            foreach (var shot in world.Projectiles.Where(shot => !before.Contains(shot)))
            {
                // Gravity has pulled on it for one tick.
                var velocity = shot.Velocity with { Y = shot.Velocity.Y - Gun.Gravity };
                spreads.Add(Math.Abs(velocity.Steepness() - world.Worms[0].Aim));
            }
        }

        return spreads;
    }

    private static World CreateWorld()
    {
        var world = new World(TestMaps.RockFloor(width: 900, height: 200, floorY: 180), playerCount: 2);
        world.Worms[0].PickUp(Gun);
        for (var tick = 0; tick < 120; tick++)
        {
            world.Step(PlayerInput.None, PlayerInput.None);
        }

        Assert.Equal(Gun, world.Worms[0].Weapon);
        return world;
    }
}
