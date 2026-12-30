using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>Draws a crate. It jumps a little when it is hit, and then shows how much health it has left.</summary>
public partial class CrateView : Node3D
{
    private const float JoltSize = 0.15f;
    private const float JoltSeconds = 0.15f;

    private Node3D _healthBar = null!;
    private int _health = Crate.StartHealth;
    private float _jolt;

    public override void _Ready() => _healthBar = GetNode<Node3D>("HealthBar");

    /// <summary>Shows a picture of what is inside, above the crate. Only weapon crates have room for it.</summary>
    public void ShowContents(Texture2D picture)
    {
        var contents = GetNode<MeshInstance3D>("Contents");
        ((ShaderMaterial)contents.MaterialOverride).SetShaderParameter("picture", picture);
        contents.Show();
    }

    public void ShowCrate(Crate crate)
    {
        _jolt = crate.Health < _health ? 1 : Mathf.Max(0, _jolt - 1 / (JoltSeconds * World.TicksPerSecond));
        _health = crate.Health;

        Position = WorldSpace.ToGodot(crate.Position);
        Scale = Vector3.One * (1 + JoltSize * _jolt);
        _healthBar.Visible = _health < Crate.StartHealth;
        _healthBar.Scale = new Vector3(Mathf.Max((float)_health / Crate.StartHealth, 0.01f), 1, 1);
    }
}
