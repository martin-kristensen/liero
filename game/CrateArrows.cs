using System.Collections.Generic;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>Points from the edge of the screen to each crate outside the picture.</summary>
public partial class CrateArrows : Control
{
    private const float BadgeSize = 24;
    private const float ArrowLength = 14;
    private const float SideMargin = 34;

    /// <summary>Leaves room for the two lines of text at the top.</summary>
    private const float TopMargin = 92;

    private static readonly Color Outline = new(0.06f, 0.05f, 0.06f);
    private static readonly Color WeaponColor = new(0.95f, 0.75f, 0.3f);
    private static readonly Color HealthColor = new(0.95f, 0.95f, 0.95f);
    private static readonly Color Red = new(0.88f, 0.16f, 0.13f);

    private IReadOnlyList<Crate> _crates = [];

    [Export] public Camera3D Camera { get; set; } = null!;

    public void ShowCrates(IReadOnlyList<Crate> crates) => _crates = crates;

    // The camera moves all the time, so draw again for every picture.
    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw()
    {
        var screen = GetRect();
        var edge = screen.GrowIndividual(-SideMargin, -TopMargin, -SideMargin, -SideMargin);
        foreach (var crate in _crates)
        {
            var middle = crate.Position with { Y = crate.Position.Y - Crate.Size / 2 };
            var target = Camera.UnprojectPosition(WorldSpace.ToGodot(middle));
            if (!screen.HasPoint(target))
            {
                DrawArrow(target.Clamp(edge.Position, edge.End), target, crate.Weapon == null);
            }
        }
    }

    /// <summary>A small picture of the crate, with a tip that points to the real one.</summary>
    private void DrawArrow(Vector2 position, Vector2 target, bool isHealth)
    {
        var color = isHealth ? HealthColor : WeaponColor;
        var forward = position.DirectionTo(target);
        var side = forward.Orthogonal();
        var tipStart = position + forward * (BadgeSize * 0.75f);
        DrawTip(tipStart - forward * 2, ArrowLength + 6, 13, Outline);
        DrawTip(tipStart, ArrowLength, 9, color);

        DrawBox(position, new Vector2(BadgeSize + 6, BadgeSize + 6), Outline);
        DrawBox(position, new Vector2(BadgeSize, BadgeSize), color);
        DrawBox(position, new Vector2(isHealth ? BadgeSize * 0.7f : BadgeSize, BadgeSize * 0.26f), Red);
        if (isHealth)
        {
            DrawBox(position, new Vector2(BadgeSize * 0.26f, BadgeSize * 0.7f), Red);
        }

        void DrawTip(Vector2 start, float length, float halfWidth, Color tipColor) =>
            DrawColoredPolygon([start - side * halfWidth, start + forward * length, start + side * halfWidth], tipColor);
    }

    private void DrawBox(Vector2 middle, Vector2 size, Color color) => DrawRect(new Rect2(middle - size / 2, size), color);
}
