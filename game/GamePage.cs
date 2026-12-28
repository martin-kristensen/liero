using System.Linq;
using Godot;

namespace Liero.Game;

/// <summary>The menu page about the match: how to win, and what players start with.</summary>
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
    }
}
