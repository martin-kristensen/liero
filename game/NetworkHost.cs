using System.Collections.Generic;
using System.Linq;
using Godot;
using Liero.Core;
using Liero.Core.Network;

namespace Liero.Game;

/// <summary>The computer that hosts a game. It decides who plays which worm, and puts the turns together.</summary>
public sealed class NetworkHost : NetworkSide
{
    /// <summary>At 60 ticks per second this is 0.05 seconds, which is hard to notice.</summary>
    private const int Delay = 3;

    private const int MostGuests = 7;
    private const int MostPeoplePerGuest = 4;

    private readonly GameBeacon _beacon = new();

    /// <summary>In the order they came. The key is the id of the connection.</summary>
    private readonly Dictionary<ulong, Guest> _guests = [];

    private readonly Dictionary<int, uint> _checksums = [];
    private int _nextNumber = HostTurns.Host + 1;
    private int _rounds;

    /// <summary>The number of the computer that paused the match.</summary>
    private int _pausedBy;

    private sealed class Guest(int number, ENetPacketPeer peer, string computer)
    {
        public int Number => number;

        public ENetPacketPeer Peer => peer;

        public string Computer => computer;

        public List<PlayerSettings> People { get; set; } = [];

        /// <summary>Those that the host has not got to yet. By tick.</summary>
        public Dictionary<int, uint> Checksums { get; } = [];
    }

    private NetworkHost()
    {
    }

    public override bool IsHost => true;

    public override string WaitingFor
    {
        get
        {
            var late = (Turns as HostTurns)?.WaitingFor.ToHashSet() ?? [];
            return string.Join(" and ", late.Select(NameOf));
        }
    }

    /// <summary>Returns null if it does not work, mostly because the game already hosts in another window.</summary>
    public static NetworkHost? Open()
    {
        var host = new NetworkHost();
        if (host.Connection.CreateHostBound(Network.ListenAddress, GamePort, MostGuests, Channels) != Error.Ok)
        {
            host.Dispose();
            return null;
        }

        host.PeopleChanged();
        return host;
    }

    public override void Poll(double delta)
    {
        base.Poll(delta);
        _beacon.Poll(Network.ComputerName, GameSettings.NetworkPeople + _guests.Values.Sum(guest => guest.People.Count), Match != null);
    }

    public override void PeopleChanged()
    {
        // During a round, nobody can change anything.
        if (Match != null)
        {
            return;
        }

        Lobby = CreateLobby(HostTurns.Host);
        foreach (var guest in _guests.Values)
        {
            Send(guest.Peer, MessageKind.Lobby, Lobby with { You = guest.Number });
        }

        RaiseLobbyChanged();
    }

    public override void SwitchTeam(int seat)
    {
        if (Match == null && seat >= 0 && seat < Lobby!.Seats.Length && FindPlayer(Lobby.Seats[seat]) is { } player)
        {
            player.TeamIndex = 1 - player.TeamIndex;
            PeopleChanged();
        }
    }

    public void StartRound()
    {
        Match = null;
        PeopleChanged();
        _rounds++;
        _checksums.Clear();
        var seed = GD.Randi();
        Match = new MatchStart(_rounds, seed, Delay, TerrainPacker.Pack(GameSettings.CreateMap(seed)), Lobby!);
        Turns = new HostTurns(Lobby!.Seats.Select(seat => seat.Owner), _guests.Values.Select(guest => guest.Number), Delay);
        foreach (var guest in _guests.Values)
        {
            guest.Checksums.Clear();
            Send(guest.Peer, MessageKind.Start, Match with { Lobby = Lobby with { You = guest.Number } });
        }

        RaiseMatchStarted();
    }

    public override void Ask(PauseRequest request) => SetPause(HostTurns.Host, request);

    public override void EndMatch() => EndMatch("");

    public override void SendTurns()
    {
        if (Turns is not HostTurns turns)
        {
            return;
        }

        foreach (var guest in _guests.Values)
        {
            SendTurns(guest.Peer, turns.PacketFor(guest.Number));
        }

        Connection.Flush();
    }

    public override void Compare(WorldChecksum checksum)
    {
        if (checksum.Round != Match?.Round)
        {
            return;
        }

        _checksums[checksum.Tick] = checksum.Value;
        foreach (var guest in _guests.Values.ToList())
        {
            Compare(guest, checksum.Tick);
        }
    }

    public override void Dispose()
    {
        foreach (var guest in _guests.Values)
        {
            guest.Peer.PeerDisconnect();
        }

        Connection.Flush();
        _beacon.Dispose();
        base.Dispose();
    }

    protected override void OnConnected(ENetPacketPeer peer)
    {
        // It is a guest when it has said hello.
    }

    protected override void OnDisconnected(ENetPacketPeer peer)
    {
        if (!_guests.Remove(peer.GetInstanceId(), out var guest))
        {
            return;
        }

        if (Turns is HostTurns turns)
        {
            turns.Drop(guest.Number);
            var worms = Match!.Lobby.Seats.Count(seat => seat.Owner == guest.Number);
            Tell($"{NameOf(guest.Number, guest.Computer)} left.{worms switch { 0 => "", 1 => " A bot takes over.", _ => " Bots take over." }}");

            // People leave from the pause menu, and then the others want to go on.
            if (_pausedBy == guest.Number)
            {
                SetPause(guest.Number, new PauseRequest(IsPaused: false, HasLostGamepad: false));
            }
        }

        PeopleChanged();
    }

    protected override void OnMessage(ENetPacketPeer peer, MessageKind kind, byte[] message)
    {
        if (!_guests.TryGetValue(peer.GetInstanceId(), out var guest))
        {
            if (kind == MessageKind.Hello)
            {
                Welcome(peer, Message.Read<Hello>(message));
            }

            return;
        }

        switch (kind)
        {
            case MessageKind.People when Message.Read<Person[]>(message) is { } people:
                SetPeople(guest, people);
                PeopleChanged();
                break;
            case MessageKind.SwitchTeam when Match == null && Message.Read<Seat>(message) is { } seat:
                // Only their own worms, whatever number they say.
                SwitchTeam(System.Array.FindIndex(
                    Lobby!.Seats, other => other.Owner == guest.Number && other.Slot == seat.Slot));
                break;
            case MessageKind.Checksum when Message.Read<WorldChecksum>(message) is { } checksum
                && checksum.Round == Match?.Round:
                guest.Checksums[checksum.Tick] = checksum.Value;
                Compare(guest, checksum.Tick);
                break;
            case MessageKind.AskForPause when Message.Read<PauseRequest>(message) is { } request:
                SetPause(guest.Number, request);
                break;
        }
    }

    /// <summary>The people on a computer in the match, since they know each other's names better than those of the computers.</summary>
    private string NameOf(int number) => NameOf(number, "someone");

    private string NameOf(int number, string otherwise)
    {
        var names = Match?.Lobby.Seats.Where(seat => seat.Owner == number).Select(seat => seat.Person.Name).ToList() ?? [];
        return names.Count > 0 ? string.Join(" and ", names) : otherwise;
    }

    private void SetPause(int number, PauseRequest request)
    {
        if (Match == null || request.IsPaused == Pause.IsPaused)
        {
            return;
        }

        _pausedBy = number;
        var name = NameOf(number);
        var pause = !request.IsPaused
            ? PauseState.Playing
            : new PauseState(IsPaused: true, request.HasLostGamepad ? $"{name}'s gamepad was unplugged" : $"By {name}");
        foreach (var guest in _guests.Values)
        {
            Send(guest.Peer, MessageKind.Pause, pause);
        }

        ChangePause(pause);
    }

    private void Tell(string news)
    {
        foreach (var guest in _guests.Values)
        {
            Send(guest.Peer, MessageKind.News, news);
        }

        RaiseNews(news);
    }

    protected override void OnTurns(ENetPacketPeer peer, byte[] packet)
    {
        if (_guests.TryGetValue(peer.GetInstanceId(), out var guest) && Turns is HostTurns turns)
        {
            var before = turns.Ready;
            turns.Receive(guest.Number, packet);

            // Pass it on at once, rather than after the next tick.
            if (turns.Ready > before)
            {
                SendTurns();
            }
        }
    }

    private void Welcome(ENetPacketPeer peer, Hello? hello)
    {
        var problem = hello?.People == null || hello.Version != GameVersion.Current
            ? $"That computer has version {GameVersion.Current} of the game. Everyone needs the same one."
            : hello.Rules != RulesCheck.Value
            ? "That computer has the same version of the game, but not the same rules. Copy the game from one to the other."
            : Match != null ? "They are playing right now. Try again when they are done." : null;
        if (problem != null)
        {
            Send(peer, MessageKind.Refused, problem);
            peer.PeerDisconnectLater();
            return;
        }

        var guest = new Guest(_nextNumber++, peer, Network.CleanComputerName(hello!.Computer));
        SetPeople(guest, hello.People);
        _guests.Add(peer.GetInstanceId(), guest);
        PeopleChanged();
    }

    /// <summary>Those who were there already stay in their team. New ones go to the smallest.</summary>
    private void SetPeople(Guest guest, Person[] people)
    {
        var before = guest.People;
        guest.People = [];
        foreach (var person in people.Where(person => person != null).Take(MostPeoplePerGuest))
        {
            var slot = guest.People.Count;
            var team = slot < before.Count ? before[slot].TeamIndex : SmallestTeam(guest);
            guest.People.Add(person.ToPlayer(team));
        }
    }

    private int SmallestTeam(Guest newest)
    {
        var people = LocalPeople.Players.Concat(_guests.Values.Where(guest => guest != newest).Append(newest).SelectMany(guest => guest.People))
            .ToList();
        return people.Count(player => player.TeamIndex == 0) <= people.Count(player => player.TeamIndex == 1) ? 0 : 1;
    }

    private PlayerSettings? FindPlayer(Seat seat) => seat.Owner is HostTurns.Host or HostTurns.Bot
        ? GameSettings.AllPlayers[seat.Slot]
        : _guests.Values.FirstOrDefault(guest => guest.Number == seat.Owner)?.People.ElementAtOrDefault(seat.Slot);

    /// <summary>People come first, in the order they came. Bots get the places that are left.</summary>
    private Lobby CreateLobby(int you)
    {
        var people = LocalPeople.Players.Select((player, slot) => (Owner: HostTurns.Host, Slot: slot, Computer: Network.ComputerName, Player: player))
            .Concat(_guests.Values.SelectMany(guest => guest.People.Select((player, slot) =>
                (Owner: guest.Number, Slot: slot, guest.Computer, Player: player))))
            .ToList();
        if (people.Count > GameSettings.PlayerCount)
        {
            GameSettings.PlayerCount = System.Math.Min(people.Count, GameSettings.AllPlayers.Length);
        }

        var places = GameSettings.Places;
        var bots = Enumerable.Range(0, GameSettings.AllPlayers.Length)
            .Skip(GameSettings.NetworkPeople)
            .Select(slot => (Owner: HostTurns.Bot, Slot: slot, Computer: "", Player: GameSettings.AllPlayers[slot]));
        var seated = people.Concat(bots).Take(places).ToList();

        // Copies, since only the looks in this match change when two are the same.
        var looks = seated
            .Select(seat => Person.From(seat.Player).ToPlayer(seat.Player.TeamIndex, seat.Player.BotLevelIndex))
            .ToArray();
        GameSettings.MakeColorsDifferent(looks);
        GameSettings.MakeTeamsWork(looks);
        for (var i = 0; i < looks.Length; i++)
        {
            seated[i].Player.TeamIndex = looks[i].TeamIndex;
        }

        return new Lobby(
            you,
            Network.ComputerName,
            GameSettings.GetRules(),
            GameSettings.MapDescription,
            [.. seated.Zip(looks, (seat, look) =>
                new Seat(seat.Owner, seat.Slot, seat.Computer, Person.From(look), look.TeamIndex, look.BotLevelIndex))],
            [.. people.Skip(places).Select(person => person.Player.Name)]);
    }

    private void Compare(Guest guest, int tick)
    {
        if (_checksums.TryGetValue(tick, out var own) && guest.Checksums.Remove(tick, out var other)
            && own != other
            && Match != null)
        {
            GD.PushError($"{guest.Computer} has another world at tick {tick}: {other:x} instead of {own:x}");
            EndMatch("The computers did not agree about the match any more, so it had to stop.");
        }
    }

    private void EndMatch(string reason)
    {
        foreach (var guest in _guests.Values)
        {
            Send(guest.Peer, MessageKind.End, reason);
        }

        RaiseMatchEnded(reason);
        PeopleChanged();
    }
}
