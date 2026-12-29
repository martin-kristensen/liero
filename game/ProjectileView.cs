using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>Picks the model for something a worm has fired, and turns it the right way.</summary>
public sealed class ProjectileView
{
    /// <summary>How far a grenade turns for each Godot unit it moves sideways, so it seems to roll.</summary>
    private const float Roll = 3f;

    private const ulong BlinkTicks = 15;

    // Loaded together with the game, so the first shot does not make it stutter.
    private readonly PackedScene _rocket = GD.Load<PackedScene>("res://rocket.tscn");
    private readonly PackedScene _bullet = GD.Load<PackedScene>("res://bullet.tscn");
    private readonly PackedScene _grenade = GD.Load<PackedScene>("res://grenade.tscn");
    private readonly PackedScene _mine = GD.Load<PackedScene>("res://mine.tscn");
    private readonly PackedScene _clusterShell = GD.Load<PackedScene>("res://cluster_shell.tscn");
    private readonly PackedScene _clusterGrenade = GD.Load<PackedScene>("res://cluster_grenade.tscn");
    private readonly PackedScene _dirtBall = GD.Load<PackedScene>("res://dirt_ball.tscn");

    public PackedScene SceneFor(Projectile projectile) =>
        projectile.Weapon == Weapon.Bazooka ? _rocket
        : projectile.Weapon == Weapon.Grenade ? _grenade
        : projectile.Weapon == Weapon.Mine ? _mine
        : projectile.Weapon == Weapon.ClusterLauncher ? _clusterShell
        : projectile.Weapon == Weapon.ClusterGrenade ? _clusterGrenade
        : projectile.Weapon == Weapon.DirtGun ? _dirtBall
        : _bullet;

    public static void Place(Projectile projectile, Node3D node)
    {
        node.Position = WorldSpace.ToGodot(projectile.Position);

        if (projectile.Weapon == Weapon.Mine)
        {
            var blinksOn = Engine.GetPhysicsFrames() / BlinkTicks % 2 == 0;
            node.GetNode<Node3D>("Light").Visible = projectile.IsArmed && blinksOn;
            return;
        }

        var angle = projectile.Weapon.Bounce > 0
            ? -node.Position.X * Roll
            : Mathf.Atan2(-projectile.Velocity.Y, projectile.Velocity.X);
        node.Rotation = new Vector3(0, 0, angle);
    }
}
