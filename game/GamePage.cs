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
                ShowWeaponCrates();
            };
        }

        var allPowerUps = GetNode<CheckBox>("%AllPowerUps");
        allPowerUps.ButtonPressed = GameSettings.StartWithAllPowerUps;
        allPowerUps.Toggled += isOn => GameSettings.StartWithAllPowerUps = isOn;

        var cratesCanBreak = GetNode<CheckBox>("%CratesCanBreak");
        cratesCanBreak.ButtonPressed = GameSettings.CratesCanBreak;
        cratesCanBreak.Toggled += isOn => GameSettings.CratesCanBreak = isOn;

        AddCrateSliders(
            GetNode("%WeaponCrates"),
            GameSettings.MostWeaponCrates,
            GameSettings.WeaponCrates,
            crates => GameSettings.WeaponCrates = crates);
        ShowWeaponCrates();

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

    /// <summary>What players start with decides whether there can be weapon crates, and whether there must be.</summary>
    private void ShowWeaponCrates()
    {
        var hasAll = GameSettings.StartWith == StartWith.AllWeapons;
        GetNode<Control>("%WeaponCard").Modulate = new Color(1, 1, 1, hasAll ? 0.35f : 1);

        var sliders = GetNode("%WeaponCrates").GetChildren().OfType<Slider>().ToArray();
        sliders[0].MinValue = GameSettings.FewestWeaponCrates;
        foreach (var slider in sliders)
        {
            slider.Editable = !hasAll;
            slider.FocusMode = hasAll ? FocusModeEnum.None : FocusModeEnum.All;
        }
    }
}
