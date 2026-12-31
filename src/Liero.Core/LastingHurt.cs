namespace Liero.Core;

/// <summary>Something that keeps hurting a worm after a hit, such as fire or poison.</summary>
/// <param name="Attacker">Who gets the kill if the worm dies from it.</param>
/// <param name="Shot">The shot that started it.</param>
/// <param name="Time">How many ticks it lasts.</param>
/// <param name="Delay">Ticks between two times it hurts.</param>
internal sealed record LastingHurt(Worm Attacker, Weapon Weapon, Shot Shot, int Time, int Delay)
{
    private const int BurnDelay = 9;
    internal const int PoisonDelay = 20;

    public static LastingHurt Burn(Worm attacker, Weapon weapon, Shot shot) =>
        new(attacker, weapon, shot, weapon.BurnTime, BurnDelay);

    public static LastingHurt Poison(Worm attacker, Weapon weapon, Shot shot) =>
        new(attacker, weapon, shot, weapon.PoisonTime, PoisonDelay);

    public int TicksLeft { get; private set; } = Time;

    /// <summary>Starts the time over, but does not put off the next time it hurts.</summary>
    public void Renew() => TicksLeft += (Time - TicksLeft) / Delay * Delay;

    /// <summary>Lasts for one tick. Returns true if it hurts now.</summary>
    public bool Step() => --TicksLeft % Delay == 0;
}
