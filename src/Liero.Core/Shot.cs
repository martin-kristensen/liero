namespace Liero.Core;

/// <summary>
/// One press of the trigger. It is shared by everything that comes from it, such as all pellets of a shotgun or the
/// small grenades of a cluster, so it only counts as one hit.
/// </summary>
internal sealed class Shot(Weapon weapon, int damagePercent)
{
    /// <summary>The weapon the worm held, also when it was a part of a cluster that hit.</summary>
    public Weapon Weapon { get; } = weapon;

    /// <summary>How strong the worm was when it fired. It may have died since then.</summary>
    public int DamagePercent { get; } = damagePercent;

    public bool HasHit { get; set; }

    /// <summary>Whether it has killed another worm.</summary>
    public bool HasKilled { get; set; }

    /// <summary>In a gun game, the weapon that came back because this shot killed the worm that fired it.</summary>
    public Weapon? BroughtBack { get; set; }
}
