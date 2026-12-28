using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>Draws one worm. It only looks at the worm, it never changes it.</summary>
public partial class WormView : Node3D
{
    private Node3D _aimPivot = null!;
    private Node3D _healthBar = null!;
    private Node3D _rope = null!;
    private Node3D _hook = null!;
    private Rope? _shownRope;
    private bool _facesRight = true;

    public override void _Ready()
    {
        _aimPivot = GetNode<Node3D>("AimPivot");
        _healthBar = GetNode<Node3D>("HealthBar");
        _rope = GetNode<Node3D>("Rope");
        _hook = GetNode<Node3D>("Hook");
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
        ShowRope(worm);

        if (cameBack)
        {
            // Appear at the new place, instead of sliding over from where it died.
            ResetPhysicsInterpolation();
        }
    }

    /// <summary>Stretches a one unit long box from the worm to the hook.</summary>
    private void ShowRope(Worm worm)
    {
        _rope.Visible = _hook.Visible = worm.Rope != null;
        if (worm.Rope != null)
        {
            // Relative to the worm, and slightly in front of the terrain so the rope is never hidden.
            var inFront = new Vector3(0, 0, 0.1f);
            var start = WorldSpace.ToGodot(worm.Center) - Position + inFront;
            var end = WorldSpace.ToGodot(worm.Rope.Position) - Position + inFront;
            var line = end - start;

            _hook.Position = end;
            _rope.Position = (start + end) / 2;
            _rope.Rotation = new Vector3(0, 0, Mathf.Atan2(line.Y, line.X));
            _rope.Scale = new Vector3(Mathf.Max(line.Length(), 0.01f), 1, 1);

            if (worm.Rope != _shownRope)
            {
                // A new throw starts at the worm, not where the last rope was.
                _rope.ResetPhysicsInterpolation();
                _hook.ResetPhysicsInterpolation();
            }
        }

        _shownRope = worm.Rope;
    }
}
