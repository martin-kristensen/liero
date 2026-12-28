using System.Linq;
using Godot;

namespace Liero.Game;

/// <summary>The menu page about the match: how to win, what players start with, and health crates.</summary>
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
            startButtons[i].Pressed += () => GameSettings.StartWith = choice;
        }

        ShowHealthChoices();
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
