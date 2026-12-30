using System.Collections.Immutable;

namespace Liero.Core.Network;

/// <summary>
/// Puts the turns together on the computer that hosts the match, and sends them to the guests. Packets can get lost or
/// arrive in the wrong order, so each one has everything that the other side has not confirmed yet.
/// </summary>
public sealed class HostTurns : ITurns
{
    /// <summary>The owner of a player that a bot plays.</summary>
    public const int Bot = -1;

    /// <summary>The host's own number among the owners.</summary>
    public const int Host = 0;

    /// <summary>So a packet is never too big to be sent in one piece.</summary>
    internal const int MostPerPacket = 60;

    private readonly int[] _owners;
    private readonly int _delay;
    private readonly ComputerInputs _own;
    private readonly Dictionary<int, ComputerInputs> _guests;
    private readonly Dictionary<int, int> _confirmed;
    private readonly List<Turn> _turns = [];
    private int _taken;

    /// <param name="owners">For each player, the number of the computer it plays on.</param>
    /// <param name="guests">The numbers of the other computers, also those without players.</param>
    /// <param name="delay">Ticks from when a button is pressed until it counts.</param>
    public HostTurns(IEnumerable<int> owners, IEnumerable<int> guests, int delay)
    {
        _owners = [.. owners];
        _delay = delay;
        _own = CreateInputs(Host);
        _guests = guests.ToDictionary(guest => guest, CreateInputs);
        _confirmed = _guests.Keys.ToDictionary(guest => guest, _ => 0);
    }

    public int Ready
    {
        get
        {
            MakeTurns();
            return _turns.Count - _taken;
        }
    }

    public bool WantsInputs => _own.Count < _taken + _delay;

    /// <summary>The guests that keep the next turn from being ready.</summary>
    public IEnumerable<int> WaitingFor => _guests.Where(guest => guest.Value.Count <= _turns.Count).Select(guest => guest.Key);

    public void AddInputs(IReadOnlyList<PlayerInput> inputs) => _own.Add(inputs);

    public bool TryTake(out Turn turn)
    {
        MakeTurns();
        turn = _taken < _turns.Count ? _turns[_taken++] : default;
        return turn.Inputs != null;
    }

    /// <summary>When a guest is gone, bots play its worms from the next turn.</summary>
    public void Drop(int guest)
    {
        _guests.Remove(guest);
        _confirmed.Remove(guest);
        for (var player = 0; player < _owners.Length; player++)
        {
            if (_owners[player] == guest)
            {
                _owners[player] = Bot;
            }
        }
    }

    /// <summary>What the guest should hear now.</summary>
    public byte[] PacketFor(int guest)
    {
        var first = _confirmed[guest];
        var count = Math.Min(_turns.Count - first, MostPerPacket);
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(_guests[guest].Count);
        writer.Write(first);
        writer.Write((byte)count);
        foreach (var turn in _turns.GetRange(first, count))
        {
            writer.Write((byte)turn.Bots);
            foreach (var input in turn.Inputs)
            {
                writer.Write((ushort)input);
            }
        }

        return stream.ToArray();
    }

    /// <summary>Reads a packet from <see cref="GuestTurns.CreatePacket"/>. Returns false if it makes no sense.</summary>
    public bool Receive(int guest, byte[] packet)
    {
        if (!_guests.TryGetValue(guest, out var inputs))
        {
            return false;
        }

        try
        {
            using var reader = new BinaryReader(new MemoryStream(packet));
            var confirmed = reader.ReadInt32();
            var first = reader.ReadInt32();
            var count = reader.ReadByte();
            if (confirmed < 0 || confirmed > _turns.Count || first < 0 || first > inputs.Count)
            {
                return false;
            }

            _confirmed[guest] = Math.Max(_confirmed[guest], confirmed);
            for (var tick = first; tick < first + count; tick++)
            {
                var read = inputs.Players.Select(_ => (PlayerInput)reader.ReadUInt16()).ToArray();
                if (tick == inputs.Count)
                {
                    inputs.Add(read);
                }
            }

            return true;
        }
        catch (EndOfStreamException)
        {
            return false;
        }
    }

    private ComputerInputs CreateInputs(int computer) =>
        new(Enumerable.Range(0, _owners.Length).Where(player => _owners[player] == computer), _delay);

    private void MakeTurns()
    {
        // Not further than the host itself plays, so everyone waits when the host does.
        while (_turns.Count < _own.Count && _guests.Values.All(guest => guest.Count > _turns.Count))
        {
            var tick = _turns.Count;
            var inputs = new PlayerInput[_owners.Length];
            foreach (var computer in _guests.Values.Append(_own))
            {
                for (var i = 0; i < computer.Players.Count; i++)
                {
                    inputs[computer.Players[i]] = computer[tick][i];
                }
            }

            var bots = Enumerable.Range(0, _owners.Length).Where(player => _owners[player] == Bot).Sum(player => 1 << player);
            _turns.Add(new Turn([.. inputs], bots));
        }
    }
}
