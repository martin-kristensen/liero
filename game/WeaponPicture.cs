using System.Linq;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>Takes a picture of a weapon's 3D model, for the menu and the player panels. All are at the same scale.</summary>
public partial class WeaponPicture : SubViewport
{
    public const int Width = 150;
    private const int Height = 56;

    // Drawn larger than it is shown, so it stays sharp on a big screen.
    private const int Sharpness = 3;

    /// <summary>How much of the 3D world fits from top to bottom.</summary>
    private const float ViewHeight = 0.5f;

    /// <summary>All of them in the same frame is too much for the graphics card.</summary>
    private const int PicturesPerFrame = 3;

    private readonly Weapon _weapon;
    private int _framesToWait;

    public WeaponPicture(Weapon weapon)
    {
        _weapon = weapon;
        Size = new Vector2I(Width, Height) * Sharpness;
        OwnWorld3D = true;
        TransparentBg = true;
        Msaa3D = Msaa.Msaa4X;
        RenderTargetUpdateMode = UpdateMode.Disabled;
        _framesToWait = Weapon.All.IndexOf(weapon) / PicturesPerFrame;
    }

    public override void _Ready()
    {
        var guns = GD.Load<PackedScene>("res://guns.tscn").Instantiate<GunView>();
        AddChild(guns);
        guns.ShowOnly(_weapon);
        guns.GetNode<Node3D>("Shovel").Visible = false;

        AddChild(MenuLight.Create());
        AddChild(new Camera3D
        {
            Projection = Camera3D.ProjectionType.Orthogonal,
            Size = ViewHeight,
            Position = MiddleOf(guns.ModelOf(_weapon)) + new Vector3(0, 0, 5),
            Environment = MenuLight.CreateEnvironment(),
        });
    }

    public override void _Process(double delta)
    {
        if (_framesToWait-- == 0)
        {
            // Nothing in it moves, so one picture is enough.
            RenderTargetUpdateMode = UpdateMode.Once;
            SetProcess(false);
        }
    }

    private static Vector3 MiddleOf(Node3D model) =>
        model.GetChildren().Cast<MeshInstance3D>()
            .Select(part => part.GlobalTransform * part.GetAabb())
            .Aggregate((all, part) => all.Merge(part))
            .GetCenter();
}
