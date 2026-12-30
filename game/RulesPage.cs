using System.Linq;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>The menu page with rules that can be changed in every game mode.</summary>
public partial class RulesPage : Control
{
    public override void _Ready()
    {
        var buttons = WeaponsOnDeathButtons;
        for (var i = 0; i < buttons.Length; i++)
        {
            var rule = (WeaponsOnDeath)i;
            buttons[i].ButtonPressed = GameSettings.WeaponsOnDeath == rule;
            buttons[i].Pressed += () => GameSettings.WeaponsOnDeath = rule;
        }

        var fallsHurt = GetNode<CheckBox>("%FallsHurt");
        fallsHurt.ButtonPressed = GameSettings.FallsHurt;
        fallsHurt.Toggled += isOn => GameSettings.FallsHurt = isOn;

        var knockBack = GetNode<CheckBox>("%KnockBack");
        knockBack.ButtonPressed = GameSettings.KnockBack;
        knockBack.Toggled += isOn => GameSettings.KnockBack = isOn;

        var friendlyFire = GetNode<CheckBox>("%FriendlyFire");
        friendlyFire.ButtonPressed = GameSettings.FriendlyFire;
        friendlyFire.Toggled += isOn => GameSettings.FriendlyFire = isOn;

        var cratesCanBreak = GetNode<CheckBox>("%CratesCanBreak");
        cratesCanBreak.ButtonPressed = GameSettings.CratesCanBreak;
        cratesCanBreak.Toggled += isOn => GameSettings.CratesCanBreak = isOn;

        var showContents = GetNode<CheckBox>("%ShowContents");
        showContents.ButtonPressed = GameSettings.ShowCrateContents;
        showContents.Toggled += isOn => GameSettings.ShowCrateContents = isOn;

        // Other pages decide whether there are weapons in crates, and teams.
        VisibilityChanged += ShowWhatApplies;
        ShowWhatApplies();
    }

    private Button[] WeaponsOnDeathButtons => GetNode("%WeaponsOnDeath").GetChildren().Cast<Button>().ToArray();

    private void ShowWhatApplies()
    {
        var applies = GameSettings.HasWeaponCrates;
        GetNode<Control>("%WeaponsOnDeath").Modulate = new Color(1, 1, 1, applies ? 1 : 0.35f);
        GetNode<Label>("%DeathHelp").Text = applies
            ? "The weapons you start with always come back."
            : "There are no weapons in crates with these game settings.";
        foreach (var button in WeaponsOnDeathButtons)
        {
            button.Disabled = !applies;
            button.FocusMode = applies ? FocusModeEnum.All : FocusModeEnum.None;
        }

        SettingRows.SetApplies(GetNode<CheckBox>("%ShowContents"), applies);
        SettingRows.SetApplies(GetNode<CheckBox>("%FriendlyFire"), GameSettings.HasTeams);
    }
}
