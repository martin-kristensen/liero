using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>The menu page about the match: how to win, the size of the map, what players start with, and which crates drop.</summary>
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
                ShowWeaponDrops();
            };
        }

        var mapSizes = GetNode("%MapSize");
        AddChoices(mapSizes, MapSize.All, size => size.Name, size => GameSettings.MapSize = size);
        mapSizes.GetChild<Button>(MapSize.All.IndexOf(GameSettings.MapSize)).ButtonPressed = true;

        AddChoices(GetNode("%WeaponDrops"), WeaponDrops.All, drops => drops.Name, drops => GameSettings.WeaponDrops = drops);
        ShowWeaponDrops();
        ShowHealthChoices();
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

    /// <summary>What players start with decides which choices make sense.</summary>
    private void ShowWeaponDrops()
    {
        var hasAll = GameSettings.StartWith == StartWith.AllWeapons;
        GetNode<Control>("%WeaponCard").Modulate = new Color(1, 1, 1, hasAll ? 0.35f : 1);

        var buttons = GetNode("%WeaponDrops").GetChildren().Cast<Button>().ToArray();
        for (var i = 0; i < buttons.Length; i++)
        {
            var drops = WeaponDrops.All[i];
            buttons[i].SetPressedNoSignal(drops == GameSettings.WeaponDropsInGame);
            buttons[i].Disabled = hasAll || (drops == WeaponDrops.None && GameSettings.StartWith == StartWith.Nothing);
        }
    }

    private void ShowHealthChoices()
    {
        var hasCrates = GetNode<CheckBox>("%HealthCrates");
        var amount = GetNode<Slider>("%HealthPerCrate");
        amount.MinValue = GameSettings.LeastHealthPerCrate;
        amount.MaxValue = GameSettings.MostHealthPerCrate;
        amount.Value = GameSettings.HealthPerCrate;
        hasCrates.ButtonPressed = GameSettings.HasHealthCrates;
        ShowAmount();

        amount.ValueChanged += health =>
        {
            GameSettings.HealthPerCrate = (int)health;
            ShowAmount();
        };
        hasCrates.Toggled += isOn =>
        {
            GameSettings.HasHealthCrates = isOn;
            ShowAmount();
        };

        void ShowAmount()
        {
            GetNode<Label>("%HealthAmount").Text = $"Heals {GameSettings.HealthPerCrate} health";

            // The amount means nothing without crates, so it is dimmed then.
            amount.Editable = GameSettings.HasHealthCrates;
            amount.FocusMode = GameSettings.HasHealthCrates ? FocusModeEnum.All : FocusModeEnum.None;
            GetNode<Control>("%HealthAmountRows").Modulate = new Color(1, 1, 1, GameSettings.HasHealthCrates ? 1 : 0.35f);
        }
    }
}
