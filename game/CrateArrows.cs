using System.Collections.Generic;
using System.Linq;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>Points from the edge of the screen to each crate outside the picture.</summary>
public partial class CrateArrows : Control
{
    private const float BadgeSize = 24;
    private const float ArrowLength = 14;
    private const float Margin = 34;

    private static readonly Color Outline = new(0.06f, 0.05f, 0.06f);
    private static readonly Color WeaponColor = new(0.95f, 0.75f, 0.3f);
    private static readonly Color HealthColor = new(0.95f, 0.95f, 0.95f);
    private static readonly Color PowerUpColor = new(0.62f, 0.34f, 0.95f);
    private static readonly Color Yellow = new(1f, 0.88f, 0.3f);
    private static readonly Color Red = new(0.88f, 0.16f, 0.13f);

    private IReadOnlyList<Crate> _crates = [];

    [Export] public Camera3D Camera { get; set; } = null!;

    /// <summary>The arrows stay out from under these.</summary>
    [Export] public Control[] Panels { get; set; } = [];

    public static Color ColorOf(CrateKind kind) => kind switch
    {
        CrateKind.Health => HealthColor,
        CrateKind.PowerUp => PowerUpColor,
        _ => WeaponColor,
    };

    public void ShowCrates(IReadOnlyList<Crate> crates) => _crates = crates;

    // The camera moves all the time, so draw again for every picture.
    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw()
    {
        var screen = GetRect();
        var edge = screen.Grow(-Margin);
        foreach (var crate in _crates)
        {
            var middle = crate.Position with { Y = crate.Position.Y - Crate.Size / 2 };
            var target = Camera.UnprojectPosition(WorldSpace.ToGodot(middle));
            if (!screen.HasPoint(target))
            {
                DrawArrow(BesidePanels(target.Clamp(edge.Position, edge.End), edge), target, crate.Kind);
            }
        }
    }

    /// <summary>Moves a point that is behind a panel out below or beside it, whichever is closer.</summary>
    private Vector2 BesidePanels(Vector2 point, Rect2 edge)
    {
        foreach (var panel in Panels.Where(panel => panel.Visible))
        {
            var area = panel.GetRect().Grow(Margin - 6);
            if (area.HasPoint(point))
            {
                Vector2[] ways =
                [
                    point with { Y = area.End.Y },
                    point with { X = area.Position.X },
                    point with { X = area.End.X },
                ];
                return ways.Where(edge.HasPoint).MinBy(point.DistanceSquaredTo);
            }
        }

        return point;
    }

    /// <summary>A small picture of the crate, with a tip that points to the real one.</summary>
    private void DrawArrow(Vector2 position, Vector2 target, CrateKind kind)
    {
        var color = ColorOf(kind);
        var forward = position.DirectionTo(target);
        var side = forward.Orthogonal();
        var tipStart = position + forward * (BadgeSize * 0.75f);
        DrawTip(tipStart - forward * 2, ArrowLength + 6, 13, Outline);
        DrawTip(tipStart, ArrowLength, 9, color);

        DrawBox(position, new Vector2(BadgeSize + 6, BadgeSize + 6), Outline);
        DrawBox(position, new Vector2(BadgeSize, BadgeSize), color);
        DrawMark(position, kind);

        void DrawTip(Vector2 start, float length, float halfWidth, Color tipColor) =>
            DrawColoredPolygon([start - side * halfWidth, start + forward * length, start + side * halfWidth], tipColor);
    }

    /// <summary>The same mark as on the crate itself.</summary>
    private void DrawMark(Vector2 middle, CrateKind kind)
    {
        const float Thickness = BadgeSize * 0.26f;
        const float Length = BadgeSize * 0.7f;
        switch (kind)
        {
            case CrateKind.Health:
                DrawBox(middle, new Vector2(Length, Thickness), Red);
                DrawBox(middle, new Vector2(Thickness, Length), Red);
                break;

            case CrateKind.PowerUp:
                var tip = middle + Vector2.Up * Length / 2;
                DrawColoredPolygon([tip, middle + new Vector2(Length / 2, 0), middle - new Vector2(Length / 2, 0)], Yellow);
                DrawBox(middle + Vector2.Down * Length / 4, new Vector2(Thickness, Length / 2), Yellow);
                break;

            default:
                DrawBox(middle, new Vector2(BadgeSize, Thickness), Red);
                break;
        }
    }

    private void DrawBox(Vector2 middle, Vector2 size, Color color) => DrawRect(new Rect2(middle - size / 2, size), color);
}
