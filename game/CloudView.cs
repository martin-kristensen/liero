using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>Draws a cloud of poison, in exactly the cells where it hurts.</summary>
public partial class CloudView : MeshInstance3D
{
    /// <summary>The cloud only looks for new holes in the ground this often.</summary>
    private const int UpdateTicks = 15;

    private const float AppearTicks = 20;
    private const float FadeTicks = 60;

    /// <summary>In front of the worms, so everything in the cloud looks green.</summary>
    private const float Depth = 0.45f;

    private Image _cells = null!;
    private ImageTexture _texture = null!;
    private ShaderMaterial _material = null!;
    private int _ticks;

    public void ShowCloud(Cloud cloud)
    {
        if (_ticks == 0)
        {
            Create(cloud);
        }

        if (_ticks % UpdateTicks == 0)
        {
            DrawCells(cloud);
        }

        _ticks++;
        var strength = Mathf.Min(_ticks / AppearTicks, cloud.TicksLeft / FadeTicks);
        _material.SetShaderParameter("strength", Mathf.Min(strength, 1));
    }

    private void Create(Cloud cloud)
    {
        Position = WorldSpace.ToGodot(cloud.Position) + new Vector3(0, 0, Depth);
        Mesh = new QuadMesh { Size = Vector2.One * cloud.Size * WorldSpace.CellSize };
        _cells = Image.CreateEmpty(cloud.Size, cloud.Size, false, Image.Format.L8);
        _texture = ImageTexture.CreateFromImage(_cells);
        _material = (ShaderMaterial)MaterialOverride.Duplicate();
        _material.SetShaderParameter("cells", _texture);
        MaterialOverride = _material;
    }

    private void DrawCells(Cloud cloud)
    {
        for (var y = 0; y < cloud.Size; y++)
        {
            for (var x = 0; x < cloud.Size; x++)
            {
                _cells.SetPixel(x, y, cloud.IsFilled(x, y) ? Colors.White : Colors.Black);
            }
        }

        _texture.Update(_cells);
    }
}
