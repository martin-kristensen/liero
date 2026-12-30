using System;
using Godot;
using Liero.Core.Network;

namespace Liero.Game;

/// <summary>What a computer that hosts a game and one that has joined it have in common.</summary>
public abstract class NetworkSide : IDisposable
{
    protected const int GamePort = 47810;

    /// <summary>For what must arrive.</summary>
    protected const int MessageChannel = 0;

    /// <summary>For turns. They are sent again until they arrive, so none has to wait for one that was lost.</summary>
    protected const int TurnChannel = 1;

    protected const int Channels = 2;

    protected ENetConnection Connection { get; } = new();

    /// <summary>Who is there, or null until the host has answered.</summary>
    public Lobby? Lobby { get; protected set; }

    /// <summary>The round that is being played, or null in the lobby.</summary>
    public MatchStart? Match { get; protected set; }

    public ITurns? Turns { get; protected set; }

    public PauseState Pause { get; private set; } = PauseState.Playing;

    public abstract bool IsHost { get; }

    /// <summary>What the match is waiting for, if it is.</summary>
    public abstract string WaitingFor { get; }

    public event Action? LobbyChanged;

    public event Action? MatchStarted;

    /// <summary>Everyone goes back to the lobby. Tells why, unless the host wanted it.</summary>
    public event Action<string>? MatchEnded;

    /// <summary>There is no connection any more. Tells why.</summary>
    public event Action<string>? Closed;

    /// <summary>The match was paused or goes on, on all computers.</summary>
    public event Action? PauseChanged;

    /// <summary>Something that the players should know, but that does not stop the match.</summary>
    public event Action<string>? News;

    /// <summary>Reads what has come in.</summary>
    public virtual void Poll(double delta)
    {
        while (true)
        {
            var happened = Connection.Service();
            var kind = happened[0].As<ENetConnection.EventType>();
            if (kind is ENetConnection.EventType.None or ENetConnection.EventType.Error)
            {
                return;
            }

            var peer = happened[1].As<ENetPacketPeer>();
            switch (kind)
            {
                case ENetConnection.EventType.Connect:
                    // Long enough for a slow computer to load the match.
                    peer.SetTimeout(32, 4000, 6000);
                    OnConnected(peer);
                    break;
                case ENetConnection.EventType.Disconnect:
                    OnDisconnected(peer);
                    break;
                case ENetConnection.EventType.Receive:
                    var packet = peer.GetPacket();
                    if (packet.Length > 0)
                    {
                        Receive(peer, happened[3].AsInt32(), packet);
                    }

                    break;
            }
        }
    }

    /// <summary>Sends the newest turns, and those that may have been lost.</summary>
    public abstract void SendTurns();

    /// <summary>Call this when the people on this computer, or their looks, have changed.</summary>
    public abstract void PeopleChanged();

    public abstract void SwitchTeam(int seat);

    /// <summary>Lets the computers find out if they do not agree any more.</summary>
    public abstract void Compare(WorldChecksum checksum);

    /// <summary>Pauses the match for everyone, or goes on. Anyone can do both.</summary>
    public abstract void Ask(PauseRequest request);

    /// <summary>Leaves the match, but not the lobby. Only the host can do that, since it does it for everyone.</summary>
    public abstract void EndMatch();

    public virtual void Dispose()
    {
        Connection.Destroy();
        Connection.Dispose();
    }

    protected abstract void OnConnected(ENetPacketPeer peer);

    protected abstract void OnDisconnected(ENetPacketPeer peer);

    protected abstract void OnMessage(ENetPacketPeer peer, MessageKind kind, byte[] message);

    protected abstract void OnTurns(ENetPacketPeer peer, byte[] packet);

    protected void Send<T>(ENetPacketPeer peer, MessageKind kind, T content)
    {
        peer.Send(MessageChannel, Message.Create(kind, content), (int)ENetPacketPeer.FlagReliable);
        Connection.Flush();
    }

    /// <summary>The first byte says which round it is, so what is left of the last one does no harm.</summary>
    protected void SendTurns(ENetPacketPeer peer, byte[] packet) =>
        peer.Send(TurnChannel, [(byte)Match!.Round, .. packet], (int)ENetPacketPeer.FlagUnsequenced);

    protected void RaiseLobbyChanged() => LobbyChanged?.Invoke();

    protected void RaiseMatchStarted()
    {
        Pause = PauseState.Playing;
        MatchStarted?.Invoke();
    }

    protected void ChangePause(PauseState pause)
    {
        if (Match != null && Pause != pause)
        {
            Pause = pause;
            PauseChanged?.Invoke();
        }
    }

    protected void RaiseMatchEnded(string reason)
    {
        Match = null;
        Turns = null;
        MatchEnded?.Invoke(reason);
    }

    protected void RaiseClosed(string reason) => Closed?.Invoke(reason);

    protected void RaiseNews(string news) => News?.Invoke(news);

    private void Receive(ENetPacketPeer peer, int channel, byte[] packet)
    {
        if (channel == MessageChannel)
        {
            OnMessage(peer, (MessageKind)packet[0], packet);
        }
        else if (Match != null && packet[0] == (byte)Match.Round)
        {
            OnTurns(peer, packet[1..]);
        }
    }
}
