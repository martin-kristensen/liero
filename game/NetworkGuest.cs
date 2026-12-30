using System.Linq;
using Godot;
using Liero.Core.Network;

namespace Liero.Game;

/// <summary>A computer that has joined someone else's game.</summary>
public sealed class NetworkGuest : NetworkSide
{
    private const double SecondsToConnect = 5;

    private readonly string _address;
    private ENetPacketPeer? _host;
    private double _waited;
    private bool _isClosed;

    private NetworkGuest(string address) => _address = address;

    public override bool IsHost => false;

    public override string WaitingFor => "the others";

    /// <summary>Returns null if the address makes no sense.</summary>
    public static NetworkGuest? Join(string address)
    {
        var guest = new NetworkGuest(address);
        if (guest.Connection.CreateHost(maxPeers: 1, Channels) == Error.Ok
            && guest.Connection.ConnectToHost(address, GamePort, Channels) is { } host)
        {
            guest._host = host;
            return guest;
        }

        guest.Dispose();
        return null;
    }

    public override void Poll(double delta)
    {
        base.Poll(delta);
        _waited += delta;
        if (Lobby == null && _waited > SecondsToConnect)
        {
            Close($"There is no answer from {_address}. The firewall on that computer may block the game.");
        }
    }

    public override void PeopleChanged()
    {
        if (Lobby != null)
        {
            Send(_host!, MessageKind.People, LocalPeople.Create());
        }
    }

    public override void SwitchTeam(int seat) => Send(_host!, MessageKind.SwitchTeam, Lobby!.Seats[seat]);

    public override void SendTurns()
    {
        if (Turns is GuestTurns turns)
        {
            SendTurns(_host!, turns.CreatePacket());
            Connection.Flush();
        }
    }

    public override void Compare(WorldChecksum checksum) => Send(_host!, MessageKind.Checksum, checksum);

    public override void Ask(PauseRequest request) => Send(_host!, MessageKind.AskForPause, request);

    public override void EndMatch()
    {
    }

    public override void Dispose()
    {
        if (_host is { } host && host.GetState() == ENetPacketPeer.PeerState.Connected)
        {
            host.PeerDisconnect();
            Connection.Flush();
        }

        base.Dispose();
    }

    protected override void OnConnected(ENetPacketPeer peer) =>
        Send(peer, MessageKind.Hello, new Hello(GameVersion.Current, RulesCheck.Value, Network.ComputerName, LocalPeople.Create()));

    protected override void OnDisconnected(ENetPacketPeer peer) => Close("The connection to the host is gone.");

    protected override void OnMessage(ENetPacketPeer peer, MessageKind kind, byte[] message)
    {
        switch (kind)
        {
            case MessageKind.Refused:
                Close(Message.Read<string>(message) ?? "");
                break;
            case MessageKind.Lobby when Message.Read<Lobby>(message) is { } lobby && IsUsable(lobby):
                UseLobby(lobby);
                RaiseLobbyChanged();
                break;
            case MessageKind.Start when Message.Read<MatchStart>(message) is { } match && IsUsable(match.Lobby):
                UseLobby(match.Lobby);
                Match = match;
                var own = Enumerable.Range(0, match.Lobby.Seats.Length)
                    .Where(seat => match.Lobby.Seats[seat].Owner == match.Lobby.You);
                Turns = new GuestTurns(own, match.Lobby.Seats.Length, match.Delay);
                RaiseMatchStarted();
                break;
            case MessageKind.Pause when Message.Read<PauseState>(message) is { } pause:
                ChangePause(pause);
                break;
            case MessageKind.News:
                RaiseNews(Message.Read<string>(message) ?? "");
                break;
            case MessageKind.End:
                RaiseMatchEnded(Message.Read<string>(message) ?? "");
                break;
        }
    }

    protected override void OnTurns(ENetPacketPeer peer, byte[] packet) => ((GuestTurns)Turns!).Receive(packet);

    private static bool IsUsable(Lobby? lobby) =>
        lobby is { Rules: not null, Seats: not null, Watching: not null }
        && lobby.Seats.Length is >= GameSettings.FewestPlayers and <= GameSettings.MostPlayers
        && lobby.Seats.All(seat => seat?.Person != null);

    private void UseLobby(Lobby lobby)
    {
        Lobby = lobby;
        GameSettings.Borrow(lobby.Rules);
    }

    private void Close(string reason)
    {
        // Being refused also ends the connection, and then the first reason is the right one.
        if (!_isClosed)
        {
            _isClosed = true;
            RaiseClosed(reason);
        }
    }
}
