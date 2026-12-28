using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Godot;
using Liero.Core;

namespace Liero.Game;

public enum StartWith
{
    Nothing,
    LightMachineGun,
    AllWeapons,
}

/// <summary>Everything chosen in the menu. It is saved to a file, so it is still there next time.</summary>
public static class GameSettings
{
    public const int MostKillsToWin = 50;

    public const int LeastHealthPerCrate = 25;
    public const int MostHealthPerCrate = Worm.MaxHealth;

    private const string File = "user://settings.cfg";
    private const string GameSection = "game";

    static GameSettings() => Load();

    public static PlayerSettings[] Players { get; } =
    [
        new() { Name = "Green", ColorIndex = 0 },
        new() { Name = "Blue", ColorIndex = 1 },
    ];

    public static int KillsToWin { get; set; } = World.DefaultKillsToWin;

    public static MapSize MapSize { get; set; } = MapSize.Small;

    /// <summary>What both players carry at the start, and when they come back after dying.</summary>
    public static StartWith StartWith { get; set; } = StartWith.AllWeapons;

    /// <summary>What was chosen in the menu. See <see cref="WeaponDropsInGame"/> for what it comes to.</summary>
    public static WeaponDrops WeaponDrops { get; set; } = WeaponDrops.Normal;

    /// <summary>There is nothing to drop when everyone has it all, and without any weapons nobody could win.</summary>
    public static WeaponDrops WeaponDropsInGame => StartWith switch
    {
        StartWith.AllWeapons => WeaponDrops.None,
        StartWith.Nothing when WeaponDrops == WeaponDrops.None => WeaponDrops.Rare,
        _ => WeaponDrops,
    };

    public static bool HasHealthCrates { get; set; } = true;

    /// <summary>How much a health crate heals. Kept while they are turned off, for when they are turned on again.</summary>
    public static int HealthPerCrate { get; set; } = World.DefaultHealthPerCrate;

    /// <summary>Weapons that are not in the game. Kept instead of the chosen ones, so new weapons are always on.</summary>
    public static HashSet<Weapon> WeaponsLeftOut { get; } = [];

    public static ImmutableArray<Weapon> StartingWeapons => StartWith switch
    {
        StartWith.Nothing => [],
        StartWith.LightMachineGun => Weapon.AtStart,
        _ => ChosenWeapons,
    };

    /// <summary>Only weapons that players do not already start with.</summary>
    public static ImmutableArray<Weapon> CrateWeapons => ChosenWeapons.RemoveRange(StartingWeapons);

    private static ImmutableArray<Weapon> ChosenWeapons => Weapon.All.RemoveAll(WeaponsLeftOut.Contains);

    public static void Save()
    {
        var file = new ConfigFile();
        file.SetValue(GameSection, "kills_to_win", KillsToWin);
        file.SetValue(GameSection, "map_size", MapSize.All.IndexOf(MapSize));
        file.SetValue(GameSection, "start_with", (int)StartWith);
        file.SetValue(GameSection, "weapon_drops", WeaponDrops.All.IndexOf(WeaponDrops));
        file.SetValue(GameSection, "health_crates", HasHealthCrates);
        file.SetValue(GameSection, "health_per_crate", HealthPerCrate);
        file.SetValue(GameSection, "weapons_left_out", WeaponsLeftOut.Select(weapon => weapon.Name).ToArray());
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
        MapSize = MapSize.All[LoadIndex(file, GameSection, "map_size", MapSize.All.IndexOf(MapSize), MapSize.All.Length)];
        StartWith = (StartWith)LoadIndex(file, GameSection, "start_with", (int)StartWith, Enum.GetValues<StartWith>().Length);
        WeaponDrops = WeaponDrops.All[
            LoadIndex(file, GameSection, "weapon_drops", WeaponDrops.All.IndexOf(WeaponDrops), WeaponDrops.All.Length)];
        HasHealthCrates = file.GetValue(GameSection, "health_crates", HasHealthCrates).AsBool();
        HealthPerCrate = Math.Clamp(
            file.GetValue(GameSection, "health_per_crate", HealthPerCrate).AsInt32(),
            LeastHealthPerCrate,
            MostHealthPerCrate);
        var leftOut = file.GetValue(GameSection, "weapons_left_out", Array.Empty<string>()).AsStringArray();
        WeaponsLeftOut.UnionWith(Weapon.All.Where(weapon => leftOut.Contains(weapon.Name)));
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
