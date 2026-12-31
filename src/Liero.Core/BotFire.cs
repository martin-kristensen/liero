namespace Liero.Core;

/// <summary>Keeps a bot out of fire on the ground.</summary>
internal sealed class BotFire(World world)
{
    /// <summary>It moves away from fire that is closer than this. Every touch sets it on fire again.</summary>
    private const int Margin = 4 * Units.PerCell;

    /// <summary>How far ahead it looks for fire when it walks.</summary>
    private const int LookAhead = 9 * Units.PerCell;

    /// <summary>How far to each side it looks for a place without fire.</summary>
    private const int LongestWay = 60;

    /// <summary>Where to go when it stands in or next to fire, or null if it does not.</summary>
    public Vector? FindWayOut(Worm worm)
    {
        var flames = FindFlames(worm);
        if (!IsFireNear(flames, worm.Position))
        {
            return null;
        }

        for (var cells = 1; cells <= LongestWay; cells++)
        {
            foreach (var side in (ReadOnlySpan<int>)[cells, -cells])
            {
                var place = worm.Position with { X = worm.Position.X + side * Units.PerCell };
                if (!IsFireNear(flames, place) && world.Terrain.HasRoom(place, Worm.Width, Worm.Height))
                {
                    return worm.Center with { X = place.X + Math.Sign(side) * Margin };
                }
            }
        }

        return null;
    }

    /// <summary>Takes away the buttons that would walk it into a fire. It waits until the fire has gone out.</summary>
    public PlayerInput StayOut(Worm worm, PlayerInput input)
    {
        var flames = FindFlames(worm);
        if (flames.Count == 0 || IsFireNear(flames, worm.Position))
        {
            return input;
        }

        return input
            & ~(IsFireAt(flames, Beside(worm, LookAhead)) ? PlayerInput.Right : PlayerInput.None)
            & ~(IsFireAt(flames, Beside(worm, -LookAhead)) ? PlayerInput.Left : PlayerInput.None);
    }

    /// <summary>The fire of teammates is harmless without friendly fire.</summary>
    private List<Projectile> FindFlames(Worm worm) =>
        [.. world.Projectiles.Where(flame => flame.Weapon.IsGroundFire && world.CanHurt(flame.Owner, worm))];

    private static bool IsFireAt(List<Projectile> flames, Vector feet) => flames.Any(flame => flame.Burns(feet));

    private static bool IsFireNear(List<Projectile> flames, Vector feet) =>
        IsFireAt(flames, feet)
        || IsFireAt(flames, feet with { X = feet.X - Margin })
        || IsFireAt(flames, feet with { X = feet.X + Margin });

    private static Vector Beside(Worm worm, int distance) => worm.Position with { X = worm.Position.X + distance };
}
