namespace Liero.Core.Tests;

public class GrasshopperTests
{
    private const int FloorY = 180;

    [Fact]
    public void It_explodes_five_times_on_its_way()
    {
        var explosions = ExplosionsOf(CreateWorld(distance: -100));

        Assert.Equal(Weapon.Grasshopper.Hops, explosions.Count);
        Assert.All(
            explosions.Zip(explosions.Skip(1), (first, second) => second.X - first.X),
            hop => Assert.InRange(hop, 2 * Worm.Height, 5 * Worm.Height));
    }

    [Fact]
    public void A_wall_turns_it_around()
    {
        var world = CreateWorld(distance: -100);
        var wall = Units.ToCell(world.Worms[0].Position.X) + 90;
        for (var y = 0; y < FloorY; y++)
        {
            for (var x = wall; x < wall + 10; x++)
            {
                world.Terrain[x, y] = Cell.Rock;
            }
        }

        var explosions = ExplosionsOf(world);

        Assert.Equal(Weapon.Grasshopper.Hops, explosions.Count);
        Assert.True(explosions[^1].X < explosions.Max(place => place.X) - Worm.Height);
    }

    [Fact]
    public void A_direct_hit_hurts_once_and_then_it_hops_on()
    {
        var world = CreateWorld(distance: 30);
        var hurt = new List<int>();
        var explosions = 0;
        Run(world, PlayerInput.Fire, 1);
        for (var tick = 0; tick < 400; tick++)
        {
            Run(world, PlayerInput.None, 1);
            hurt.AddRange(world.Events
                .Where(gameEvent => gameEvent.Kind == GameEventKind.WormHurt && gameEvent.Worm == world.Worms[1])
                .Select(gameEvent => gameEvent.Amount));
            explosions += world.Events.Count(gameEvent => gameEvent.Kind == GameEventKind.Exploded);
        }

        Assert.InRange(hurt[0], 25, 40);
        Assert.True(world.Worms[1].IsAlive);
        Assert.Equal(Weapon.Grasshopper.Hops, explosions);
    }

    [Fact]
    public void A_bot_can_hit_with_it()
    {
        var world = CreateWorld(distance: 90);

        var shot = BotSights.Find(world.Terrain, world.Clouds, world.Worms[0], world.Worms[1], Weapon.Grasshopper);

        Assert.NotNull(shot);
    }

    private static List<Vector> ExplosionsOf(World world)
    {
        var places = new List<Vector>();
        Run(world, PlayerInput.Fire, 1);
        for (var tick = 0; tick < 500; tick++)
        {
            Run(world, PlayerInput.None, 1);
            places.AddRange(world.Events
                .Where(gameEvent => gameEvent.Kind == GameEventKind.Exploded)
                .Select(gameEvent => gameEvent.Position));
        }

        Assert.Empty(world.Projectiles);
        return places;
    }

    private static World CreateWorld(int distance)
    {
        var world = new World(
            TestMaps.RockFloor(width: 900, height: 200, FloorY),
            playerCount: 2,
            startingWeapons: [Weapon.Grasshopper],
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
