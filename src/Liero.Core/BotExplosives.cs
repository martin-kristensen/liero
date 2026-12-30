namespace Liero.Core;

/// <summary>
/// Makes a bot run away from the explosives it has dropped. Like with mines, it does not look out for those of
/// enemies, or it would be no use to drop any.
/// </summary>
internal sealed class BotExplosives(World world, int player)
{
    /// <summary>How far outside the blast it runs.</summary>
    private const int Margin = 8 * Units.PerCell;

    /// <summary>How many places around the explosives it looks at.</summary>
    private const int Places = 16;

    private const int FullCircle = 3600;

    /// <summary>Where to go when it is too close, or null if it is not.</summary>
    public Vector? FindWayOut(Worm worm)
    {
        var explosives = world.Projectiles
            .Where(shot => shot.Weapon.LiesStill && IsDangerous(shot))
            .MinBy(shot => shot.Position.DistanceTo(worm.Center));
        if (explosives == null || explosives.Position.DistanceTo(worm.Center) > SafeDistance(explosives.Weapon))
        {
            return null;
        }

        return FindSafePlace(world.Terrain, worm, explosives) ?? StraightAway(worm, explosives);
    }

    /// <summary>The closest place outside the blast with room for the worm, or null when there is only ground.</summary>
    public static Vector? FindSafePlace(Terrain terrain, Worm worm, Projectile explosives)
    {
        Vector? best = null;
        for (var i = 0; i < Places; i++)
        {
            var way = Vector.FromAngle(i * FullCircle / Places, SafeDistance(explosives.Weapon) + Margin);
            var feet = new Vector(explosives.Position.X + way.X, explosives.Position.Y + way.Y);
            var center = feet with { Y = feet.Y - Worm.Height / 2 };
            if (terrain.HasRoom(feet, Worm.Width, Worm.Height)
                && (best is not { } other || center.DistanceTo(worm.Center) < other.DistanceTo(worm.Center)))
            {
                best = center;
            }
        }

        return best;
    }

    private static int SafeDistance(Weapon weapon) => weapon.BlastRadius * Units.PerCell + Margin;

    private static Vector StraightAway(Worm worm, Projectile explosives)
    {
        var distance = SafeDistance(explosives.Weapon) + Margin;
        var isRight = worm.Center.X >= explosives.Position.X;
        return worm.Center with { X = explosives.Position.X + (isRight ? distance : -distance) };
    }

    /// <summary>Its own, and with friendly fire also those of its teammates.</summary>
    private bool IsDangerous(Projectile explosives)
    {
        var self = world.Worms[player];
        return explosives.Owner == self || (explosives.Owner.IsTeammateOf(self) && world.HasFriendlyFire);
    }
}
