namespace Liero.Core.Tests;

public class FallDamageTests
{
    private const int FloorY = 280;

    [Theory]
    [InlineData(50, 0, 0)]
    [InlineData(70, 3, 8)]
    [InlineData(100, 10, 16)]
    [InlineData(200, 35, 43)]
    [InlineData(250, 45, 60)]
    public void A_longer_fall_lands_faster_and_hurts_more(int cells, int least, int most)
    {
        var world = CreateWorld(cells);

        var damage = FallToTheGround(world);

        Assert.InRange(damage, least, most);
        Assert.Equal(Worm.StartHealth - damage, world.Worms[0].Health);
    }

    [Fact]
    public void A_worm_that_is_already_fast_lands_harder_from_the_same_height()
    {
        var slow = CreateWorld(cells: 70);
        var fast = CreateWorld(cells: 140);
        while (fast.Worms[0].Position.Y < slow.Worms[0].Position.Y)
        {
            fast.Step(PlayerInput.None);
        }

        Assert.True(FallToTheGround(fast) > FallToTheGround(slow));
    }

    [Fact]
    public void Falls_do_not_hurt_unless_the_rule_is_on()
    {
        var world = CreateWorld(cells: 250, fallsHurt: false);

        Assert.Equal(0, FallToTheGround(world));
        Assert.Equal(Worm.StartHealth, world.Worms[0].Health);
    }

    [Fact]
    public void The_highest_jump_does_not_hurt()
    {
        var world = CreateWorld(cells: 0);
        var worm = world.Worms[0];
        worm.Take(PowerUp.HigherJumps);
        worm.Take(PowerUp.HigherJumps);
        world.Step(PlayerInput.None);
        world.Step(PlayerInput.Jump);
        Assert.True(worm.Velocity.Y < 0);

        Assert.Equal(0, FallToTheGround(world));
    }

    [Fact]
    public void A_rope_takes_the_speed_out_of_a_fall()
    {
        var world = CreateWorld(cells: 200, wallX: 110);
        var worm = world.Worms[0];
        while (worm.Aim < 450)
        {
            world.Step(PlayerInput.AimUp);
        }

        world.Step(PlayerInput.Jump);
        for (var tick = 0; tick < 300; tick++)
        {
            world.Step(PlayerInput.None);
            Assert.DoesNotContain(world.Events, e => e.Kind == GameEventKind.LandedHard);
        }

        Assert.True(worm.Rope!.IsAttached);
    }

    [Fact]
    public void Dying_from_a_fall_counts_as_killing_yourself()
    {
        var world = CreateWorld(cells: 200);
        var worm = world.Worms[0];
        worm.Kills = 3;
        worm.TakeDamage(Worm.StartHealth - 1);

        FallToTheGround(world);

        Assert.False(worm.IsAlive);
        Assert.Equal(2, worm.Kills);
        Assert.Equal(1, worm.Stats.Deaths);
    }

    [Fact]
    public void The_guess_for_a_fall_is_right()
    {
        var world = CreateWorld(cells: 200);
        for (var tick = 0; tick < 20; tick++)
        {
            world.Step(PlayerInput.None);
        }

        var worm = world.Worms[0];
        var guess = worm.FallDamageAfter(FloorY * Units.PerCell - worm.Position.Y);

        Assert.InRange(FallToTheGround(world), guess - 1, guess + 1);
    }

    [Fact]
    public void A_bot_brakes_with_its_rope()
    {
        var world = CreateWorld(cells: 220, wallX: 110);
        var brake = new BotBrake(world);
        var previous = PlayerInput.None;
        for (var tick = 0; tick < 150; tick++)
        {
            previous = brake.Brake(world.Worms[0], PlayerInput.None, previous);
            world.Step(previous);
        }

        Assert.True(world.Worms[0].Health > Worm.StartHealth - 10);
        Assert.NotNull(world.Worms[0].Rope);
    }

    /// <summary>Returns how much the landing hurt.</summary>
    private static int FallToTheGround(World world)
    {
        for (var tick = 0; tick < 200; tick++)
        {
            world.Step(PlayerInput.None);
            if (world.Events.FirstOrDefault(e => e.Kind == GameEventKind.LandedHard) is { Amount: > 0 } landing)
            {
                return landing.Amount;
            }
        }

        return 0;
    }

    /// <summary>With a worm in the air, this far above the ground, and maybe a wall to its right.</summary>
    private static World CreateWorld(int cells, bool fallsHurt = true, int? wallX = null)
    {
        var terrain = TestMaps.RockFloor(width: 200, height: 300, FloorY);
        for (var y = 0; wallX is { } start && y < FloorY; y++)
        {
            for (var x = start; x < terrain.Width; x++)
            {
                terrain[x, y] = Cell.Rock;
            }
        }

        var world = new World(terrain, playerCount: 1, weaponCrates: CrateDrops.None, fallsHurt: fallsHurt);
        world.Worms[0].Respawn(new Vector(80 * Units.PerCell, (FloorY - cells) * Units.PerCell));
        return world;
    }
}
