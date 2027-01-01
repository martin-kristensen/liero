using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>Draws the water as one see-through sheet in front of the whole map, so what is in it turns blue.</summary>
public partial class WaterView : MeshInstance3D
{
    private readonly ShaderMaterial _material = new() { Shader = GD.Load<Shader>("res://water.gdshader") };

    private Terrain? _terrain;
    private int _drawnRevision;
    private byte[] _pixels = [];
    private Image _image = null!;
    private ImageTexture _texture = null!;

    public WaterView()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        CastShadow = ShadowCastingSetting.Off;
    }

    /// <summary>For a new map, or another moment on the same one.</summary>
    public void Start(Terrain terrain)
    {
        _terrain = terrain;
        _pixels = new byte[terrain.Width * terrain.Height];
        terrain.CopyWaterTo(_pixels);
        _image = Image.CreateFromData(terrain.Width, terrain.Height, false, Image.Format.L8, _pixels);
        _texture = ImageTexture.CreateFromImage(_image);
        _drawnRevision = terrain.WaterRevision;

        var size = new Vector2(terrain.Width, terrain.Height);
        _material.SetShaderParameter("mask", _texture);
        _material.SetShaderParameter("cells", size);
        Mesh = new QuadMesh { Size = size * WorldSpace.CellSize, Material = _material };
        Position = new Vector3(size.X, -size.Y, 0) * WorldSpace.CellSize / 2;
    }

    /// <summary>At most once for each picture, also when the world moves many ticks until then.</summary>
    public override void _Process(double delta)
    {
        if (_terrain == null || _terrain.WaterRevision == _drawnRevision)
        {
            return;
        }

        _drawnRevision = _terrain.WaterRevision;
        _terrain.CopyWaterTo(_pixels);
        _image.SetData(_terrain.Width, _terrain.Height, false, Image.Format.L8, _pixels);
        _texture.Update(_image);
    }
}
