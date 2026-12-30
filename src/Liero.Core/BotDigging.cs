namespace Liero.Core;

/// <summary>
/// Helps a bot to shoot a shaft through the dirt above it, so it can take the rope up. In all other directions the
/// shovel is just as quick as running, but a worm that jumps at a ceiling with it falls down after each stab.
/// </summary>
internal static class BotDigging
{
    private const int HighestShaft = 85 * Units.PerCell;

    /// <summary>The shovel reaches this far up from the ground.</summary>
    private const int ShovelReach = 12 * Units.PerCell;

    /// <summary>How far outside a blast it must be.</summary>
    private const int SafetyMargin = 8 * Units.PerCell;

    /// <summary>
    /// Worse diggers are not worth the ammo. Machine guns, shotguns and the bazooka clear 90 or more, and the magnum,
    /// the sniper rifle and the rail gun less than 25.
    /// </summary>
    private const int LeastDirtPerSecond = 50;

    /// <summary>
    /// The lowest dirt straight above the worm, up to this height. Null when the way is open, the shovel reaches it, or
    /// there is rock in the way.
    /// </summary>
    public static Vector? FindCeiling(Terrain terrain, Worm worm, int top)
    {
        var center = worm.Center;
        if (center.Y - top > HighestShaft)
        {
            return null;
        }

        Vector? ceiling = null;
        var middle = Units.ToCell(center.X);
        for (var y = Units.ToCell(center.Y); y >= Units.ToCell(top); y--)
        {
            // The middle first, and then what is left at the sides.
            foreach (var side in (int[])[0, -1, 1, -2, 2])
            {
                var x = middle + side;
                if (terrain[x, y] == Cell.Rock)
                {
                    return null;
                }

                if (terrain[x, y] == Cell.Dirt)
                {
                    ceiling ??= new Vector(center.X + side * Units.PerCell, y * Units.PerCell);
                }
            }
        }

        return ceiling is { } dirt && center.Y - dirt.Y > ShovelReach ? dirt : null;
    }

    /// <summary>The weapon that makes the shaft the fastest, or null when none of them is any good.</summary>
    public static Weapon? BestWeapon(Worm worm, Vector ceiling, Vector goal) =>
        worm.Weapons
            .Select(carried => carried.Weapon)
            .Where(weapon => IsGoodFor(weapon, worm, ceiling, goal))
            .MaxBy(DirtPerSecond);

    /// <summary>
    /// Whether this weapon opens the way without hurting the worm, or blowing up what it is on its way to.
    /// </summary>
    public static bool IsGoodFor(Weapon weapon, Worm worm, Vector ceiling, Vector goal)
    {
        // Not the ones that lie around, turn, or bounce back before they explode.
        var hitsWhereItAims = weapon is { Speed: > 0, Fuse: 0, Bounce: 0, TurnSpeed: 0, TriggerRadius: 0, Hops: 0, Cluster: null };
        if (!hitsWhereItAims || DirtPerSecond(weapon) < LeastDirtPerSecond)
        {
            return false;
        }

        var safeDistance = weapon.BlastRadius * Units.PerCell + SafetyMargin;
        return weapon.BlastDamage == 0
            || (ceiling.DistanceTo(worm.Center) > safeDistance && ceiling.DistanceTo(goal) > safeDistance);
    }

    /// <summary>About how much a weapon digs, for comparing it with the others.</summary>
    private static int DirtPerSecond(Weapon weapon)
    {
        var shots = Math.Max(1, weapon.MagazineSize);
        var ticks = shots * weapon.FireDelay + weapon.Cooldown;
        return shots * weapon.Pellets * weapon.BlastRadius * weapon.BlastRadius * World.TicksPerSecond / ticks;
    }
}
