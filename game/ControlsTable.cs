using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Liero.Game;

/// <summary>Lists what every button does, read from the input map so it always shows the real ones.</summary>
public partial class ControlsTable : GridContainer
{
    private static readonly (string Text, string[] Actions)[] Rows =
    [
        ("Run", ["left", "right"]),
        ("Aim", ["aim_up", "aim_down"]),
        ("Jump, then rope in the air", ["jump"]),
        ("Climb rope: hold, then aim up or down", ["climb"]),
        ("Fire", ["fire"]),
        ("Dig", ["dig"]),
        ("Reload", ["reload"]),
        ("Switch weapon", ["next_weapon"]),
    ];

    private static readonly Color Dimmed = new(1, 1, 1, 0.65f);

    public override void _Ready()
    {
        Columns = 4;
        AddCell("", Colors.White);
        foreach (var player in GameSettings.Players)
        {
            AddCell(player.Name, player.Color.Lightened(0.4f));
        }

        AddCell("Gamepad", Dimmed);

        foreach (var (text, actions) in Rows)
        {
            AddCell(text, Dimmed);
            for (var player = 0; player < GameSettings.Players.Length; player++)
            {
                AddCell(string.Join(" / ", actions.Select(action => KeyBinds.NameOf(player, action))), Colors.White);
            }

            // Both gamepads have the same buttons.
            AddCell(string.Join(" or ", ButtonsOf(actions).Select(GamepadNameOf).OfType<string>().Distinct()), Colors.White);
        }
    }

    private static IEnumerable<InputEvent> ButtonsOf(string[] actions) =>
        actions.SelectMany(action => InputMap.ActionGetEvents($"p1_{action}"));

    private static string? GamepadNameOf(InputEvent input) => input switch
    {
        InputEventJoypadMotion => "left stick",
        InputEventJoypadButton button => button.ButtonIndex switch
        {
            JoyButton.DpadUp or JoyButton.DpadDown or JoyButton.DpadLeft or JoyButton.DpadRight => "D-pad",
            JoyButton.LeftShoulder => "Left shoulder",
            JoyButton.RightShoulder => "Right shoulder",
            var other => other.ToString(),
        },
        _ => null,
    };

    private void AddCell(string text, Color color) => AddChild(new Label
    {
        Text = text,
        Modulate = color,
        CustomMinimumSize = new Vector2(110, 0),
    });
}
