using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>The menu page about the match: how to win, the size of the map, what players start with, which crates drop, and the mini-map.</summary>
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

        var mapSizes = GetNode("%MapSize");
        AddChoices(mapSizes, MapSize.All, size => size.Name, size => GameSettings.MapSize = size);
        mapSizes.GetChild<Button>(MapSize.All.IndexOf(GameSettings.MapSize)).ButtonPressed = true;

        var showMiniMap = GetNode<CheckBox>("%ShowMiniMap");
        showMiniMap.ButtonPressed = GameSettings.ShowMiniMap;
        showMiniMap.Toggled += isOn => GameSettings.ShowMiniMap = isOn;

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
        AddSlider(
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

    /// <summary>Fills a row with one button for each choice, where only one can be down.</summary>
    private static void AddChoices<T>(Node row, IEnumerable<T> choices, Func<T, string> getName, Action<T> choose)
    {
        var onlyOne = new ButtonGroup();
        foreach (var choice in choices)
        {
            var button = new Button
            {
                Name = getName(choice),
                Text = getName(choice),
                CustomMinimumSize = new Vector2(0, 46),
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                ToggleMode = true,
                ButtonGroup = onlyOne,
            };
            button.Pressed += () => choose(choice);
            row.AddChild(button);
        }
    }

    /// <summary>The two settings that every kind of crate has.</summary>
    private static void AddCrateSliders(Node grid, int most, CrateDrops current, Action<CrateDrops> choose)
    {
        AddSlider(
            grid,
            "Most at once",
            (0, most, Step: 1),
            current.Max,
            max => max == 0 ? "None" : $"{max}",
            max => choose(current = current with { Max = max }));
        AddSlider(
            grid,
            "New one every",
            (GameSettings.FewestCrateSeconds, GameSettings.MostCrateSeconds, Step: 5),
            current.Seconds,
            seconds => $"{seconds} seconds",
            seconds => choose(current = current with { Seconds = seconds }));
    }

    /// <summary>Adds a row to a grid with three columns: what it is, a slider, and what it is set to.</summary>
    private static void AddSlider(
        Node grid,
        string text,
        (int Min, int Max, int Step) range,
        int current,
        Func<int, string> describe,
        Action<int> choose)
    {
        var slider = new HSlider
        {
            Name = text.Replace(" ", ""),
            CustomMinimumSize = new Vector2(200, 36),
            MinValue = range.Min,
            MaxValue = range.Max,
            Step = range.Step,
            Value = current,
        };
        var value = new Label { Text = describe(current), CustomMinimumSize = new Vector2(110, 0) };
        slider.ValueChanged += number =>
        {
            value.Text = describe((int)number);
            choose((int)number);
        };

        grid.AddChild(new Label { Text = text });
        grid.AddChild(slider);
        grid.AddChild(value);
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
