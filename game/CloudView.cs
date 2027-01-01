using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>Draws a cloud of poison, in the cells where it hurts. Its edge is soft, and reaches a little further.
/// When it explodes, a wave of fire goes through it.</summary>
public partial class CloudView : MeshInstance3D
{
    /// <summary>The cloud only looks for new holes in the ground this often.</summary>
    private const int UpdateTicks = 15;

    private const float AppearTicks = 15;
    private const float FadeTicks = 60;

    /// <summary>Room for the soft edge around the cloud, in cells.</summary>
    private const int Margin = 5;

    /// <summary>How many cells the edge is smoothed over, to each side. Done twice, which makes it round.</summary>
    private const int Softness = 2;

    /// <summary>In front of the worms, so everything in the cloud looks green.</summary>
    private const float Depth = 0.45f;

    private Image _cells = null!;
    private ImageTexture _texture = null!;
    private ShaderMaterial _material = null!;
    private int _ticks;

    private static int SizeWithMargin(Cloud cloud) => cloud.Size + 2 * Margin;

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
        _material.SetShaderParameter("grown", Mathf.Min(_ticks / AppearTicks, 1));
        _material.SetShaderParameter("strength", Mathf.Min(cloud.TicksLeft / FadeTicks, 1));
        if (cloud.IsExploding)
        {
            _material.SetShaderParameter("fire_reach", cloud.TicksBurned * Cloud.FireSpeed);
            _material.SetShaderParameter("spark", new Vector2(cloud.Spark.X, cloud.Spark.Y) + Vector2.One * (Margin + 0.5f));
        }
    }

    private void Create(Cloud cloud)
    {
        Position = WorldSpace.ToGodot(cloud.Position) + new Vector3(0, 0, Depth);
        Mesh = new QuadMesh { Size = Vector2.One * SizeWithMargin(cloud) * WorldSpace.CellSize };
        _cells = Image.CreateEmpty(SizeWithMargin(cloud), SizeWithMargin(cloud), false, Image.Format.L8);
        _texture = ImageTexture.CreateFromImage(_cells);
        _material = (ShaderMaterial)MaterialOverride.Duplicate();
        _material.SetShaderParameter("cells", _texture);
        _material.SetShaderParameter("size", SizeWithMargin(cloud));
        _material.SetShaderParameter("variant", cloud.Id % 100);
        MaterialOverride = _material;
    }

    private void DrawCells(Cloud cloud)
    {
        var size = SizeWithMargin(cloud);
        var amounts = new float[size, size];
        for (var y = 0; y < cloud.Size; y++)
        {
            for (var x = 0; x < cloud.Size; x++)
            {
                amounts[x + Margin, y + Margin] = cloud.IsFilled(x, y) ? 1 : 0;
            }
        }

        amounts = Smooth(Smooth(amounts));
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                _cells.SetPixel(x, y, new Color(amounts[x, y], 0, 0));
            }
        }

        _texture.Update(_cells);
    }

    /// <summary>Gives each cell the average of the cells around it.</summary>
    private static float[,] Smooth(float[,] amounts) => SmoothAcross(SmoothAcross(amounts));

    /// <summary>Smooths in one direction and swaps x and y, so doing it twice smooths in both directions.</summary>
    private static float[,] SmoothAcross(float[,] amounts)
    {
        var size = amounts.GetLength(0);
        var smooth = new float[size, size];
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var sum = 0f;
                for (var near = Mathf.Max(x - Softness, 0); near <= Mathf.Min(x + Softness, size - 1); near++)
                {
                    sum += amounts[near, y];
                }

                smooth[y, x] = sum / (2 * Softness + 1);
            }
        }

        return smooth;
    }
}
