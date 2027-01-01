namespace Liero.Core.Tests;

public class BouncingGunsTests
{
    private const int FloorY = 80;
    private const int WallDistance = 40;

    [Fact]
    public void A_ricochet_bullet_breaks_the_ground_only_after_one_bounce()
    {
        // Fired from high up, so it flies over the worm when it comes back.
        var world = CreateWorld(Weapon.RicochetRifle, Cell.Dirt);
        world.Worms[0].Respawn(world.Worms[0].Position with { Y = FloorY / 2 * Units.PerCell });
        world.Step(PlayerInput.Fire, PlayerInput.None);
        var bullet = Assert.Single(world.Projectiles);
        var dirt = CountDirt(world);

        RunUntil(world, () => bullet.Velocity.X < 0);
        Assert.Contains(world.Events, e => e.Kind == GameEventKind.Bounced);
        Assert.Equal(dirt, CountDirt(world));

        RunUntil(world, () => world.Projectiles.Count == 0);
        Assert.Contains(world.Events, e => e.Kind == GameEventKind.Exploded);
    }

    [Theory]
    [InlineData(nameof(Weapon.RicochetRifle))]
    [InlineData(nameof(Weapon.Zapper))]
    public void A_bounced_shot_hits_the_worm_that_fired_it(string name)
    {
        var weapon = Get(name);
        var world = CreateWorld(weapon);
        world.Step(PlayerInput.Fire, PlayerInput.None);

        RunUntil(world, () => world.Worms[0].Health < Worm.StartHealth);

        Assert.Equal(Worm.StartHealth - weapon.HitDamage, world.Worms[0].Health);
        Assert.Empty(world.Projectiles);
    }

    [Theory]
    [InlineData(nameof(Weapon.RicochetRifle))]
    [InlineData(nameof(Weapon.Zapper))]
    [InlineData(nameof(Weapon.SpikeBalls))]
    public void Firing_at_your_own_feet_is_safe_at_first(string name)
    {
        var world = CreateWorld(Get(name));
        for (var tick = 0; tick < 80; tick++)
        {
            world.Step(PlayerInput.AimDown, PlayerInput.None);
        }

        world.Step(PlayerInput.Fire, PlayerInput.None);
        for (var tick = 0; tick < 6; tick++)
        {
            world.Step(PlayerInput.None, PlayerInput.None);
        }

        Assert.Equal(Worm.StartHealth, world.Worms[0].Health);
    }

    [Theory]
    [InlineData(nameof(Weapon.RicochetRifle))]
    [InlineData(nameof(Weapon.Zapper))]
    [InlineData(nameof(Weapon.SpikeBalls))]
    public void They_hurt_the_other_worm(string name)
    {
        var weapon = Get(name);
        var world = CreateWorld(weapon, wall: null);
        world.Worms[1].Respawn(world.Worms[0].Position with { X = world.Worms[0].Position.X + 20 * Units.PerCell });
        world.Step(PlayerInput.Fire, PlayerInput.None);

        RunUntil(world, () => world.Worms[1].Health < Worm.StartHealth);

        Assert.Equal(0, (Worm.StartHealth - world.Worms[1].Health) % weapon.HitDamage);
    }

    [Fact]
    public void The_zapper_flies_straight_keeps_its_speed_and_goes_out_quietly()
    {
        var world = CreateWorld(Weapon.Zapper);

        // Fired from high up, so it flies over the worm when it comes back.
        world.Worms[0].Respawn(world.Worms[0].Position with { Y = FloorY / 2 * Units.PerCell });
        world.Step(PlayerInput.Fire, PlayerInput.None);
        var shot = Assert.Single(world.Projectiles);
        world.Worms[0].Respawn(world.Worms[0].Position with { Y = FloorY * Units.PerCell });
        var height = shot.Position.Y;
        var bounces = 0;

        for (var tick = 1; tick < Weapon.Zapper.Fuse; tick++)
        {
            Assert.Contains(shot, world.Projectiles);
            Assert.Equal(height, shot.Position.Y);
            Assert.Equal(Weapon.Zapper.Speed, Math.Abs(shot.Velocity.X));
            world.Step(PlayerInput.None, PlayerInput.None);
            bounces += world.Events.Count(e => e.Kind == GameEventKind.Bounced);
            Assert.DoesNotContain(world.Events, e => e.Kind == GameEventKind.Exploded);
        }

        Assert.True(bounces > 10, $"{bounces} bounces");
        Assert.Empty(world.Projectiles);
    }

    [Fact]
    public void The_zapper_does_not_get_stuck_in_holes_that_are_one_cell_high()
    {
        for (var ticksOfAiming = 0; ticksOfAiming < 60; ticksOfAiming++)
        {
            var world = CreateWorld(Weapon.Zapper);
            var wall = Units.ToCell(world.Worms[0].Position.X) + WallDistance;
            for (var y = 1; y < FloorY - 1; y += 2)
            {
                for (var x = wall; x < wall + 9; x++)
                {
                    world.Terrain[x, y] = Cell.Air;
                }
            }

            for (var tick = 0; tick < ticksOfAiming; tick++)
            {
                world.Step(PlayerInput.AimUp, PlayerInput.None);
            }

            world.Step(PlayerInput.Fire, PlayerInput.None);
            var bouncesInARow = 0;
            while (world.Projectiles.Count > 0)
            {
                world.Step(PlayerInput.None, PlayerInput.None);
                bouncesInARow = world.Events.Any(e => e.Kind == GameEventKind.Bounced) ? bouncesInARow + 1 : 0;
                Assert.True(bouncesInARow < 20, $"Stuck after aiming for {ticksOfAiming} ticks");
            }
        }
    }

    [Fact]
    public void Spike_balls_come_to_rest_and_then_fade_away()
    {
        var world = CreateWorld(Weapon.SpikeBalls, wall: null);
        world.Step(PlayerInput.Fire, PlayerInput.None);
        Assert.Equal(8, world.Projectiles.Count);
        var balls = world.Projectiles.ToList();

        RunUntil(world, () => balls.All(ball => ball.TicksLeft != null));
        for (var tick = 0; tick < 60; tick++)
        {
            world.Step(PlayerInput.None, PlayerInput.None);
        }

        Assert.All(balls, ball => Assert.InRange(ball.Position.Y, (FloorY - 2) * Units.PerCell, FloorY * Units.PerCell));
        Assert.All(balls, ball => Assert.InRange(Math.Abs(ball.Velocity.X), 0, 50));
        Assert.Equal(8, world.Projectiles.Count);

        RunUntil(world, () => world.Projectiles.Count == 0);
        Assert.Equal(Worm.StartHealth, world.Worms[1].Health);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Spike_balls_on_the_ground_hurt_any_worm_that_steps_on_them(int player)
    {
        var world = CreateWorld(Weapon.SpikeBalls, wall: null);
        world.Step(PlayerInput.Fire, PlayerInput.None);
        var ball = world.Projectiles[0];
        RunUntil(world, () => ball.TicksLeft < Weapon.SpikeBalls.RestTime / 2);
        Assert.Equal(Worm.StartHealth, world.Worms[player].Health);

        world.Worms[player].Respawn(world.Worms[player].Position with { X = ball.Position.X });
        for (var tick = 0; tick < 5; tick++)
        {
            world.Step(PlayerInput.None, PlayerInput.None);
        }

        Assert.True(world.Worms[player].Health <= Worm.StartHealth - Weapon.SpikeBalls.HitDamage);
        Assert.DoesNotContain(ball, world.Projectiles);
    }

    [Fact]
    public void The_same_inputs_give_the_same_game()
    {
        var worlds = Enumerable.Range(0, 2)
            .Select(_ => new World(
                seed: 3, playerCount: 2, startingWeapons: [Weapon.RicochetRifle, Weapon.Zapper, Weapon.SpikeBalls]))
            .ToList();
        var buttons = new Random(4);
        for (var tick = 0; tick < 3000; tick++)
        {
            var first = (PlayerInput)buttons.Next(1024) | PlayerInput.Fire;
            var second = (PlayerInput)buttons.Next(1024);
            worlds.ForEach(world => world.Step(first, second));
        }

        Assert.Equal(worlds[0].GetChecksum(), worlds[1].GetChecksum());
    }

    private static Weapon Get(string name) => (Weapon)typeof(Weapon).GetField(name)!.GetValue(null)!;

    private static int CountDirt(World world)
    {
        var dirt = 0;
        foreach (var cell in world.Terrain.Cells)
        {
            dirt += cell == Cell.Dirt ? 1 : 0;
        }

        return dirt;
    }

    private static void RunUntil(World world, Func<bool> isDone)
    {
        for (var tick = 0; tick < 600; tick++)
        {
            world.Step(PlayerInput.None, PlayerInput.None);
            if (isDone())
            {
                return;
            }
        }

        Assert.Fail("It never happened.");
    }

    /// <summary>The first worm stands on a rock floor with a wall on each side of it, facing right.</summary>
    private static World CreateWorld(Weapon weapon, Cell? wall = Cell.Rock)
    {
        var world = new World(
            TestMaps.RockFloor(width: 600, height: 100, FloorY),
            playerCount: 2,
            startingWeapons: [weapon],
            crateWeapons: [],
            healthCrates: new CrateDrops(Max: 0, Seconds: 20),
            powerUpCrates: new CrateDrops(Max: 0, Seconds: 20));
        for (var tick = 0; tick < 120; tick++)
        {
            world.Step(PlayerInput.None, PlayerInput.None);
        }

        var middle = Units.ToCell(world.Worms[0].Position.X);
        for (var y = 0; y < FloorY && wall is { } ground; y++)
        {
            for (var thickness = 0; thickness < 10; thickness++)
            {
                world.Terrain[middle - WallDistance - thickness, y] = ground;
                world.Terrain[middle + WallDistance + thickness, y] = ground;
            }
        }

        return world;
    }
}
