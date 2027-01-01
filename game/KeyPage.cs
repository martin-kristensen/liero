using System.Collections.Generic;
using Godot;

namespace Liero.Game;

/// <summary>The menu page where the players choose their keys and gamepad buttons.</summary>
public partial class KeyPage : Control
{
    private const string Help = "Choose a key or button to change it. If the new one is already used, the two swap.";
    private const string HelpForKey = "Press the new key, or Esc to cancel.";
    private const string HelpForButton = "Press the new button on a gamepad, or Esc to cancel. "
        + "The left stick, the D-pad, Start and Back cannot be used.";

    private const int ColumnWidth = 190;

    private static readonly Dictionary<string, string> Texts = new()
    {
        ["left"] = "Run left",
        ["right"] = "Run right",
        ["aim_up"] = "Aim up",
        ["aim_down"] = "Aim down",
        ["jump"] = "Jump, then rope in the air",
        ["climb"] = "Climb rope or dive (hold, then aim up or down)",
        ["fire"] = "Fire",
        ["dig"] = "Dig",
        ["reload"] = "Reload",
        ["next_weapon"] = "Switch weapon",
    };

    /// <summary>The buttons are the same on all gamepads, so one is enough.</summary>
    private static readonly Controller[] Columns = [.. Controller.Keys, Controller.Gamepad(0)];

    private static readonly Color Dimmed = new(1, 1, 1, 0.5f);

    private readonly Dictionary<Slot, Button> _buttons = [];
    private Label _help = null!;
    private Slot? _waitingFor;
    private ulong _lastFrameWaiting;

    /// <summary>The menu must not also react to a button that was meant for this page.</summary>
    public bool IsTakingInput => _waitingFor != null || _lastFrameWaiting == Engine.GetProcessFrames();

    public override void _Ready()
    {
        _help = GetNode<Label>("%Help");
        GetNode<Button>("%StandardControls").Pressed += () =>
        {
            KeyBinds.UseStandardControls();
            ShowControls();
        };

        FillTable();
    }

    public override void _Input(InputEvent input)
    {
        if (_waitingFor is not { } waiting)
        {
            return;
        }

        switch (input)
        {
            case InputEventJoypadButton { Pressed: true } or InputEventJoypadMotion when waiting.IsGamepad:
                if (GamepadButtons.From(input) is { } button)
                {
                    KeyBinds.Change(waiting.Action, button);
                    StopWaiting();
                }

                GetViewport().SetInputAsHandled();
                break;

            case InputEventKey { Pressed: true } when waiting.IsGamepad:
                StopWaiting();
                GetViewport().SetInputAsHandled();
                break;

            // Holding the key down repeats it, and the Windows key opens the start menu.
            case InputEventKey { Pressed: true, Echo: false } key when key.PhysicalKeycode is not (Key.None or Key.Meta):
                if (key.PhysicalKeycode != Key.Escape)
                {
                    KeyBinds.Change(waiting.Column.Index, waiting.Action, key.PhysicalKeycode);
                }

                StopWaiting();
                GetViewport().SetInputAsHandled();
                break;

            case InputEventJoypadButton { Pressed: true }:
                StopWaiting();
                GetViewport().SetInputAsHandled();
                break;

            // The click still counts, for example on another key.
            case InputEventMouseButton { Pressed: true }:
                StopWaiting();
                break;

            case InputEventKey { Pressed: true } or InputEventJoypadMotion:
                GetViewport().SetInputAsHandled();
                break;
        }
    }

    private void FillTable()
    {
        var table = GetNode<GridContainer>("%Keys");
        table.AddChild(new Label());
        foreach (var column in Columns)
        {
            var heading = new Label
            {
                Text = column.IsGamepad ? "Gamepad" : column.Name,
                HorizontalAlignment = HorizontalAlignment.Center,
            };
            table.AddChild(heading);
        }

        foreach (var action in KeyBinds.Actions)
        {
            table.AddChild(new Label { Text = Texts[action] });
            foreach (var column in Columns)
            {
                if (!column.IsGamepad || KeyBinds.GamepadActions.Contains(action))
                {
                    AddButton(table, new Slot(column, action));
                }
                else
                {
                    AddFixedControl(table, column.NameOf(action));
                }
            }
        }

        ShowControls();
    }

    private void AddButton(Node table, Slot slot)
    {
        var button = new Button
        {
            Name = $"{slot.Column.Name.Replace(" ", "")}_{slot.Action}",
            CustomMinimumSize = new Vector2(ColumnWidth, 38),
        };
        button.Pressed += () => WaitFor(slot);
        _buttons.Add(slot, button);
        table.AddChild(button);
    }

    /// <summary>Shows what does something on the gamepad when players cannot change it.</summary>
    private static void AddFixedControl(Node table, string text)
    {
        var label = new Label
        {
            Text = text,
            Modulate = Dimmed,
            CustomMinimumSize = new Vector2(ColumnWidth, 38),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        label.AddThemeFontSizeOverride("font_size", 16);
        table.AddChild(label);
    }

    private void WaitFor(Slot slot)
    {
        _waitingFor = slot;
        _buttons[slot].Text = slot.IsGamepad ? "Press a button" : "Press a key";
        _help.Text = slot.IsGamepad ? HelpForButton : HelpForKey;
    }

    private void StopWaiting()
    {
        _waitingFor = null;
        _lastFrameWaiting = Engine.GetProcessFrames();
        ShowControls();
    }

    private void ShowControls()
    {
        _help.Text = Help;
        foreach (var (slot, button) in _buttons)
        {
            button.Text = slot.Column.NameOf(slot.Action);
        }
    }

    /// <summary>One thing that can be changed on the page.</summary>
    private readonly record struct Slot(Controller Column, string Action)
    {
        public bool IsGamepad => Column.IsGamepad;
    }
}
