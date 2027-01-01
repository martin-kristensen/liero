using System;
using Godot;

namespace Liero.Game;

/// <param name="Picture">Gets the finished picture.</param>
/// <param name="ViewHeight">How much of the 3D world fits from top to bottom.</param>
/// <param name="Pose">Gets the model ready when it stands in the studio, and returns where the camera must look.</param>
public sealed record PictureOrder(
    ImageTexture Picture, Vector2I Size, float ViewHeight, Func<Node3D> CreateModel, Func<Node3D, Vector3> Pose);

/// <summary>A small world of its own with a light and a camera, that takes pictures of one model after the other.</summary>
public partial class PictureStudio : SubViewport
{
    private const float CameraDistance = 5;

    private readonly Camera3D _camera = new()
    {
        Projection = Camera3D.ProjectionType.Orthogonal,
        Environment = MenuLight.CreateEnvironment(),
    };

    private PictureOrder? _order;
    private Node3D? _model;
    private int _framesBefore;

    public PictureStudio()
    {
        // The camera must jump to the next model. The smooth movement of the game would make it glide there.
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        OwnWorld3D = true;
        TransparentBg = true;
        Msaa3D = Msaa.Msaa4X;
        RenderTargetUpdateMode = UpdateMode.Disabled;
        AddChild(MenuLight.Create());
        AddChild(_camera);
    }

    public bool IsFree => _order == null;

    public void Take(PictureOrder order)
    {
        _order = order;
        Size = order.Size;
        _model = order.CreateModel();

        // So nobody blinks.
        _model.ProcessMode = ProcessModeEnum.Disabled;
        AddChild(_model);
        _camera.Size = order.ViewHeight;
        _camera.Position = order.Pose(_model) + new Vector3(0, 0, CameraDistance);
        Shoot();
    }

    public override void _Process(double delta)
    {
        // Nothing is drawn while the window is minimized.
        if (_order == null || Engine.GetFramesDrawn() <= _framesBefore)
        {
            return;
        }

        var image = GetTexture().GetImage();
        if (image == null || image.IsInvisible())
        {
            Shoot();
            return;
        }

        _order.Picture.SetImage(image);
        _model!.QueueFree();
        RemoveChild(_model);
        _model = null;
        _order = null;
    }

    private void Shoot()
    {
        _framesBefore = Engine.GetFramesDrawn();
        RenderTargetUpdateMode = UpdateMode.Once;
    }
}
