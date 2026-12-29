using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Liero.Game;

/// <summary>Makes each panel see-through while a worm is behind it.</summary>
public partial class PanelFader : Node
{
    private const float FadedOpacity = 0.3f;
    private const float FadeSeconds = 0.2f;

    /// <summary>The panels begin to fade a little before the worm gets there.</summary>
    private const float Distance = 20;

    private IReadOnlyList<Vector2> _worms = [];

    [Export] public Control[] Panels { get; set; } = [];

    /// <param name="worms">Where the worms are on the screen.</param>
    public void MakeWayFor(IReadOnlyList<Vector2> worms) => _worms = worms;

    public override void _Process(double delta)
    {
        foreach (var panel in Panels)
        {
            var opacity = _worms.Any(panel.GetRect().Grow(Distance).HasPoint) ? FadedOpacity : 1;
            var step = (float)delta / FadeSeconds;
            panel.Modulate = panel.Modulate with { A = Mathf.MoveToward(panel.Modulate.A, opacity, step) };
        }
    }
}
