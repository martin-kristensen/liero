namespace Liero.Core.Tests;

public class AimSpeedTests
{
    [Theory]
    [InlineData("Slow", 300)]
    [InlineData("Normal", 450)]
    [InlineData("Fast", 600)]
    [InlineData("Very fast", 740)]
    public void It_decides_how_far_the_aim_gets_in_half_a_second(string name, int leastAim)
    {
        var aim = AimAfter(name, ticks: 30);

        Assert.InRange(aim, leastAim, leastAim + 30);
    }

    [Theory]
    [InlineData("Normal")]
    [InlineData("Fast")]
    [InlineData("Very fast")]
    public void A_short_tap_moves_the_aim_as_little_as_usual(string name)
    {
        Assert.Equal(75, AimAfter(name, ticks: 5));
    }

    [Fact]
    public void It_starts_over_when_the_aim_turns_around()
    {
        var world = CreateWorld("Very fast");
        Run(world, PlayerInput.AimUp, 20);
        var aim = world.Worms[0].Aim;

        world.Step(PlayerInput.AimDown, PlayerInput.None);

        Assert.Equal(aim - AimSpeed.Normal.Top, world.Worms[0].Aim);
    }

    [Theory]
    [InlineData(450)]
    [InlineData(-450)]
    public void Each_player_has_their_own(int aim)
    {
        var world = CreateWorld("Very fast");
        var button = aim > 0 ? PlayerInput.AimUp : PlayerInput.AimDown;
        for (var tick = 0; tick < 30; tick++)
        {
            world.Step(button, button);
        }

        Assert.Equal(aim, world.Worms[1].Aim);
        Assert.True(Math.Abs(world.Worms[0].Aim) > Math.Abs(aim));
    }

    private static int AimAfter(string name, int ticks)
    {
        var world = CreateWorld(name);
        Run(world, PlayerInput.AimUp, ticks);
        return world.Worms[0].Aim;
    }

    private static World CreateWorld(string name)
    {
        var world = new World(seed: 1, playerCount: 2);
        world.SetAimSpeed(0, AimSpeed.All.Single(speed => speed.Name == name));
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
