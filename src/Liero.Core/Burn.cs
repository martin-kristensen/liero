namespace Liero.Core;

/// <summary>A worm on fire.</summary>
/// <param name="Attacker">Who gets the kill if the worm dies from it.</param>
/// <param name="Shot">The shot that lit it.</param>
internal sealed record Burn(Worm Attacker, Weapon Weapon, Shot Shot)
{
    /// <summary>Ticks between two times it hurts.</summary>
    private const int Delay = 9;

    public int TicksLeft { get; private set; } = Weapon.BurnTime;

    /// <summary>Burns for one tick. Returns true if it hurts now.</summary>
    public bool Step() => --TicksLeft % Delay == 0;
}
