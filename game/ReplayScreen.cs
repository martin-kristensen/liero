using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>Shows a saved replay from start to end. It can pause, jump and change speed. This node is never paused.</summary>
public partial class ReplayScreen : Node3D
{
    private const int JumpTicks = 10 * World.TicksPerSecond;

    /// <summary>How long the help stays after the last time someone did something.</summary>
    private const double HelpSeconds = 6;

    private static readonly ImmutableArray<(double Speed, string Name)> Speeds =
        [(0.5, "Half speed"), (1, "Normal speed"), (2, "Double speed"), (4, "Four times speed")];

    private const int NormalSpeed = 1;

    /// <summary>What <see cref="Open"/> has made ready for the scene.</summary>
    private static Recording? _opened;

    /// <summary>Everyone in the menu can use their own buttons, whoever played in the round.</summary>
    private readonly PlayerControls[] _controls =
        [.. Enumerable.Range(1, GameSettings.MostPlayers).Select(player => new PlayerControls(player))];

    private readonly Recording _recording = _opened!;
    private World _world = null!;
    private WorldView _view = null!;
    private Label _state = null!;
    private Label _time = null!;
    private Godot.Range _progress = null!;
    private CanvasItem _help = null!;
    private PlayerInput _held;
    private double _helpLeft = HelpSeconds;
    private int _speed = NormalSpeed;

    /// <summary>Whether the menu should open the page with replays, since that is where the player came from.</summary>
    public static bool WantsPage { get; set; }

    private bool IsAtEnd => _world.Tick >= _recording.Length;

    /// <summary>Returns false if the replay does not work with this version of the game.</summary>
    public static bool Open(SceneTree tree, SavedReplay replay)
    {
        GameSettings.Borrow(replay.Rules);
        GameSettings.MatchPlayers = [.. replay.Players.Select(player => player.ToSettings())];
        _opened = replay.CreateRecording();
        if (_opened == null)
        {
            GiveBackSettings();
            return false;
        }

        WantsPage = true;
        tree.ChangeSceneToFile("res://replay_screen.tscn");
        return true;
    }

    public override void _Ready()
    {
        _state = GetNode<Label>("%State");
        _time = GetNode<Label>("%Time");
        _progress = GetNode<Godot.Range>("%Progress");
        _progress.MaxValue = _recording.Length;
        _help = GetNode<CanvasItem>("%Help");
        _view = GetNode<WorldView>("WorldView");
        _view.AddPlayers(GameSettings.Players);

        // The button that opened the replay is still held.
        _held = ReadButtons();
        _world = _recording.PlayUntil(0);
        _view.Start(_world);
        ShowState();
    }

    public override void _ExitTree()
    {
        GetTree().Paused = false;
        GameSpeed.Set(1);
        GiveBackSettings();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!GetTree().Paused)
        {
            _recording.PlayTick(_world);
            _view.Show(_world);
            ShowState();
        }
    }

    public override void _Process(double delta)
    {
        if (Input.IsActionJustPressed("pause"))
        {
            GetTree().ChangeSceneToFile(MapTrial.ReturnScene);
            return;
        }

        var held = ReadButtons();
        var pressed = held & ~_held;
        _held = held;
        if (pressed != PlayerInput.None)
        {
            Use(pressed);
            _helpLeft = HelpSeconds;
            ShowState();
        }

        _helpLeft -= delta / Engine.TimeScale;
        _help.Visible = _helpLeft > 0 || GetTree().Paused;
    }

    private static void GiveBackSettings()
    {
        _opened = null;
        GameSettings.MatchPlayers = null;
        GameSettings.GiveBack();
    }

    /// <summary>The buttons for the menus work too, for a gamepad that nobody has chosen.</summary>
    private PlayerInput ReadButtons()
    {
        var held = _controls.Aggregate(PlayerInput.None, (all, controls) => all | controls.Read());
        foreach (var (action, input) in new[]
        {
            ("ui_left", PlayerInput.Left),
            ("ui_right", PlayerInput.Right),
            ("ui_up", PlayerInput.AimUp),
            ("ui_down", PlayerInput.AimDown),
            ("ui_accept", PlayerInput.Fire),
        })
        {
            held |= Input.IsActionPressed(action) ? input : PlayerInput.None;
        }

        // Both do the same here, so pressing one while the other is held is not new.
        return held.HasFlag(PlayerInput.Jump) ? (held & ~PlayerInput.Jump) | PlayerInput.Fire : held;
    }

    private void Use(PlayerInput pressed)
    {
        if (pressed.HasFlag(PlayerInput.Fire))
        {
            if (IsAtEnd)
            {
                GetTree().Paused = false;
                JumpTo(0);
            }
            else
            {
                GetTree().Paused = !GetTree().Paused;
            }
        }
        else if (pressed.HasFlag(PlayerInput.Left))
        {
            JumpTo(_world.Tick - JumpTicks);
        }
        else if (pressed.HasFlag(PlayerInput.Right))
        {
            JumpTo(_world.Tick + JumpTicks);
        }
        else if (pressed.HasFlag(PlayerInput.AimUp))
        {
            ChangeSpeed(1);
        }
        else if (pressed.HasFlag(PlayerInput.AimDown))
        {
            ChangeSpeed(-1);
        }
    }

    private void JumpTo(int tick)
    {
        tick = Math.Clamp(tick, 0, _recording.Length);
        if (tick < _world.Tick)
        {
            _world = _recording.PlayUntil(tick);
        }

        while (_world.Tick < tick)
        {
            _recording.PlayTick(_world);
        }

        _view.JumpTo(_world);
    }

    private void ChangeSpeed(int change)
    {
        _speed = Math.Clamp(_speed + change, 0, Speeds.Length - 1);
        GameSpeed.Set(Speeds[_speed].Speed);
    }

    private void ShowState()
    {
        _state.Text = IsAtEnd ? "The end" : GetTree().Paused ? "Paused" : Speeds[_speed].Name;
        _time.Text = $"{TimeText.Of(_world.Tick)} / {TimeText.Of(_recording.Length)}";
        _progress.Value = _world.Tick;
    }
}
