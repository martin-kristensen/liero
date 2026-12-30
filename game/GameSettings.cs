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

    static GameSettings()
    {
        Load();
        KeyBinds.Apply();
    }

    public const int FewestPlayers = 2;

    /// <summary>Also the ones that are not playing now, since their choices are kept.</summary>
    public static PlayerSettings[] AllPlayers { get; } =
    [
        new() { Name = "Green", ColorIndex = 0, Controller = Controller.LeftKeys },
        new() { Name = "Blue", ColorIndex = 1, Controller = Controller.RightKeys },
        new() { Name = "Red", ColorIndex = 2, TeamIndex = 1 },
        new() { Name = "Yellow", ColorIndex = 3, TeamIndex = 1 },
    ];

    /// <summary>The number of players chosen in the menu.</summary>
    public static int PlayerCount { get; set; } = FewestPlayers;

    /// <summary>The ones who play. There are only two flags, so without teams only two can play for them.</summary>
    public static PlayerSettings[] Players =>
        AllPlayers[..(Mode == GameMode.CaptureTheFlag && !HasTeams ? FewestPlayers : PlayerCount)];

    /// <summary>Whether teams are chosen in the menu. Two players are always against each other.</summary>
    public static bool WantsTeams { get; set; }

    public static bool HasTeams => WantsTeams && PlayerCount > FewestPlayers;

    /// <summary>For each team, its place in <see cref="PlayerSettings.Colors"/>.</summary>
    public static int[] TeamColors { get; } = [1, 2];

    /// <summary>Whether players can hurt their teammates.</summary>
    public static bool FriendlyFire { get; set; }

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

    /// <summary>What all players carry at the start, and when they come back after dying.</summary>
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

    public static string TeamName(int team) => $"{PlayerSettings.ColorNames[TeamColors[team]]} team";

    /// <summary>In capture the flag, the color of a flag, which belongs to a team or to a player.</summary>
    public static Color FlagColor(int flag) =>
        HasTeams ? PlayerSettings.Colors[TeamColors[flag]] : AllPlayers[flag].Color;

    /// <summary>
    /// Makes sure that both teams have a player, and that teammates have different characters, since they have the same
    /// color.
    /// </summary>
    /// <param name="newest">The player who has just changed teams, and has to pick another character if there is one like it.</param>
    public static void MakeTeamsWork(PlayerSettings? newest = null)
    {
        if (!HasTeams)
        {
            return;
        }

        var playing = AllPlayers[..PlayerCount];
        if (playing.All(player => player.TeamIndex == playing[0].TeamIndex))
        {
            playing[^1].TeamIndex = 1 - playing[0].TeamIndex;
        }

        List<PlayerSettings> done = [];
        foreach (var player in playing.OrderBy(player => player == newest))
        {
            var taken = done.Where(other => other.TeamIndex == player.TeamIndex).Select(other => other.CharacterIndex).ToList();
            if (taken.Contains(player.CharacterIndex))
            {
                player.CharacterIndex = Enumerable.Range(0, Character.All.Length).Except(taken).First();
            }

            done.Add(player);
        }
    }

    /// <summary>
    /// Gives a new color to each player who has the same as one before them, since their worms would be impossible to
    /// tell apart.
    /// </summary>
    public static void MakeColorsDifferent()
    {
        for (var player = 1; player < AllPlayers.Length; player++)
        {
            if (AllPlayers.Take(player).Any(other => other.ColorIndex == AllPlayers[player].ColorIndex))
            {
                AllPlayers[player].ColorIndex = Enumerable.Range(0, PlayerSettings.Colors.Length)
                    .First(color => AllPlayers.All(other => other.ColorIndex != color));
            }
        }
    }

    public static void Save()
    {
        var file = new ConfigFile();
        file.SetValue(GameSection, "mode", (int)Mode);
        file.SetValue(GameSection, "player_count", PlayerCount);
        file.SetValue(GameSection, "teams", WantsTeams);
        file.SetValue(GameSection, "team_colors", TeamColors);
        file.SetValue(GameSection, "friendly_fire", FriendlyFire);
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
        SaveKeys(file);
        for (var player = 0; player < AllPlayers.Length; player++)
        {
            var section = SectionOf(player);
            file.SetValue(section, "name", AllPlayers[player].Name);
            file.SetValue(section, "color", AllPlayers[player].ColorIndex);
            file.SetValue(section, "team", AllPlayers[player].TeamIndex);
            file.SetValue(section, "character", AllPlayers[player].CharacterIndex);
            file.SetValue(section, "voice", AllPlayers[player].VoiceIndex);
            file.SetValue(section, "controller", AllPlayers[player].Controller?.Name ?? "");
            file.SetValue(section, "bot_level", AllPlayers[player].BotLevelIndex);
            file.SetValue(section, "auto_weapon_swap", AllPlayers[player].AutoWeaponSwap);
            file.SetValue(section, "damage_taken", AllPlayers[player].DamageTaken);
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
        PlayerCount = Math.Clamp(
            file.GetValue(GameSection, "player_count", PlayerCount).AsInt32(), FewestPlayers, AllPlayers.Length);
        WantsTeams = file.GetValue(GameSection, "teams", WantsTeams).AsBool();
        FriendlyFire = file.GetValue(GameSection, "friendly_fire", FriendlyFire).AsBool();
        LoadTeamColors(file);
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
        LoadKeys(file);
        for (var player = 0; player < AllPlayers.Length; player++)
        {
            var section = SectionOf(player);
            var settings = AllPlayers[player];
            settings.Name = file.GetValue(section, "name", settings.Name).AsString();
            settings.ColorIndex = LoadIndex(file, section, "color", settings.ColorIndex, PlayerSettings.Colors.Length);
            settings.TeamIndex = LoadIndex(file, section, "team", settings.TeamIndex, TeamColors.Length);
            settings.CharacterIndex = LoadIndex(file, section, "character", settings.CharacterIndex, Character.All.Length);
            settings.VoiceIndex = LoadIndex(file, section, "voice", settings.VoiceIndex, Voice.All.Length);
            LoadController(file, section, settings);
            settings.AutoWeaponSwap = file.GetValue(section, "auto_weapon_swap", settings.AutoWeaponSwap).AsBool();
            settings.DamageTaken = Math.Clamp(
                file.GetValue(section, "damage_taken", settings.DamageTaken).AsInt32(),
                PlayerSettings.LeastDamageTaken,
                PlayerSettings.MostDamageTaken);
        }

        MakeColorsDifferent();
        MakeTeamsWork();
    }

    private static void LoadTeamColors(ConfigFile file)
    {
        var colors = file.GetValue(GameSection, "team_colors", TeamColors).AsInt32Array();
        if (colors.Length == TeamColors.Length
            && colors.Distinct().Count() == colors.Length
            && colors.All(color => color >= 0 && color < PlayerSettings.Colors.Length))
        {
            colors.CopyTo(TeamColors, 0);
        }
    }

    /// <summary>The first two sections have a set of keys each, from when each player had their own. The gamepad
    /// buttons are in the first.</summary>
    private static void SaveKeys(ConfigFile file)
    {
        for (var keySet = 0; keySet < KeyBinds.KeySets; keySet++)
        {
            foreach (var action in KeyBinds.Actions)
            {
                file.SetValue(SectionOf(keySet), $"key_{action}", (long)KeyBinds.KeyOf(keySet, action));
            }
        }

        foreach (var action in KeyBinds.GamepadActions)
        {
            file.SetValue(SectionOf(0), $"gamepad_{action}", KeyBinds.ButtonOf(action).ToString());
        }
    }

    private static void LoadKeys(ConfigFile file)
    {
        for (var keySet = 0; keySet < KeyBinds.KeySets; keySet++)
        {
            foreach (var action in KeyBinds.Actions)
            {
                var standard = (long)KeyBinds.KeyOf(keySet, action);
                var key = file.GetValue(SectionOf(keySet), $"key_{action}", standard).AsInt64();
                KeyBinds.Load(keySet, action, (Key)key);
            }
        }

        foreach (var action in KeyBinds.GamepadActions)
        {
            if (GamepadButtons.FromName(file.GetValue(SectionOf(0), $"gamepad_{action}", "").AsString()) is { } button)
            {
                KeyBinds.Load(action, button);
            }
        }
    }

    private static void LoadController(ConfigFile file, string section, PlayerSettings player)
    {
        // Before there was a page for controllers, this was 0 for a person, or else the number of the bot level.
        var playedBy = LoadIndex(file, section, "played_by", 0, BotLevel.All.Length + 1);
        player.BotLevelIndex = LoadIndex(
            file, section, "bot_level", playedBy > 0 ? playedBy - 1 : player.BotLevelIndex, BotLevel.All.Length);
        if (file.HasSectionKey(section, "controller"))
        {
            player.Controller = Controller.FromName(file.GetValue(section, "controller").AsString());
        }
        else if (playedBy > 0)
        {
            player.Controller = null;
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
