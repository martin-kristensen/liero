namespace Liero.Core;

/// <summary>
/// What a worm has done during the round, to show when it is over. It never changes the game, so it is not part of
/// the checksum.
/// </summary>
public sealed class WormStats
{
    private readonly Dictionary<Weapon, int> _shots = [];
    private readonly Dictionary<Weapon, int> _damage = [];
    private int _streak;

    public int Deaths { get; private set; }

    /// <summary>Health taken from other worms. Damage beyond what they had left does not count.</summary>
    public int DamageDealt => _damage.Values.Sum();

    /// <summary>Shots fired with weapons that can hurt. All pellets of a shotgun are one shot.</summary>
    public int Shots { get; private set; }

    /// <summary>Shots that hurt another worm, by hitting it or by exploding close to it.</summary>
    public int Hits { get; private set; }

    /// <summary>The most kills without dying in between.</summary>
    public int BestStreak { get; private set; }

    public int CratesTaken { get; internal set; }

    /// <summary>Cells of dirt removed with the shovel and with weapons.</summary>
    public int DirtRemoved { get; internal set; }

    /// <summary>The gun it spent the most time firing and reloading, or null if it never fired.</summary>
    public Weapon? MostUsedWeapon => Most(_shots.ToDictionary(used => used.Key, used => TimeToFire(used.Key, used.Value)));

    /// <summary>The weapon that did the most damage, which may be the shovel, or null if nothing did.</summary>
    public Weapon? BestWeapon => Most(_damage);

    public int DamageWith(Weapon weapon) => _damage.GetValueOrDefault(weapon);

    internal void AddShot(Weapon weapon)
    {
        _shots[weapon] = _shots.GetValueOrDefault(weapon) + 1;
        if (weapon.DirtRadius == 0)
        {
            Shots++;
        }
    }

    internal void AddHit() => Hits++;

    internal void AddDamage(Weapon weapon, int damage) => _damage[weapon] = DamageWith(weapon) + damage;

    internal void AddKill()
    {
        _streak++;
        BestStreak = Math.Max(BestStreak, _streak);
    }

    internal void AddDeath()
    {
        Deaths++;
        _streak = 0;
    }

    /// <summary>In ticks. Counting shots would be unfair to weapons that fire slowly.</summary>
    private static int TimeToFire(Weapon weapon, int shots) =>
        shots * weapon.FireDelay + (weapon.MagazineSize > 0 ? shots * weapon.Cooldown / weapon.MagazineSize : 0);

    private static Weapon? Most(Dictionary<Weapon, int> amounts) =>
        amounts.Count == 0 ? null : amounts.MaxBy(amount => amount.Value).Key;
}
