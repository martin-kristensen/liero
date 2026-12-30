namespace Liero.Core.Tests;

public class FourPlayerTests
{
    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    public void Everyone_starts_apart_from_the_others_on_the_smallest_map(int players)
    {
        var world = new World(seed: 1, players, map: MapSettings.Default with { Size = MapSize.ExtraSmall });

        var closest = world.Worms
            .SelectMany(worm => world.Worms.Where(other => other != worm).Select(other => other.Center.DistanceTo(worm.Center)))
            .Min();

        Assert.True(closest > 2 * World.SpawnRadius * Units.PerCell);
    }

    [Theory]
    [InlineData(GameMode.Normal)]
    [InlineData(GameMode.GunGame)]
    public void Four_bots_fight_the_same_way_every_time(GameMode mode)
    {
        var first = Play(mode);
        var second = Play(mode);

        Assert.Equal(first.GetChecksum(), second.GetChecksum());
        Assert.Equal(4, first.Worms.Count);
        Assert.True(first.Worms.Count(worm => worm.Stats.DamageDealt > 0) >= 2);
    }

    private static World Play(GameMode mode)
    {
        var world = new World(seed: 3, playerCount: 4, map: MapSettings.Default with { Size = MapSize.ExtraSmall }, mode: mode);
        var bots = Enumerable.Range(0, 4).Select(player => new Bot(world, player, BotLevel.Normal, seed: (uint)player)).ToList();
        for (var tick = 0; tick < 40 * World.TicksPerSecond && world.Winner == null; tick++)
        {
            world.Step(bots.Select(bot => bot.Think()).ToArray());
        }

        return world;
    }
}
