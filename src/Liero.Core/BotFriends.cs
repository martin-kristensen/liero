namespace Liero.Core;

/// <summary>Keeps a bot from hurting its teammates. Only used in worlds with friendly fire.</summary>
internal sealed class BotFriends(World world)
{
    /// <summary>How close to a teammate it dares to shoot.</summary>
    private const int Margin = 8 * Units.PerCell;

    /// <summary>It does not think about teammates further away than this.</summary>
    private const int Reach = 130 * Units.PerCell;

    /// <summary>Takes away the buttons that would hurt a teammate.</summary>
    /// <param name="enemy">What it shoots at, or null if it only shoots its way through dirt.</param>
    public PlayerInput HoldFire(Worm worm, Worm? enemy, PlayerInput input)
    {
        if (!world.HasFriendlyFire || (input & (PlayerInput.Fire | PlayerInput.Dig)) == 0)
        {
            return input;
        }

        var friends = worm.Team.Members.Where(friend => friend != worm && friend.IsAlive).ToList();
        if (friends.Any(friend => worm.CanStab(friend.Center)))
        {
            input &= ~PlayerInput.Dig;
        }

        return friends.Any(friend => IsInDanger(worm, enemy, friend)) ? input & ~PlayerInput.Fire : input;
    }

    private static bool IsInDanger(Worm worm, Worm? enemy, Worm friend)
    {
        // Not beyond the enemy, which stops most shots.
        var length = Math.Min(Reach, enemy == null || worm.Weapon is { Pierces: true } ? Reach : enemy.Center.DistanceTo(worm.Center));
        var shot = worm.ShotVelocity(spread: 0, length);
        var end = new Vector(worm.Center.X + shot.X, worm.Center.Y + shot.Y);
        if (friend.Center.DistanceToPath(worm.Center, end) <= Margin)
        {
            return true;
        }

        var blast = Math.Max(worm.Weapon?.BlastRadius ?? 0, worm.Weapon?.CloudRadius ?? 0) * Units.PerCell;
        return enemy != null && friend.Center.DistanceTo(enemy.Center) <= blast;
    }
}
