using Godot;

namespace Liero.Game;

/// <summary>The version of the game, such as 0.1.0. It is only written in the project settings, under Application > Config.</summary>
public static class GameVersion
{
    public static string Current { get; } = ProjectSettings.GetSetting("application/config/version").AsString();
}
