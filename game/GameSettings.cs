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
    public const int MostFlagsToWin = 20;

    public const int MostWeaponCrates = 10;
    public const int MostHealthCrates = 5;
    public const int MostPowerUpCrates = 3;
    public const int FewestCrateSeconds = 5;
    public const int MostCrateSeconds = 120;

    public const int LeastHealthPerCrate = 25;
    public const int MostHealthPerCrate = Worm.StartHealth;

    private const string File = "user://settings.cfg";
    private const string GameSection = "game";

    static GameSettings() => Load();

    public static PlayerSettings[] Players { get; } =
    [
        new() { Name = "Green", ColorIndex = 0 },
        new() { Name = "Blue", ColorIndex = 1 },
    ];

    public static GameMode Mode { get; set; }

    /// <summary>In capture the flag. The menu calls them rounds.</summary>
    public static int FlagsToWin { get; set; } = World.DefaultFlagsToWin;

    public static int KillsToWin { get; set; } = World.DefaultKillsToWin;

    /// <summary>What random maps are like.</summary>
    public static MapSettings Map { get; set; } = MapSettings.Default;

    /// <summary>Whether to play on <see cref="OwnMap"/> instead of random maps.</summary>
    public static bool PlaysOwnMap { get; set; }

    /// <summary>The name of the saved map that was chosen last. It may have been deleted since.</summary>
    public static string OwnMap { get; set; } = "";

    public static bool ShowMiniMap { get; set; } = true;

    /// <summary>What both players carry at the start, and when they come back after dying.</summary>
    public static StartWith StartWith { get; set; } = StartWith.AllWeapons;

    /// <summary>Everyone starts at the highest level of each power-up. They lose them when they die, like all others.</summary>
    public static bool StartWithAllPowerUps { get; set; }

    /// <summary>There are none when everyone starts with all weapons, since then there is nothing left to find.</summary>
    public static CrateDrops WeaponCrates { get; set; } = CrateDrops.Default;

    /// <summary>Players who start with nothing must be able to find a weapon.</summary>
    public static int FewestWeaponCrates => StartWith == StartWith.Nothing ? 1 : 0;

    public static CrateDrops HealthCrates { get; set; } = CrateDrops.Default;

    public static CrateDrops PowerUpCrates { get; set; } = CrateDrops.DefaultPowerUps;

    /// <summary>How much a health crate heals.</summary>
    public static int HealthPerCrate { get; set; } = World.DefaultHealthPerCrate;

    /// <summary>Whether players can find weapons in crates with the chosen settings.</summary>
    public static bool HasWeaponCrates => WeaponCrates.Max > 0 && !CrateWeapons.IsEmpty;

    public static WeaponsOnDeath WeaponsOnDeath { get; set; }

    /// <summary>Whether worms get hurt when they hit the ground too fast.</summary>
    public static bool FallsHurt { get; set; }

    /// <summary>Whether hits push worms.</summary>
    public static bool KnockBack { get; set; } = true;

    /// <summary>In percent. 0 is off.</summary>
    public static int MusicVolume { get; set; } = 70;

    /// <summary>In percent. 0 is off.</summary>
    public static int SoundVolume { get; set; } = 100;

    /// <summary>Whether weapons can destroy crates.</summary>
    public static bool CratesCanBreak { get; set; }

    /// <summary>Whether everyone can see which weapon is in a crate.</summary>
    public static bool ShowCrateContents { get; set; }

    /// <summary>Weapons that are not in the game. Kept instead of the chosen ones, so new weapons are always on.</summary>
    public static HashSet<Weapon> WeaponsLeftOut { get; } = [];

    public static ImmutableArray<Weapon> StartingWeapons => Mode == GameMode.GunGame ? ChosenWeapons : StartWith switch
    {
        StartWith.Nothing => [],
        StartWith.LightMachineGun => Weapon.AtStart,
        _ => ChosenWeapons,
    };

    /// <summary>Only weapons that players do not already start with.</summary>
    public static ImmutableArray<Weapon> CrateWeapons => ChosenWeapons.RemoveRange(StartingWeapons);

    private static ImmutableArray<Weapon> ChosenWeapons => Weapon.All.RemoveAll(WeaponsLeftOut.Contains);

    /// <summary>The map for a new round. If the chosen map is gone, it is a random one.</summary>
    public static Terrain CreateMap(uint seed) =>
        (PlaysOwnMap ? SavedMaps.Load(OwnMap) : null) ?? MapGenerator.Create(seed, Map);

    public static void Save()
    {
        var file = new ConfigFile();
        file.SetValue(GameSection, "mode", (int)Mode);
        file.SetValue(GameSection, "flags_to_win", FlagsToWin);
        file.SetValue(GameSection, "kills_to_win", KillsToWin);
        file.SetValue(GameSection, "map_size", Map.Size.Name);
        file.SetValue(GameSection, "map_dirt", Map.DirtPercent);
        file.SetValue(GameSection, "map_rock", Map.RockPercent);
        file.SetValue(GameSection, "plays_own_map", PlaysOwnMap);
        file.SetValue(GameSection, "own_map", OwnMap);
        file.SetValue(GameSection, "show_mini_map", ShowMiniMap);
        file.SetValue(GameSection, "start_with", (int)StartWith);
        file.SetValue(GameSection, "start_with_all_power_ups", StartWithAllPowerUps);
        SaveCrates(file, "weapon_crates", WeaponCrates);
        SaveCrates(file, "health_crates", HealthCrates);
        SaveCrates(file, "power_up_crates", PowerUpCrates);
        file.SetValue(GameSection, "health_per_crate", HealthPerCrate);
        file.SetValue(GameSection, "crates_can_break", CratesCanBreak);
        file.SetValue(GameSection, "show_crate_contents", ShowCrateContents);
        file.SetValue(GameSection, "falls_hurt", FallsHurt);
        file.SetValue(GameSection, "knock_back", KnockBack);
        file.SetValue(GameSection, "music_volume", MusicVolume);
        file.SetValue(GameSection, "sound_volume", SoundVolume);
        file.SetValue(GameSection, "weapons_on_death", (int)WeaponsOnDeath);
        file.SetValue(GameSection, "weapons_left_out", WeaponsLeftOut.Select(weapon => weapon.Name).ToArray());
        for (var player = 0; player < Players.Length; player++)
        {
            var section = SectionOf(player);
            file.SetValue(section, "name", Players[player].Name);
            file.SetValue(section, "color", Players[player].ColorIndex);
            file.SetValue(section, "character", Players[player].CharacterIndex);
            file.SetValue(section, "voice", Players[player].VoiceIndex);
            file.SetValue(section, "played_by", Players[player].PlayedByIndex);
            file.SetValue(section, "auto_weapon_swap", Players[player].AutoWeaponSwap);
            file.SetValue(section, "damage_taken", Players[player].DamageTaken);
            foreach (var action in KeyBinds.Actions)
            {
                file.SetValue(section, $"key_{action}", (long)KeyBinds.KeyOf(player, action));
            }

            foreach (var action in KeyBinds.GamepadActions)
            {
                file.SetValue(section, $"gamepad_{action}", KeyBinds.ButtonOf(player, action).ToString());
            }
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

        Mode = (GameMode)LoadIndex(file, GameSection, "mode", (int)Mode, Enum.GetValues<GameMode>().Length);
        FlagsToWin = Math.Clamp(file.GetValue(GameSection, "flags_to_win", FlagsToWin).AsInt32(), 1, MostFlagsToWin);
        KillsToWin = Math.Clamp(file.GetValue(GameSection, "kills_to_win", KillsToWin).AsInt32(), 1, MostKillsToWin);
        Map = new MapSettings(
            LoadMapSize(file),
            Math.Clamp(
                file.GetValue(GameSection, "map_dirt", Map.DirtPercent).AsInt32(),
                MapSettings.LeastDirt,
                MapSettings.MostDirt),
            Math.Clamp(file.GetValue(GameSection, "map_rock", Map.RockPercent).AsInt32(), 0, MapSettings.MostRock));
        PlaysOwnMap = file.GetValue(GameSection, "plays_own_map", PlaysOwnMap).AsBool();
        OwnMap = file.GetValue(GameSection, "own_map", OwnMap).AsString();
        ShowMiniMap = file.GetValue(GameSection, "show_mini_map", ShowMiniMap).AsBool();
        StartWith = (StartWith)LoadIndex(file, GameSection, "start_with", (int)StartWith, Enum.GetValues<StartWith>().Length);
        StartWithAllPowerUps = file.GetValue(GameSection, "start_with_all_power_ups", StartWithAllPowerUps).AsBool();
        WeaponCrates = LoadCrates(file, "weapon_crates", WeaponCrates, FewestWeaponCrates, MostWeaponCrates);
        HealthCrates = LoadCrates(file, "health_crates", HealthCrates, 0, MostHealthCrates);
        PowerUpCrates = LoadCrates(file, "power_up_crates", PowerUpCrates, 0, MostPowerUpCrates);
        HealthPerCrate = Math.Clamp(
            file.GetValue(GameSection, "health_per_crate", HealthPerCrate).AsInt32(),
            LeastHealthPerCrate,
            MostHealthPerCrate);
        CratesCanBreak = file.GetValue(GameSection, "crates_can_break", CratesCanBreak).AsBool();
        ShowCrateContents = file.GetValue(GameSection, "show_crate_contents", ShowCrateContents).AsBool();
        FallsHurt = file.GetValue(GameSection, "falls_hurt", FallsHurt).AsBool();
        KnockBack = file.GetValue(GameSection, "knock_back", KnockBack).AsBool();
        MusicVolume = Math.Clamp(file.GetValue(GameSection, "music_volume", MusicVolume).AsInt32(), 0, 100);
        SoundVolume = Math.Clamp(file.GetValue(GameSection, "sound_volume", SoundVolume).AsInt32(), 0, 100);
        WeaponsOnDeath = (WeaponsOnDeath)LoadIndex(
            file, GameSection, "weapons_on_death", (int)WeaponsOnDeath, Enum.GetValues<WeaponsOnDeath>().Length);
        var leftOut = file.GetValue(GameSection, "weapons_left_out", Array.Empty<string>()).AsStringArray();
        WeaponsLeftOut.UnionWith(Weapon.All.Where(weapon => leftOut.Contains(weapon.Name)));
        for (var player = 0; player < Players.Length; player++)
        {
            var section = SectionOf(player);
            var settings = Players[player];
            settings.Name = file.GetValue(section, "name", settings.Name).AsString();
            settings.ColorIndex = LoadIndex(file, section, "color", settings.ColorIndex, PlayerSettings.Colors.Length);
            settings.CharacterIndex = LoadIndex(file, section, "character", settings.CharacterIndex, Character.All.Length);
            settings.VoiceIndex = LoadIndex(file, section, "voice", settings.VoiceIndex, Voice.All.Length);
            settings.PlayedByIndex = LoadIndex(
                file, section, "played_by", settings.PlayedByIndex, BotLevel.All.Length + 1);
            settings.AutoWeaponSwap = file.GetValue(section, "auto_weapon_swap", settings.AutoWeaponSwap).AsBool();
            settings.DamageTaken = Math.Clamp(
                file.GetValue(section, "damage_taken", settings.DamageTaken).AsInt32(),
                PlayerSettings.LeastDamageTaken,
                PlayerSettings.MostDamageTaken);
            foreach (var action in KeyBinds.Actions)
            {
                var key = file.GetValue(section, $"key_{action}", (long)KeyBinds.KeyOf(player, action)).AsInt64();
                KeyBinds.Load(player, action, (Key)key);
            }

            foreach (var action in KeyBinds.GamepadActions)
            {
                if (GamepadButtons.FromName(file.GetValue(section, $"gamepad_{action}", "").AsString()) is { } button)
                {
                    KeyBinds.Load(player, action, button);
                }
            }
        }
    }

    private static void SaveCrates(ConfigFile file, string name, CrateDrops crates)
    {
        file.SetValue(GameSection, $"{name}_max", crates.Max);
        file.SetValue(GameSection, $"{name}_seconds", crates.Seconds);
    }

    private static CrateDrops LoadCrates(ConfigFile file, string name, CrateDrops current, int fewest, int most) => new(
        Math.Clamp(file.GetValue(GameSection, $"{name}_max", current.Max).AsInt32(), fewest, most),
        Math.Clamp(
            file.GetValue(GameSection, $"{name}_seconds", current.Seconds).AsInt32(),
            FewestCrateSeconds,
            MostCrateSeconds));

    private static int LoadIndex(ConfigFile file, string section, string key, int current, int count) =>
        Math.Clamp(file.GetValue(section, key, current).AsInt32(), 0, count - 1);

    private static MapSize LoadMapSize(ConfigFile file)
    {
        var value = file.GetValue(GameSection, "map_size", Map.Size.Name);

        // It used to be saved as a number, when there were only three sizes.
        ImmutableArray<MapSize> numbered = [MapSize.Small, MapSize.Medium, MapSize.Large];
        return value.VariantType == Variant.Type.Int
            ? numbered[Math.Clamp(value.AsInt32(), 0, numbered.Length - 1)]
            : MapSize.All.FirstOrDefault(size => size.Name == value.AsString()) ?? Map.Size;
    }

    private static string SectionOf(int player) => $"player{player + 1}";
}
