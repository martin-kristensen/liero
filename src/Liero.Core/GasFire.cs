namespace Liero.Core;

/// <summary>Poison gas that explodes. Clouds that touch each other share one, so nobody gets hurt twice.</summary>
/// <param name="Owner">Who gets the kills: the one whose fire it was, not the one who threw the gas.</param>
/// <param name="Weapon">The fire that lit it.</param>
/// <param name="Shot">The shot that the fire came from.</param>
internal sealed record GasFire(Worm Owner, Weapon Weapon, Shot Shot)
{
    internal const int Damage = 50;
    internal const int KnockBack = 1400;

    /// <summary>The worms it has reached.</summary>
    public HashSet<Worm> Reached { get; } = [];
}
