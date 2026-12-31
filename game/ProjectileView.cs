using System.Linq;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>Picks the model for something a worm has fired, and turns it the right way.</summary>
public sealed class ProjectileView
{
    /// <summary>How far a grenade turns for each Godot unit it moves sideways, so it seems to roll.</summary>
    private const float Roll = 3f;

    private const ulong BlinkTicks = 15;

    // A floating mine moves a little up and down, but only on the screen.
    private const float BobSpeed = 0.05f;
    private const float BobHeight = 0.06f;

    /// <summary>How long something that fades away takes to do it.</summary>
    private const float FadeTicks = 24;

    private const float SmallestFlame = 0.75f;
    private const float LargestFlame = 1.9f;

    // Fire on the ground flickers, and gets smaller during its last second.
    private const float FlickerSpeed = 0.3f;
    private const float FlickerSize = 0.25f;
    private const float DyingTicks = 60;
    private const float FlameHeight = 1.7f;
    private const float FlameRadius = 0.26f;

    /// <summary>The speed up or down that stretches the legs of a grasshopper all the way.</summary>
    private const float FullStretchSpeed = 1500;

    /// <summary>Lifts the balls, so they lie on the ground and not halfway in it.</summary>
    private static readonly Vector3 SpikeBallHeight = new(0, 0.1f, 0);

    /// <summary>These roll on the ground. Other shots point the way they fly.</summary>
    private static readonly Weapon[] Rolling =
        [Weapon.Grenade, Weapon.PoisonGrenade, Weapon.Napalm, Weapon.ClusterGrenade, Weapon.SpikeBalls];

    // Loaded together with the game, so the first shot does not make it stutter.
    private readonly PackedScene _rocket = GD.Load<PackedScene>("res://rocket.tscn");
    private readonly PackedScene _miniRocket = GD.Load<PackedScene>("res://mini_rocket.tscn");
    private readonly PackedScene _bullet = GD.Load<PackedScene>("res://bullet.tscn");
    private readonly PackedScene _grenade = GD.Load<PackedScene>("res://grenade.tscn");
    private readonly PackedScene _mine = GD.Load<PackedScene>("res://mine.tscn");
    private readonly PackedScene _grasshopper = GD.Load<PackedScene>("res://grasshopper.tscn");
    private readonly PackedScene _napalm = GD.Load<PackedScene>("res://napalm.tscn");
    private readonly PackedScene _slug = GD.Load<PackedScene>("res://slug.tscn");
    private readonly PackedScene _explosives = GD.Load<PackedScene>("res://explosives.tscn");
    private readonly PackedScene _floatingMine = GD.Load<PackedScene>("res://floating_mine.tscn");
    private readonly PackedScene _clusterShell = GD.Load<PackedScene>("res://cluster_shell.tscn");
    private readonly PackedScene _clusterGrenade = GD.Load<PackedScene>("res://cluster_grenade.tscn");
    private readonly PackedScene _ricochetBullet = GD.Load<PackedScene>("res://ricochet_bullet.tscn");
    private readonly PackedScene _zap = GD.Load<PackedScene>("res://zap.tscn");
    private readonly PackedScene _spikeBall = GD.Load<PackedScene>("res://spike_ball.tscn");
    private readonly PackedScene _flame = GD.Load<PackedScene>("res://flame.tscn");
    private readonly PackedScene _homingRocket = GD.Load<PackedScene>("res://homing_rocket.tscn");
    private readonly PackedScene _dart = GD.Load<PackedScene>("res://dart.tscn");
    private readonly PackedScene _poisonGrenade = GD.Load<PackedScene>("res://poison_grenade.tscn");
    private readonly PackedScene _dirtBall = GD.Load<PackedScene>("res://dirt_ball.tscn");

    public PackedScene SceneFor(Projectile projectile) =>
        projectile.Weapon == Weapon.Bazooka ? _rocket
        : projectile.Weapon == Weapon.MiniRockets ? _miniRocket
        : projectile.Weapon == Weapon.Grenade ? _grenade
        : projectile.Weapon == Weapon.Explosives ? _explosives
        : projectile.Weapon == Weapon.GaussGun ? _slug
        : projectile.Weapon == Weapon.Grasshopper ? _grasshopper
        : projectile.Weapon == Weapon.Mine ? _mine
        : projectile.Weapon == Weapon.FloatingMine ? _floatingMine
        : projectile.Weapon == Weapon.ClusterLauncher ? _clusterShell
        : projectile.Weapon == Weapon.ClusterGrenade ? _clusterGrenade
        : projectile.Weapon == Weapon.DirtGun ? _dirtBall
        : projectile.Weapon == Weapon.RicochetRifle ? _ricochetBullet
        : projectile.Weapon == Weapon.Zapper ? _zap
        : projectile.Weapon == Weapon.SpikeBalls ? _spikeBall
        : projectile.Weapon == Weapon.Flamethrower || projectile.Weapon.IsGroundFire ? _flame
        : projectile.Weapon == Weapon.Napalm ? _napalm
        : projectile.Weapon == Weapon.HomingRocket ? _homingRocket
        : projectile.Weapon == Weapon.PoisonDarts ? _dart
        : projectile.Weapon == Weapon.PoisonGrenade ? _poisonGrenade
        : _bullet;

    public static void Place(Projectile projectile, Node3D node)
    {
        node.Position = WorldSpace.ToGodot(projectile.Position);

        if (projectile.Weapon.LiesStill)
        {
            // On for a moment after each beep.
            var delay = projectile.BeepDelay;
            node.GetNode<Node3D>("Light").Visible = projectile.TicksLeft % delay > delay / 2;
            return;
        }

        if (projectile.Weapon.TriggerRadius > 0)
        {
            var blinksOn = Engine.GetPhysicsFrames() / BlinkTicks % 2 == 0;
            node.GetNode<Node3D>("Light").Visible = projectile.IsArmed && blinksOn;
            if (projectile.Weapon.Floats)
            {
                // Not all at the same time.
                var bob = Mathf.Sin(Engine.GetPhysicsFrames() * BobSpeed + projectile.Id);
                node.Position += new Vector3(0, bob * BobHeight, 0);
            }

            return;
        }

        if (projectile.Weapon.IsGroundFire)
        {
            // Not all at the same time.
            var flicker = 1 + FlickerSize * Mathf.Sin(Engine.GetPhysicsFrames() * FlickerSpeed + projectile.Id * 2);
            var size = Mathf.Clamp(projectile.TicksLeft!.Value / DyingTicks, 0.1f, 1);
            node.Scale = new Vector3(size, size * flicker * FlameHeight, size);
            node.Position += new Vector3(0, FlameRadius * node.Scale.Y / 2, 0);
            return;
        }

        if (projectile.Weapon.Hops > 0)
        {
            // It looks the way it hops. The legs are stretched on the way up and down, and pulled in at the top.
            node.Rotation = new Vector3(0, projectile.Velocity.X >= 0 ? 0 : Mathf.Pi, 0);
            var stretch = Mathf.Min(1, Mathf.Abs(projectile.Velocity.Y) / FullStretchSpeed);
            node.GetNode<Node3D>("Legs").Scale = new Vector3(1, Mathf.Lerp(0.5f, 1.3f, stretch), 1);
            return;
        }

        if (projectile.Weapon == Weapon.SpikeBalls)
        {
            node.Position += SpikeBallHeight;
        }

        if (projectile.Weapon == Weapon.Flamethrower)
        {
            // A flame starts small at the nozzle and spreads out as it burns.
            var left = (float)projectile.TicksLeft!.Value / (Weapon.Flamethrower.Fuse + Weapon.Flamethrower.FuseSpread);
            node.Scale = Vector3.One * Mathf.Lerp(LargestFlame, SmallestFlame, left);
        }

        if (projectile is { Weapon.FadesAway: true, TicksLeft: < (int)FadeTicks })
        {
            foreach (var part in node.GetChildren().OfType<GeometryInstance3D>())
            {
                part.Transparency = 1 - projectile.TicksLeft.Value / FadeTicks;
            }
        }

        var angle = Rolling.Contains(projectile.Weapon)
            ? -node.Position.X * Roll
            : Mathf.Atan2(-projectile.Velocity.Y, projectile.Velocity.X);
        node.Rotation = new Vector3(0, 0, angle);
    }
}
