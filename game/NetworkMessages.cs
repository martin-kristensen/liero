using System;
using System.Linq;
using System.Text.Json;
using Liero.Core;

namespace Liero.Game;

/// <summary>What the first byte of a message says about the rest.</summary>
public enum MessageKind : byte
{
    // From a guest to the host.
    Hello,
    People,
    SwitchTeam,
    Checksum,
    AskForPause,

    // From the host to the guests.
    Refused,
    Lobby,
    Start,
    End,
    Pause,
    News,
}

/// <summary>The first thing a guest says.</summary>
/// <param name="Version">See <see cref="GameVersion"/>.</param>
/// <param name="Rules">Finds differences in the rules between two games with the same version. See <see cref="Core.Network.RulesCheck"/>.</param>
public sealed record Hello(string Version, uint Rules, string Computer, Person[] People);

/// <summary>What someone has chosen for their worm.</summary>
public sealed record Person(
    string Name,
    int ColorIndex,
    int CharacterIndex,
    int VoiceIndex,
    int AimSpeedIndex,
    bool AutoWeaponSwap,
    int DamageTaken)
{
    public const int LongestName = 12;

    public static Person From(PlayerSettings player) => new(
        player.Name,
        player.ColorIndex,
        player.CharacterIndex,
        player.VoiceIndex,
        player.AimSpeedIndex,
        player.AutoWeaponSwap,
        player.DamageTaken);

    /// <summary>It can come from another computer, so nothing in it can be trusted.</summary>
    public PlayerSettings ToPlayer(int team = 0, int botLevel = PlayerSettings.NormalBot) => new()
    {
        Name = CleanName(),
        ColorIndex = Limit(ColorIndex, PlayerSettings.Colors.Length),
        CharacterIndex = Limit(CharacterIndex, Character.All.Length),
        VoiceIndex = Limit(VoiceIndex, Voice.All.Length),
        AimSpeedIndex = Limit(AimSpeedIndex, AimSpeed.All.Length),
        AutoWeaponSwap = AutoWeaponSwap,
        DamageTaken = Math.Clamp(DamageTaken, PlayerSettings.LeastDamageTaken, PlayerSettings.MostDamageTaken),
        TeamIndex = Limit(team, GameSettings.TeamColors.Length),
        BotLevelIndex = Limit(botLevel, BotLevel.All.Length),
    };

    private static int Limit(int index, int count) => Math.Clamp(index, 0, count - 1);

    private string CleanName()
    {
        var name = string.Concat((Name ?? "").Where(letter => !char.IsControl(letter)).Take(LongestName)).Trim();
        return name.Length > 0 ? name : "Player";
    }
}

/// <summary>One of the worms in the match, and who plays it.</summary>
/// <param name="Owner">The number of the computer, or <see cref="Core.Network.HostTurns.Bot"/>.</param>
/// <param name="Slot">Which of the players on that computer.</param>
public sealed record Seat(int Owner, int Slot, string Computer, Person Person, int Team, int BotLevel)
{
    public PlayerSettings ToPlayer() => Person.ToPlayer(Team, BotLevel);
}

/// <param name="You">The number of the computer that this was sent to. The host is 0.</param>
/// <param name="Map">What to call the map.</param>
/// <param name="Watching">Those there was no place for.</param>
public sealed record Lobby(int You, string Host, MatchRules Rules, string Map, Seat[] Seats, string[] Watching)
{
    public PlayerSettings[] CreatePlayers() => [.. Seats.Select(seat => seat.ToPlayer())];
}

/// <summary>All that a computer needs to play the same round as the others.</summary>
/// <param name="Delay">Ticks from when a button is pressed until it counts.</param>
/// <param name="Map">See <see cref="Core.Network.TerrainPacker"/>.</param>
public sealed record MatchStart(int Round, uint Seed, int Delay, byte[] Map, Lobby Lobby);

/// <summary>Someone wants to stop the match for a while, or go on.</summary>
/// <param name="HasLostGamepad">Whether it is because a gamepad was unplugged.</param>
public sealed record PauseRequest(bool IsPaused, bool HasLostGamepad);

/// <summary>Whether the match is paused for everyone.</summary>
/// <param name="Reason">Who did it, or why.</param>
public sealed record PauseState(bool IsPaused, string Reason)
{
    public static readonly PauseState Playing = new(IsPaused: false, "");
}

public sealed record WorldChecksum(int Round, int Tick, uint Value);

/// <summary>Turns messages into bytes and back.</summary>
public static class Message
{
    public static byte[] Create<T>(MessageKind kind, T content) =>
        [(byte)kind, .. JsonSerializer.SerializeToUtf8Bytes(content)];

    /// <summary>Returns null if it is not such a message.</summary>
    public static T? Read<T>(byte[] message)
        where T : class
    {
        try
        {
            return JsonSerializer.Deserialize<T>(message.AsSpan(1));
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
