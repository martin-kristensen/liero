using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>Draws one worm. It only looks at the worm, it never changes it.</summary>
public partial class WormView : Node3D
{
    private Node3D _aimPivot = null!;
    private Node3D _healthBar = null!;
    private bool _facesRight = true;

    public override void _Ready()
    {
        _aimPivot = GetNode<Node3D>("AimPivot");
        _healthBar = GetNode<Node3D>("HealthBar");
    }

    public void SetColor(Color color) =>
        GetNode<MeshInstance3D>("Body").MaterialOverride = new StandardMaterial3D { AlbedoColor = color };

    public void ShowWorm(Worm worm)
    {
        var cameBack = worm.IsAlive && !Visible;
        Visible = worm.IsAlive;
        if (!worm.IsAlive)
        {
            return;
        }

        Position = WorldSpace.ToGodot(worm.Position);

        var degrees = worm.Aim / 10f;
        _aimPivot.RotationDegrees = new Vector3(0, 0, worm.FacesRight ? degrees : 180 - degrees);

        if (worm.FacesRight != _facesRight)
        {
            // Flip the gun at once instead of letting Godot smoothly swing it around.
            _facesRight = worm.FacesRight;
            _aimPivot.ResetPhysicsInterpolation();
        }

        _healthBar.Scale = new Vector3((float)worm.Health / Worm.MaxHealth, 1, 1);

        if (cameBack)
        {
            // Appear at the new place, instead of sliding over from where it died.
            ResetPhysicsInterpolation();
        }
    }
}
