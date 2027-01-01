using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>
/// Shows where a worm aims, in the color of the player: small dots from the gun to a bigger one, or a long line for the
/// sniper rifle.
/// </summary>
public partial class AimMarker : Node3D
{
    private const int DotCount = 6;
    private const float FirstDot = 1f;
    private const float FaintestDot = 0.15f;
    private const float ClearestDot = 0.8f;
    private const float LineOpacity = 0.7f;

    private Node3D _dots = null!;
    private MeshInstance3D _crosshair = null!;
    private MeshInstance3D _line = null!;

    [Export]
    public Mesh DotMesh { get; set; } = null!;

    public override void _Ready()
    {
        _dots = GetNode<Node3D>("Dots");
        _crosshair = GetNode<MeshInstance3D>("Dots/Crosshair");
        _line = GetNode<MeshInstance3D>("Line");
    }

    public void SetColor(Color player)
    {
        var color = player.Lightened(0.4f);
        _crosshair.MaterialOverride = CreateMaterial(color);
        _line.MaterialOverride = CreateMaterial(color with { A = LineOpacity });
        for (var i = 0; i < DotCount; i++)
        {
            var opacity = Mathf.Lerp(FaintestDot, ClearestDot, i / (DotCount - 1f));
            _dots.AddChild(new MeshInstance3D
            {
                Mesh = DotMesh,
                MaterialOverride = CreateMaterial(color with { A = opacity }),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Position = new Vector3(Mathf.Lerp(FirstDot, _crosshair.Position.X, (float)i / DotCount), 0, 0),
            });
        }
    }

    public void ShowFor(Weapon? weapon)
    {
        _line.Visible = weapon == Weapon.SniperRifle;
        _dots.Visible = !_line.Visible;
    }

    /// <summary>Not shaded, so it can be seen in the dark.</summary>
    private static StandardMaterial3D CreateMaterial(Color color) => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        AlbedoColor = color,
        Transparency = color.A < 1 ? BaseMaterial3D.TransparencyEnum.Alpha : BaseMaterial3D.TransparencyEnum.Disabled,
    };
}
