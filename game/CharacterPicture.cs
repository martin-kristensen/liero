using Godot;

namespace Liero.Game;

/// <summary>Takes a picture of a character in the player's color, for the menu.</summary>
public partial class CharacterPicture : SubViewport
{
    public const int Width = 56;
    private const int Height = 62;

    // Drawn larger than it is shown, so it stays sharp on a big screen.
    private const int Sharpness = 3;

    /// <summary>How much of the 3D world fits from top to bottom.</summary>
    private const float ViewHeight = 1.15f;

    private readonly WormModel _model;

    public CharacterPicture(Character character)
    {
        _model = character.CreateModel();
        Size = new Vector2I(Width, Height) * Sharpness;
        OwnWorld3D = true;
        TransparentBg = true;
        RenderTargetUpdateMode = UpdateMode.Disabled;
        Msaa3D = Msaa.Msaa4X;
    }

    public override void _Ready()
    {
        AddChild(_model);
        _model.FaceRight();
        AddChild(MenuLight.Create());
        AddChild(new Camera3D
        {
            Projection = Camera3D.ProjectionType.Orthogonal,
            Size = ViewHeight,
            Position = new Vector3(0, 0.52f, 5),
            Environment = MenuLight.CreateEnvironment(),
        });
    }

    /// <summary>Nothing in it moves, so one picture is enough until the color changes.</summary>
    public void Take(Color color)
    {
        _model.SetColor(color);
        RenderTargetUpdateMode = UpdateMode.Once;
    }
}
