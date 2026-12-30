namespace Liero.Core.Network;

/// <summary>The turns on a computer that has joined a match. The host puts them together.</summary>
public sealed class GuestTurns : ITurns
{
    private readonly int _playerCount;
    private readonly int _delay;
    private readonly ComputerInputs _own;
    private readonly List<Turn> _turns = [];
    private int _confirmed;
    private int _taken;

    /// <param name="ownPlayers">The players on this computer.</param>
    /// <param name="playerCount">All players in the match.</param>
    /// <param name="delay">The same as the host has.</param>
    public GuestTurns(IEnumerable<int> ownPlayers, int playerCount, int delay)
    {
        _playerCount = playerCount;
        _delay = delay;
        _own = new ComputerInputs(ownPlayers, delay);
        _confirmed = delay;
    }

    public int Ready => _turns.Count - _taken;

    public bool WantsInputs => _own.Count < _taken + _delay;

    public void AddInputs(IReadOnlyList<PlayerInput> inputs) => _own.Add(inputs);

    public bool TryTake(out Turn turn)
    {
        turn = _taken < _turns.Count ? _turns[_taken++] : default;
        return turn.Inputs != null;
    }

    /// <summary>What the host should hear now.</summary>
    public byte[] CreatePacket()
    {
        var count = Math.Min(_own.Count - _confirmed, HostTurns.MostPerPacket);
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(_turns.Count);
        writer.Write(_confirmed);
        writer.Write((byte)count);
        for (var tick = _confirmed; tick < _confirmed + count; tick++)
        {
            foreach (var input in _own[tick])
            {
                writer.Write((ushort)input);
            }
        }

        return stream.ToArray();
    }

    /// <summary>Reads a packet from <see cref="HostTurns.PacketFor"/>. Returns false if it makes no sense.</summary>
    public bool Receive(byte[] packet)
    {
        try
        {
            using var reader = new BinaryReader(new MemoryStream(packet));
            var confirmed = reader.ReadInt32();
            var first = reader.ReadInt32();
            var count = reader.ReadByte();
            if (confirmed < 0 || confirmed > _own.Count || first < 0 || first > _turns.Count)
            {
                return false;
            }

            _confirmed = Math.Max(_confirmed, confirmed);
            for (var tick = first; tick < first + count; tick++)
            {
                var bots = reader.ReadByte();
                var inputs = Enumerable.Range(0, _playerCount).Select(_ => (PlayerInput)reader.ReadUInt16()).ToArray();
                if (tick == _turns.Count)
                {
                    _turns.Add(new Turn([.. inputs], bots));
                }
            }

            return true;
        }
        catch (EndOfStreamException)
        {
            return false;
        }
    }
}
