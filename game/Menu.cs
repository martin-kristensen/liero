using System.Collections.Generic;
using System.Linq;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>The first screen: choose the players and the weapons, then start the game.</summary>
public partial class Menu : Control
{
    private Sounds _sounds = null!;
    private SpinBox _killsToWin = null!;
    private readonly Dictionary<Weapon, Button> _weapons = [];

    public override void _Ready()
    {
        _sounds = GetNode<Sounds>("Sounds");
        OpenPlayerSetups();

        _killsToWin = GetNode<SpinBox>("%KillsToWin");
        _killsToWin.MaxValue = GameSettings.MostKillsToWin;
        _killsToWin.Value = GameSettings.KillsToWin;

        ShowStartChoices();
        ShowWeapons();

        var start = GetNode<Button>("%Start");
        start.Pressed += StartGame;
        start.GrabFocus();
        GetNode<Button>("%Quit").Pressed += Quit;
    }

    private void OpenPlayerSetups()
    {
        var players = GameSettings.Players;
        var setups = players.Select((_, player) => GetNode<PlayerSetup>($"%Player{player + 1}")).ToArray();
        for (var i = 0; i < setups.Length; i++)
        {
            var player = i;
            var other = setups[1 - player];
            setups[player].Open(players[player], player + 1);
            setups[player].ColorChanged += () => other.BlockColor(players[player].ColorIndex);
            setups[player].VoiceTried += voice => _sounds.TryVoice(player, voice);
        }

        setups[0].BlockColor(players[1].ColorIndex);
        setups[1].BlockColor(players[0].ColorIndex);
    }

    private void ShowStartChoices()
    {
        var buttons = GetNode("%StartWith").GetChildren().Cast<Button>().ToArray();
        for (var i = 0; i < buttons.Length; i++)
        {
            var choice = (StartWith)i;
            buttons[i].ButtonPressed = GameSettings.StartWith == choice;
            buttons[i].Pressed += () => GameSettings.StartWith = choice;
        }
    }

    private void ShowWeapons()
    {
        foreach (var weapon in Weapon.All)
        {
            var button = new Button
            {
                Name = weapon.Name.Replace(" ", ""),
                Text = weapon.Name,
                ToggleMode = true,
                ButtonPressed = !GameSettings.WeaponsLeftOut.Contains(weapon),
            };
            button.Toggled += isOn => ChooseWeapon(weapon, isOn);
            _weapons.Add(weapon, button);
            GetNode("%Weapons").AddChild(button);
        }

        KeepOneWeapon();
    }

    private void ChooseWeapon(Weapon weapon, bool isOn)
    {
        if (isOn)
        {
            GameSettings.WeaponsLeftOut.Remove(weapon);
        }
        else
        {
            GameSettings.WeaponsLeftOut.Add(weapon);
        }

        KeepOneWeapon();
    }

    /// <summary>The last weapon cannot be turned off, since nobody could win without any.</summary>
    private void KeepOneWeapon()
    {
        var chosen = _weapons.Values.Where(button => button.ButtonPressed).ToList();
        foreach (var button in _weapons.Values)
        {
            button.Disabled = chosen.Count == 1 && button == chosen[0];
        }
    }

    private void StartGame()
    {
        SaveChoices();
        GetTree().ChangeSceneToFile("res://main.tscn");
    }

    private void Quit()
    {
        SaveChoices();
        GetTree().Quit();
    }

    private void SaveChoices()
    {
        // Also uses a number that was typed without pressing Enter.
        _killsToWin.Apply();
        GameSettings.KillsToWin = (int)_killsToWin.Value;
        GameSettings.Save();
    }
}
