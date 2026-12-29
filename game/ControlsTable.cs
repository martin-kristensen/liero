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
            for (var player = 1; player <= GameSettings.Players.Length; player++)
            {
                AddCell(string.Join(" / ", EventsOf<InputEventKey>(player, actions).Select(NameOf)), Colors.White);
            }

            // Both gamepads have the same buttons.
            AddCell(string.Join(" or ", EventsOf<InputEvent>(1, actions).Select(GamepadNameOf).OfType<string>().Distinct()), Colors.White);
        }
    }

    private static IEnumerable<T> EventsOf<T>(int player, string[] actions)
        where T : InputEvent =>
        actions.SelectMany(action => InputMap.ActionGetEvents($"p{player}_{action}")).OfType<T>();

    /// <summary>What is printed on the key, which depends on the keyboard's language.</summary>
    private static string NameOf(InputEventKey key) =>
        OS.GetKeycodeString(DisplayServer.KeyboardGetKeycodeFromPhysical(key.PhysicalKeycode));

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
