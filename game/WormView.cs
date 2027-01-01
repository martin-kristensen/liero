using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>Draws one worm. It only looks at the worm, it never changes it.</summary>
public partial class WormView : Node3D
{
    /// <summary>The ammo bar turns grey while the weapon cools down.</summary>
    private static readonly StandardMaterial3D CooldownMaterial = new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        AlbedoColor = new Color(0.65f, 0.65f, 0.7f),
    };

    /// <summary>Behind the gun.</summary>
    public static readonly Vector3 ModelPlace = new(0, 0, -0.3f);

    private const float TextShownSeconds = 1f;
    private const float TextFadeSeconds = 0.5f;

    private WormModel _model = null!;
    private readonly GunView _guns = CubeModels.CreateGuns();
    private Node3D _aimPivot = null!;
    private AimMarker _aimMarker = null!;
    private Node3D _healthBar = null!;
    private MeshInstance3D _ammoBar = null!;
    private Label3D _text = null!;
    private Tween? _textFade;
    private Weapon? _broughtBack;
    private CarriedWeapon? _shownWeapon;
    private Node3D _rope = null!;
    private Node3D _hook = null!;
    private CpuParticles3D _fire = null!;
    private CpuParticles3D _bubbles = null!;
    private ShieldView _shield = null!;
    private Rope? _shownRope;
    private bool _facesRight = true;
    private bool _hasBeenShown;

    public override void _Ready()
    {
        _aimPivot = GetNode<Node3D>("AimPivot");
        _aimPivot.AddChild(_guns);
        _aimMarker = GetNode<AimMarker>("AimPivot/AimMarker");
        _healthBar = GetNode<Node3D>("HealthBar");
        _ammoBar = GetNode<MeshInstance3D>("AmmoBar");
        _text = GetNode<Label3D>("Text");
        _rope = GetNode<Node3D>("Rope");
        _hook = GetNode<Node3D>("Hook");
        _fire = GetNode<CpuParticles3D>("Fire");
        _bubbles = GetNode<CpuParticles3D>("Bubbles");
        _shield = GetNode<ShieldView>("Shield");
    }

    /// <summary>Must be called before the worm is shown.</summary>
    public void SetLooks(PlayerSettings player)
    {
        _model = player.Character.CreateModel();
        _model.Position = ModelPlace;
        AddChild(_model);
        _model.SetColor(player.Color);
        _aimMarker.SetColor(player.Color);
    }

    public void ShowWorm(Worm worm)
    {
        var cameBack = worm.IsAlive && !Visible;
        Visible = worm.IsAlive;
        _fire.Emitting = worm.IsBurning;
        _bubbles.Emitting = worm.IsPoisoned;
        if (!worm.IsAlive)
        {
            return;
        }

        if (cameBack)
        {
            _model.Reset();

            // It may be finished again already, when the shot killed the other worm a moment later.
            if (_broughtBack is { } weapon && worm.Carries(weapon))
            {
                ShowText($"{weapon.Name} is back!");
            }

            _broughtBack = null;
        }

        Position = WorldSpace.ToGodot(worm.Position);
        _model.ShowWorm(worm);
        _guns.ShowWorm(worm);
        _shield.ShowShield(worm);

        var degrees = worm.Aim / 10f;
        _aimPivot.RotationDegrees = new Vector3(0, 0, worm.FacesRight ? degrees : 180 - degrees);

        _aimMarker.ShowFor(worm.Weapon);

        if (worm.FacesRight != _facesRight)
        {
            // Flip the gun at once instead of letting Godot smoothly swing it around.
            _facesRight = worm.FacesRight;
            _aimPivot.ResetPhysicsInterpolation();
        }

        // The bar gets longer than usual when a power-up gives more than the normal health.
        _healthBar.Scale = new Vector3((float)worm.Health / Worm.StartHealth, 1, 1);
        ShowAmmo(worm.HeldWeapon);

        // Not when a worm first appears or comes back, only when it switches or picks something up.
        if (worm.HeldWeapon is { } held && held != _shownWeapon && _hasBeenShown && !cameBack)
        {
            ShowText(held.Weapon.Name);
        }

        _shownWeapon = worm.HeldWeapon;
        _hasBeenShown = true;
        ShowRope(worm);

        if (cameBack)
        {
            // Appear at the new place, instead of sliding over from where it died.
            ResetPhysicsInterpolation();
        }
    }

    public void ShowPowerUp(PowerUp powerUp, int level) => ShowText($"{powerUp.Name}, level {level}");

    public void ShowPickup(Weapon weapon) => ShowText($"+ {weapon.Name}");

    /// <summary>In a gun game, when it got a kill with this weapon.</summary>
    public void ShowFinished(Weapon weapon) => ShowText($"{weapon.Name} done!");

    /// <summary>Does nothing for events that are not about flags.</summary>
    public void ShowFlagEvent(GameEventKind kind)
    {
        var text = kind switch
        {
            GameEventKind.FlagTaken => "Got the flag!",
            GameEventKind.FlagReturned => "Flag is safe!",
            GameEventKind.FlagCaptured => "Score!",
            _ => null,
        };
        if (text != null)
        {
            ShowText(text);
        }
    }

    /// <summary>In a gun game, when it killed itself. The worm is gone, so the text waits until it comes back.</summary>
    public void ShowBroughtBack(Weapon weapon) => _broughtBack = weapon;

    /// <summary>For a new round or a replay.</summary>
    public void Reset()
    {
        _broughtBack = null;
        _hasBeenShown = false;
        _textFade?.Kill();
        SetTextOpacity(0);
    }

    /// <summary>When it came back without a weapon it had found.</summary>
    public void ShowLost(Weapon weapon) => ShowText($"Lost the {weapon.Name}");

    /// <summary>A poisoned worm can take a health crate just to get cured.</summary>
    public void ShowHealing(int amount) => ShowText(amount > 0 ? $"+{amount} health" : "Cured!");

    /// <summary>Shows a text above the worm for a moment, then fades it away.</summary>
    private void ShowText(string text)
    {
        _textFade?.Kill();
        _text.Text = text;
        SetTextOpacity(1);

        _textFade = CreateTween();
        _textFade.TweenInterval(TextShownSeconds);
        _textFade.TweenMethod(Callable.From<float>(SetTextOpacity), 1f, 0f, TextFadeSeconds);
    }

    private void SetTextOpacity(float opacity)
    {
        _text.Modulate = _text.Modulate with { A = opacity };
        _text.OutlineModulate = _text.OutlineModulate with { A = opacity };
    }

    /// <summary>The bar shrinks as the shots are used, then grows back while the weapon cools down.</summary>
    private void ShowAmmo(CarriedWeapon? held)
    {
        _ammoBar.Visible = held?.Weapon.MagazineSize > 0;
        if (held == null || !_ammoBar.Visible)
        {
            return;
        }

        var isCoolingDown = held.CooldownLeft > 0;
        var filled = isCoolingDown
            ? 1 - (float)held.CooldownLeft / held.CooldownLength
            : (float)held.Ammo / held.Weapon.MagazineSize;

        // Never exactly zero, because Godot cannot draw something without a size.
        _ammoBar.Scale = new Vector3(Mathf.Max(filled, 0.01f), 1, 1);
        _ammoBar.MaterialOverride = isCoolingDown ? CooldownMaterial : null;
    }

    /// <summary>Stretches a one unit long box from the worm to the hook.</summary>
    private void ShowRope(Worm worm)
    {
        _rope.Visible = _hook.Visible = worm.Rope != null;
        if (worm.Rope != null)
        {
            // Relative to the worm, and slightly in front of the terrain so the rope is never hidden.
            var inFront = new Vector3(0, 0, 0.1f);
            var start = WorldSpace.ToGodot(worm.Center) - Position + inFront;
            var end = WorldSpace.ToGodot(worm.Rope.Position) - Position + inFront;
            var line = end - start;

            _hook.Position = end;
            _rope.Position = (start + end) / 2;
            _rope.Rotation = new Vector3(0, 0, Mathf.Atan2(line.Y, line.X));
            _rope.Scale = new Vector3(Mathf.Max(line.Length(), 0.01f), 1, 1);

            if (worm.Rope != _shownRope)
            {
                // A new throw starts at the worm, not where the last rope was.
                _rope.ResetPhysicsInterpolation();
                _hook.ResetPhysicsInterpolation();
            }
        }

        _shownRope = worm.Rope;
    }
}
