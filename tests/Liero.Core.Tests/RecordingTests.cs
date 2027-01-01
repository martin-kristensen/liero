namespace Liero.Core.Tests;

public class RecordingTests
{
    private const int Ticks = 1800;

    private static readonly CrateDrops ManyCrates = new(Max: 5, Seconds: 2);

    [Theory]
    [InlineData(GameMode.Normal)]
    [InlineData(GameMode.GunGame)]
    [InlineData(GameMode.CaptureTheFlag)]
    public void It_plays_the_same_round_again_with_all_kinds_of_random_crates(GameMode mode)
    {
        var (recording, checksums, events) = Record(mode);

        var replay = recording.PlayUntil(0);

        for (var tick = 0; tick < recording.Length; tick++)
        {
            recording.PlayTick(replay);
            Assert.Equal(checksums[tick], replay.GetChecksum());
            Assert.Equal(events[tick], Kinds(replay));
        }

        if (mode == GameMode.Normal)
        {
            var happened = events.SelectMany(kinds => kinds).ToHashSet();
            Assert.Contains(GameEventKind.WeaponPickedUp, happened);
            Assert.Contains(GameEventKind.HealthPickedUp, happened);
            Assert.Contains(GameEventKind.PowerUpPickedUp, happened);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(Ticks / 2)]
    [InlineData(Ticks)]
    public void It_can_start_anywhere(int tick)
    {
        var (recording, checksums, _) = Record(GameMode.Normal);

        var replay = recording.PlayUntil(tick);

        Assert.Equal(tick, replay.Tick);
        Assert.Equal(checksums[tick - 1], replay.GetChecksum());
    }

    [Fact]
    public void It_ends_with_the_same_winner_and_then_stands_still()
    {
        var recording = new Recording(() => CreateWorld(GameMode.Normal, killsToWin: 1));
        var bots = CreateBots(recording.World);
        while (recording.World.Winner == null && recording.World.Tick < 20000)
        {
            recording.Step(bots.Select(bot => bot.Think()).ToArray());
        }

        recording.Step(PlayerInput.Fire, PlayerInput.Fire, PlayerInput.Fire);
        var replay = recording.PlayUntil(recording.Length - 1);
        Assert.Null(replay.Winner);
        recording.PlayTick(replay);
        Assert.Contains(replay.Events, e => e.Kind == GameEventKind.RoundWon);
        recording.PlayTick(replay);

        Assert.Empty(replay.Events);
        Assert.Equal(recording.World.Tick, recording.Length);
        Assert.Equal(recording.World.GetChecksum(), replay.GetChecksum());
    }

    [Fact]
    public void It_is_the_same_after_it_was_packed_and_is_small()
    {
        var (recording, checksums, _) = Record(GameMode.Normal);

        var packed = recording.Pack();
        var unpacked = Recording.Unpack(packed, () => CreateWorld(GameMode.Normal, killsToWin: 99))!;

        Assert.Equal(recording.Length, unpacked.Length);
        Assert.Equal(checksums[^1], unpacked.PlayUntil(unpacked.Length).GetChecksum());
        Assert.InRange(packed.Length, 1, 5000);
    }

    [Fact]
    public void It_refuses_what_is_not_a_recording()
    {
        var (recording, _, _) = Record(GameMode.Normal);
        var packed = recording.Pack();

        Assert.Null(Unpack([]));
        Assert.Null(Unpack([1, 2, 3, 4, 5, 6, 7, 8]));
        Assert.Null(Unpack(packed[..(packed.Length / 2)]));

        static Recording? Unpack(byte[] bytes) =>
            Recording.Unpack(bytes, () => CreateWorld(GameMode.Normal, killsToWin: 99));
    }

    private static (Recording Recording, List<uint> Checksums, List<GameEventKind[]> Events) Record(GameMode mode)
    {
        var recording = new Recording(() => CreateWorld(mode, killsToWin: 99));
        var bots = CreateBots(recording.World);
        var checksums = new List<uint>();
        var events = new List<GameEventKind[]>();
        for (var tick = 0; tick < Ticks && recording.World.Winner == null; tick++)
        {
            if (tick % 300 == 0)
            {
                recording.SetAimSpeed(1, AimSpeed.All[tick / 300 % AimSpeed.All.Length]);
            }

            recording.Step(bots.Select(bot => bot.Think()).ToArray());
            checksums.Add(recording.World.GetChecksum());
            events.Add(Kinds(recording.World));
        }

        return (recording, checksums, events);
    }

    private static List<Bot> CreateBots(World world) =>
        [.. Enumerable.Range(0, 3).Select(player => new Bot(world, player, BotLevel.Hard, (uint)player))];

    private static World CreateWorld(GameMode mode, int killsToWin) => new(
        seed: 3,
        playerCount: 3,
        killsToWin,
        weaponCrates: ManyCrates,
        healthCrates: ManyCrates,
        powerUpCrates: ManyCrates,
        cratesCanBreak: true,
        map: MapSettings.Default with { Size = MapSize.ExtraSmall },
        mode: mode,
        weaponsOnDeath: WeaponsOnDeath.LoseOne);

    private static GameEventKind[] Kinds(World world) => [.. world.Events.Select(e => e.Kind)];
}
