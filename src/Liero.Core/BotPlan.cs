namespace Liero.Core;

/// <summary>Decides what a bot goes for in capture the flag.</summary>
internal static class BotPlan
{
    /// <summary>On its way to a flag, it only stops for an enemy that is closer than this.</summary>
    private const int TooCloseToIgnore = 15 * Units.PerCell;

    /// <summary>A guard stays this close to its flag.</summary>
    private const int GuardDistance = 20 * Units.PerCell;

    /// <summary>A guard goes for enemies that are this close to its flag.</summary>
    private const int AlarmDistance = 70 * Units.PerCell;

    /// <summary>Where to go, or null when it is best to go for the enemy, or when there are no flags.</summary>
    public static Vector? FindFlagGoal(World world, Worm worm)
    {
        if (world.Mode != GameMode.CaptureTheFlag)
        {
            return null;
        }

        var own = OwnFlag(world, worm);
        var carries = CarriesFlag(world, worm);
        var hasHelp = worm.Team.Members.Any(friend => friend != worm && friend.IsAlive);
        if (own.Carrier is { } thief)
        {
            // Someone else gets the flag back while the one with the other flag keeps it safe.
            return carries && hasHelp ? Above(own.Home) : thief.Team.Members.Count > 1 ? thief.Center : null;
        }

        // A flag on the ground is not safe, and without it at home it cannot score.
        if (!own.IsHome)
        {
            return Above(own.Position);
        }

        if (carries)
        {
            return Above(own.Home);
        }

        // When a teammate already has it, there is time to fight.
        return world.Flags
            .Where(flag => flag != own && flag.Carrier?.Team != worm.Team)
            .MinBy(flag => flag.Position.DistanceTo(worm.Position)) is { } other
            ? Above(other.Position)
            : null;
    }

    /// <summary>Where a guard waits, or null when it cannot guard and should do the same as the others.</summary>
    public static Vector? FindGuardPlace(World world, Worm worm) =>
        world.Mode == GameMode.CaptureTheFlag && !CarriesFlag(world, worm) && OwnFlag(world, worm) is { IsHome: true } own
            ? Above(own.Home)
            : null;

    /// <summary>Whether an enemy is so close to the flag that its guard should fight.</summary>
    public static bool IsInDanger(World world, Worm worm, Vector guardPlace) =>
        world.Worms.Any(other =>
            other.Team != worm.Team && other.IsAlive && other.Center.DistanceTo(guardPlace) < AlarmDistance);

    /// <summary>Whether a guard is so close to where it waits that it can stand still.</summary>
    public static bool IsAtGuardPlace(Worm worm, Vector place) => worm.Center.DistanceTo(place) < GuardDistance;

    private static Flag OwnFlag(World world, Worm worm) => world.Flags.First(flag => flag.Team == worm.Team);

    private static bool CarriesFlag(World world, Worm worm) => world.Flags.Any(flag => flag.Carrier == worm);

    /// <summary>Whether to keep going instead of stopping to fight, since kills do not win.</summary>
    public static bool IsInAHurry(Worm worm, Worm enemy) =>
        enemy.Center.DistanceTo(worm.Center) > TooCloseToIgnore;

    /// <summary>Where the middle of a worm is when it stands there.</summary>
    private static Vector Above(Vector ground) => ground with { Y = ground.Y - Worm.Height / 2 };
}
