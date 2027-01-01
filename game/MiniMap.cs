using System.Collections.Generic;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>Shows the whole map in small, with the worms, the crates and the part that is on the screen.</summary>
public partial class MiniMap : Control
{
    private const float WormRadius = 4;
    private const float CrateSize = 6;
    private const float FrameWidth = 2;
    private const float FlagSize = 14;

    /// <summary>
    /// The game can be seen through the ground, but the worms and crates stay clear. <see cref="PanelFader"/> makes
    /// all of it fainter still while a worm is behind it.
    /// </summary>
    private const float GroundOpacity = 0.5f;

    private static readonly Color Outline = new(0.06f, 0.05f, 0.06f);
    private static readonly Color ScreenColor = new(1, 1, 1, 0.55f);

    /// <summary>Kept from the start, since the settings change as soon as a network match ends, while this is still drawn.</summary>
    private readonly PlayerSettings[] _players = GameSettings.Players;

    private readonly TerrainPicture _ground = new();
    private World? _shownWorld;
    private World _world = null!;

    [Export] public Camera3D Camera { get; set; } = null!;

    public void ShowWorld(World world)
    {
        _world = world;
        if (_shownWorld != world)
        {
            _shownWorld = world;
            _ground.Show(world.Terrain);
        }
    }

    /// <summary>
    /// The worms and the camera move all the time, so draw again for every picture. The ground is painted here too, and
    /// not for every tick, since a replay can have many ticks for each picture.
    /// </summary>
    public override void _Process(double delta)
    {
        if (_shownWorld != null)
        {
            _ground.Show(_world.Terrain);
        }

        QueueRedraw();
    }

    public override void _Draw()
    {
        var area = new Rect2(Vector2.Zero, Size);
        DrawRect(area.Grow(FrameWidth / 2), Outline with { A = GroundOpacity }, filled: false, FrameWidth);
        DrawTextureRect(_ground.Texture, area, tile: false, Colors.White with { A = GroundOpacity });
        DrawRect(ScreenArea().Intersection(area), ScreenColor, filled: false);

        foreach (var crate in _world.Crates)
        {
            var size = new Vector2(CrateSize, CrateSize);
            var corner = ToMap(crate.Position) - size / 2;
            DrawRect(new Rect2(corner, size).Grow(1), Outline);
            DrawRect(new Rect2(corner, size), Arrows.ColorOf(crate.Kind));
        }

        for (var player = 0; player < _world.Worms.Count; player++)
        {
            var worm = _world.Worms[player];
            if (worm.IsAlive)
            {
                var position = ToMap(worm.Center);
                DrawCircle(position, WormRadius + 1.5f, Outline);
                DrawCircle(position, WormRadius, _players[player].Color);
            }
        }

        DrawFlags();
    }

    /// <summary>The platforms stay where they are when the flags are taken.</summary>
    private void DrawFlags()
    {
        for (var i = 0; i < _world.Flags.Count; i++)
        {
            var flag = _world.Flags[i];
            var color = GameSettings.FlagColor(i);
            var platform = new Rect2(ToMap(flag.Home) - new Vector2(5, 0), new Vector2(10, 3));
            DrawRect(platform.Grow(1), Outline);
            DrawRect(platform, color);

            // The pole stands in the middle of the platform, or on the worm.
            Arrows.DrawFlag(this, ToMap(flag.Position) + new Vector2(FlagSize * 0.3f, -FlagSize / 2), FlagSize, color);
        }
    }

    private Vector2 ToMap(Vector position) => ToMap(WorldSpace.ToGodot(position));

    private Vector2 ToMap(Vector3 position)
    {
        var mapSize = new Vector2(_world.Terrain.Width, _world.Terrain.Height) * WorldSpace.CellSize;
        return new Vector2(position.X, -position.Y) / mapSize * Size;
    }

    /// <summary>The part of the map that the camera sees.</summary>
    private Rect2 ScreenArea()
    {
        var distance = Camera.GlobalPosition.Z;
        var start = ToMap(Camera.ProjectPosition(Vector2.Zero, distance));
        var end = ToMap(Camera.ProjectPosition(GetViewportRect().Size, distance));
        return new Rect2(start, end - start);
    }
}
