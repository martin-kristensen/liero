namespace Liero.Core.Tests;

public class WorldTests
{
    [Fact]
    public void Firing_blasts_a_hole_where_the_rocket_hits()
    {
        var world = new World(new Terrain(200, 100, Cell.Dirt), playerCount: 1);
        // The worm starts in a cave with radius 16, so this cell is still dirt.
        Assert.Equal(Cell.Dirt, world.Terrain[118, 45]);

        world.Step(PlayerInput.Fire);
        Assert.Single(world.Projectiles);
        for (var tick = 0; tick < 30; tick++)
        {
            world.Step(PlayerInput.None);
        }

        Assert.Empty(world.Projectiles);
        Assert.Equal(Cell.Air, world.Terrain[118, 45]);
    }

    [Fact]
    public void Holding_fire_shoots_once_per_reload()
    {
        var world = new World(new Terrain(200, 100), playerCount: 1);
        var ids = new HashSet<int>();

        for (var tick = 0; tick < 100; tick++)
        {
            world.Step(PlayerInput.Fire);
            ids.UnionWith(world.Projectiles.Select(projectile => projectile.Id));
        }

        Assert.Equal(3, ids.Count);
    }

    [Fact]
    public void Same_seed_and_inputs_give_the_same_game()
    {
        var first = new World(seed: 42, playerCount: 2);
        var second = new World(seed: 42, playerCount: 2);
        var random = new SeededRandom(7);

        for (var tick = 0; tick < 1800; tick++)
        {
            var one = (PlayerInput)random.Next(0, 128);
            var two = (PlayerInput)random.Next(0, 128);
            first.Step(one, two);
            second.Step(one, two);
        }

        Assert.Equal(first.GetChecksum(), second.GetChecksum());
        Assert.NotEqual(first.GetChecksum(), new World(seed: 42, playerCount: 2).GetChecksum());
    }

    [Fact]
    public void Different_seeds_give_different_maps()
    {
        Assert.NotEqual(new World(1, 1).GetChecksum(), new World(2, 1).GetChecksum());
    }
}
