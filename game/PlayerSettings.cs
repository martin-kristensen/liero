using System.Linq;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>What a player has chosen in the menu.</summary>
public sealed class PlayerSettings
{
    /// <summary>
    /// Far enough from each other, the ground and the dark tunnels to tell worms apart. New ones go last, since saved settings and
    /// computers in a network game only know the place in this list.
    /// </summary>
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
        new(0f, 0.44f, 0.08f),
        new(0.16f, 0.2f, 0.7f),
        new(0.6f, 0.04f, 0.2f),
        new(0.6f, 0.6f, 0.06f),
        new(0f, 0.6f, 0.55f),
        new(0.54f, 0.07f, 0.7f),
        new(0.88f, 0.08f, 0.6f),
        new(0.8f, 0.74f, 1f),
    ];

    public static readonly string[] ColorNames =
    [
        "Green", "Blue", "Red", "Yellow", "Orange", "Purple", "Pink", "Turquoise",
        "Dark green", "Dark blue", "Dark red", "Olive", "Teal", "Violet", "Magenta", "Lavender",
    ];

    public const int NormalBot = 1;

    public required string Name { get; set; }

    public required int ColorIndex { get; set; }

    public string ColorName => ColorNames[ColorIndex];

    /// <summary>Whether the player has chosen a name. Everyone else is called after their color.</summary>
    public bool HasOwnName => !ColorNames.Contains(Name);

    /// <summary>Which team the player is in, when there are teams.</summary>
    public int TeamIndex { get; set; }

    public int CharacterIndex { get; set; }

    public int VoiceIndex { get; set; } = 1;

    public int AimSpeedIndex { get; set; } = AimSpeed.All.IndexOf(AimSpeed.Normal);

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

    public void ChangeColor(int index)
    {
        ColorIndex = index;
        NameAfterColor();
    }

    /// <summary>Unless the player has a name of their own.</summary>
    public void NameAfterColor()
    {
        if (!HasOwnName)
        {
            Name = ColorName;
        }
    }

    public Character Character => Character.All[CharacterIndex];

    public Voice Voice => Voice.All[VoiceIndex];

    public AimSpeed AimSpeed => AimSpeed.All[AimSpeedIndex];
}
