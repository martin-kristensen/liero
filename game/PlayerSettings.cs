using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>What a player has chosen in the menu.</summary>
public sealed class PlayerSettings
{
    public static readonly Color[] Colors =
    [
        new(0.48f, 0.85f, 0.3f),
        new(0.3f, 0.6f, 1f),
        new(0.95f, 0.3f, 0.25f),
        new(1f, 0.85f, 0.25f),
        new(1f, 0.55f, 0.15f),
        new(0.7f, 0.4f, 0.95f),
        new(1f, 0.5f, 0.8f),
        new(0.3f, 0.9f, 0.85f),
    ];

    public static readonly string[] ColorNames =
        ["Green", "Blue", "Red", "Yellow", "Orange", "Purple", "Pink", "Turquoise"];

    private const int NormalBot = 1;

    public required string Name { get; set; }

    public required int ColorIndex { get; set; }

    /// <summary>Which team the player is in, when there are teams.</summary>
    public int TeamIndex { get; set; }

    public int CharacterIndex { get; set; }

    public int VoiceIndex { get; set; } = 1;

    /// <summary>What this player plays with, or null for nothing. No two players have the same.</summary>
    public Controller? Controller { get; set; }

    /// <summary>How good the bot is when nobody plays this worm.</summary>
    public int BotLevelIndex { get; set; } = NormalBot;

    /// <summary>The bot that plays this worm, or null when a person does.</summary>
    public BotLevel? Bot => Controller is { IsConnected: true } ? null : BotLevel.All[BotLevelIndex];

    /// <summary>Whether the worm switches to a weapon when it takes one from a crate.</summary>
    public bool AutoWeaponSwap { get; set; } = true;

    public const int LeastDamageTaken = 50;
    public const int MostDamageTaken = 150;

    /// <summary>In percent, to make the fight fair between good and new players.</summary>
    public int DamageTaken { get; set; } = 100;

    /// <summary>Teammates all have the color of their team.</summary>
    public Color Color => Colors[GameSettings.HasTeams ? GameSettings.TeamColors[TeamIndex] : ColorIndex];

    public Character Character => Character.All[CharacterIndex];

    public Voice Voice => Voice.All[VoiceIndex];
}
