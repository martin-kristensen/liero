using System;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>Shows flying dirt, blood, explosion flashes, beams and screen shake for each game event.</summary>
public partial class Effects : Node3D
{
    private const int MaxDebris = 80;
    private const int MostSteam = 12;
    private const int TicksToSteam = 15;

    /// <summary>In each tick, one in this many pieces of lava throws some sparks.</summary>
    private const int TicksToSpark = 150;

    private const float FlashSeconds = 0.2f;
    private const float ShakeSeconds = 0.35f;

    /// <summary>A blast that hurts less than this shakes the screen less.</summary>
    private const float FullShakeDamage = 40;
    private const float BeamSeconds = 0.45f;

    /// <summary>How far in front of the worm a beam starts, so it comes out of the gun.</summary>
    private const float GunLength = 0.9f;

    private static readonly Color DirtColor = new(0.85f, 0.62f, 0.4f);
    private static readonly Color WaterColor = new(0.55f, 0.82f, 1);
    private static readonly Color LavaColor = new(1, 0.75f, 0.15f);
    private static readonly Color HealColor = new(0.35f, 0.95f, 0.4f);
    private static readonly Color PowerUpColor = new(0.75f, 0.45f, 1f);

    private static readonly Color SparkColor = new(1, 0.7f, 0.25f);
    private static readonly Color PoisonColor = new(0.45f, 0.9f, 0.2f);
    private static readonly Color ShieldColor = new(0.3f, 0.6f, 1);
    private static readonly Color ZapColor = new(0.4f, 0.9f, 1);

    private readonly PackedScene _steamScene = GD.Load<PackedScene>("res://steam.tscn");

    private float _shake;

    [Export] public PackedScene DebrisScene { get; set; } = null!;

    [Export] public PackedScene FlashScene { get; set; } = null!;

    [Export] public PackedScene BeamScene { get; set; } = null!;

    [Export] public Camera3D Camera { get; set; } = null!;

    /// <summary>How far the screen moves in a big blast, as a part of its height. Set to 0 to turn it off.</summary>
    [Export] public float ShakeSize { get; set; } = 0.014f;

    /// <param name="blood">The color of the worm it happened to.</param>
    public void Show(GameEvent gameEvent, Color blood)
    {
        switch (gameEvent.Kind)
        {
            case GameEventKind.ShotFired when gameEvent.BeamEnd is { } end:
                AddBeam(gameEvent.Position, end);
                AddDebris(end, DirtColor, gameEvent.Amount / 6);
                _shake = Mathf.Max(_shake, 0.6f);
                break;

            case GameEventKind.Exploded when gameEvent.Weapon == Weapon.PoisonGrenade:
                AddDebris(gameEvent.Position, PoisonColor, 25);
                break;

            case GameEventKind.Exploded when gameEvent.Weapon == Weapon.Napalm:
                AddDebris(gameEvent.Position, SparkColor, 30);
                AddFlash(gameEvent.Position, gameEvent.Weapon.BlastRadius * WorldSpace.CellSize * 1.5f);
                break;

            case GameEventKind.Exploded:
                // Hitting rock removes nothing, so then no dirt flies.
                AddDebris(gameEvent.Position, DirtColor, gameEvent.Amount / 6);
                if (gameEvent.Weapon == Weapon.Zapper)
                {
                    AddDebris(gameEvent.Position, ZapColor, 40);
                    _shake = Mathf.Max(_shake, 0.6f);
                }

                if (gameEvent.Weapon is { BlastDamage: > 0 })
                {
                    AddFlash(gameEvent.Position, gameEvent.Weapon.BlastRadius * WorldSpace.CellSize);
                    _shake = Mathf.Max(_shake, Mathf.Min(1, gameEvent.Weapon.BlastDamage / FullShakeDamage));
                }

                break;

            case GameEventKind.GasExploded:
                AddDebris(gameEvent.Position, SparkColor, 40);
                _shake = 1;
                break;

            case GameEventKind.Bounced when gameEvent.Weapon == Weapon.RicochetRifle:
                AddDebris(gameEvent.Position, SparkColor, 3);
                break;

            case GameEventKind.Bounced when gameEvent.Weapon == Weapon.Zapper:
                AddDebris(gameEvent.Position, ZapColor, 6);
                break;

            case GameEventKind.Drilled:
            case GameEventKind.DirtAdded:
            case GameEventKind.Dug:
                AddDebris(gameEvent.Position, DirtColor, gameEvent.Amount / 8);
                break;

            case GameEventKind.Splashed:
                AddDebris(gameEvent.Position, WaterColor, gameEvent.Amount);
                break;

            case GameEventKind.SplashedInLava:
                AddDebris(gameEvent.Position, LavaColor, gameEvent.Amount);
                break;

            case GameEventKind.Evaporated:
                AddSteam(gameEvent.Position, gameEvent.Amount);
                break;

            case GameEventKind.PoisonHurt:
                AddDebris(gameEvent.Position, PoisonColor, gameEvent.Amount);
                break;

            case GameEventKind.ShieldHit:
                AddDebris(gameEvent.Position, ShieldColor, 2 + gameEvent.Amount / 3);
                break;

            case GameEventKind.ShieldBroken:
                AddDebris(gameEvent.Position, ShieldColor, 30);
                break;

            case GameEventKind.LandedHard:
                AddDebris(gameEvent.Position, DirtColor, 6 + gameEvent.Amount / 2);
                break;

            case GameEventKind.WormHurt:
                AddDebris(gameEvent.Position, blood, 2 + gameEvent.Amount / 3);
                break;

            case GameEventKind.HealthPickedUp:
                AddDebris(gameEvent.Position, HealColor, 16);
                break;

            case GameEventKind.PowerUpPickedUp:
                AddDebris(gameEvent.Position, PowerUpColor, 30);
                break;

            case GameEventKind.CrateHit when gameEvent.CrateKind is { } hit:
                AddDebris(gameEvent.Position, Arrows.ColorOf(hit), 1 + gameEvent.Amount / 8);
                break;

            case GameEventKind.CrateDestroyed when gameEvent.CrateKind is { } destroyed:
                AddDebris(gameEvent.Position, Arrows.ColorOf(destroyed), 60);
                break;

            case GameEventKind.WormDied:
                AddDebris(gameEvent.Position, blood, 50);
                break;
        }
    }

    public void AddLavaSparks(LavaSurface lava)
    {
        foreach (var piece in lava.Pieces)
        {
            if (GD.Randi() % TicksToSpark == 0)
            {
                AddParticles(DebrisScene, piece, SparkColor, 3);
            }
        }
    }

    /// <summary>Removes what still flies around.</summary>
    public void Clear()
    {
        _shake = 0;
        foreach (var child in GetChildren())
        {
            child.QueueFree();
        }
    }

    public override void _Process(double delta)
    {
        _shake = Mathf.Max(0, _shake - (float)delta / ShakeSeconds);

        // Squared, so the shake starts hard and dies out softly.
        var screenHeight = 2 * Camera.Position.Z * Mathf.Tan(Mathf.DegToRad(Camera.Fov / 2));
        var size = _shake * _shake * ShakeSize * screenHeight;
        Camera.HOffset = (float)GD.RandRange(-1.0, 1.0) * size;
        Camera.VOffset = (float)GD.RandRange(-1.0, 1.0) * size;
    }

    private void AddDebris(Vector position, Color color, int amount)
    {
        if (amount > 0)
        {
            AddParticles(DebrisScene, WorldSpace.ToGodot(position), color, Math.Min(amount, MaxDebris));
        }
    }

    /// <summary>Little water makes steam only now and then, so a lot of it does not fill the screen.</summary>
    private void AddSteam(Vector position, int amount)
    {
        if (GD.Randi() % TicksToSteam < amount)
        {
            AddParticles(_steamScene, WorldSpace.ToGodot(position), Colors.White, Math.Min(4 + amount, MostSteam));
        }
    }

    private void AddParticles(PackedScene scene, Vector3 position, Color color, int amount)
    {
        var particles = scene.Instantiate<CpuParticles3D>();
        particles.Amount = amount;
        particles.Color = color;
        particles.Finished += particles.QueueFree;
        AddAt(particles, position);
        particles.Emitting = true;
    }

    private void AddFlash(Vector position, float radius)
    {
        var flash = FlashScene.Instantiate<MeshInstance3D>();
        AddAt(flash, position);
        flash.Scale = Vector3.One * radius * 0.4f;

        var tween = flash.CreateTween().SetParallel();
        tween.TweenProperty(flash, "scale", Vector3.One * radius, FlashSeconds);
        tween.TweenProperty(flash, "transparency", 1f, FlashSeconds);
        tween.Chain().TweenCallback(Callable.From(flash.QueueFree));
    }

    /// <summary>A bright line that gets thinner until it is gone.</summary>
    private void AddBeam(Vector start, Vector end)
    {
        var line = WorldSpace.ToGodot(end) - WorldSpace.ToGodot(start);
        var length = line.Length() - GunLength;
        if (length <= 0)
        {
            return;
        }

        var beam = BeamScene.Instantiate<Node3D>();
        AddAt(beam, end);
        beam.Position -= line.Normalized() * length / 2;
        beam.Rotation = new Vector3(0, 0, Mathf.Atan2(line.Y, line.X));
        beam.Scale = new Vector3(length, 1, 1);

        var tween = beam.CreateTween();
        tween.TweenProperty(beam, "scale", new Vector3(length, 0.01f, 0.01f), BeamSeconds);
        tween.TweenCallback(Callable.From(beam.QueueFree));
    }

    private void AddAt(Node3D node, Vector position) => AddAt(node, WorldSpace.ToGodot(position));

    private void AddAt(Node3D node, Vector3 position)
    {
        node.PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        node.Position = position;
        AddChild(node);
    }
}
