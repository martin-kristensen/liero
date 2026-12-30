using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>The glow around a worm with a shield. It gets weaker with the shield, and flashes when the shield is hit.</summary>
public partial class ShieldView : MeshInstance3D
{
    private const float FlashSeconds = 0.25f;

    private int _shield;
    private float _flash;

    public void ShowShield(Worm worm)
    {
        _flash = worm.Shield < _shield ? 1 : Mathf.Max(0, _flash - 1 / (FlashSeconds * World.TicksPerSecond));
        _shield = worm.Shield;
        Visible = worm.Shield > 0;
        if (Visible)
        {
            var material = (ShaderMaterial)MaterialOverride;
            material.SetShaderParameter("strength", (float)worm.Shield / worm.MaxShield);
            material.SetShaderParameter("flash", _flash);
        }
    }
}
