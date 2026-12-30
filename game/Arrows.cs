using System;
using System.Linq;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>Points from the edge of the screen to the crates, flags and empty platforms outside the picture.</summary>
public partial class Arrows : Control
{
    private const float BadgeSize = 24;
    private const float ArrowLength = 14;
    private const float Margin = 34;

    private static readonly Color Outline = new(0.06f, 0.05f, 0.06f);
    private static readonly Color FlagBackground = new(0.25f, 0.2f, 0.18f);
    private static readonly Color WeaponColor = new(0.95f, 0.75f, 0.3f);
    private static readonly Color HealthColor = new(0.95f, 0.95f, 0.95f);
    private static readonly Color PowerUpColor = new(0.62f, 0.34f, 0.95f);
    private static readonly Color Yellow = new(1f, 0.88f, 0.3f);
    private static readonly Color Red = new(0.88f, 0.16f, 0.13f);

    private World? _world;

    [Export] public Camera3D Camera { get; set; } = null!;

    /// <summary>The arrows stay out from under these.</summary>
    [Export] public Control[] Panels { get; set; } = [];

    public static Color ColorOf(CrateKind kind) => kind switch
    {
        CrateKind.Health => HealthColor,
        CrateKind.PowerUp => PowerUpColor,
        _ => WeaponColor,
    };

    /// <summary>A small flag with its pole to the left, for the arrows and the mini-map.</summary>
    public static void DrawFlag(CanvasItem canvas, Vector2 middle, float height, Color color)
    {
        var top = middle + new Vector2(-height * 0.35f, -height / 2);
        canvas.DrawRect(new Rect2(top, new Vector2(height * 0.14f, height)), Colors.White);
        canvas.DrawRect(new Rect2(top + new Vector2(height * 0.14f, 0), new Vector2(height * 0.65f, height * 0.5f)), color);
    }

    public void ShowWorld(World world) => _world = world;

    // The camera moves all the time, so draw again for every picture.
    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw()
    {
        if (_world == null)
        {
            return;
        }

        foreach (var crate in _world.Crates)
        {
            PointTo(crate.Center, ColorOf(crate.Kind), middle => DrawMark(middle, crate.Kind));
        }

        for (var i = 0; i < _world.Flags.Count; i++)
        {
            var flag = _world.Flags[i];
            var color = GameSettings.FlagColor(i);
            if (!flag.IsHome)
            {
                PointTo(flag.Home, color, DrawPlatform);
            }

            PointTo(
                flag.Position with { Y = flag.Position.Y - Flag.Height / 2 },
                FlagBackground,
                middle => DrawFlag(this, middle, BadgeSize * 0.8f, color));
        }
    }

    private void PointTo(Vector place, Color color, Action<Vector2> drawMark)
    {
        var screen = GetRect();
        var edge = screen.Grow(-Margin);
        var target = Camera.UnprojectPosition(WorldSpace.ToGodot(place));
        if (!screen.HasPoint(target))
        {
            DrawArrow(BesidePanels(target.Clamp(edge.Position, edge.End), edge), target, color, drawMark);
        }
    }

    /// <summary>A platform without its flag.</summary>
    private void DrawPlatform(Vector2 middle) =>
        DrawBox(middle + Vector2.Down * BadgeSize * 0.2f, new Vector2(BadgeSize * 0.75f, BadgeSize * 0.25f), Outline);

    /// <summary>Moves a point that is behind a panel out above, below or beside it, whichever is closer.</summary>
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
                    point with { Y = area.Position.Y },
                    point with { X = area.Position.X },
                    point with { X = area.End.X },
                ];

                // A little more room, since a rectangle does not count its own right and bottom sides as inside.
                return ways.Where(edge.Grow(1).HasPoint).MinBy(point.DistanceSquaredTo);
            }
        }

        return point;
    }

    /// <summary>A small picture of the thing, with a tip that points to the real one.</summary>
    private void DrawArrow(Vector2 position, Vector2 target, Color color, Action<Vector2> drawMark)
    {
        var forward = position.DirectionTo(target);
        var side = forward.Orthogonal();
        var tipStart = position + forward * (BadgeSize * 0.75f);
        DrawTip(tipStart - forward * 2, ArrowLength + 6, 13, Outline);
        DrawTip(tipStart, ArrowLength, 9, color);

        DrawBox(position, new Vector2(BadgeSize + 6, BadgeSize + 6), Outline);
        DrawBox(position, new Vector2(BadgeSize, BadgeSize), color);
        drawMark(position);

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
