namespace Liero.Core.Tests;

public class BotTests
{
    private const int Minute = 60 * World.TicksPerSecond;

    public static TheoryData<string> Levels => [.. BotLevel.All.Select(level => level.Name)];

    [Theory]
    [MemberData(nameof(Levels))]
    public void A_bot_finds_and_kills_a_worm_that_stands_still_somewhere_else_on_the_map(string levelName)
    {
        var level = BotLevel.All.Single(level => level.Name == levelName);
        var world = new World(seed: 4, playerCount: 2, killsToWin: 1, map: new MapSettings(MapSize.Medium, 95, 5));
        var bot = new Bot(world, player: 0, level, seed: 1);

        for (var tick = 0; tick < 2 * Minute && world.Winner == null; tick++)
        {
            world.Step(bot.Think(), PlayerInput.None);
        }

        Assert.Equal(world.Worms[0], world.Winner);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 2)]
    public void A_better_bot_gets_more_kills(int worse, int better)
    {
        var worseKills = 0;
        var betterKills = 0;
        for (uint seed = 1; seed <= 4; seed++)
        {
            // They swap places, so neither has the better start.
            var isSwapped = seed % 2 == 0;
            var levels = isSwapped ? (better, worse) : (worse, better);
            var world = Fight(seed, levels, Minute, Weapon.All);
            worseKills += world.Worms[isSwapped ? 1 : 0].Kills;
            betterKills += world.Worms[isSwapped ? 0 : 1].Kills;
        }

        Assert.True(betterKills > worseKills, $"{betterKills} kills against {worseKills}");
    }

    [Fact]
    public void Bots_without_weapons_find_some()
    {
        var world = Fight(seed: 2, levels: (1, 1), ticks: Minute, startingWeapons: []);

        Assert.All(world.Worms, worm => Assert.NotNull(worm.Stats.MostUsedWeapon));
    }

    [Fact]
    public void The_same_seeds_give_the_same_fight()
    {
        var first = Fight(seed: 3, levels: (0, 2), ticks: Minute, Weapon.All);
        var second = Fight(seed: 3, levels: (0, 2), ticks: Minute, Weapon.All);

        Assert.Equal(first.GetChecksum(), second.GetChecksum());
    }

    [Fact]
    public void Thinking_does_not_change_the_world()
    {
        var world = new World(seed: 5, playerCount: 2, startingWeapons: Weapon.All);
        var bot = new Bot(world, player: 0, BotLevel.Hard, seed: 1);
        for (var tick = 0; tick < 20 * World.TicksPerSecond; tick++)
        {
            var before = world.GetChecksum();
            var input = bot.Think();
            Assert.Equal(before, world.GetChecksum());
            world.Step(input, PlayerInput.None);
        }
    }

    [Theory]
    [InlineData(100, 0, 0)]
    [InlineData(-100, 0, 0)]
    [InlineData(100, -100, 450)]
    [InlineData(-100, 100, -450)]
    [InlineData(0, -100, 900)]
    [InlineData(0, 100, -900)]
    public void Steepness_is_the_way_a_worm_must_aim(int x, int y, int expected)
    {
        Assert.InRange(new Vector(x, y).Steepness(), expected - 5, expected + 5);
    }

    private static World Fight(
        uint seed, (int First, int Second) levels, int ticks,
        System.Collections.Immutable.ImmutableArray<Weapon> startingWeapons)
    {
        var world = new World(seed, playerCount: 2, killsToWin: 1000, startingWeapons: startingWeapons);
        var first = new Bot(world, player: 0, BotLevel.All[levels.First], seed);
        var second = new Bot(world, player: 1, BotLevel.All[levels.Second], seed + 1);
        for (var tick = 0; tick < ticks; tick++)
        {
            world.Step(first.Think(), second.Think());
        }

        return world;
    }
}
