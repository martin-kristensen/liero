using System.Collections.Generic;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>Shows the gun or shovel the worm is holding, and moves it when it fires or digs.</summary>
public partial class GunView : Node3D
{
    private const float Kick = 0.16f;
    private const float Thrust = 0.35f;

    private static readonly Dictionary<Weapon, string> Models = new()
    {
        [Weapon.MachineGun] = "LightMachineGun",
        [Weapon.Bazooka] = "Bazooka",
        [Weapon.HeavyMachineGun] = "HeavyMachineGun",
        [Weapon.Shotgun] = "Shotgun",
        [Weapon.HeavyShotgun] = "HeavyShotgun",
        [Weapon.Grenade] = "Grenade",
        [Weapon.Explosives] = "Explosives",
        [Weapon.Napalm] = "Napalm",
        [Weapon.Grasshopper] = "Grasshopper",
        [Weapon.GaussGun] = "GaussGun",
        [Weapon.Mine] = "Mine",
        [Weapon.ClusterLauncher] = "ClusterLauncher",
        [Weapon.RailGun] = "RailGun",
        [Weapon.Uzi] = "Uzi",
        [Weapon.SniperRifle] = "SniperRifle",
        [Weapon.Magnum] = "Magnum",
        [Weapon.DirtGun] = "DirtGun",
        [Weapon.RicochetRifle] = "RicochetRifle",
        [Weapon.Zapper] = "Zapper",
        [Weapon.SpikeBalls] = "SpikeBalls",
        [Weapon.Flamethrower] = "Flamethrower",
        [Weapon.HomingRocket] = "HomingRocket",
        [Weapon.Ak47] = "Ak47",
        [Weapon.FloatingMine] = "FloatingMine",
        [Weapon.DesertEagle] = "DesertEagle",
        [Weapon.Winchester] = "Winchester",
        [Weapon.MiniRockets] = "MiniRockets",
        [Weapon.PoisonDarts] = "PoisonDarts",
        [Weapon.PoisonGrenade] = "PoisonGrenade",
    };

    /// <summary>These leave the worm's hands, so they are only there when the next one is ready.</summary>
    private static readonly HashSet<Weapon> Thrown =
        [
            Weapon.Grenade, Weapon.PoisonGrenade, Weapon.Napalm, Weapon.Grasshopper, Weapon.Explosives,
            Weapon.Mine, Weapon.FloatingMine, Weapon.SpikeBalls,
        ];

    private float _kick;
    private int _previousCooldown;
    private int _previousDigCooldown;

    public Node3D ModelOf(Weapon weapon) => GetNode<Node3D>(Models[weapon]);

    /// <summary>Hides all guns but this one, or all of them.</summary>
    public void ShowOnly(Weapon? weapon)
    {
        foreach (var other in Models.Keys)
        {
            ModelOf(other).Visible = other == weapon;
        }
    }

    public void ShowWorm(Worm worm)
    {
        // The shovel comes out while digging, and when there is nothing else to hold.
        var digs = worm.DigCooldown > 0 || worm.Weapon == null;
        GetNode<Node3D>("Shovel").Visible = digs;

        var isGone = worm.Weapon is { } weapon && Thrown.Contains(weapon) && worm.HeldWeapon?.CooldownLeft > 0;
        ShowOnly(digs || isGone ? null : worm.Weapon);

        // The cooldowns only go up when a shot is fired or the worm digs. The shovel is thrust forwards.
        _kick = worm.FireCooldown > _previousCooldown ? Kick
            : worm.DigCooldown > _previousDigCooldown ? -Thrust
            : _kick * 0.75f;
        _previousCooldown = worm.FireCooldown;
        _previousDigCooldown = worm.DigCooldown;
        Position = new Vector3(-_kick, 0, 0);

        // Aiming left turns the gun around, so roll it to keep the right side up.
        Rotation = new Vector3(worm.FacesRight ? 0 : Mathf.Pi, 0, 0);
    }
}
