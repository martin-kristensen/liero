using System.Collections.Immutable;

namespace Liero.Core.Network;

/// <summary>What all players do in one tick. Every computer plays the same turns, and so gets the same world.</summary>
/// <param name="Inputs">One for each player. What it says for a bot means nothing.</param>
/// <param name="Bots">The players that bots play, as bits. Every computer lets its own copy of the bot think.</param>
public readonly record struct Turn(ImmutableArray<PlayerInput> Inputs, int Bots)
{
    public bool IsBot(int player) => (Bots & (1 << player)) != 0;
}
