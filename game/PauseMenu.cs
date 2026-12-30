using System;
using Godot;

namespace Liero.Game;

/// <summary>Stops the game while it is open. This node keeps running while the rest is paused.</summary>
public partial class PauseMenu : Control
{
    private Button _continue = null!;
    private Button _controls = null!;
    private Button _back = null!;
    private Control _mainPage = null!;
    private Control _controlsPage = null!;
    private Button _controllers = null!;
    private ControllerPage _controllerPage = null!;

    /// <summary>When the page for controllers is closed, since bots and people may have taken over from each other.</summary>
    public event Action? ControllersAssigned;

    public override void _Ready()
    {
        _continue = GetNode<Button>("%Continue");
        _continue.Pressed += () => SetOpen(false);
        var mainMenu = GetNode<Button>("%MainMenu");
        mainMenu.Text = WayBack.Text;
        mainMenu.Pressed += LeaveGame;

        _mainPage = GetNode<Control>("%MainPage");
        _controlsPage = GetNode<Control>("%ControlsPage");
        _controls = GetNode<Button>("%Controls");
        _controls.Pressed += () => ShowControls(true);
        _back = GetNode<Button>("%Back");
        _back.Pressed += () => ShowControls(false);
        _controllerPage = GetNode<ControllerPage>("%ControllerPage");
        _controllers = GetNode<Button>("%Controllers");
        _controllers.Pressed += () => ShowControllers(true);

        // In a network game they are chosen in the lobby.
        _controllers.Visible = Network.Instance.Side == null;
        _controllerPage.GetNode<Button>("%Back").Pressed += () => ShowControllers(false);
    }

    /// <summary>Pauses the game to let people choose again, for example when a gamepad was unplugged.</summary>
    public void AskForControllers(string reason)
    {
        SetOpen(true);
        ShowControls(false);
        ShowControllers(true);
        _controllerPage.ShowNotice(reason);
    }

    public override void _Process(double delta)
    {
        if (_controllerPage.IsTakingInput)
        {
            return;
        }

        if (_controlsPage.IsVisibleInTree())
        {
            // The same button as for pausing goes back one step, it does not start the game again.
            if (Input.IsActionJustPressed("pause") || Input.IsActionJustPressed("ui_cancel"))
            {
                ShowControls(false);
            }
        }
        else if (Input.IsActionJustPressed("pause"))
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
        else
        {
            // The volume may have changed.
            GameSettings.Save();
        }
    }

    private void ShowControls(bool isShown)
    {
        _controlsPage.Visible = isShown;
        _mainPage.Visible = !isShown;
        (isShown ? _back : _controls).GrabFocus();
    }

    private void ShowControllers(bool isShown)
    {
        _mainPage.Visible = !isShown;
        _controllerPage.Visible = isShown;
        if (!isShown)
        {
            GameSettings.Save();
            ControllersAssigned?.Invoke();
            _controllers.GrabFocus();
        }
    }

    private void LeaveGame()
    {
        GameSettings.Save();
        WayBack.Go(GetTree());
    }
}
