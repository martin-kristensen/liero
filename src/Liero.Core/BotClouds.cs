namespace Liero.Core;

/// <summary>Keeps a bot out of poison clouds.</summary>
internal sealed class BotClouds(World world)
{
    /// <summary>How far outside of a cloud it wants to be.</summary>
    private const int Margin = 12 * Units.PerCell;

    /// <summary>Fire this close to a cloud may light it soon.</summary>
    private const int FireDistance = 25 * Units.PerCell;

    /// <summary>How far ahead it looks for clouds when it walks.</summary>
    private const int LookAhead = 6 * Units.PerCell;

    /// <summary>Where to go when it stands in a cloud, or null if it does not.</summary>
    public Vector? FindWayOut(Worm worm)
    {
        if (DangersTo(worm).FirstOrDefault(cloud => cloud.Touches(worm)) is not { } cloud)
        {
            return null;
        }

        var distance = cloud.Weapon.CloudRadius * Units.PerCell + Margin;
        var right = worm.Center with { X = cloud.Position.X + distance };
        var left = worm.Center with { X = cloud.Position.X - distance };
        var (near, far) = worm.Center.X >= cloud.Position.X ? (right, left) : (left, right);
        return IsBlocked(near) && !IsBlocked(far) ? far : near;
    }

    /// <summary>Takes away the buttons that would walk it into a cloud. It waits outside until the cloud is gone.</summary>
    public PlayerInput StayOut(Worm worm, PlayerInput input)
    {
        if (world.Clouds.Count == 0 || DangersTo(worm).Any(cloud => cloud.Touches(worm)))
        {
            return input;
        }

        return input
            & ~(IsCloudAt(worm, LookAhead) ? PlayerInput.Right : PlayerInput.None)
            & ~(IsCloudAt(worm, -LookAhead) ? PlayerInput.Left : PlayerInput.None);
    }

    /// <summary>The clouds of teammates are harmless without friendly fire, as long as no fire gets to them.</summary>
    private IEnumerable<Cloud> DangersTo(Worm worm) =>
        world.Clouds.Where(cloud => world.CanHurt(cloud.Owner, worm) || IsFireClose(cloud, worm));

    private bool IsFireClose(Cloud cloud, Worm worm)
    {
        var reach = cloud.Weapon.CloudRadius * Units.PerCell + FireDistance;
        return cloud.IsExploding
            || world.Projectiles.Any(shot =>
                (shot.Weapon.BurnTime > 0 || shot.Weapon.Cluster?.BurnTime > 0)
                && world.CanHurt(shot.Owner, worm)
                && shot.Position.DistanceTo(cloud.Position) < reach)
            || world.Worms.Any(other => other is { IsAlive: true, IsBurning: true } && other.Center.DistanceTo(cloud.Position) < reach);
    }

    private bool IsCloudAt(Worm worm, int distance) =>
        DangersTo(worm).Any(cloud => cloud.Touches(worm.Position with { X = worm.Position.X + distance }));

    private bool IsBlocked(Vector place) => world.Terrain.IsSolid(Units.ToCell(place.X), Units.ToCell(place.Y));
}
