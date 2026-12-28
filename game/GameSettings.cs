using System;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>Everything chosen in the menu. It is saved to a file, so it is still there next time.</summary>
public static class GameSettings
{
    public const int MostKillsToWin = 50;

    private const string File = "user://settings.cfg";
    private const string GameSection = "game";

    static GameSettings() => Load();

    public static PlayerSettings[] Players { get; } =
    [
        new() { Name = "Green", ColorIndex = 0 },
        new() { Name = "Blue", ColorIndex = 1 },
    ];

    public static int KillsToWin { get; set; } = World.DefaultKillsToWin;

    /// <summary>Both players carry every weapon from the start, instead of finding them in crates.</summary>
    public static bool StartWithAllWeapons { get; set; } = true;

    public static void Save()
    {
        var file = new ConfigFile();
        file.SetValue(GameSection, "kills_to_win", KillsToWin);
        file.SetValue(GameSection, "start_with_all_weapons", StartWithAllWeapons);
        for (var player = 0; player < Players.Length; player++)
        {
            var section = SectionOf(player);
            file.SetValue(section, "name", Players[player].Name);
            file.SetValue(section, "color", Players[player].ColorIndex);
            file.SetValue(section, "voice", Players[player].VoiceIndex);
        }

        var error = file.Save(File);
        if (error != Error.Ok)
        {
            GD.PushWarning($"Could not save the settings: {error}");
        }
    }

    private static void Load()
    {
        // There is no file the first time, and then the choices above are used.
        var file = new ConfigFile();
        if (file.Load(File) != Error.Ok)
        {
            return;
        }

        KillsToWin = Math.Clamp(file.GetValue(GameSection, "kills_to_win", KillsToWin).AsInt32(), 1, MostKillsToWin);
        StartWithAllWeapons = file.GetValue(GameSection, "start_with_all_weapons", StartWithAllWeapons).AsBool();
        for (var player = 0; player < Players.Length; player++)
        {
            var section = SectionOf(player);
            var settings = Players[player];
            settings.Name = file.GetValue(section, "name", settings.Name).AsString();
            settings.ColorIndex = LoadIndex(file, section, "color", settings.ColorIndex, PlayerSettings.Colors.Length);
            settings.VoiceIndex = LoadIndex(file, section, "voice", settings.VoiceIndex, Voice.All.Length);
        }
    }

    private static int LoadIndex(ConfigFile file, string section, string key, int current, int count) =>
        Math.Clamp(file.GetValue(section, key, current).AsInt32(), 0, count - 1);

    private static string SectionOf(int player) => $"player{player + 1}";
}
