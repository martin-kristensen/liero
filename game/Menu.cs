using System.Linq;
using Godot;

namespace Liero.Game;

/// <summary>The first screen: both players choose how they look and sound, then start the game.</summary>
public partial class Menu : Control
{
    private Sounds _sounds = null!;
    private SpinBox _killsToWin = null!;
    private CheckBox _allWeapons = null!;

    public override void _Ready()
    {
        _sounds = GetNode<Sounds>("Sounds");
        OpenPlayerSetups();

        _killsToWin = GetNode<SpinBox>("%KillsToWin");
        _killsToWin.MaxValue = GameSettings.MostKillsToWin;
        _killsToWin.Value = GameSettings.KillsToWin;

        _allWeapons = GetNode<CheckBox>("%AllWeapons");
        _allWeapons.ButtonPressed = GameSettings.StartWithAllWeapons;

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
        GameSettings.StartWithAllWeapons = _allWeapons.ButtonPressed;
        GameSettings.Save();
    }
}
