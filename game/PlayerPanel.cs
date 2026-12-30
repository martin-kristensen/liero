using System.Collections.Generic;
using System.Linq;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>Shows how one player is doing, in a corner of the screen.</summary>
public partial class PlayerPanel : PanelContainer
{
    private static readonly Color AmmoColor = new(1f, 0.8f, 0.2f);

    /// <summary>Grey while the weapon cools down, like the bar above the worm.</summary>
    private static readonly Color CooldownColor = new(0.65f, 0.65f, 0.7f);

    private readonly Dictionary<PowerUp, PowerUpBadge> _badges = PowerUp.All.ToDictionary(
        powerUp => powerUp,
        powerUp => new PowerUpBadge(powerUp));

    private Label _killsLabel = null!;
    private Label _kills = null!;
    private ProgressBar _healthBar = null!;
    private Label _health = null!;
    private ProgressBar _shieldBar = null!;
    private TextureRect _weaponPicture = null!;
    private Label _weapon = null!;
    private ProgressBar _ammoBar = null!;
    private Label _ammo = null!;

    public override void _Ready()
    {
        _killsLabel = GetNode<Label>("%KillsLabel");
        _kills = GetNode<Label>("%Kills");
        _healthBar = GetNode<ProgressBar>("%HealthBar");
        _health = GetNode<Label>("%Health");
        _shieldBar = GetNode<ProgressBar>("%ShieldBar");
        _weaponPicture = GetNode<TextureRect>("%WeaponPicture");
        _weapon = GetNode<Label>("%Weapon");
        _ammoBar = GetNode<ProgressBar>("%AmmoBar");
        _ammo = GetNode<Label>("%Ammo");

        foreach (var badge in _badges.Values)
        {
            GetNode("%PowerUps").AddChild(badge);
        }
    }

    public void SetPlayer(PlayerSettings player)
    {
        var name = GetNode<Label>("%PlayerName");
        name.Text = player.Name;
        name.Modulate = player.Color.Lightened(0.4f);
        if (player.DamageTaken != 100)
        {
            // Right after the name, instead of over at the kills.
            name.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
            name.TextOverrunBehavior = TextServer.OverrunBehavior.NoTrimming;
            var handicap = GetNode<Label>("%Handicap");
            handicap.Text = $"{player.DamageTaken} %";
            handicap.Show();
        }
    }

    /// <summary>For a new round, so the power-ups do not light up as if they were just gained or lost.</summary>
    public void Reset(Worm worm)
    {
        foreach (var (powerUp, badge) in _badges)
        {
            badge.Reset(worm.LevelOf(powerUp));
        }
    }

    /// <summary>What counts depends on the kind of game, and teammates share it.</summary>
    public void ShowScore(Worm worm, GameMode mode)
    {
        (_killsLabel.Text, _kills.Text) = mode switch
        {
            GameMode.GunGame => ("Weapons", $"{worm.WeaponsFinished} / {worm.WeaponsToFinish}"),
            GameMode.CaptureTheFlag => ("Flags", $"{worm.Team.FlagsCaptured} / {GameSettings.FlagsToWin}"),
            _ => ("Kills", $"{worm.Team.Kills} / {GameSettings.KillsToWin}"),
        };
        if (GameSettings.HasTeams)
        {
            _killsLabel.Text = "Team";
        }
    }

    public void ShowWorm(Worm worm, IReadOnlyDictionary<Weapon, Texture2D> weaponPictures)
    {
        _healthBar.Value = (double)worm.Health / worm.MaxHealth;
        _health.Text = $"{worm.Health} / {worm.MaxHealth}";
        _shieldBar.Visible = worm.MaxShield > 0;
        _shieldBar.Value = worm.MaxShield > 0 ? (double)worm.Shield / worm.MaxShield : 0;
        ShowWeapon(worm.HeldWeapon, weaponPictures);

        foreach (var (powerUp, badge) in _badges)
        {
            badge.ShowLevel(worm.LevelOf(powerUp));
        }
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
