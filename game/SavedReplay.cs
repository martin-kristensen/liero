using System;
using System.Linq;
using System.Text.Json.Serialization;
using Godot;
using Liero.Core;
using Liero.Core.Network;

namespace Liero.Game;

/// <summary>All that is needed to play a round again. It is what the file of a replay contains.</summary>
/// <param name="RulesCheck">See <see cref="Core.Network.RulesCheck"/>. Any change in the rules would make another round of it.</param>
/// <param name="Map">What the map was like when the round started. See <see cref="TerrainPacker"/>.</param>
/// <param name="Winner">The place of the winner among the players.</param>
/// <param name="Ticks">How long the round took.</param>
/// <param name="Checksum">Of the world at the end, to know for sure that it is the same round.</param>
/// <param name="Buttons">See <see cref="Recording.Pack"/>.</param>
public sealed record SavedReplay(
    DateTime Date,
    uint RulesCheck,
    MatchRules Rules,
    ReplayPlayer[] Players,
    uint Seed,
    byte[] Map,
    int Winner,
    int Ticks,
    uint Checksum,
    byte[] Buttons)
{
    [JsonIgnore]
    public bool IsFromOtherVersion => RulesCheck != Core.Network.RulesCheck.Value;

    /// <summary>Whether all parts are there. The file may have been changed, or come from someone else.</summary>
    [JsonIgnore]
    public bool IsComplete =>
        Rules is { TeamColors.Length: 2 }
        && Rules.TeamColors.All(color => color >= 0 && color < PlayerSettings.Colors.Length)
        && Players is { Length: >= GameSettings.FewestPlayers and <= GameSettings.MostPlayers }
        && Players.All(player => player is { Person: not null, Team: 0 or 1 })
        && Winner >= 0
        && Winner < Players.Length
        && Map != null
        && Buttons != null;

    private bool HasTeams => Rules.WantsTeams && Rules.PlayerCount > GameSettings.FewestPlayers;

    [JsonIgnore]
    public string WinnerName => HasTeams
        ? $"{PlayerSettings.ColorNames[Rules.TeamColors[Players[Winner].Team]]} team"
        : Players[Winner].ToSettings().Name;

    /// <summary>For the round that was just played, with the rules and players as they are now.</summary>
    public static SavedReplay Create(Recording recording, Terrain map, uint seed)
    {
        var world = recording.World;
        return new SavedReplay(
            DateTime.Now,
            Core.Network.RulesCheck.Value,
            GameSettings.GetRules(),
            [.. GameSettings.Players.Select(player => new ReplayPlayer(Person.From(player), player.TeamIndex))],
            seed,
            TerrainPacker.Pack(map),
            Enumerable.Range(0, world.Worms.Count).First(player => world.Worms[player] == world.Winner),
            recording.Length,
            world.GetChecksum(),
            recording.Pack());
    }

    /// <summary>
    /// Returns null if it does not give the same round any more. <see cref="GameSettings"/> must have its rules and
    /// players for as long as the recording is used.
    /// </summary>
    public Recording? CreateRecording()
    {
        if (TerrainPacker.Unpack(Map) is not { } map)
        {
            return null;
        }

        var recording = Recording.Unpack(Buttons, () => GameSettings.CreateWorld(map.Copy(), Seed));
        return recording?.PlayUntil(recording.Length).GetChecksum() == Checksum ? recording : null;
    }

    public Color ColorOf(int player) => PlayerSettings.Colors[
        HasTeams ? Rules.TeamColors[Players[player].Team] : Players[player].ToSettings().ColorIndex];
}

/// <summary>One of the worms, no matter if a person or a bot played it.</summary>
public sealed record ReplayPlayer(Person Person, int Team)
{
    public PlayerSettings ToSettings() => Person.ToPlayer(Team);
}
