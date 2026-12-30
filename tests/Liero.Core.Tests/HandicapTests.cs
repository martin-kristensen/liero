namespace Liero.Core.Tests;

public class HandicapTests
{
    [Theory]
    [InlineData(50)]
    [InlineData(100)]
    [InlineData(150)]
    public void It_changes_how_much_a_hit_hurts(int percent)
    {
        var world = CreateWorld([100, percent], Weapon.SniperRifle);
        world.Step(PlayerInput.Fire, PlayerInput.None);
        Run(world, PlayerInput.None, 30);

        Assert.Equal(Weapon.SniperRifle.HitDamage * percent / 100, Worm.StartHealth - world.Worms[1].Health);
    }

    [Fact]
    public void Weak_hits_are_halved_too()
    {
        var normal = BurnDamage(100);
        var half = BurnDamage(50);

        Assert.True(normal > 10);
        Assert.InRange(half, normal / 2 - 1, normal / 2 + 1);
    }

    [Fact]
    public void Falls_count_too()
    {
        Assert.InRange(FallDamage(50), FallDamage(100) / 2, FallDamage(100) / 2 + 1);
    }

    [Fact]
    public void Its_own_shots_count_too()
    {
        Assert.InRange(DamageToItself(150), DamageToItself(100) * 3 / 2 - 1, DamageToItself(100) * 3 / 2 + 1);
    }

    private static int DamageToItself(int percent)
    {
        var world = CreateWorld([percent, 100], Weapon.Bazooka, distance: 200);
        while (world.Worms[0].Aim > -700)
        {
            world.Step(PlayerInput.AimDown, PlayerInput.None);
        }

        world.Step(PlayerInput.Fire, PlayerInput.None);
        Run(world, PlayerInput.None, 60);
        Assert.True(world.Worms[0].Health < Worm.StartHealth);
        return Worm.StartHealth - world.Worms[0].Health;
    }

    private static int BurnDamage(int percent)
    {
        var world = CreateWorld([100, percent], Weapon.Flamethrower, distance: 15);
        Run(world, PlayerInput.Fire, 20);
        Run(world, PlayerInput.None, 300);
        return Worm.StartHealth - world.Worms[1].Health;
    }

    private static int FallDamage(int percent)
    {
        var world = CreateWorld([100, percent], Weapon.Bazooka);
        var worm = world.Worms[1];
        worm.Respawn(worm.Position with { Y = worm.Position.Y - 120 * Units.PerCell });
        Run(world, PlayerInput.None, 120);
        Assert.True(worm.Health < Worm.StartHealth);
        return Worm.StartHealth - worm.Health;
    }

    private static void Run(World world, PlayerInput input, int ticks)
    {
        for (var tick = 0; tick < ticks; tick++)
        {
            world.Step(input, PlayerInput.None);
        }
    }

    /// <summary>The first worm faces the second, which stands some cells to the right.</summary>
    private static World CreateWorld(int[] damageTaken, Weapon weapon, int distance = 40)
    {
        var world = new World(
            TestMaps.RockFloor(width: 600, height: 180, floorY: 150),
            playerCount: 2,
            startingWeapons: [weapon],
            weaponCrates: CrateDrops.None,
            healthCrates: CrateDrops.None,
            powerUpCrates: CrateDrops.None,
            fallsHurt: true,
            damageTakenPercents: [.. damageTaken]);
        Run(world, PlayerInput.None, 200);
        var first = world.Worms[0].Position;
        world.Worms[1].Respawn(first with { X = first.X + distance * Units.PerCell });
        return world;
    }
}
