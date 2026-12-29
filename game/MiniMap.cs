using System.Collections.Generic;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>Shows the whole map in small, with the worms, the crates and the part that is on the screen.</summary>
public partial class MiniMap : Control
{
    private const int BytesPerCell = 3;
    private const float WormRadius = 4;
    private const float CrateSize = 6;

    private static readonly Color AirColor = new(0.1f, 0.09f, 0.12f);
    private static readonly Color DirtColor = new(0.5f, 0.33f, 0.2f);
    private static readonly Color RockColor = new(0.55f, 0.58f, 0.64f);
    private static readonly Color Outline = new(0.06f, 0.05f, 0.06f);
    private static readonly Color ScreenColor = new(1, 1, 1, 0.55f);

    private Terrain? _terrain;
    private byte[] _pixels = [];
    private int[,] _drawnRevisions = new int[0, 0];
    private Image _image = null!;
    private ImageTexture _texture = null!;
    private World _world = null!;

    [Export] public Camera3D Camera { get; set; } = null!;

    public void ShowWorld(World world)
    {
        _world = world;
        ShowTerrain(world.Terrain);
    }

    // The worms and the camera move all the time, so draw again for every picture.
    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw()
    {
        var area = new Rect2(Vector2.Zero, Size);
        DrawRect(area.Grow(2), Outline);
        DrawTextureRect(_texture, area, tile: false);
        DrawRect(ScreenArea().Intersection(area), ScreenColor, filled: false);

        foreach (var crate in _world.Crates)
        {
            var size = new Vector2(CrateSize, CrateSize);
            var corner = ToMap(crate.Position) - size / 2;
            DrawRect(new Rect2(corner, size).Grow(1), Outline);
            DrawRect(new Rect2(corner, size), CrateArrows.ColorOf(crate.Kind));
        }

        for (var player = 0; player < _world.Worms.Count; player++)
        {
            var worm = _world.Worms[player];
            if (worm.IsAlive)
            {
                var position = ToMap(worm.Center);
                DrawCircle(position, WormRadius + 1.5f, Outline);
                DrawCircle(position, WormRadius, GameSettings.Players[player].Color);
            }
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

    /// <summary>The ground is a picture with one pixel per cell. Only changed chunks are painted again.</summary>
    private void ShowTerrain(Terrain terrain)
    {
        var isNew = _terrain != terrain;
        if (isNew)
        {
            _terrain = terrain;
            _pixels = new byte[terrain.Width * terrain.Height * BytesPerCell];
            _drawnRevisions = new int[terrain.ChunksWide, terrain.ChunksHigh];
        }

        var hasChanged = isNew;
        for (var chunkY = 0; chunkY < terrain.ChunksHigh; chunkY++)
        {
            for (var chunkX = 0; chunkX < terrain.ChunksWide; chunkX++)
            {
                var revision = terrain.ChunkRevision(chunkX, chunkY);
                if (isNew || _drawnRevisions[chunkX, chunkY] != revision)
                {
                    _drawnRevisions[chunkX, chunkY] = revision;
                    PaintChunk(terrain, chunkX, chunkY);
                    hasChanged = true;
                }
            }
        }

        if (isNew)
        {
            _image = Image.CreateFromData(terrain.Width, terrain.Height, false, Image.Format.Rgb8, _pixels);
            _texture = ImageTexture.CreateFromImage(_image);
        }
        else if (hasChanged)
        {
            _image.SetData(terrain.Width, terrain.Height, false, Image.Format.Rgb8, _pixels);
            _texture.Update(_image);
        }
    }

    private void PaintChunk(Terrain terrain, int chunkX, int chunkY)
    {
        var startX = chunkX * Terrain.ChunkSize;
        var startY = chunkY * Terrain.ChunkSize;
        for (var y = startY; y < Mathf.Min(startY + Terrain.ChunkSize, terrain.Height); y++)
        {
            for (var x = startX; x < Mathf.Min(startX + Terrain.ChunkSize, terrain.Width); x++)
            {
                var color = terrain[x, y] switch
                {
                    Cell.Dirt => DirtColor,
                    Cell.Rock => RockColor,
                    _ => AirColor,
                };
                var pixel = (y * terrain.Width + x) * BytesPerCell;
                _pixels[pixel] = (byte)color.R8;
                _pixels[pixel + 1] = (byte)color.G8;
                _pixels[pixel + 2] = (byte)color.B8;
            }
        }
    }
}
