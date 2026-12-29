using System.Collections.Generic;
using System.Linq;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>Shows how one player is doing, in a corner of the screen.</summary>
public partial class PlayerPanel : PanelContainer
{
    private const float FadedOpacity = 0.3f;
    private const float FadeSeconds = 0.2f;

    private static readonly Color AmmoColor = new(1f, 0.8f, 0.2f);

    /// <summary>Grey while the weapon cools down, like the bar above the worm.</summary>
    private static readonly Color CooldownColor = new(0.65f, 0.65f, 0.7f);

    private readonly Dictionary<PowerUp, PowerUpBadge> _badges = PowerUp.All.ToDictionary(
        powerUp => powerUp,
        powerUp => new PowerUpBadge(powerUp));

    private Label _kills = null!;
    private ProgressBar _healthBar = null!;
    private Label _health = null!;
    private TextureRect _weaponPicture = null!;
    private Label _weapon = null!;
    private ProgressBar _ammoBar = null!;
    private Label _ammo = null!;
    private bool _isInTheWay;

    public override void _Ready()
    {
        _kills = GetNode<Label>("%Kills");
        _healthBar = GetNode<ProgressBar>("%HealthBar");
        _health = GetNode<Label>("%Health");
        _weaponPicture = GetNode<TextureRect>("%WeaponPicture");
        _weapon = GetNode<Label>("%Weapon");
        _ammoBar = GetNode<ProgressBar>("%AmmoBar");
        _ammo = GetNode<Label>("%Ammo");

        foreach (var badge in _badges.Values)
        {
            GetNode("%PowerUps").AddChild(badge);
        }
    }

    public override void _Process(double delta)
    {
        var opacity = _isInTheWay ? FadedOpacity : 1;
        Modulate = Modulate with { A = Mathf.MoveToward(Modulate.A, opacity, (float)delta / FadeSeconds) };
    }

    public void SetPlayer(PlayerSettings player)
    {
        var name = GetNode<Label>("%PlayerName");
        name.Text = player.Name;
        name.Modulate = player.Color.Lightened(0.4f);
    }

    public void Reset()
    {
        foreach (var badge in _badges.Values)
        {
            badge.Reset();
        }
    }

    public void ShowWorm(Worm worm, int killsToWin, IReadOnlyDictionary<Weapon, Texture2D> weaponPictures)
    {
        _kills.Text = $"{worm.Kills} / {killsToWin}";
        _healthBar.Value = (double)worm.Health / worm.MaxHealth;
        _health.Text = $"{worm.Health} / {worm.MaxHealth}";
        ShowWeapon(worm.HeldWeapon, weaponPictures);

        foreach (var (powerUp, badge) in _badges)
        {
            badge.ShowLevel(worm.LevelOf(powerUp));
        }
    }

    /// <summary>The panel becomes see-through when a worm is behind it.</summary>
    /// <param name="worms">Where the worms are on the screen.</param>
    public void MakeWayFor(IEnumerable<Vector2> worms)
    {
        var area = GetRect().Grow(20);
        _isInTheWay = worms.Any(area.HasPoint);
    }

    private void ShowWeapon(CarriedWeapon? held, IReadOnlyDictionary<Weapon, Texture2D> pictures)
    {
        _weapon.Text = held?.Weapon.Name ?? "No weapon";
        _weaponPicture.Texture = held == null ? null : pictures[held.Weapon];

        _ammoBar.Visible = held?.Weapon.MagazineSize > 0;
        if (held == null || !_ammoBar.Visible)
        {
            return;
        }

        var isCoolingDown = held.CooldownLeft > 0;
        _ammo.Text = isCoolingDown ? "Reloading" : $"{held.Ammo} / {held.Weapon.MagazineSize}";
        _ammoBar.SelfModulate = isCoolingDown ? CooldownColor : AmmoColor;
        _ammoBar.Value = isCoolingDown
            ? 1 - (double)held.CooldownLeft / held.CooldownLength
            : (double)held.Ammo / held.Weapon.MagazineSize;
    }
}
