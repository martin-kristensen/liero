using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>
/// The page where everyone picks which player their controller plays. It is in the menu and in the pause menu. Each
/// controller moves itself, so nobody has to know its number. Players without a controller are bots.
/// </summary>
public partial class ControllerPage : Control
{
    private const int CardWidth = 270;
    private const float StickPushed = 0.6f;
    private const float StickReleased = 0.3f;

    private const string Help = "Press Down to choose bot levels. Esc or Start closes the page.";

    private static readonly Color Dimmed = new(1, 1, 1, 0.6f);

    /// <summary>Which way each stick is held, so one push only counts once.</summary>
    private readonly Dictionary<(int Gamepad, JoyAxis Axis), int> _sticks = [];

    private readonly Texture2D _gamepadPicture = GD.Load<Texture2D>("res://gamepad.svg");
    private readonly Texture2D _keyboardPicture = GD.Load<Texture2D>("res://keyboard.svg");
    private readonly Texture2D _robotPicture = GD.Load<Texture2D>("res://robot.svg");

    private Container _players = null!;
    private Container _unused = null!;
    private Label _help = null!;
    private Button _back = null!;

    /// <summary>The one that has gone down to the buttons, or null.</summary>
    private Controller? _choosing;

    private ulong _closedInFrame;

    private enum Command
    {
        Left,
        Right,
        Up,
        Down,
        Accept,
        Leave,
        Close,
    }

    /// <summary>The menu around it must not also react to a button that was meant for this page.</summary>
    public bool IsTakingInput => IsVisibleInTree() || _closedInFrame == Engine.GetProcessFrames();

    private static PlayerSettings[] Players => GameSettings.Players;

    public override void _Ready()
    {
        _players = GetNode<Container>("%Players");
        _unused = GetNode<Container>("%Unused");
        _help = GetNode<Label>("%Help");
        _back = GetNode<Button>("%Back");
        _back.Pressed += () => _closedInFrame = Engine.GetProcessFrames();
        VisibilityChanged += Open;
        Input.JoyConnectionChanged += OnConnectionChanged;
    }

    public override void _ExitTree() => Input.JoyConnectionChanged -= OnConnectionChanged;

    public void ShowNotice(string notice) => _help.Text = $"{notice} {Help}";

    public override void _Input(InputEvent input)
    {
        if (!IsVisibleInTree())
        {
            return;
        }

        if (Read(input) is var (controller, command))
        {
            GetViewport().SetInputAsHandled();
            Do(controller, command);
        }
        else if (input is InputEventJoypadButton or InputEventJoypadMotion)
        {
            GetViewport().SetInputAsHandled();
        }
    }

    private static int? PlayerOf(Controller controller)
    {
        var player = Array.FindIndex(Players, player => player.Controller == controller);
        return player < 0 ? null : player;
    }

    private void Open()
    {
        if (!IsVisibleInTree())
        {
            return;
        }

        _help.Text = Help;
        _sticks.Clear();
        StopChoosing();
        ShowControllers();

        // The menu gives the focus to the button, but here it only shows who is choosing.
        Callable.From(StopChoosing).CallDeferred();
    }

    private void OnConnectionChanged(long gamepad, bool isConnected)
    {
        if (IsVisibleInTree())
        {
            ShowControllers();
        }
    }

    private (Controller Controller, Command Command)? Read(InputEvent input)
    {
        switch (input)
        {
            case InputEventJoypadButton { Pressed: true } button:
                Command? pressed = button.ButtonIndex switch
                {
                    JoyButton.DpadLeft => Command.Left,
                    JoyButton.DpadRight => Command.Right,
                    JoyButton.DpadUp => Command.Up,
                    JoyButton.DpadDown => Command.Down,
                    JoyButton.A => Command.Accept,
                    JoyButton.B => Command.Leave,
                    JoyButton.Start or JoyButton.Back => Command.Close,
                    _ => null,
                };
                return pressed is { } done ? (Controller.Gamepad(button.Device), done) : null;

            case InputEventJoypadMotion { Axis: JoyAxis.LeftX or JoyAxis.LeftY } motion:
                return ReadStick(motion) is { } way ? (Controller.Gamepad(motion.Device), way) : null;

            case InputEventKey { Pressed: true, Echo: false } key:
                return ReadKey(key.PhysicalKeycode);

            default:
                return null;
        }
    }

    private Command? ReadStick(InputEventJoypadMotion motion)
    {
        var stick = (motion.Device, motion.Axis);
        var before = _sticks.GetValueOrDefault(stick);
        var size = Mathf.Abs(motion.AxisValue);
        if (size < StickReleased)
        {
            _sticks[stick] = 0;
        }

        var way = Math.Sign(motion.AxisValue);
        if (size < StickPushed || way == before)
        {
            return null;
        }

        _sticks[stick] = way;
        return motion.Axis == JoyAxis.LeftX
            ? way < 0 ? Command.Left : Command.Right
            : way < 0 ? Command.Up : Command.Down;
    }

    /// <summary>The keys that run, aim, jump and reload in the game.</summary>
    private static (Controller Controller, Command Command)? ReadKey(Key key)
    {
        if (key == Key.Escape)
        {
            return (Controller.LeftKeys, Command.Close);
        }

        foreach (var keys in Controller.Keys)
        {
            foreach (var (action, command) in new[]
            {
                ("left", Command.Left),
                ("right", Command.Right),
                ("aim_up", Command.Up),
                ("aim_down", Command.Down),
                ("jump", Command.Accept),
                ("reload", Command.Leave),
            })
            {
                if (KeyBinds.KeyOf(keys.Index, action) == key)
                {
                    return (keys, command);
                }
            }
        }

        return null;
    }

    private void Do(Controller controller, Command command)
    {
        if (command == Command.Close)
        {
            Close();
        }
        else if (_choosing == controller)
        {
            Choose(command);
        }
        else if (command == Command.Down && _choosing == null)
        {
            _choosing = controller;
            (FindButtons().FirstOrDefault() ?? _back).GrabFocus();
        }
        else if (PlayerOf(controller) is { } player)
        {
            DoWithPlayer(player, command);
        }
        else if (command == Command.Accept)
        {
            Join(controller);
        }
        else if (command == Command.Leave && controller.IsGamepad)
        {
            Close();
        }
    }

    private void DoWithPlayer(int player, Command command)
    {
        switch (command)
        {
            case Command.Left when player > 0:
                Swap(player, player - 1);
                break;
            case Command.Right when player < Players.Length - 1:
                Swap(player, player + 1);
                break;
            case Command.Leave:
                Players[player].Controller = null;
                ApplyChanges();
                break;
        }
    }

    private void Join(Controller controller)
    {
        if (Players.FirstOrDefault(player => player.Bot != null) is not { } free)
        {
            _help.Text = "All players have a controller. Someone has to leave first.";
            return;
        }

        // It may still belong to a player who is not in the game now.
        foreach (var player in GameSettings.AllPlayers.Where(player => player.Controller == controller))
        {
            player.Controller = null;
        }

        free.Controller = controller;
        ApplyChanges();
    }

    private void Swap(int player, int other)
    {
        (Players[player].Controller, Players[other].Controller) = (Players[other].Controller, Players[player].Controller);
        ApplyChanges();
    }

    private void ApplyChanges()
    {
        KeyBinds.Apply();
        _help.Text = Help;
        ShowControllers();
    }

    /// <summary>Moves between the buttons, for the one controller that has gone down to them.</summary>
    private void Choose(Command command)
    {
        var button = GetViewport().GuiGetFocusOwner() as Button ?? _back;
        switch (command)
        {
            case Command.Accept:
                button.ButtonPressed = button.ToggleMode;
                button.EmitSignal(BaseButton.SignalName.Pressed);
                break;
            case Command.Leave:
                StopChoosing();
                break;
            case Command.Left or Command.Right:
                // The players in between may not be bots, and then have no buttons.
                var buttons = FindButtons().ToList();
                var index = buttons.IndexOf(button);
                var other = index + (command == Command.Left ? -BotLevel.All.Length : BotLevel.All.Length);
                if (index >= 0 && other >= 0 && other < buttons.Count)
                {
                    buttons[other].GrabFocus();
                }

                break;
            default:
                if (button.FindValidFocusNeighbor(command == Command.Up ? Side.Top : Side.Bottom) is { } next)
                {
                    next.GrabFocus();
                }
                else if (command == Command.Up)
                {
                    StopChoosing();
                }

                break;
        }
    }

    private void StopChoosing()
    {
        _choosing = null;
        GetViewport()?.GuiReleaseFocus();
    }

    private void Close() => _back.EmitSignal(BaseButton.SignalName.Pressed);

    private IEnumerable<Button> FindButtons() => _players.FindChildren("*", "Button", owned: false).Cast<Button>();

    private void ShowControllers()
    {
        Clear(_players);
        foreach (var player in Players)
        {
            _players.AddChild(CreateCard(player));
        }

        Clear(_unused);
        var unused = Controller.AllConnected.Where(controller => PlayerOf(controller) == null).ToList();
        foreach (var controller in unused)
        {
            _unused.AddChild(CreateUnused(controller));
        }

        GetNode<Control>("%UnusedRow").Modulate = unused.Count == 0 ? Colors.Transparent : Colors.White;

        // The button that had the focus is gone.
        if (_choosing != null)
        {
            _back.GrabFocus();
        }
    }

    private PanelContainer CreateCard(PlayerSettings player)
    {
        var (card, rows) = CreatePanel();
        card.CustomMinimumSize = new Vector2(CardWidth, 330);
        var name = CreateText(player.Name, 26, player.Color.Lightened(0.4f));
        name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        rows.AddChild(name);

        if (player.Bot != null)
        {
            rows.AddChild(CreatePicture(_robotPicture, 80));
            var missing = player.Controller is { } controller ? $"{controller.Name} is not connected" : "Bot";
            rows.AddChild(CreateText(missing, 17, Colors.White));
            AddLevels(rows, player);
        }
        else
        {
            var controller = player.Controller!;
            rows.AddChild(CreatePicture(controller.IsGamepad ? _gamepadPicture : _keyboardPicture, 110));
            rows.AddChild(CreateText(controller.Name, 24, Colors.White));
            var (move, leave) = controller.IsGamepad
                ? ("Left / Right", "B")
                : ($"{controller.NameOf("left")} / {controller.NameOf("right")}", controller.NameOf("reload"));
            rows.AddChild(CreateText($"{move}: move\n{leave}: leave", 18, Dimmed));
        }

        return card;
    }

    private static void AddLevels(Container rows, PlayerSettings player)
    {
        var onlyOne = new ButtonGroup();
        for (var i = 0; i < BotLevel.All.Length; i++)
        {
            var index = i;
            var button = new Button
            {
                Name = BotLevel.All[i].Name,
                Text = BotLevel.All[i].Name,
                CustomMinimumSize = new Vector2(0, 38),
                ToggleMode = true,
                ButtonGroup = onlyOne,
                ButtonPressed = i == player.BotLevelIndex,
            };
            button.Pressed += () => player.BotLevelIndex = index;
            rows.AddChild(button);
        }
    }

    private PanelContainer CreateUnused(Controller controller)
    {
        var (panel, rows) = CreatePanel();
        rows.AddChild(CreatePicture(controller.IsGamepad ? _gamepadPicture : _keyboardPicture, 40));
        var join = controller.IsGamepad ? "A" : controller.NameOf("jump");
        rows.AddChild(CreateText($"{controller.Name}\n{join}: join", 18, Colors.White));
        return panel;
    }

    private (PanelContainer Panel, VBoxContainer Rows) CreatePanel()
    {
        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", GetNode<PanelContainer>("%PanelStyle").GetThemeStylebox("panel"));
        var rows = new VBoxContainer();
        rows.AddThemeConstantOverride("separation", 8);
        panel.AddChild(rows);
        return (panel, rows);
    }

    private static TextureRect CreatePicture(Texture2D picture, int height) => new()
    {
        Texture = picture,
        CustomMinimumSize = new Vector2(0, height),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
    };

    private static Label CreateText(string text, int size, Color color)
    {
        var label = new Label { Text = text, Modulate = color, HorizontalAlignment = HorizontalAlignment.Center };
        label.AddThemeFontSizeOverride("font_size", size);
        return label;
    }

    private static void Clear(Node parent)
    {
        foreach (var child in parent.GetChildren())
        {
            parent.RemoveChild(child);
            child.QueueFree();
        }
    }
}
