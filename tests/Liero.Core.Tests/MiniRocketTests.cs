namespace Liero.Core.Tests;

public class MiniRocketTests
{
    [Fact]
    public void They_fly_out_one_after_another_in_less_than_a_second()
    {
        var world = CreateWorld(distance: 300);
        var shots = 0;
        for (var tick = 0; tick < World.TicksPerSecond; tick++)
        {
            Run(world, PlayerInput.Fire, 1);
            var fired = world.Events.Count(gameEvent => gameEvent.Kind == GameEventKind.ShotFired);
            Assert.InRange(fired, 0, 1);
            shots += fired;
        }

        Assert.Equal(Weapon.MiniRockets.MagazineSize, shots);
        Assert.Equal(0, world.Worms[0].HeldWeapon!.Ammo);
    }

    [Fact]
    public void Letting_go_saves_the_rest()
    {
        var world = CreateWorld(distance: 300);

        Run(world, PlayerInput.Fire, 2 * Weapon.MiniRockets.FireDelay);
        Run(world, PlayerInput.None, 60);

        Assert.Equal(Weapon.MiniRockets.MagazineSize - 2, world.Worms[0].HeldWeapon!.Ammo);
    }

    [Fact]
    public void One_rocket_hurts_little_but_all_of_them_kill_up_close()
    {
        var world = CreateWorld(distance: 40);
        Run(world, PlayerInput.Fire, 1);
        Run(world, PlayerInput.None, 30);
        Assert.InRange(Worm.StartHealth - world.Worms[1].Health, 10, 19);
        Assert.Equal(Worm.StartHealth, world.Worms[0].Health);

        Run(world, PlayerInput.Fire, World.TicksPerSecond);
        Run(world, PlayerInput.None, 30);
        Assert.False(world.Worms[1].IsAlive);
    }

    private static World CreateWorld(int distance)
    {
        var world = new World(
            TestMaps.RockFloor(width: 900, height: 200, floorY: 180),
            playerCount: 2,
            startingWeapons: [Weapon.MiniRockets],
            crateWeapons: []);
        Run(world, PlayerInput.None, 120);
        var worm = world.Worms[0];
        world.Worms[1].Respawn(worm.Position with { X = worm.Position.X + distance * Units.PerCell });
        return world;
    }

    private static void Run(World world, PlayerInput input, int ticks)
    {
        for (var tick = 0; tick < ticks; tick++)
        {
            world.Step(input, PlayerInput.None);
        }
    }
}
