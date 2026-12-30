using System;
using System.Linq;
using Godot;

namespace Liero.Game;

/// <summary>
/// The menu page with the number of players, and how each of them looks and sounds. It shows two at a time.
/// </summary>
public partial class PlayerPage : Control
{
    private const int PerPage = 2;

    private PlayerSetup[] _setups = [];
    private Button _firstPair = null!;
    private Button _secondPair = null!;

    public event Action<int, Voice>? VoiceTried;

    public override void _Ready()
    {
        var players = GameSettings.AllPlayers;
        _setups = [.. players.Select((_, player) => GetNode<PlayerSetup>($"%Player{player + 1}"))];
        for (var i = 0; i < _setups.Length; i++)
        {
            var player = i;
            _setups[player].Open(player);
            _setups[player].ColorChanged += BlockColors;
            _setups[player].VoiceTried += voice => VoiceTried?.Invoke(player, voice);
        }

        var counts = GetNode("%PlayerCount");
        SettingRows.AddChoices(
            counts,
            Enumerable.Range(GameSettings.FewestPlayers, players.Length - GameSettings.FewestPlayers + 1),
            count => $"{count}",
            ChooseCount);
        counts.GetChild<Button>(GameSettings.PlayerCount - GameSettings.FewestPlayers).ButtonPressed = true;

        _firstPair = GetNode<Button>("%FirstPair");
        _firstPair.Pressed += () => ShowPair(0);
        _secondPair = GetNode<Button>("%SecondPair");
        _secondPair.Pressed += () => ShowPair(1);

        ShowPair(0);
        BlockColors();
    }

    /// <summary>Goes straight to the new players, since they are the ones to set up.</summary>
    private void ChooseCount(int count)
    {
        var hasMore = count > GameSettings.PlayerCount;
        GameSettings.PlayerCount = count;
        GameSettings.MakeColorsDifferent();
        Array.ForEach(_setups, setup => setup.ShowColor());
        BlockColors();
        ShowPair(hasMore ? 1 : 0);
    }

    private void ShowPair(int pair)
    {
        var count = GameSettings.PlayerCount;
        for (var player = 0; player < _setups.Length; player++)
        {
            _setups[player].Visible = player < count && player / PerPage == pair;
        }

        GetNode<Control>("%Pairs").Visible = count > PerPage;
        _secondPair.Text = count == 3 ? "Player 3" : "Players 3 and 4";
        (pair == 0 ? _firstPair : _secondPair).ButtonPressed = true;
    }

    private void BlockColors()
    {
        var playing = GameSettings.AllPlayers.Take(GameSettings.PlayerCount).ToList();
        for (var player = 0; player < _setups.Length; player++)
        {
            var self = GameSettings.AllPlayers[player];
            _setups[player].BlockColors([.. playing.Where(other => other != self).Select(other => other.ColorIndex)]);
        }
    }
}
