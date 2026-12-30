namespace Liero.Core;

/// <summary>A weapon a worm carries, with the ammo left in it.</summary>
public sealed class CarriedWeapon(Weapon weapon)
{
    public Weapon Weapon { get; } = weapon;

    /// <summary>Shots left before the weapon must cool down. Not used by weapons without a magazine.</summary>
    public int Ammo { get; private set; } = weapon.MagazineSize;

    /// <summary>Ticks left until an empty weapon is full again, or 0 when it is ready.</summary>
    public int CooldownLeft { get; private set; }

    /// <summary>How long the cooldown was when it began. Power-ups make it shorter.</summary>
    public int CooldownLength { get; private set; } = weapon.Cooldown;

    /// <summary>Ticks without a shot until the worm holds it steady again.</summary>
    private const int SteadyDelay = 30;

    private int _shotsInARow;
    private int _ticksSinceShot;

    /// <summary>How far the last shot could stray from the aim, in tenths of a degree.</summary>
    internal int LastSpread => SpreadOf(_shotsInARow);

    /// <summary>How far the next one can.</summary>
    internal int NextSpread => SpreadOf(_shotsInARow + 1);

    internal bool IsReady => CooldownLeft == 0;

    /// <summary>Cools down one tick. Only happens while the worm holds it, so switching weapons does not hide the wait.</summary>
    internal void Step()
    {
        if (++_ticksSinceShot >= SteadyDelay)
        {
            _shotsInARow = 0;
        }

        if (CooldownLeft > 0 && --CooldownLeft == 0)
        {
            Ammo = Weapon.MagazineSize;
        }
    }

    /// <param name="cooldown">How long the cooldown takes if this was the last shot.</param>
    internal void UseShot(int cooldown)
    {
        _shotsInARow++;
        _ticksSinceShot = 0;
        if (Weapon.MagazineSize > 0 && --Ammo == 0)
        {
            CoolDown(cooldown);
        }
    }

    /// <summary>Takes the whole cooldown, however many shots are left. Returns false when there is nothing to reload.</summary>
    internal bool TryReload(int cooldown)
    {
        if (!IsReady || Ammo >= Weapon.MagazineSize)
        {
            return false;
        }

        Ammo = 0;
        CoolDown(cooldown);
        return true;
    }

    private int SpreadOf(int shot)
    {
        var tooMany = Math.Max(0, shot - Weapon.SteadyShots);
        return Weapon.SpreadGrowth == 0
            ? Weapon.Spread
            : Math.Min(Weapon.Spread + tooMany * Weapon.SpreadGrowth, Weapon.MaxSpread);
    }

    private void CoolDown(int cooldown) => CooldownLeft = CooldownLength = cooldown;

    internal void AddTo(ref Checksum checksum)
    {
        checksum.Add(Weapon.All.IndexOf(Weapon));
        checksum.Add(Ammo);
        checksum.Add(CooldownLeft);
        checksum.Add(_shotsInARow);
        checksum.Add(_ticksSinceShot);
    }
}
