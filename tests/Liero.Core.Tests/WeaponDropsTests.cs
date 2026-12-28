namespace Liero.Core.Tests;

public class WeaponDropsTests
{
    [Theory]
    [InlineData("None", 0)]
    [InlineData("Rare", 2)]
    [InlineData("Normal", 3)]
    [InlineData("Many", 6)]
    public void Each_choice_has_its_own_most_crates(string choice, int expected)
    {
        var world = CreateWorld(choice, Weapon.AtStart);
        var most = 0;
        for (var tick = 0; tick < 6000; tick++)
        {
            world.Step(PlayerInput.None);
            most = Math.Max(most, world.Crates.Count);
        }

        Assert.Equal(expected, most);
    }

    [Theory]
    [InlineData("Rare", 10, 20)]
    [InlineData("Normal", 5, 10)]
    [InlineData("Many", 2, 4)]
    public void Crates_come_at_their_own_pace(string choice, int firstSeconds, int secondsBetween)
    {
        var world = CreateWorld(choice, Weapon.AtStart);

        AssertNextCrateAfter(world, firstSeconds);
        AssertNextCrateAfter(world, secondsBetween);
    }

    [Theory]
    [InlineData("Rare", 2)]
    [InlineData("Many", 6)]
    public void Worms_without_weapons_find_the_most_crates_from_the_start(string choice, int expected) =>
        Assert.Equal(expected, CreateWorld(choice, []).Crates.Count);

    private static void AssertNextCrateAfter(World world, int seconds)
    {
        var before = world.Crates.Count;
        for (var tick = 1; tick < seconds * World.TicksPerSecond; tick++)
        {
            world.Step(PlayerInput.None);
        }

        Assert.Equal(before, world.Crates.Count);
        world.Step(PlayerInput.None);
        Assert.Equal(before + 1, world.Crates.Count);
    }

    /// <summary>Open air above a floor, where every crate finds a place. The worm stands still in the middle.</summary>
    private static World CreateWorld(string choice, System.Collections.Immutable.ImmutableArray<Weapon> startingWeapons)
    {
        var terrain = new Terrain(400, 100);
        for (var x = 0; x < terrain.Width; x++)
        {
            terrain[x, 99] = Cell.Rock;
        }

        return new World(
            terrain,
            playerCount: 1,
            seed: 7,
            startingWeapons: startingWeapons,
            healthPerCrate: 0,
            weaponDrops: WeaponDrops.All.Single(drops => drops.Name == choice));
    }
}
