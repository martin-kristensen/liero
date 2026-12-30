using System.Diagnostics;
using Liero.Core.Network;

namespace Liero.Core.Tests;

public class NetworkTests
{
    private const int Delay = 3;

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 30)]
    [InlineData(6, 50)]
    public void Computers_play_the_same_match_even_when_packets_are_slow_lost_and_out_of_order(int slowest, int lostPercent)
    {
        var match = new Match(owners: [0, 1, 2, HostTurns.Bot], slowest, lostPercent);

        match.Run(ticks: 1500);

        var played = match.Computers.Min(computer => computer.World.Tick);
        Assert.True(played > 250, $"Only {played} turns");
        match.Computers.ForEach(computer => computer.PlayUntil(played, match));
        Assert.Single(match.Computers.Select(computer => computer.Checksums[played]).Distinct());
        Assert.Contains(match.Computers[0].World.Worms, worm => worm.Stats.Shots > 0);
    }

    [Fact]
    public void On_a_fast_network_nobody_waits()
    {
        var match = new Match(owners: [0, 1], slowest: 0, lostPercent: 0);

        match.Run(ticks: 600);

        Assert.All(match.Computers, computer => Assert.InRange(computer.World.Tick, 595, 600));
    }

    [Fact]
    public void Everyone_waits_for_a_computer_that_stops()
    {
        var match = new Match(owners: [0, 1, 2], slowest: 0, lostPercent: 0);
        match.Run(ticks: 100);
        match.Computers[1].IsPaused = true;
        match.Run(ticks: 100);

        Assert.All(match.Computers, computer => Assert.InRange(computer.World.Tick, 90, 100 + Delay));
        Assert.Equal([1], ((HostTurns)match.Computers[0].Turns).WaitingFor);

        match.Computers[1].IsPaused = false;
        match.Run(ticks: 100);

        Assert.All(match.Computers, computer => Assert.True(computer.World.Tick > 180));
    }

    [Fact]
    public void Bots_take_over_for_a_computer_that_is_gone_and_the_others_still_agree()
    {
        var match = new Match(owners: [0, 1, 2], slowest: 2, lostPercent: 20);
        match.Run(ticks: 200);

        match.Drop(1);
        match.Run(ticks: 600);

        var played = match.Computers.Min(computer => computer.World.Tick);
        Assert.True(played > 300);
        match.Computers.ForEach(computer => computer.PlayUntil(played, match));
        Assert.Single(match.Computers.Select(computer => computer.Checksums[played]).Distinct());
        Assert.NotNull(match.Computers[0].Bots[1]);
    }

    [Fact]
    public void Packets_that_make_no_sense_are_ignored()
    {
        var host = new HostTurns([0, 1], [1], Delay);
        var guest = new GuestTurns([1], playerCount: 2, Delay);
        var random = new Random(1);
        for (var i = 0; i < 2000; i++)
        {
            var packet = new byte[random.Next(0, 40)];
            random.NextBytes(packet);
            host.Receive(1, packet);
            guest.Receive(packet);
        }

        Assert.False(host.Receive(5, guest.CreatePacket()));
        Assert.InRange(host.Ready, 0, Delay);
    }

    [Fact]
    public void A_map_is_the_same_after_it_was_sent()
    {
        foreach (var size in MapSize.All)
        {
            var terrain = MapGenerator.Create(seed: 4, MapSettings.Default with { Size = size });

            var packed = TerrainPacker.Pack(terrain);

            Assert.True(terrain.LooksLike(TerrainPacker.Unpack(packed)!));
            Assert.True(packed.Length < 60_000, $"{size.Name}: {packed.Length} bytes");
        }
    }

    [Fact]
    public void Something_that_is_not_a_map_is_refused()
    {
        var packed = TerrainPacker.Pack(MapGenerator.Create(seed: 4, MapSettings.Default));

        Assert.Null(TerrainPacker.Unpack([]));
        Assert.Null(TerrainPacker.Unpack([99, 1, 2]));
        Assert.Null(TerrainPacker.Unpack([1, 1, 2, 3, 4, 5]));
        Assert.Null(TerrainPacker.Unpack(packed[..(packed.Length / 2)]));
    }

    [Fact]
    public void The_check_of_the_rules_is_quick()
    {
        var watch = Stopwatch.StartNew();

        Assert.NotEqual(0u, RulesCheck.Value);

        Assert.True(watch.ElapsedMilliseconds < 5000, $"{watch.ElapsedMilliseconds} ms");
    }

    private sealed class Match
    {
        private readonly List<(int At, Action Deliver)> _onTheWay = [];
        private readonly Random _random = new(5);
        private readonly int _slowest;
        private readonly int _lostPercent;
        private int _tick;

        public Match(int[] owners, int slowest, int lostPercent)
        {
            _slowest = slowest;
            _lostPercent = lostPercent;
            var guests = owners.Where(owner => owner > 0).Distinct().ToList();
            Computers.Add(new Computer(0, new HostTurns(owners, guests, Delay), owners));
            Computers.AddRange(guests.Select(guest => new Computer(
                guest,
                new GuestTurns(Enumerable.Range(0, owners.Length).Where(player => owners[player] == guest), owners.Length, Delay),
                owners)));
        }

        public List<Computer> Computers { get; } = [];

        public void Drop(int guest)
        {
            ((HostTurns)Computers[0].Turns).Drop(guest);
            Computers.RemoveAll(computer => computer.Number == guest);
        }

        public void Run(int ticks)
        {
            for (var i = 0; i < ticks; i++)
            {
                _tick++;
                Deliver();
                Computers.ForEach(computer => computer.Play());
                Exchange();
            }
        }

        public void Exchange()
        {
            var host = (HostTurns)Computers[0].Turns;
            foreach (var computer in Computers.Skip(1))
            {
                var guest = (GuestTurns)computer.Turns;
                var toGuest = host.PacketFor(computer.Number);
                var toHost = guest.CreatePacket();
                Send(() => guest.Receive(toGuest));
                Send(() => host.Receive(computer.Number, toHost));
            }
        }

        private void Send(Action deliver)
        {
            if (_random.Next(100) >= _lostPercent)
            {
                _onTheWay.Add((_tick + 1 + _random.Next(_slowest + 1), deliver));
            }
        }

        private void Deliver()
        {
            var arrived = _onTheWay.Where(packet => packet.At <= _tick).ToList();
            _onTheWay.RemoveAll(packet => packet.At <= _tick);
            arrived.ForEach(packet => packet.Deliver());
        }
    }

    private sealed class Computer(int number, ITurns turns, int[] owners)
    {
        private readonly Random _random = new(number);
        private readonly int _own = owners.Count(owner => owner == number);

        public int Number => number;

        public ITurns Turns => turns;

        public bool IsPaused { get; set; }

        public World World { get; } = new(seed: 9, owners.Length, map: MapSettings.Default with { Size = MapSize.ExtraSmall });

        public Bot?[] Bots { get; } = new Bot?[owners.Length];

        public Dictionary<int, uint> Checksums { get; } = [];

        public void Play()
        {
            if (IsPaused || !turns.TryTake(out var turn))
            {
                return;
            }

            var inputs = new PlayerInput[owners.Length];
            for (var player = 0; player < owners.Length; player++)
            {
                if (turn.IsBot(player))
                {
                    Bots[player] ??= new Bot(World, player, BotLevel.Hard, seed: (uint)player);
                }

                inputs[player] = Bots[player]?.Think() ?? turn.Inputs[player];
            }

            World.Step(inputs);
            Checksums[World.Tick] = World.GetChecksum();
            if (turns.WantsInputs)
            {
                turns.AddInputs([.. Enumerable.Range(0, _own).Select(_ => (PlayerInput)_random.Next(1024))]);
            }
        }

        public void PlayUntil(int tick, Match match)
        {
            for (var i = 0; i < 1000 && World.Tick < tick; i++)
            {
                match.Run(ticks: 1);
            }
        }
    }
}
