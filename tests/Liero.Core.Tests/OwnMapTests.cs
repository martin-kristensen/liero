namespace Liero.Core.Tests;

public class OwnMapTests
{
    /// <summary>Players can build anything, also maps with nothing but one kind of ground.</summary>
    [Theory]
    [InlineData(Cell.Air)]
    [InlineData(Cell.Dirt)]
    [InlineData(Cell.Rock)]
    public void Any_map_can_be_played(Cell everywhere)
    {
        var terrain = new Terrain(MapSize.Small.Width, MapSize.Small.Height, everywhere);
        MapGenerator.AddBorder(terrain);
        var world = new World(terrain, playerCount: 2, startingWeapons: []);

        for (var tick = 0; tick < 3000; tick++)
        {
            if (tick % 500 == 0)
            {
                world.Worms[0].TakeDamage(1000);
            }

            world.Step(PlayerInput.Fire | PlayerInput.Right, PlayerInput.Jump | PlayerInput.Left);
        }

        Assert.All(world.Worms, worm => Assert.True(terrain.HasRoom(worm.Position, Worm.Width, Worm.Height)));
    }
}
