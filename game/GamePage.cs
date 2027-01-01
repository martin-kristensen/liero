using System;
using System.Linq;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>The menu page about the match: how to win, what players start with, and which crates drop.</summary>
public partial class GamePage : Control
{
    public override void _Ready()
    {
        AddMode("%Normal", GameMode.Normal);
        AddMode("%GunGame", GameMode.GunGame);
        AddMode("%CaptureTheFlag", GameMode.CaptureTheFlag);

        var flagsToWin = GetNode<SpinBox>("%FlagsToWin");
        flagsToWin.MaxValue = GameSettings.MostFlagsToWin;
        flagsToWin.Value = GameSettings.FlagsToWin;
        flagsToWin.UpdateOnTextChanged = true;
        flagsToWin.ValueChanged += flags => GameSettings.FlagsToWin = (int)flags;

        var killsToWin = GetNode<SpinBox>("%KillsToWin");
        killsToWin.MaxValue = GameSettings.MostKillsToWin;
        killsToWin.Value = GameSettings.KillsToWin;
        killsToWin.UpdateOnTextChanged = true;
        killsToWin.ValueChanged += kills => GameSettings.KillsToWin = (int)kills;

        var startButtons = GetNode("%StartWith").GetChildren().Cast<Button>().ToArray();
        for (var i = 0; i < startButtons.Length; i++)
        {
            var choice = (StartWith)i;
            startButtons[i].ButtonPressed = GameSettings.StartWith == choice;
            startButtons[i].Pressed += () =>
            {
                GameSettings.StartWith = choice;
                ShowWhatApplies();
            };
        }

        var allPowerUps = GetNode<CheckBox>("%AllPowerUps");
        allPowerUps.ButtonPressed = GameSettings.StartWithAllPowerUps;
        allPowerUps.Toggled += isOn => GameSettings.StartWithAllPowerUps = isOn;

        var instantReplay = GetNode<CheckBox>("%InstantReplay");
        instantReplay.ButtonPressed = GameSettings.InstantReplay;
        instantReplay.Toggled += isOn => GameSettings.InstantReplay = isOn;

        var teams = GetNode<CheckBox>("%Teams");
        teams.ButtonPressed = GameSettings.WantsTeams;
        teams.Toggled += isOn =>
        {
            GameSettings.WantsTeams = isOn;
            GameSettings.MakeTeamsWork();
            ShowWhatApplies();
        };

        AddCrateSliders(
            GetNode("%WeaponCrates"),
            GameSettings.MostWeaponCrates,
            GameSettings.WeaponCrates,
            crates => GameSettings.WeaponCrates = crates);
        ShowWhatApplies();

        // The number of players can have changed.
        VisibilityChanged += ShowWhatApplies;

        var healthCrates = GetNode("%HealthCrates");
        AddCrateSliders(
            healthCrates,
            GameSettings.MostHealthCrates,
            GameSettings.HealthCrates,
            crates => GameSettings.HealthCrates = crates);
        SettingRows.AddSlider(
            healthCrates,
            "Heals",
            (GameSettings.LeastHealthPerCrate, GameSettings.MostHealthPerCrate, Step: 5),
            GameSettings.HealthPerCrate,
            health => $"{health} health",
            health => GameSettings.HealthPerCrate = health);

        AddCrateSliders(
            GetNode("%PowerUpCrates"),
            GameSettings.MostPowerUpCrates,
            GameSettings.PowerUpCrates,
            crates => GameSettings.PowerUpCrates = crates);
    }

    /// <summary>The two settings that every kind of crate has.</summary>
    private static void AddCrateSliders(Node grid, int most, CrateDrops current, Action<CrateDrops> choose)
    {
        SettingRows.AddSlider(
            grid,
            "Most at once",
            (0, most, Step: 1),
            current.Max,
            max => max == 0 ? "None" : $"{max}",
            max => choose(current = current with { Max = max }));
        SettingRows.AddSlider(
            grid,
            "New one every",
            (GameSettings.FewestCrateSeconds, GameSettings.MostCrateSeconds, Step: 5),
            current.Seconds,
            seconds => $"{seconds} seconds",
            seconds => choose(current = current with { Seconds = seconds }));
    }

    private void AddMode(string buttonName, GameMode mode)
    {
        var button = GetNode<Button>(buttonName);
        button.ButtonPressed = GameSettings.Mode == mode;
        button.Pressed += () =>
        {
            GameSettings.Mode = mode;
            ShowWhatApplies();
        };
    }

    /// <summary>
    /// A gun game has its own way to win and always starts with all weapons. What players start with also decides
    /// whether there can be weapon crates, and whether there must be.
    /// </summary>
    private void ShowWhatApplies()
    {
        var canChooseStart = GameSettings.Mode != GameMode.GunGame;
        GetNode<Control>("%GunGameHelp").Visible = !canChooseStart;
        GetNode<Control>("%FlagHelp").Visible = GameSettings.Mode == GameMode.CaptureTheFlag
            && !GameSettings.HasTeams
            && GameSettings.PlayerCount > GameSettings.FewestPlayers;
        var canHaveTeams = GameSettings.PlayerCount > GameSettings.FewestPlayers;
        var teams = GetNode<CheckBox>("%Teams");
        teams.Text = canHaveTeams ? "Teams" : "Teams (for 3 or 4 players)";
        SettingRows.SetApplies(teams, canHaveTeams);
        GetNode<Control>("%KillsRow").Visible = GameSettings.Mode == GameMode.Normal;
        GetNode<Control>("%FlagsRow").Visible = GameSettings.Mode == GameMode.CaptureTheFlag;
        GetNode<Control>("%StartWith").Modulate = Faded(canChooseStart);
        foreach (var button in GetNode("%StartWith").GetChildren().Cast<Button>())
        {
            button.Disabled = !canChooseStart;
            button.FocusMode = canChooseStart ? FocusModeEnum.All : FocusModeEnum.None;
        }

        var hasWeaponCrates = canChooseStart && GameSettings.StartWith != StartWith.AllWeapons;
        GetNode<Control>("%WeaponCard").Modulate = Faded(hasWeaponCrates);
        var sliders = GetNode("%WeaponCrates").GetChildren().OfType<Slider>().ToArray();
        sliders[0].MinValue = GameSettings.FewestWeaponCrates;
        foreach (var slider in sliders)
        {
            slider.Editable = hasWeaponCrates;
            slider.FocusMode = hasWeaponCrates ? FocusModeEnum.All : FocusModeEnum.None;
        }
    }

    private static Color Faded(bool applies) => new(1, 1, 1, applies ? 1 : 0.35f);
}
