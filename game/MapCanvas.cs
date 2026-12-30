using System;
using System.Linq;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>Shows the map in the editor as large as it fits, and paints on it with the mouse.</summary>
public partial class MapCanvas : Control
{
    public const int LargestBrush = 40;

    private static readonly Color FrameColor = new(1, 1, 1, 0.25f);

    private readonly TerrainPicture _picture = new();
    private MapBuilder _builder = null!;
    private (int X, int Y)? _lastCell;
    private Cell _paintingWith;
    private bool _isMouseInside;

    public event Action? BrushResized;

    /// <summary>What the left mouse button paints. The right one always removes.</summary>
    public Cell Brush { get; set; } = Cell.Air;

    /// <summary>In cells. Zero is a single cell.</summary>
    public int BrushRadius { get; set; } = 8;

    /// <summary>The part of this control where the map is.</summary>
    private Rect2 MapArea
    {
        get
        {
            var map = new Vector2(_builder.Terrain.Width, _builder.Terrain.Height);
            var size = map * Mathf.Min(Size.X / map.X, Size.Y / map.Y);
            return new Rect2((Size - size) / 2, size);
        }
    }

    private float PixelsPerCell => MapArea.Size.X / _builder.Terrain.Width;

    public void Open(MapBuilder builder)
    {
        _builder = builder;
        _picture.Show(builder.Terrain);
        TextureFilter = TextureFilterEnum.Nearest;
        MouseEntered += () => _isMouseInside = true;
        MouseExited += () => _isMouseInside = false;
    }

    public override void _Process(double delta)
    {
        _picture.Show(_builder.Terrain);
        QueueRedraw();
    }

    public override void _GuiInput(InputEvent input)
    {
        switch (input)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp, Pressed: true }:
                ResizeBrush(1);
                break;

            case InputEventMouseButton { ButtonIndex: MouseButton.WheelDown, Pressed: true }:
                ResizeBrush(-1);
                break;

            case InputEventMouseButton { ButtonIndex: MouseButton.Left or MouseButton.Right } click:
                if (click.Pressed && !_builder.IsPainting)
                {
                    _paintingWith = click.ButtonIndex == MouseButton.Left ? Brush : Cell.Air;
                    _builder.StartStroke();
                    PaintTo(CellAt(click.Position));
                }
                else if (!click.Pressed && (click.ButtonMask & (MouseButtonMask.Left | MouseButtonMask.Right)) == 0)
                {
                    StopPainting();
                }

                break;

            case InputEventMouseMotion move when _builder.IsPainting:
                PaintTo(CellAt(move.Position));
                break;
        }
    }

    public override void _Notification(int what)
    {
        // The mouse button can be released in another program, and then nobody tells us.
        if (what == NotificationWMWindowFocusOut && _builder != null)
        {
            StopPainting();
        }
    }

    public override void _Draw()
    {
        var area = MapArea;
        DrawTextureRect(_picture.Texture, area, tile: false);
        DrawRect(area, FrameColor, filled: false, width: 2);

        // Teammates start next to each other.
        var players = GameSettings.Players;
        if (GameSettings.HasTeams)
        {
            players = [.. players.OrderBy(player => player.TeamIndex)];
        }

        for (var player = 0; player < players.Length; player++)
        {
            var (x, y) = World.StartPlace(_builder.Terrain, player, players.Length);
            var color = players[player].Color;
            DrawArc(PlaceOf(x, y), World.SpawnRadius * PixelsPerCell, 0, Mathf.Tau, 48, color with { A = 0.7f }, 2, true);
        }

        if (_isMouseInside || _builder.IsPainting)
        {
            var (x, y) = CellAt(GetLocalMousePosition());
            var radius = (BrushRadius + 0.5f) * PixelsPerCell;
            DrawArc(PlaceOf(x, y), radius + 1, 0, Mathf.Tau, 48, Colors.Black, 3, true);
            DrawArc(PlaceOf(x, y), radius, 0, Mathf.Tau, 48, Colors.White, 1.5f, true);
        }
    }

    private void ResizeBrush(int change)
    {
        BrushRadius = Mathf.Clamp(BrushRadius + change, 0, LargestBrush);
        BrushResized?.Invoke();
    }

    private void PaintTo((int X, int Y) cell)
    {
        _builder.Paint(_lastCell ?? cell, cell, BrushRadius, _paintingWith);
        _lastCell = cell;
    }

    private void StopPainting()
    {
        _builder.EndStroke();
        _lastCell = null;
    }

    private (int X, int Y) CellAt(Vector2 position)
    {
        var cell = (position - MapArea.Position) / PixelsPerCell;
        return (Mathf.FloorToInt(cell.X), Mathf.FloorToInt(cell.Y));
    }

    /// <summary>The middle of a cell on the screen.</summary>
    private Vector2 PlaceOf(int x, int y) => MapArea.Position + new Vector2(x + 0.5f, y + 0.5f) * PixelsPerCell;
}
