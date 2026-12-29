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

    internal bool IsReady => CooldownLeft == 0;

    /// <summary>Cools down one tick. Only happens while the worm holds it, so switching weapons does not hide the wait.</summary>
    internal void Step()
    {
        if (CooldownLeft > 0 && --CooldownLeft == 0)
        {
            Ammo = Weapon.MagazineSize;
        }
    }

    /// <param name="cooldown">How long the cooldown takes if this was the last shot.</param>
    internal void UseShot(int cooldown)
    {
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

    private void CoolDown(int cooldown) => CooldownLeft = CooldownLength = cooldown;

    internal void AddTo(ref Checksum checksum)
    {
        checksum.Add(Weapon.All.IndexOf(Weapon));
        checksum.Add(Ammo);
        checksum.Add(CooldownLeft);
    }
}
