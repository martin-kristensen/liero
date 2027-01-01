namespace Liero.Core.Tests;

public class TeamBotTests
{
    [Theory]
    [InlineData(GameMode.Normal, false)]
    [InlineData(GameMode.Normal, true)]
    [InlineData(GameMode.GunGame, false)]
    [InlineData(GameMode.GunGame, true)]
    [InlineData(GameMode.CaptureTheFlag, false)]
    [InlineData(GameMode.CaptureTheFlag, true)]
    public void Two_teams_of_bots_play_until_one_wins(GameMode mode, bool friendlyFire)
    {
        var world = Play(mode, friendlyFire, teams: [0, 0, 1, 1], minutes: 12);

        Assert.NotNull(world.Winner);
    }

    [Fact]
    public void Bots_seldom_kill_their_teammates()
    {
        var world = Play(GameMode.Normal, friendlyFire: true, teams: [0, 0, 1, 1], minutes: 4, killsToWin: 100, lavaPercent: 0);

        var kills = world.Worms.Sum(worm => worm.Kills);
        var deaths = world.Worms.Sum(worm => worm.Stats.Deaths);
        Assert.True(kills > 10 && kills * 100 > deaths * 60, $"{kills} kills and {deaths} deaths");
    }

    private static World Play(GameMode mode, bool friendlyFire, int[] teams, int minutes, int killsToWin = 10, int lavaPercent = 2)
    {
        var world = new World(
            seed: 5,
            teams.Length,
            killsToWin,
            startingWeapons: [Weapon.Magnum, Weapon.Uzi, Weapon.Shotgun, Weapon.Bazooka],
            map: MapSettings.Default with { Size = MapSize.Small, LavaPercent = lavaPercent },
            mode: mode,
            flagsToWin: 2, // Guards are good, so more takes very long.
            teams: [.. teams],
            friendlyFire: friendlyFire);
        var bots = teams
            .Select((team, player) => new Bot(
                world, player, BotLevel.Hard, seed: (uint)player + 1, isGuard: teams.Take(player).Contains(team)))
            .ToList();
        for (var player = 0; player < teams.Length; player++)
        {
            world.SetAimSpeed(player, BotLevel.Hard.AimSpeed);
        }

        for (var tick = 0; tick < minutes * 60 * World.TicksPerSecond && world.Winner == null; tick++)
        {
            world.Step(bots.Select(bot => bot.Think()).ToArray());
        }

        return world;
    }
}
