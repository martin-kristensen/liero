namespace Liero.Core;

/// <summary>
/// A tiny random number generator (xorshift). We own the code, so a seed gives the same numbers on
/// every computer and in every .NET version.
/// </summary>
public sealed class SeededRandom(uint seed)
{
    // Xorshift gets stuck on zero, so swap that one seed for another.
    private uint _state = seed == 0 ? 2463534242 : seed;

    internal uint State => _state;

    /// <summary>A number from <paramref name="min"/> up to, but not including, <paramref name="max"/>.</summary>
    public int Next(int min, int max)
    {
        _state ^= _state << 13;
        _state ^= _state >> 17;
        _state ^= _state << 5;
        return min + (int)(_state % (uint)(max - min));
    }
}
