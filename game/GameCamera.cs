using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Liero.Game;

/// <summary>
/// Keeps all worms in the picture. It zooms in when they are close to each other, and out as far as it takes
/// when they are not. All sizes are in Godot units, and a worm is one unit tall.
/// </summary>
public partial class GameCamera : Camera3D
{
    /// <summary>How much is seen outside the edge of the map.</summary>
    private const float Border = 0.35f;

    /// <summary>Shadows further away than this are not drawn, so it has to grow when the camera is far away.</summary>
    private const float ShadowDistance = 80;
    private const float ShadowDistanceBehindGround = 32;

    private IReadOnlyList<Node3D> _worms = [];
    private Rect2 _map;

    /// <summary>The part of the world that has to be seen. It follows the worms smoothly.</summary>
    private Rect2 _area;

    /// <summary>The most it zooms in, given as how much of the world is seen from top to bottom.</summary>
    [Export] public float ClosestHeight { get; set; } = 14;

    /// <summary>The space to the sides of the worms, and above and below them.</summary>
    [Export] public Vector2 Margin { get; set; } = new(6, 4.5f);

    /// <summary>Higher is faster. Zooming out is quick, so nobody leaves the picture.</summary>
    [Export] public float ZoomOutSpeed { get; set; } = 7;

    [Export] public float ZoomInSpeed { get; set; } = 2;

    [Export] public DirectionalLight3D Sun { get; set; } = null!;

    /// <summary>Jumps straight to the worms on a new map.</summary>
    public void Follow(IReadOnlyList<Node3D> worms, Vector2 mapSize)
    {
        _worms = worms;
        _map = new Rect2(0, -mapSize.Y, mapSize).Grow(Border);
        _area = AreaAround(worms.Select(worm => worm.GlobalPosition));
        ShowArea();
    }

    public override void _Process(double delta)
    {
        // A dead worm stays where it died until it comes back, so the picture is calm in between.
        var target = AreaAround(_worms.Select(worm => worm.GetGlobalTransformInterpolated().Origin));
        var faster = 1 - Mathf.Exp(-ZoomOutSpeed * (float)delta);
        var slower = 1 - Mathf.Exp(-ZoomInSpeed * (float)delta);

        // Each side moves on its own: quickly outwards and slowly inwards.
        var start = new Vector2(
            Mathf.Lerp(_area.Position.X, target.Position.X, target.Position.X < _area.Position.X ? faster : slower),
            Mathf.Lerp(_area.Position.Y, target.Position.Y, target.Position.Y < _area.Position.Y ? faster : slower));
        var end = new Vector2(
            Mathf.Lerp(_area.End.X, target.End.X, target.End.X > _area.End.X ? faster : slower),
            Mathf.Lerp(_area.End.Y, target.End.Y, target.End.Y > _area.End.Y ? faster : slower));
        _area = new Rect2(start, end - start);
        ShowArea();
    }

    /// <summary>A box around all worms with some space on each side, but nothing outside the map.</summary>
    private Rect2 AreaAround(IEnumerable<Vector3> positions)
    {
        var points = positions.Select(position => new Vector2(position.X, position.Y)).ToList();
        var start = points.Aggregate((a, b) => a.Min(b)) - Margin;
        var end = points.Aggregate((a, b) => a.Max(b)) + Margin;
        return new Rect2(start, end - start).Intersection(_map);
    }

    private void ShowArea()
    {
        var screen = GetViewport().GetVisibleRect().Size;
        var aspect = screen.X / screen.Y;
        var height = Mathf.Max(ClosestHeight, Mathf.Max(_area.Size.Y, _area.Size.X / aspect));
        var view = new Vector2(height * aspect, height);

        var center = _area.GetCenter();
        var distance = height / 2 / Mathf.Tan(Mathf.DegToRad(Fov / 2));
        Position = new Vector3(
            KeepInside(center.X, view.X, _map.Position.X, _map.End.X),
            KeepInside(center.Y, view.Y, _map.Position.Y, _map.End.Y),
            distance);
        Sun.DirectionalShadowMaxDistance = Mathf.Max(ShadowDistance, distance + ShadowDistanceBehindGround);
    }

    /// <summary>Moves the picture away from the edge of the map, or to the middle if the whole map fits in it.</summary>
    private static float KeepInside(float center, float size, float start, float end) =>
        size >= end - start ? (start + end) / 2 : Mathf.Clamp(center, start + size / 2, end - size / 2);
}
