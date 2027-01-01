using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>Makes a button in the map editor look like what it paints. The textures come from tools/make_buttons.py.</summary>
public static class BrushLook
{
    private const int TextEdge = 8;

    private static readonly Color TextEdgeColor = new(0.08f, 0.05f, 0.04f);

    public static void Use(Button button, Cell cell)
    {
        var name = $"res://buttons/brush_{cell.ToString().ToLowerInvariant()}";
        SetTexture(button, "normal", $"{name}.png");
        SetTexture(button, "hover", $"{name}_hover.png");
        SetTexture(button, "pressed", $"{name}_chosen.png");
        SetTexture(button, "hover_pressed", $"{name}_chosen.png");

        // Light text with a dark edge can be read on all of them.
        button.AddThemeConstantOverride("outline_size", TextEdge);
        button.AddThemeColorOverride("font_outline_color", TextEdgeColor);
        foreach (var color in (string[])["font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color", "font_focus_color"])
        {
            button.AddThemeColorOverride(color, Colors.White);
        }
    }

    /// <summary>Keeps the size and the edges that all buttons have.</summary>
    private static void SetTexture(Button button, string state, string path)
    {
        var box = (StyleBoxTexture)button.GetThemeStylebox("normal").Duplicate();
        box.Texture = GD.Load<Texture2D>(path);
        button.AddThemeStyleboxOverride(state, box);
    }
}
