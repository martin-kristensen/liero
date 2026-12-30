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
        world.Worms[0].ThrowRope();
        world.Step(PlayerInput.None);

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

    [Theory]
    [InlineData(PlayerInput.None, false)]
    [InlineData(PlayerInput.AimUp, true)]
    public void Letting_go_adds_a_jump_only_while_holding_up(PlayerInput held, bool jumps)
    {
        var world = HangingWorld();
        var worm = world.Worms[0];
        var startY = worm.Position.Y;

        Run(world, PlayerInput.Jump | held, 1);
        Assert.Null(worm.Rope);
        Assert.Equal(jumps, world.Events.Any(e => e.Kind == GameEventKind.Jumped));

        // As high as a jump from the ground: about 20 cells.
        var highest = startY;
        for (var tick = 0; tick < 60; tick++)
        {
            world.Step(PlayerInput.None);
            highest = Math.Min(highest, worm.Position.Y);
        }

        Assert.InRange(startY - highest, jumps ? 18 * Units.PerCell : 0, jumps ? 25 * Units.PerCell : Units.PerCell);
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
    public void The_hook_flies_in_an_arc()
    {
        var (world, rope) = ThrowInTheOpen(aimUp: 20);
        var startY = rope.Position.Y;

        Run(world, PlayerInput.None, 10);
        var early = rope.Position.Y - startY;
        Run(world, PlayerInput.None, 10);
        var late = rope.Position.Y - startY - early;

        // It goes up, but slower and slower.
        Assert.True(early < 0);
        Assert.True(late > early + 5 * Units.PerCell);
    }

    [Theory]
    [InlineData(PlayerInput.None, 0)]
    [InlineData(PlayerInput.Right, 1)]
    [InlineData(PlayerInput.Left, -1)]
    public void The_hook_keeps_the_speed_of_the_worm(PlayerInput run, int direction)
    {
        var (world, rope) = ThrowInTheOpen(aimUp: 60, run);
        var startX = rope.Position.X;

        Run(world, PlayerInput.None, 20);

        // Straight up, so all of the way sideways comes from running.
        Assert.InRange((rope.Position.X - startX) * direction, direction == 0 ? 0 : 15 * Units.PerCell, 25 * Units.PerCell);
        Assert.True(direction != 0 || rope.Position.X == startX);
    }

    [Theory]
    [InlineData(20)]
    [InlineData(40)]
    [InlineData(60)]
    public void A_throw_that_hits_nothing_stops_at_its_full_length_and_falls_until_it_lands(int aimUp)
    {
        var (world, rope) = ThrowInTheOpen(aimUp);
        var worm = world.Worms[0];
        var longest = 0;
        var highest = int.MaxValue;
        var hasMissed = false;

        for (var tick = 0; tick < 600 && !rope.IsAttached; tick++)
        {
            longest = Math.Max(longest, rope.Position.DistanceTo(worm.Center));
            highest = Math.Min(highest, rope.Position.Y);
            hasMissed |= rope.HasMissed;
            world.Step(PlayerInput.None);
        }

        Assert.True(hasMissed);
        Assert.True(rope.IsAttached);
        Assert.False(rope.HasMissed);
        Assert.Same(rope, worm.Rope);
        Assert.InRange(longest, Rope.StartReach * 9 / 10, Rope.StartReach);
        Assert.True(rope.Position.Y > highest + 30 * Units.PerCell);
    }

    [Fact]
    public void A_hook_that_falls_down_onto_a_ledge_holds_the_worm_until_it_jumps()
    {
        // There is nothing to hit on the way up, but a ledge below where the hook ends up.
        var terrain = new Terrain(1000, 2000);
        var world = new World(terrain, playerCount: 1);
        var worm = world.Worms[0];
        for (var tick = 0; tick < 30; tick++)
        {
            world.Step(PlayerInput.AimUp);
        }

        Run(world, PlayerInput.Jump, 1);
        var rope = worm.Rope!;
        for (var tick = 0; tick < 100 && !rope.HasMissed; tick++)
        {
            world.Step(PlayerInput.None);
        }

        Assert.True(rope.HasMissed);
        for (var x = -60; x <= 60; x++)
        {
            terrain[Units.ToCell(rope.Position.X) + x, Units.ToCell(rope.Position.Y) + 30] = Cell.Rock;
        }

        for (var tick = 0; tick < 60 && !rope.IsAttached; tick++)
        {
            world.Step(PlayerInput.None);
        }

        Assert.True(rope.IsAttached);
        Run(world, PlayerInput.None, 120);
        Assert.Same(rope, worm.Rope);
        Assert.InRange(worm.Center.DistanceTo(rope.Position), 0, Rope.StartReach + 30 * Units.PerCell);

        Run(world, PlayerInput.Jump, 1);
        Assert.Null(worm.Rope);
    }

    [Fact]
    public void Jumping_after_a_miss_throws_a_new_rope_right_away()
    {
        // High up, so the worm is still falling when the first throw has missed.
        var terrain = new Terrain(1000, 2000);
        var world = new World(terrain, playerCount: 1);
        var worm = world.Worms[0];
        Run(world, PlayerInput.Jump, 1);
        var first = worm.Rope!;
        for (var tick = 0; tick < 100 && !first.HasMissed; tick++)
        {
            world.Step(PlayerInput.None);
        }

        Run(world, PlayerInput.Jump, 1);

        Assert.NotNull(worm.Rope);
        Assert.NotSame(first, worm.Rope);
    }

    [Fact]
    public void Swinging_is_faster_than_running()
    {
        var world = CreateWorld();
        // Hook the ceiling diagonally ahead, climb off the floor, then let gravity do the work.
        Run(world, PlayerInput.AimUp, 30);
        world.Worms[0].ThrowRope();
        world.Step(PlayerInput.None);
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

    [Fact]
    public void Pushing_along_while_swinging_and_letting_go_in_time_flings_the_worm_above_the_hook()
    {
        var highest = int.MaxValue;
        for (var release = 100; release <= 300; release += 5)
        {
            highest = Math.Min(highest, HighestAfterSwinging(release));
        }

        Assert.True(highest < 0, $"The best was {highest / Units.PerCell} cells below the hook");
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

    /// <summary>
    /// Swings on a 50 cell rope in the open, always pushing the way it already moves. Returns how far below the hook
    /// the worm gets at most after letting go, or a negative number if it gets above it.
    /// </summary>
    private static int HighestAfterSwinging(int ticks)
    {
        var world = new World(TestMaps.RockFloor(width: 1200, height: 1200, floorY: 620), playerCount: 1);
        world.Terrain.Fill(600, 564, radius: 2, Cell.Rock);
        Run(world, PlayerInput.AimUp, 100);
        world.Worms[0].ThrowRope();
        world.Step(PlayerInput.None);
        Run(world, PlayerInput.None, 40);
        for (var x = 0; x < world.Terrain.Width; x++)
        {
            for (var y = 620; y < world.Terrain.Height; y++)
            {
                world.Terrain[x, y] = Cell.Air;
            }
        }

        Run(world, PlayerInput.None, 100);
        var worm = world.Worms[0];
        var hookY = worm.Rope!.Position.Y;
        for (var tick = 0; tick < ticks; tick++)
        {
            world.Step(worm.Velocity.X >= 0 ? PlayerInput.Right : PlayerInput.Left);
        }

        Run(world, PlayerInput.Jump, 1);
        var highest = int.MaxValue;
        for (var tick = 0; tick < 60; tick++)
        {
            world.Step(PlayerInput.None);
            highest = Math.Min(highest, worm.Center.Y - hookY);
        }

        return highest;
    }

    /// <summary>Throws from a floor without a ceiling, after aiming up and running for a moment.</summary>
    private static (World World, Rope Rope) ThrowInTheOpen(int aimUp, PlayerInput run = PlayerInput.None)
    {
        var world = new World(TestMaps.RockFloor(width: 1000, height: 420, floorY: 400), playerCount: 1);
        Run(world, PlayerInput.None, 200);
        Run(world, PlayerInput.AimUp, aimUp);
        Run(world, run, 30);
        world.Worms[0].ThrowRope();
        world.Step(run);
        return (world, world.Worms[0].Rope!);
    }

    private static World HangingWorld()
    {
        var world = CreateWorld();
        Run(world, PlayerInput.AimUp, 60);
        world.Worms[0].ThrowRope();
        world.Step(PlayerInput.None);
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
