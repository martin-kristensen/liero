using System;
using System.Collections.Generic;
using System.Linq;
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

    /// <summary>In a network game, one for each of the people on this computer.</summary>
    private readonly List<(PlayerSettings Player, Button Button)> _ownControllers = [];

    /// <summary>The network game that is being played, or null.</summary>
    private readonly NetworkSide? _network = Network.Instance.Side;

    /// <summary>When the page for controllers is closed, since bots and people may have taken over from each other.</summary>
    public event Action? ControllersAssigned;

    public override void _Ready()
    {
        _continue = GetNode<Button>("%Continue");
        _continue.Pressed += () => Ask(isOpen: false);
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

        // In a network game, this computer only decides about its own people.
        _controllers.Visible = _network == null;
        if (_network != null)
        {
            AddOwnControllers();
            _network.PauseChanged += ShowNetworkPause;

            // Someone may have paused while this computer was still loading the match.
            ShowNetworkPause();
        }
        _controllerPage.GetNode<Button>("%Back").Pressed += () => ShowControllers(false);
    }

    public override void _ExitTree()
    {
        if (_network != null)
        {
            _network.PauseChanged -= ShowNetworkPause;
        }
    }

    /// <summary>Pauses a network match when one of the people here cannot play any more.</summary>
    public void AskAfterLostGamepad() => _network?.Ask(new PauseRequest(IsPaused: true, HasLostGamepad: true));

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
        if (_controllerPage.IsTakingInput || MenuMoves.IsTakingInput)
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
            Ask(!Visible);
        }
    }

    /// <summary>In a network game, everyone pauses together, so it only happens when the host says so.</summary>
    private void Ask(bool isOpen)
    {
        if (_network == null)
        {
            SetOpen(isOpen);
        }
        else
        {
            _network.Ask(new PauseRequest(isOpen, HasLostGamepad: false));
        }
    }

    private void ShowNetworkPause()
    {
        var pause = _network!.Pause;
        if (pause.IsPaused == Visible)
        {
            return;
        }

        var reason = GetNode<Label>("%Reason");
        reason.Text = pause.Reason;
        reason.Show();
        ShowOwnControllers();
        ShowControls(false);
        SetOpen(pause.IsPaused);
    }

    private void AddOwnControllers()
    {
        var match = _network!.Match;
        foreach (var seat in match?.Lobby.Seats.Where(seat => seat.Owner == match.Lobby.You) ?? [])
        {
            var player = GameSettings.AllPlayers[seat.Slot];
            var button = new Button { CustomMinimumSize = new Vector2(280, 46) };
            button.Pressed += () =>
            {
                LocalPeople.ChangeController(player);
                ShowOwnControllers();
            };
            _ownControllers.Add((player, button));
            GetNode("%OwnControllers").AddChild(button);
        }
    }

    private void ShowOwnControllers()
    {
        foreach (var (player, button) in _ownControllers)
        {
            var isMissing = player.Controller is not { IsConnected: true };
            button.Text = $"{player.Name}: {player.Controller?.Name ?? "nothing"}{(isMissing ? " (unplugged)" : "")}";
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
