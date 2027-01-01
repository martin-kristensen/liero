using System.Linq;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>
/// The body of a worm, or of another character. Its parts wiggle when it runs, stretch when it jumps and squash when
/// it lands. This is only for show: the rules always see the worm as the same box.
/// A scene for it needs a Head with Eyes in it. Parts without a material get the player's color, and a darker one if
/// they are in the group "dark".
/// </summary>
public partial class WormModel : Node3D
{
    // Turned a little towards the camera, so both eyes can be seen.
    private const float RightAngle = -0.6f;
    private const float LeftAngle = -Mathf.Pi - RightAngle;
    private const float TurnSpeed = 0.25f;

    private const float RunSpeed = 1000f;
    private const float FallSpeed = 3000f;
    private const float WiggleHeight = 0.05f;
    private const float RunLean = 0.2f;
    private const int BlinkTicks = 8;
    private const int ShortestStare = 90;
    private const int LongestStare = 360;

    // The green glow of poison slowly comes and goes.
    private const float PoisonPulse = 0.12f;
    private static readonly Color PoisonColor = new(0.1f, 0.75f, 0f);

    public const string DarkGroup = "dark";
    private const float Darkness = 0.45f;

    private readonly StandardMaterial3D _skin = CreateSkin();
    private readonly StandardMaterial3D _darkSkin = CreateSkin();

    private Node3D[] _segments = null!;
    private Vector3[] _restingPlaces = null!;
    private Node3D _head = null!;
    private Vector3 _headRestingPlace;
    private Node3D _eyes = null!;

    private int _ticks;

    // Each starts at its own time, so several next to each other do not blink and breathe together.
    private int _ticksToBlink = GD.RandRange(0, LongestStare);
    private float _wigglePhase = GD.Randf() * Mathf.Tau;
    private float _stretch;
    private float _stretchSpeed;
    private Color _color;
    private float _hurtGlow;
    private float _previousFall;
    private int _previousHealth;

    /// <summary>How far the head has moved up, because the body wiggles and breathes.</summary>
    public float HeadLift => _head.Position.Y - _headRestingPlace.Y;

    public override void _Ready()
    {
        _head = GetNode<Node3D>("Head");
        _headRestingPlace = _head.Position;
        _eyes = GetNode<Node3D>("Head/Eyes");
        _segments = GetChildren().Cast<Node3D>().ToArray();
        _restingPlaces = _segments.Select(segment => segment.Position).ToArray();
        foreach (var part in FindChildren("*", nameof(MeshInstance3D)).Cast<MeshInstance3D>())
        {
            if (part.Mesh != null && part.Mesh.SurfaceGetMaterial(0) == null)
            {
                part.MaterialOverride = part.IsInGroup(DarkGroup) ? _darkSkin : _skin;
            }
        }

        Reset();
    }

    /// <summary>The cubes of the body have slightly different shades.</summary>
    private static StandardMaterial3D CreateSkin() =>
        new() { Roughness = 0.7f, EmissionEnabled = true, VertexColorUseAsAlbedo = true };

    public void SetColor(Color color)
    {
        _color = color;
        ShowColor(color);
    }

    private void ShowColor(Color color)
    {
        _skin.AlbedoColor = color;
        _darkSkin.AlbedoColor = color.Darkened(Darkness);
    }

    /// <summary>For pictures, where nothing moves.</summary>
    public void FaceRight() => Rotation = new Vector3(0, RightAngle, 0);

    /// <summary>Forgets all movement, for a worm that appears in a new place.</summary>
    public void Reset()
    {
        _stretch = 1;
        _stretchSpeed = 0;
        _hurtGlow = 0;
        _previousFall = 0;
        _previousHealth = Worm.StartHealth;
    }

    public void ShowWorm(Worm worm)
    {
        _ticks++;
        var run = Mathf.Clamp(Mathf.Abs(worm.Velocity.X) / RunSpeed, 0, 1);

        Turn(worm, run);
        Wiggle(run);
        Stretch(worm.Velocity.Y / FallSpeed);
        Glow(worm);

        _head.Rotation = new Vector3(0, 0, Mathf.DegToRad(worm.Aim / 10f) * 0.4f);
        Blink();
    }

    private void Blink()
    {
        _ticksToBlink--;
        _eyes.Scale = new Vector3(1, _ticksToBlink < 0 ? 0.1f : 1, 1);
        if (_ticksToBlink <= -BlinkTicks)
        {
            _ticksToBlink = GD.RandRange(ShortestStare, LongestStare);
        }
    }

    private void Turn(Worm worm, float run)
    {
        var angle = Mathf.Lerp(Rotation.Y, worm.FacesRight ? RightAngle : LeftAngle, TurnSpeed);
        Rotation = new Vector3(0, angle, -RunLean * run);
    }

    /// <summary>A wave that travels through the body from the tail to the head.</summary>
    private void Wiggle(float run)
    {
        _wigglePhase += 0.1f + 0.4f * run;
        for (var i = 0; i < _segments.Length; i++)
        {
            var height = WiggleHeight * (0.15f + 0.85f * run);
            var wave = Mathf.Max(0, Mathf.Sin(_wigglePhase - i));
            _segments[i].Position = _restingPlaces[i] + new Vector3(0, wave * height, 0);
        }
    }

    /// <summary>Behaves like a spring, so the worm bounces a little after a jump or a landing.</summary>
    private void Stretch(float fall)
    {
        var landed = _previousFall > 0.2f && fall <= 0;
        if (landed)
        {
            _stretchSpeed -= 0.25f * _previousFall;
        }

        var wanted = 1 + 0.25f * Mathf.Min(Mathf.Abs(fall), 1);
        _stretchSpeed = (_stretchSpeed + (wanted - _stretch) * 0.2f) * 0.75f;
        _stretch = Mathf.Clamp(_stretch + _stretchSpeed, 0.6f, 1.3f);
        _previousFall = fall;

        // Thinner when longer, so the worm always looks like the same amount of worm.
        var thickness = 1 / Mathf.Sqrt(_stretch);
        Scale = new Vector3(thickness, _stretch, thickness);
    }

    private void Glow(Worm worm)
    {
        // Poison takes one health at a time, and then the green glow is enough.
        var lost = _previousHealth - worm.Health;
        _hurtGlow = lost > (worm.IsPoisoned ? 1 : 0) ? 1 : _hurtGlow * 0.85f;
        _previousHealth = worm.Health;

        var glow = new Color(_hurtGlow, _hurtGlow * 0.6f, _hurtGlow * 0.6f);

        // In between, the worm has its own color, so the players can still tell the worms apart.
        var poison = worm.IsPoisoned ? 0.5f + 0.5f * Mathf.Sin(_ticks * PoisonPulse) : 0;
        glow += PoisonColor * poison;

        // Bright colors would hide the glow, so the worm also gets darker.
        ShowColor(_color.Darkened(0.5f * poison));
        _skin.Emission = _darkSkin.Emission = glow;
    }
}
