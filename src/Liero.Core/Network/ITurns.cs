namespace Liero.Core.Network;

/// <summary>
/// The turns of a network match on one computer. The buttons pressed here only count a few ticks later, so there is
/// time to tell the others. A computer that has not heard from the others waits.
/// </summary>
public interface ITurns
{
    /// <summary>How many turns are ready to be played.</summary>
    int Ready { get; }

    /// <summary>Whether it is time for <see cref="AddInputs"/>. It is once after each turn.</summary>
    bool WantsInputs { get; }

    /// <summary>Adds the buttons of the players on this computer, in order.</summary>
    void AddInputs(IReadOnlyList<PlayerInput> inputs);

    /// <summary>Takes the next turn to play. Returns false when it has to wait.</summary>
    bool TryTake(out Turn turn);
}
