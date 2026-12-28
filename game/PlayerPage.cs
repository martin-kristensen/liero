using System;
using System.Linq;
using Godot;

namespace Liero.Game;

/// <summary>The menu page where both players choose how they look and sound.</summary>
public partial class PlayerPage : Control
{
    public event Action<int, Voice>? VoiceTried;

    public override void _Ready()
    {
        var players = GameSettings.Players;
        var setups = players.Select((_, player) => GetNode<PlayerSetup>($"%Player{player + 1}")).ToArray();
        for (var i = 0; i < setups.Length; i++)
        {
            var player = i;
            var other = setups[1 - player];
            setups[player].Open(players[player], player + 1);
            setups[player].ColorChanged += () => other.BlockColor(players[player].ColorIndex);
            setups[player].VoiceTried += voice => VoiceTried?.Invoke(player, voice);
        }

        setups[0].BlockColor(players[1].ColorIndex);
        setups[1].BlockColor(players[0].ColorIndex);
    }
}
