using System.Collections.Generic;
using Godot;

namespace Liero.Game;

/// <summary>The menu page where both players choose their keys.</summary>
public partial class KeyPage : Control
{
    private const string Help = "Choose a key to change it. If the new key is already used, the two swap.";
    private const string HelpWhileWaiting = "Press the new key, or Esc to cancel.";

    private static readonly Dictionary<string, string> Texts = new()
    {
        ["left"] = "Run left",
        ["right"] = "Run right",
        ["aim_up"] = "Aim up",
        ["aim_down"] = "Aim down",
        ["jump"] = "Jump, then rope in the air",
        ["climb"] = "Climb rope (hold, then aim up or down)",
        ["fire"] = "Fire",
        ["dig"] = "Dig",
        ["reload"] = "Reload",
        ["next_weapon"] = "Switch weapon",
    };

    private readonly Dictionary<(int Player, string Action), Button> _buttons = [];
    private readonly List<Label> _names = [];
    private Label _help = null!;
    private (int Player, string Action)? _waitingFor;
    private ulong _lastFrameWaiting;

    /// <summary>The menu must not also react to a button that was meant for this page.</summary>
    public bool IsTakingInput => _waitingFor != null || _lastFrameWaiting == Engine.GetProcessFrames();

    public override void _Ready()
    {
        _help = GetNode<Label>("%Help");
        GetNode<Button>("%StandardKeys").Pressed += () =>
        {
            KeyBinds.UseStandardKeys();
            ShowKeys();
        };

        var table = GetNode("%Keys");
        table.AddChild(new Label());
        foreach (var _ in GameSettings.Players)
        {
            var name = new Label
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            };
            _names.Add(name);
            table.AddChild(name);
        }

        foreach (var action in KeyBinds.Actions)
        {
            table.AddChild(new Label { Text = Texts[action] });
            for (var player = 0; player < GameSettings.Players.Length; player++)
            {
                AddButton(table, player, action);
            }
        }

        // The names and colors can have changed since the last time the page was open.
        VisibilityChanged += ShowPlayers;
        ShowPlayers();
        ShowKeys();
    }

    public override void _Input(InputEvent input)
    {
        if (_waitingFor is not { } waiting)
        {
            return;
        }

        switch (input)
        {
            // Holding the key down repeats it, and the Windows key opens the start menu.
            case InputEventKey { Pressed: true, Echo: false } key when key.PhysicalKeycode is not (Key.None or Key.Meta):
                if (key.PhysicalKeycode != Key.Escape)
                {
                    KeyBinds.Change(waiting.Player, waiting.Action, key.PhysicalKeycode);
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

    private void AddButton(Node table, int player, string action)
    {
        var button = new Button
        {
            Name = $"Player{player + 1}_{action}",
            CustomMinimumSize = new Vector2(180, 38),
        };
        button.Pressed += () => WaitForKey(player, action);
        _buttons.Add((player, action), button);
        table.AddChild(button);
    }

    private void WaitForKey(int player, string action)
    {
        _waitingFor = (player, action);
        _buttons[(player, action)].Text = "Press a key";
        _help.Text = HelpWhileWaiting;
    }

    private void StopWaiting()
    {
        _waitingFor = null;
        _lastFrameWaiting = Engine.GetProcessFrames();
        ShowKeys();
    }

    private void ShowKeys()
    {
        _help.Text = Help;
        foreach (var ((player, action), button) in _buttons)
        {
            button.Text = KeyBinds.NameOf(player, action);
        }
    }

    private void ShowPlayers()
    {
        for (var player = 0; player < _names.Count; player++)
        {
            _names[player].Text = GameSettings.Players[player].Name;
            _names[player].Modulate = GameSettings.Players[player].Color.Lightened(0.4f);
        }
    }
}
