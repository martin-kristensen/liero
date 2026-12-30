namespace Liero.Core;

/// <summary>Worms that win together. Without teams in the game, each worm is a team of its own.</summary>
public sealed class Team
{
    private readonly List<Worm> _members = [];

    public IReadOnlyList<Worm> Members => _members;

    /// <summary>
    /// The points in a normal game. It is not always the sum of what its worms have, since each worm's kills never go
    /// below zero, but killing itself or a teammate still costs the team a point.
    /// </summary>
    public int Kills { get; private set; }

    /// <summary>How many times one of its worms has brought home a flag.</summary>
    public int FlagsCaptured => _members.Sum(worm => worm.FlagsCaptured);

    internal void Add(Worm worm) => _members.Add(worm);

    internal void AddKill() => Kills++;

    internal void LoseKill() => Kills = Math.Max(0, Kills - 1);
}
