using Godot;

namespace Liero.Game;

/// <summary>Stops the game while it is open. This node keeps running while the rest is paused.</summary>
public partial class PauseMenu : Control
{
    private Button _continue = null!;

    public override void _Ready()
    {
        _continue = GetNode<Button>("%Continue");
        _continue.Pressed += () => SetOpen(false);
        GetNode<Button>("%MainMenu").Pressed += GoToMainMenu;
    }

    public override void _Process(double delta)
    {
        if (Input.IsActionJustPressed("pause"))
        {
            SetOpen(!Visible);
        }
    }

    private void SetOpen(bool isOpen)
    {
        Visible = isOpen;
        GetTree().Paused = isOpen;
        if (isOpen)
        {
            _continue.GrabFocus();
        }
    }

    private void GoToMainMenu()
    {
        GetTree().Paused = false;
        GetTree().ChangeSceneToFile("res://menu.tscn");
    }
}
