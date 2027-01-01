using Godot;

namespace Liero.Game;

/// <summary>
/// Makes what is inside a little see-through, as if it was one picture. A label that is transparent itself gets spots,
/// since its outline is also drawn behind the letters.
/// </summary>
public partial class SeeThrough : Control
{
    /// <summary>In pixels, for outlines, which are outside the size of a label.</summary>
    private const float Margin = 40;

    private float _fade = 1;

    /// <summary>1 is solid.</summary>
    [Export] public float Opacity { get; set; } = 0.85f;

    /// <summary>From 0, where nothing is seen, to 1, where it is as solid as it gets.</summary>
    protected float Fade
    {
        get => _fade;
        set
        {
            _fade = value;
            SelfModulate = SelfModulate with { A = Opacity * value };
        }
    }

    public override void _Ready()
    {
        RenderingServer.CanvasItemSetCanvasGroupMode(
            GetCanvasItem(), RenderingServer.CanvasGroupMode.Transparent, Margin, fitEmpty: true, fitMargin: Margin);
        Fade = 1;
    }
}
