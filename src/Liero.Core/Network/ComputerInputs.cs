namespace Liero.Core.Network;

/// <summary>All that the players on one computer have pressed, tick by tick.</summary>
internal sealed class ComputerInputs
{
    private readonly List<PlayerInput[]> _ticks = [];

    /// <param name="players">The players on that computer. It can also have none and only watch.</param>
    /// <param name="delay">Nobody can press anything in the first ticks.</param>
    public ComputerInputs(IEnumerable<int> players, int delay)
    {
        Players = [.. players];
        for (var tick = 0; tick < delay; tick++)
        {
            _ticks.Add(new PlayerInput[Players.Count]);
        }
    }

    public IReadOnlyList<int> Players { get; }

    public int Count => _ticks.Count;

    public PlayerInput[] this[int tick] => _ticks[tick];

    public void Add(IReadOnlyList<PlayerInput> inputs)
    {
        if (inputs.Count != Players.Count)
        {
            throw new ArgumentException($"Expected {Players.Count} inputs but got {inputs.Count}.", nameof(inputs));
        }

        _ticks.Add([.. inputs]);
    }
}
