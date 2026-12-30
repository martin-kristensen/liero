namespace Liero.Core.Tests;

public class MapSizeTests
{
    [Theory]
    [InlineData("Extra small", 280, 175)]
    [InlineData("Small", 400, 250)]
    [InlineData("Medium", 560, 350)]
    [InlineData("Large", 800, 500)]
    [InlineData("Massive", 1120, 700)]
    public void The_map_has_the_chosen_size_with_rock_all_around(string choice, int width, int height)
    {
        var terrain = new World(seed: 1, playerCount: 2, map: MapSettings.Default with { Size = Find(choice) }).Terrain;

        Assert.Equal((width, height), (terrain.Width, terrain.Height));
        Assert.All(Enumerable.Range(0, width), x => Assert.True(terrain[x, 0] == Cell.Rock && terrain[x, height - 1] == Cell.Rock));
        Assert.All(Enumerable.Range(0, height), y => Assert.True(terrain[0, y] == Cell.Rock && terrain[width - 1, y] == Cell.Rock));
    }

    [Fact]
    public void Bigger_maps_have_as_much_open_space_for_their_size()
    {
        var small = OpenShare(MapSize.Small);
        Assert.InRange(OpenShare(MapSize.Medium), small * 0.8, small * 1.25);
        Assert.InRange(OpenShare(MapSize.Large), small * 0.8, small * 1.25);
        Assert.InRange(OpenShare(MapSize.ExtraSmall), small * 0.8, small * 1.25);
        Assert.InRange(OpenShare(MapSize.Massive), small * 0.8, small * 1.25);
    }

    [Theory]
    [InlineData("Extra small")]
    [InlineData("Medium")]
    [InlineData("Large")]
    [InlineData("Massive")]
    public void The_same_seed_and_inputs_give_the_same_game(string choice)
    {
        var first = new World(seed: 9, playerCount: 2, map: MapSettings.Default with { Size = Find(choice) });
        var second = new World(seed: 9, playerCount: 2, map: MapSettings.Default with { Size = Find(choice) });

        for (var tick = 0; tick < 600; tick++)
        {
            var input = tick % 90 < 45 ? PlayerInput.Right | PlayerInput.Fire : PlayerInput.Left | PlayerInput.Dig;
            first.Step(input, PlayerInput.Fire);
            second.Step(input, PlayerInput.Fire);
        }

        Assert.Equal(first.GetChecksum(), second.GetChecksum());
    }

    private static MapSize Find(string choice) => MapSize.All.Single(size => size.Name == choice);

    /// <summary>The part of the map that is open air, over some maps since they vary.</summary>
    private static double OpenShare(MapSize size) =>
        Enumerable.Range(1, 20).Average(seed =>
        {
            var terrain = MapGenerator.Create((uint)seed, MapSettings.Default with { Size = size });
            var open = 0;
            for (var y = 0; y < terrain.Height; y++)
            {
                for (var x = 0; x < terrain.Width; x++)
                {
                    open += terrain.IsSolid(x, y) ? 0 : 1;
                }
            }

            return (double)open / (terrain.Width * terrain.Height);
        });
}
