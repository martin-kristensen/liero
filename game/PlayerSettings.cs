using Godot;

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

    public required string Name { get; set; }

    public required int ColorIndex { get; set; }

    public int CharacterIndex { get; set; }

    public int VoiceIndex { get; set; } = 1;

    /// <summary>Whether the worm switches to a weapon when it takes one from a crate.</summary>
    public bool AutoWeaponSwap { get; set; } = true;

    public Color Color => Colors[ColorIndex];

    public Character Character => Character.All[CharacterIndex];

    public Voice Voice => Voice.All[VoiceIndex];
}
