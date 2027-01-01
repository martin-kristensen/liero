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
        ("Climb rope or dive: hold, then aim up or down", ["climb"]),
        ("Fire", ["fire"]),
        ("Dig", ["dig"]),
        ("Reload", ["reload"]),
        ("Switch weapon", ["next_weapon"]),
    ];

    private static readonly Color Dimmed = new(1, 1, 1, 0.65f);

    public override void _Ready()
    {
        // The buttons are the same on all gamepads.
        Controller[] columns = [.. Controller.Keys, Controller.Gamepad(0)];
        Columns = columns.Length + 1;
        AddCell("", Colors.White);
        foreach (var column in columns)
        {
            AddCell(column.IsGamepad ? "Gamepad" : column.Name, Dimmed);
        }

        foreach (var (text, actions) in Rows)
        {
            AddCell(text, Dimmed);
            foreach (var column in columns)
            {
                AddCell(string.Join(" / ", actions.Select(column.NameOf).Distinct()), Colors.White);
            }
        }
    }

    private void AddCell(string text, Color color) => AddChild(new Label
    {
        Text = text,
        Modulate = color,
        CustomMinimumSize = new Vector2(150, 0),
    });
}
