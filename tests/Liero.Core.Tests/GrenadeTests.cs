namespace Liero.Core.Tests;

public class GrenadeTests
{
    private const int FloorY = 80;

    [Fact]
    public void It_bounces_and_explodes_when_the_fuse_runs_out()
    {
        var world = CreateWorld();
        world.Step(PlayerInput.Fire, PlayerInput.None);
        var grenade = Assert.Single(world.Projectiles);
        var bounces = 0;

        for (var tick = 1; tick < Weapon.Grenade.Fuse - 1; tick++)
        {
            world.Step(PlayerInput.None, PlayerInput.None);
            bounces += world.Events.Count(e => e.Kind == GameEventKind.Bounced);
            Assert.True(grenade.Position.Y < FloorY * Units.PerCell);
        }

        Assert.InRange(bounces, 1, 6);
        Assert.Contains(grenade, world.Projectiles);

        world.Step(PlayerInput.None, PlayerInput.None);
        Assert.Empty(world.Projectiles);
        Assert.Contains(world.Events, e => e.Kind == GameEventKind.Exploded);
    }

    [Fact]
    public void It_bounces_back_from_a_wall()
    {
        var world = CreateWorld();
        var wallX = Units.ToCell(world.Worms[0].Position.X) + 15;
        for (var y = 0; y < FloorY; y++)
        {
            world.Terrain[wallX, y] = Cell.Rock;
        }

        world.Step(PlayerInput.Fire, PlayerInput.None);
        var grenade = Assert.Single(world.Projectiles);
        for (var tick = 0; tick < 20; tick++)
        {
            world.Step(PlayerInput.None, PlayerInput.None);
        }

        Assert.True(grenade.Velocity.X < 0);
        Assert.True(grenade.Position.X < wallX * Units.PerCell);
    }

    [Fact]
    public void It_does_not_explode_on_a_worm_but_the_blast_hurts()
    {
        var world = CreateWorld();
        var hurtAt = -1;

        // Drop it at the worm's own feet and stay there.
        for (var tick = 0; tick < 80; tick++)
        {
            world.Step(PlayerInput.AimDown, PlayerInput.None);
        }

        for (var tick = 0; tick < 200 && hurtAt < 0; tick++)
        {
            world.Step(tick == 0 ? PlayerInput.Fire : PlayerInput.None, PlayerInput.None);
            hurtAt = world.Worms[0].Health < Worm.StartHealth ? tick : -1;
        }

        Assert.Equal(Weapon.Grenade.Fuse - 1, hurtAt);
    }

    private static World CreateWorld()
    {
        var world = new World(TestMaps.RockFloor(width: 300, height: 100, FloorY), playerCount: 2);
        world.Worms[0].PickUp(Weapon.Grenade);
        for (var tick = 0; tick < 120; tick++)
        {
            world.Step(PlayerInput.None, PlayerInput.None);
        }

        return world;
    }
}
