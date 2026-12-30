namespace Liero.Core.Tests;

public class ClusterLauncherTests
{
    private const int FloorY = 80;

    [Theory]
    [InlineData(Cell.Rock)]
    [InlineData(Cell.Dirt)]
    public void It_explodes_on_impact_and_throws_seven_grenades_in_different_directions(Cell ground)
    {
        var world = FireAtFloor(ground);

        var grenades = world.Projectiles.ToList();
        Assert.Equal(7, grenades.Count);
        Assert.All(grenades, grenade => Assert.Equal(Weapon.ClusterGrenade, grenade.Weapon));
        Assert.All(grenades, grenade => Assert.False(IsInGround(world, grenade)));
        Assert.Equal(7, grenades.Select(grenade => grenade.Velocity).Distinct().Count());
        Assert.Contains(grenades, grenade => grenade.Velocity.X < -500);
        Assert.Contains(grenades, grenade => grenade.Velocity.X > 500);

        for (var tick = 0; tick < 25; tick++)
        {
            world.Step(PlayerInput.None);
        }

        // They really fly apart, instead of being stuck where the shot hit.
        Assert.All(grenades, grenade => Assert.False(IsInGround(world, grenade)));
        Assert.True(grenades.Max(grenade => grenade.Position.X) - grenades.Min(grenade => grenade.Position.X) > 30 * Units.PerCell);
    }

    [Fact]
    public void The_grenades_explode_one_after_another_and_throw_nothing_new()
    {
        var world = FireAtFloor(Cell.Rock);
        var explosions = new List<int>();

        for (var tick = 0; tick < 120; tick++)
        {
            world.Step(PlayerInput.None);
            explosions.AddRange(world.Events.Where(e => e.Kind == GameEventKind.Exploded).Select(_ => tick));
        }

        Assert.Equal(7, explosions.Count);
        Assert.True(explosions.Distinct().Count() > 2);
        Assert.Empty(world.Projectiles);
    }

    [Fact]
    public void No_weapon_has_a_longer_cooldown()
    {
        Assert.All(Weapon.All.Remove(Weapon.ClusterLauncher), weapon => Assert.True(weapon.Cooldown <= Weapon.ClusterLauncher.Cooldown));
        Assert.Contains(Weapon.ClusterLauncher, Weapon.InCrates);
    }

    /// <summary>Fires down at an angle, and stops at the tick when the shot hits the floor.</summary>
    private static World FireAtFloor(Cell ground)
    {
        var world = new World(TestMaps.RockFloor(width: 400, height: 120, FloorY, ground), playerCount: 1, healthCrates: CrateDrops.None);
        world.Worms[0].PickUp(Weapon.ClusterLauncher);
        for (var tick = 0; tick < 120; tick++)
        {
            world.Step(tick < 8 ? PlayerInput.AimDown : PlayerInput.None);
        }

        world.Step(PlayerInput.Fire);
        Assert.Equal(Weapon.ClusterLauncher, Assert.Single(world.Projectiles).Weapon);
        for (var tick = 0; tick < 100 && world.Projectiles.Count == 1; tick++)
        {
            world.Step(PlayerInput.None);
        }

        return world;
    }

    private static bool IsInGround(World world, Projectile projectile) =>
        world.Terrain.IsSolid(Units.ToCell(projectile.Position.X), Units.ToCell(projectile.Position.Y));
}
