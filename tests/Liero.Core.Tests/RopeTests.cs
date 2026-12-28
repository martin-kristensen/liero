namespace Liero.Core.Tests;

public class RopeTests
{
    private const int CeilingY = 20;
    private const int FloorY = 90;

    [Fact]
    public void Hooking_the_ceiling_does_not_pull_the_worm_up()
    {
        var world = CreateWorld();
        Run(world, PlayerInput.AimUp, 60);
        Run(world, PlayerInput.Rope, 1);

        Run(world, PlayerInput.None, 120);

        Assert.True(world.Worms[0].Rope!.IsAttached);
        Assert.Equal(FloorY * Units.PerCell, world.Worms[0].Position.Y);
    }

    [Fact]
    public void The_worm_hangs_still_where_it_stopped_climbing()
    {
        var world = HangingWorld();
        var y = world.Worms[0].Position.Y;
        Assert.InRange(Units.ToCell(y), CeilingY + 20, FloorY - 20);

        Run(world, PlayerInput.None, 120);

        Assert.InRange(world.Worms[0].Position.Y, y - 200, y + 200);
    }

    [Fact]
    public void Jump_lets_go()
    {
        var world = HangingWorld();

        Run(world, PlayerInput.Jump, 1);
        Assert.Null(world.Worms[0].Rope);

        Run(world, PlayerInput.None, 120);
        Assert.Equal(FloorY * Units.PerCell, world.Worms[0].Position.Y);
    }

    [Fact]
    public void Up_and_down_climb_while_the_climb_button_is_held()
    {
        var world = HangingWorld();
        var worm = world.Worms[0];
        var startY = worm.Position.Y;
        var aim = worm.Aim;

        Run(world, PlayerInput.Climb | PlayerInput.AimUp, 20);
        var highY = worm.Position.Y;
        Assert.True(highY < startY - 5 * Units.PerCell, $"Climbed from {startY} to {highY}");

        Run(world, PlayerInput.Climb | PlayerInput.AimDown, 40);
        Run(world, PlayerInput.None, 60);
        Assert.True(worm.Position.Y > startY + 10 * Units.PerCell, $"Lowered from {highY} to {worm.Position.Y}");
        Assert.Equal(aim, worm.Aim);
    }

    [Fact]
    public void Up_and_down_aim_while_hanging_without_the_climb_button()
    {
        var world = HangingWorld();
        var aim = world.Worms[0].Aim;
        var length = world.Worms[0].Rope!.Length;

        Run(world, PlayerInput.AimDown, 10);

        Assert.True(world.Worms[0].Aim < aim);
        Assert.Equal(length, world.Worms[0].Rope!.Length);
    }

    [Fact]
    public void Jump_jumps_on_the_ground_throws_in_the_air_and_then_lets_go()
    {
        var world = CreateWorld();
        var worm = world.Worms[0];
        Run(world, PlayerInput.AimUp, 60);

        // Holding the button is one press, so it only jumps.
        Run(world, PlayerInput.Jump, 10);
        Assert.True(worm.Position.Y < FloorY * Units.PerCell);
        Assert.Null(worm.Rope);

        Run(world, PlayerInput.None, 1);
        Run(world, PlayerInput.Jump, 1);
        Assert.NotNull(worm.Rope);

        // It catches the ceiling and keeps the worm from falling back to the floor.
        Run(world, PlayerInput.None, 200);
        Assert.True(worm.Rope!.IsAttached);
        Assert.True(worm.Position.Y < FloorY * Units.PerCell);

        Run(world, PlayerInput.Jump, 1);
        Assert.Null(worm.Rope);
    }

    [Fact]
    public void Breaks_loose_when_the_ground_around_the_hook_is_blasted_away()
    {
        var world = HangingWorld();
        var hook = world.Worms[0].Rope!.Position;

        world.Terrain.Blast(Units.ToCell(hook.X), Units.ToCell(hook.Y), radius: 5);
        Run(world, PlayerInput.None, 1);

        Assert.Null(world.Worms[0].Rope);
    }

    [Fact]
    public void Disappears_when_it_reaches_nothing()
    {
        var world = CreateWorld();

        Run(world, PlayerInput.Rope, 10);
        Assert.False(world.Worms[0].Rope!.IsAttached);

        Run(world, PlayerInput.None, 30);
        Assert.Null(world.Worms[0].Rope);
    }

    [Fact]
    public void Swinging_is_faster_than_running()
    {
        var world = CreateWorld();
        // Hook the ceiling diagonally ahead, climb off the floor, then let gravity do the work.
        Run(world, PlayerInput.AimUp, 30);
        Run(world, PlayerInput.Rope, 1);
        Run(world, PlayerInput.None, 30);
        Run(world, PlayerInput.Climb | PlayerInput.AimUp, 40);
        var topSpeed = 0;

        for (var tick = 0; tick < 90; tick++)
        {
            world.Step(PlayerInput.None);
            topSpeed = Math.Max(topSpeed, world.Worms[0].Velocity.X);
        }

        Assert.InRange(topSpeed, 1500, 4000);
    }

    [Theory]
    [InlineData(2, true)]
    [InlineData(20, false)]
    public void Swinging_slides_over_a_small_bump_but_not_a_wall(int height, bool getsPast)
    {
        var world = HangingWorld();
        var worm = world.Worms[0];
        var feet = Units.ToCell(worm.Position.Y);
        var bumpX = Units.ToCell(worm.Position.X) + 6;
        FillDirt(world.Terrain, bumpX, feet - height, bumpX + 1, FloorY);

        var furthest = 0;
        for (var tick = 0; tick < 60; tick++)
        {
            world.Step(PlayerInput.Right);
            furthest = Math.Max(furthest, worm.Position.X);
        }

        Assert.Equal(getsPast, furthest > (bumpX + 2) * Units.PerCell);
    }

    [Theory]
    [InlineData(2, true)]
    [InlineData(-10, false)]
    public void Climbing_slides_around_a_small_bump_but_not_a_ceiling(int startsAt, bool getsPast)
    {
        var world = HangingWorld();
        var worm = world.Worms[0];
        var x = Units.ToCell(worm.Position.X);
        var bumpY = Units.ToCell(worm.Position.Y - Worm.Height) - 5;
        FillDirt(world.Terrain, x + startsAt, bumpY, x + 10, bumpY + 1);

        Run(world, PlayerInput.Climb | PlayerInput.AimUp, 30);

        Assert.Equal(getsPast, worm.Position.Y < bumpY * Units.PerCell);
    }

    private static void FillDirt(Terrain terrain, int left, int top, int right, int bottom)
    {
        for (var x = left; x <= right; x++)
        {
            for (var y = top; y <= bottom; y++)
            {
                terrain[x, y] = Cell.Dirt;
            }
        }
    }

    private static World HangingWorld()
    {
        var world = CreateWorld();
        Run(world, PlayerInput.AimUp, 60);
        Run(world, PlayerInput.Rope, 1);
        Run(world, PlayerInput.None, 30);
        Run(world, PlayerInput.Climb | PlayerInput.AimUp, 40);
        Run(world, PlayerInput.None, 200);
        return world;
    }

    /// <summary>A wide room with a dirt ceiling, and the worm standing on the floor.</summary>
    private static World CreateWorld()
    {
        var terrain = new Terrain(400, 110);
        for (var x = 0; x < terrain.Width; x++)
        {
            for (var y = 0; y < terrain.Height; y++)
            {
                if (y < CeilingY || y >= FloorY)
                {
                    terrain[x, y] = Cell.Dirt;
                }
            }
        }

        var world = new World(terrain, playerCount: 1);
        Run(world, PlayerInput.None, 120);
        return world;
    }

    private static void Run(World world, PlayerInput input, int ticks)
    {
        for (var tick = 0; tick < ticks; tick++)
        {
            world.Step(input);
        }
    }
}
