namespace Liero.Core.Tests;

public class WormTests
{
    private const int FloorY = 80;

    [Fact]
    public void Falls_and_lands_exactly_on_the_floor()
    {
        var world = WorldWithFloor();

        Run(world, PlayerInput.None, 120);

        Assert.Equal(FloorY * Units.PerCell, world.Worms[0].Position.Y);
        Assert.Equal(0, world.Worms[0].Velocity.Y);
    }

    [Theory]
    [InlineData(PlayerInput.Right, 1)]
    [InlineData(PlayerInput.Left, -1)]
    public void Runs_in_the_direction_that_is_held(PlayerInput input, int expectedDirection)
    {
        var world = StandingWorld();
        var startX = world.Worms[0].Position.X;

        Run(world, input, 30);

        Assert.Equal(expectedDirection, Math.Sign(world.Worms[0].Position.X - startX));
        Assert.Equal(expectedDirection > 0, world.Worms[0].FacesRight);
    }

    [Fact]
    public void Stops_right_against_a_wall()
    {
        var world = StandingWorld(terrain => AddBlock(terrain, 120, FloorY - 20, FloorY));

        Run(world, PlayerInput.Right, 120);

        Assert.Equal(120 * Units.PerCell, world.Worms[0].Position.X + Worm.Width / 2);
    }

    [Theory]
    [InlineData(3, true)]
    [InlineData(4, false)]
    public void Walks_up_low_steps_only(int stepHeight, bool expectedToClimb)
    {
        var world = StandingWorld(terrain =>
        {
            for (var x = 120; x < terrain.Width; x++)
            {
                AddBlock(terrain, x, FloorY - stepHeight, FloorY);
            }
        });

        Run(world, PlayerInput.Right, 60);

        var expectedY = expectedToClimb ? FloorY - stepHeight : FloorY;
        Assert.Equal(expectedY * Units.PerCell, world.Worms[0].Position.Y);
    }

    [Fact]
    public void Jumps_about_twice_its_own_height_and_lands_again()
    {
        var world = StandingWorld();
        var highest = int.MaxValue;

        for (var tick = 0; tick < 90; tick++)
        {
            world.Step(PlayerInput.Jump);
            highest = Math.Min(highest, world.Worms[0].Position.Y);
        }

        var jumpHeight = FloorY * Units.PerCell - highest;
        Assert.InRange(jumpHeight, 2 * Worm.Height, 3 * Worm.Height);

        // The button was held the whole time, which must not make the worm jump again.
        Assert.Equal(FloorY * Units.PerCell, world.Worms[0].Position.Y);
    }

    [Fact]
    public void Bumps_its_head_on_a_ceiling()
    {
        var world = StandingWorld(terrain =>
        {
            for (var x = 0; x < terrain.Width; x++)
            {
                terrain[x, FloorY - 15] = Cell.Dirt;
            }
        });
        var highest = int.MaxValue;

        for (var tick = 0; tick < 60; tick++)
        {
            world.Step(PlayerInput.Jump);
            highest = Math.Min(highest, world.Worms[0].Position.Y - Worm.Height);
        }

        Assert.Equal((FloorY - 14) * Units.PerCell, highest);
    }

    [Fact]
    public void Aim_stops_at_straight_up()
    {
        var world = StandingWorld();

        Run(world, PlayerInput.AimUp, 200);

        Assert.Equal(900, world.Worms[0].Aim);
    }

    private static World StandingWorld(Action<Terrain>? build = null)
    {
        var world = WorldWithFloor();
        Run(world, PlayerInput.None, 120);
        build?.Invoke(world.Terrain);
        return world;
    }

    private static World WorldWithFloor()
    {
        var terrain = new Terrain(200, 100);
        for (var x = 0; x < terrain.Width; x++)
        {
            AddBlock(terrain, x, FloorY, terrain.Height);
        }

        return new World(terrain, playerCount: 1);
    }

    private static void AddBlock(Terrain terrain, int x, int top, int bottom)
    {
        for (var y = top; y < bottom; y++)
        {
            terrain[x, y] = Cell.Dirt;
        }
    }

    private static void Run(World world, PlayerInput input, int ticks)
    {
        for (var tick = 0; tick < ticks; tick++)
        {
            world.Step(input);
        }
    }
}
