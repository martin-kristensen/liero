using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>Draws the water or the lava as one see-through sheet in front of the whole map, so what is in it gets its color.</summary>
public partial class LiquidView : MeshInstance3D
{
    private readonly Cell _kind;
    private readonly ShaderMaterial _material;

    private Terrain? _terrain;
    private int _drawnRevision;
    private byte[] _pixels = [];
    private Image _image = null!;
    private ImageTexture _texture = null!;

    /// <param name="kind">Water or lava.</param>
    public LiquidView(Cell kind, string shader)
    {
        _kind = kind;
        _material = new ShaderMaterial { Shader = GD.Load<Shader>(shader) };
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        CastShadow = ShadowCastingSetting.Off;
    }

    private int Revision => _kind == Cell.Lava ? _terrain!.LavaRevision : _terrain!.WaterRevision;

    /// <summary>For a new map, or another moment on the same one.</summary>
    public void Start(Terrain terrain)
    {
        _terrain = terrain;
        _pixels = new byte[terrain.Width * terrain.Height];
        terrain.CopyTo(_pixels, _kind);
        _image = Image.CreateFromData(terrain.Width, terrain.Height, false, Image.Format.L8, _pixels);
        _texture = ImageTexture.CreateFromImage(_image);
        _drawnRevision = Revision;

        var size = new Vector2(terrain.Width, terrain.Height);
        _material.SetShaderParameter("mask", _texture);
        _material.SetShaderParameter("cells", size);
        Mesh = new QuadMesh { Size = size * WorldSpace.CellSize, Material = _material };
        Position = new Vector3(size.X, -size.Y, 0) * WorldSpace.CellSize / 2;
    }

    /// <summary>At most once for each picture, also when the world moves many ticks until then.</summary>
    public override void _Process(double delta)
    {
        if (_terrain == null || Revision == _drawnRevision)
        {
            return;
        }

        _drawnRevision = Revision;
        _terrain.CopyTo(_pixels, _kind);
        _image.SetData(_terrain.Width, _terrain.Height, false, Image.Format.L8, _pixels);
        _texture.Update(_image);
    }
}
