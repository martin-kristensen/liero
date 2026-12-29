namespace Liero.Core.Tests;

public class GameEventTests
{
    [Fact]
    public void A_shot_and_its_explosion_are_reported_once()
    {
        var world = new World(new Terrain(200, 100, Cell.Dirt), playerCount: 1);
        var events = new List<GameEvent>();

        Step(world, PlayerInput.Fire, events);
        for (var tick = 0; tick < 30; tick++)
        {
            Step(world, PlayerInput.None, events);
        }

        Assert.Equal(Weapon.MachineGun, Assert.Single(events, e => e.Kind == GameEventKind.ShotFired).Weapon);
        var explosion = Assert.Single(events, e => e.Kind == GameEventKind.Exploded);
        Assert.InRange(explosion.Amount, 10, 60);
    }

    [Fact]
    public void Jumping_throwing_the_rope_and_hooking_are_reported_in_order()
    {
        var world = new World(new Terrain(200, 100, Cell.Dirt), playerCount: 1);
        var events = new List<GameEvent>();
        Step(world, PlayerInput.AimUp, events, ticks: 60);
        events.Clear();

        Step(world, PlayerInput.Jump, events);
        Step(world, PlayerInput.None, events);
        Step(world, PlayerInput.Jump, events);
        Step(world, PlayerInput.None, events, ticks: 20);

        Assert.Equal(
            [GameEventKind.Jumped, GameEventKind.RopeThrown, GameEventKind.RopeAttached],
            events.Select(e => e.Kind));
        Assert.Same(world.Worms[0], events[0].Worm);
    }

    [Fact]
    public void Winning_is_reported_once_and_then_nothing_more_happens()
    {
        var terrain = new Terrain(200, 100);
        for (var x = 0; x < terrain.Width; x++)
        {
            terrain[x, 80] = Cell.Rock;
        }

        var world = new World(terrain, playerCount: 2, killsToWin: 1);
        var events = new List<GameEvent>();
        for (var tick = 0; tick < 100; tick++)
        {
            world.Step(PlayerInput.None, PlayerInput.None);
        }

        for (var tick = 0; tick < 600; tick++)
        {
            world.Step(PlayerInput.Fire, PlayerInput.None);
            events.AddRange(world.Events);
        }

        Assert.Same(world.Worms[0], world.Winner);
        Assert.Single(events, e => e.Kind == GameEventKind.WormDied);
        Assert.Single(events, e => e.Kind == GameEventKind.RoundWon);
        Assert.InRange(events.Where(e => e.Kind == GameEventKind.WormHurt).Sum(e => e.Amount), Worm.StartHealth, Worm.StartHealth + 5);
        Assert.Empty(world.Events);

        // The first worm shoots to the right, and the splatter of the second flies the same way.
        Assert.True(events.Single(e => e.Kind == GameEventKind.WormDied).HitDirection.X > 0);
    }

    private static void Step(World world, PlayerInput input, List<GameEvent> events, int ticks = 1)
    {
        for (var tick = 0; tick < ticks; tick++)
        {
            world.Step(input);
            events.AddRange(world.Events);
        }
    }
}
