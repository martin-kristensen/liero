namespace Liero.Core;

/// <summary>Something that keeps hurting a worm after a hit, such as fire or poison.</summary>
/// <param name="Attacker">Who gets the kill if the worm dies from it.</param>
/// <param name="Weapon">The weapon that started it, or null for lava.</param>
/// <param name="Shot">The shot that started it, or null for lava.</param>
/// <param name="Time">How many ticks it lasts.</param>
/// <param name="Delay">Ticks between two times it hurts.</param>
internal sealed record LastingHurt(Worm Attacker, Weapon? Weapon, Shot? Shot, int Time, int Delay)
{
    private const int BurnDelay = 9;
    internal const int PoisonDelay = 20;

    /// <summary>A worm burns this long after it got out of lava.</summary>
    private const int LavaBurnTime = World.TicksPerSecond;

    public static LastingHurt Burn(Worm attacker, Weapon weapon, Shot shot) =>
        new(attacker, weapon, shot, weapon.BurnTime, BurnDelay);

    public static LastingHurt BurnFromLava(Worm attacker) => new(attacker, null, null, LavaBurnTime, BurnDelay);

    public static LastingHurt Poison(Worm attacker, Weapon weapon, Shot shot) =>
        new(attacker, weapon, shot, weapon.PoisonTime, PoisonDelay);

    public int TicksLeft { get; private set; } = Time;

    /// <summary>Starts the time over, but does not put off the next time it hurts.</summary>
    public void Renew() => TicksLeft += (Time - TicksLeft) / Delay * Delay;

    /// <summary>Lasts for one tick. Returns true if it hurts now.</summary>
    public bool Step() => --TicksLeft % Delay == 0;
}
