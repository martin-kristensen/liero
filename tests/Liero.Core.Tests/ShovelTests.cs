namespace Liero.Core.Tests;

public class ShovelTests
{
    [Theory]
    [InlineData(PlayerInput.Dig)]
    [InlineData(PlayerInput.Fire)]
    public void Each_stab_hurts_a_worm_in_front_a_little(PlayerInput button)
    {
        var world = CreateWorld(cellsBetween: 10);

        Run(world, button, 1);
        Assert.Equal(Worm.StartHealth - 5, world.Worms[1].Health);
        Assert.Equal(Worm.StartHealth, world.Worms[0].Health);

        // Holding the button stabs again and again, but not on every tick.
        Run(world, button, 2 * Weapon.Shovel.FireDelay);
        Assert.Equal(Worm.StartHealth - 15, world.Worms[1].Health);
    }

    [Fact]
    public void It_does_not_reach_far_or_behind()
    {
        var world = CreateWorld(cellsBetween: 20);
        Run(world, PlayerInput.Dig, 60);
        Assert.Equal(Worm.StartHealth, world.Worms[1].Health);

        world = CreateWorld(cellsBetween: 10);
        Run(world, PlayerInput.Left | PlayerInput.Dig, 1);
        Assert.Equal(Worm.StartHealth, world.Worms[1].Health);
    }

    [Fact]
    public void Killing_with_it_gives_a_point_and_can_win()
    {
        var world = CreateWorld(cellsBetween: 10, killsToWin: 1);

        Run(world, PlayerInput.Dig, 20 * Weapon.Shovel.FireDelay);

        Assert.False(world.Worms[1].IsAlive);
        Assert.Equal(1, world.Worms[0].Kills);
        Assert.Equal(world.Worms[0], world.Winner);
    }

    [Fact]
    public void Two_worms_can_kill_each_other_at_the_same_moment()
    {
        var world = CreateWorld(cellsBetween: 10);
        world.Step(PlayerInput.None, PlayerInput.Left);
        var both = PlayerInput.Dig;

        for (var tick = 0; tick < 20 * Weapon.Shovel.FireDelay; tick++)
        {
            world.Step(both, both);
        }

        Assert.All(world.Worms, worm => Assert.False(worm.IsAlive));
        Assert.All(world.Worms, worm => Assert.Equal(1, worm.Kills));
    }

    /// <summary>Two worms without weapons on a floor. The first one walks up to the other and stops.</summary>
    private static World CreateWorld(int cellsBetween, int killsToWin = 10)
    {
        var world = new World(
            TestMaps.RockFloor(width: 600, height: 100, floorY: 80),
            playerCount: 2,
            killsToWin: killsToWin,
            startingWeapons: [],
            crateWeapons: []);
        Run(world, PlayerInput.None, 60);
        while (world.Worms[1].Position.X - world.Worms[0].Position.X > cellsBetween * Units.PerCell)
        {
            world.Step(PlayerInput.Right, PlayerInput.None);
        }

        Run(world, PlayerInput.None, 30);
        Assert.Equal(Worm.StartHealth, world.Worms[1].Health);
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
