namespace Liero.Core;

/// <summary>Decides what a bot goes for in capture the flag.</summary>
internal static class BotPlan
{
    /// <summary>On its way to a flag, it only stops for an enemy that is closer than this.</summary>
    private const int TooCloseToIgnore = 15 * Units.PerCell;

    /// <summary>Where to go, or null when it is best to go for the enemy, or when there are no flags.</summary>
    public static Vector? FindFlagGoal(World world, Worm worm)
    {
        if (world.Mode != GameMode.CaptureTheFlag)
        {
            return null;
        }

        var own = world.Flags.First(flag => flag.Owner == worm);
        if (own.Carrier != null)
        {
            return null;
        }

        // A flag on the ground is not safe, and without it at home it cannot score.
        if (!own.IsHome)
        {
            return Above(own.Position);
        }

        return CarriesFlag(world, worm)
            ? Above(own.Home)
            : Above(world.Flags
                .Where(flag => flag != own)
                .MinBy(flag => flag.Position.DistanceTo(worm.Position))!.Position);
    }

    private static bool CarriesFlag(World world, Worm worm) => world.Flags.Any(flag => flag.Carrier == worm);

    /// <summary>Whether to keep going instead of stopping to fight, since kills do not win.</summary>
    public static bool IsInAHurry(Worm worm, Worm enemy) =>
        enemy.Center.DistanceTo(worm.Center) > TooCloseToIgnore;

    /// <summary>Where the middle of a worm is when it stands there.</summary>
    private static Vector Above(Vector ground) => ground with { Y = ground.Y - Worm.Height / 2 };
}
