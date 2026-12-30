using Liero.Core;

namespace Liero.Game;

/// <summary>
/// The settings from the menu that must be the same on all computers in a network match. The host sends its own to the
/// others.
/// </summary>
public sealed record MatchRules
{
    public required GameMode Mode { get; init; }
    public required int PlayerCount { get; init; }
    public required bool WantsTeams { get; init; }
    public required int[] TeamColors { get; init; }
    public required bool FriendlyFire { get; init; }
    public required int FlagsToWin { get; init; }
    public required int KillsToWin { get; init; }
    public required StartWith StartWith { get; init; }
    public required bool StartWithAllPowerUps { get; init; }
    public required CrateDrops WeaponCrates { get; init; }
    public required CrateDrops HealthCrates { get; init; }
    public required CrateDrops PowerUpCrates { get; init; }
    public required int HealthPerCrate { get; init; }
    public required bool CratesCanBreak { get; init; }
    public required bool ShowCrateContents { get; init; }
    public required bool FallsHurt { get; init; }
    public required bool KnockBack { get; init; }
    public required WeaponsOnDeath WeaponsOnDeath { get; init; }

    /// <summary>The names of the weapons that are not in the game.</summary>
    public required string[] WeaponsLeftOut { get; init; }
}
