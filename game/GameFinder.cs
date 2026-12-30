using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Godot;

namespace Liero.Game;

/// <summary>A game that someone hosts, as others see it before they join.</summary>
/// <param name="Id">The same game can answer on several addresses.</param>
public sealed record FoundGame(string Id, string Computer, int People, bool IsPlaying)
{
    public string Address { get; init; } = "";
}

/// <summary>Answers those who ask the whole network whether someone hosts a game.</summary>
public sealed class GameBeacon : IDisposable
{
    internal const string Question = "Mayhem Below?";
    internal const int Port = 47811;

    private readonly PacketPeerUdp _socket = new();
    private readonly string _id = Guid.NewGuid().ToString();

    public GameBeacon() => _socket.Bind(Port, Network.ListenAddress);

    public void Poll(string computer, int people, bool isPlaying)
    {
        while (_socket.GetAvailablePacketCount() > 0)
        {
            if (Encoding.UTF8.GetString(_socket.GetPacket()) == Question)
            {
                _socket.SetDestAddress(_socket.GetPacketIP(), _socket.GetPacketPort());
                _socket.PutPacket(JsonSerializer.SerializeToUtf8Bytes(new FoundGame(_id, computer, people, isPlaying)));
            }
        }
    }

    public void Dispose()
    {
        _socket.Close();
        _socket.Dispose();
    }
}

/// <summary>Asks the whole network once per second whether someone hosts a game.</summary>
public sealed class GameFinder : IDisposable
{
    private const double SecondsBetweenQuestions = 1;
    private const double SecondsUntilForgotten = 3.5;

    private readonly PacketPeerUdp _socket = new();
    private readonly Dictionary<string, (FoundGame Game, double Age)> _games = [];
    private double _untilQuestion;

    public GameFinder()
    {
        _socket.Bind(0, Network.ListenAddress);
        _socket.SetBroadcastEnabled(true);
    }

    public IReadOnlyList<FoundGame> Games => [.. _games.Values.Select(found => found.Game).OrderBy(game => game.Computer)];

    /// <summary>The addresses of this computer, for those who have to type it.</summary>
    public static IReadOnlyList<string> OwnAddresses =>
        [.. Interfaces.Where(network => network.HasGateway).Select(network => network.Address.ToString())];

    private static IEnumerable<(IPAddress Address, IPAddress Mask, bool HasGateway)> Interfaces =>
        from network in NetworkInterface.GetAllNetworkInterfaces()
        where network.OperationalStatus == OperationalStatus.Up
        let properties = network.GetIPProperties()
        from address in properties.UnicastAddresses
        where address.Address.AddressFamily == AddressFamily.InterNetwork
        select (
            address.Address,
            address.IPv4Mask,
            properties.GatewayAddresses.Any(gateway => gateway.Address.AddressFamily == AddressFamily.InterNetwork));

    public void Poll(double delta)
    {
        foreach (var (id, found) in _games.ToList())
        {
            _games[id] = found with { Age = found.Age + delta };
            if (found.Age > SecondsUntilForgotten)
            {
                _games.Remove(id);
            }
        }

        _untilQuestion -= delta;
        if (_untilQuestion <= 0)
        {
            _untilQuestion = SecondsBetweenQuestions;
            Ask();
        }

        while (_socket.GetAvailablePacketCount() > 0)
        {
            Read(_socket.GetPacket(), _socket.GetPacketIP());
        }
    }

    public void Dispose()
    {
        _socket.Close();
        _socket.Dispose();
    }

    private void Ask()
    {
        // A computer can be on several networks, and Windows only asks one of them by itself.
        var everyone = Interfaces.Select(network => BroadcastOf(network.Address, network.Mask).ToString());
        foreach (var address in everyone.Append(IPAddress.Loopback.ToString()).Distinct())
        {
            _socket.SetDestAddress(address, GameBeacon.Port);
            _socket.PutPacket(Encoding.UTF8.GetBytes(GameBeacon.Question));
        }
    }

    private void Read(byte[] packet, string address)
    {
        try
        {
            if (JsonSerializer.Deserialize<FoundGame>(packet) is { Id: not null, Computer: not null } game)
            {
                var known = _games.TryGetValue(game.Id, out var before) ? before.Game.Address : address;
                _games[game.Id] = (game with { Address = known }, 0);
            }
        }
        catch (JsonException)
        {
            // Some other program uses the same port.
        }
    }

    private static IPAddress BroadcastOf(IPAddress address, IPAddress mask) =>
        new([.. address.GetAddressBytes().Zip(mask.GetAddressBytes(), (part, inMask) => (byte)(part | ~inMask))]);
}
