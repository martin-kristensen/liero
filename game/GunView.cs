using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>Shows the gun the worm is holding, and kicks it back when it fires.</summary>
public partial class GunView : Node3D
{
    private const float Kick = 0.16f;

    private float _kick;
    private int _previousCooldown;

    public void ShowWorm(Worm worm)
    {
        GetNode<Node3D>("LightMachineGun").Visible = worm.Weapon == Weapon.MachineGun;
        GetNode<Node3D>("Bazooka").Visible = worm.Weapon == Weapon.Bazooka;
        GetNode<Node3D>("HeavyMachineGun").Visible = worm.Weapon == Weapon.HeavyMachineGun;
        GetNode<Node3D>("Shotgun").Visible = worm.Weapon == Weapon.Shotgun;
        GetNode<Node3D>("HeavyShotgun").Visible = worm.Weapon == Weapon.HeavyShotgun;

        // These leave the worm's hands when used, so they are only there when the next one is ready.
        var isReady = worm.HeldWeapon.CooldownLeft == 0;
        GetNode<Node3D>("Grenade").Visible = worm.Weapon == Weapon.Grenade && isReady;
        GetNode<Node3D>("Mine").Visible = worm.Weapon == Weapon.Mine && isReady;

        // The cooldown only goes up when a shot is fired.
        _kick = worm.FireCooldown > _previousCooldown ? Kick : _kick * 0.75f;
        _previousCooldown = worm.FireCooldown;
        Position = new Vector3(-_kick, 0, 0);

        // Aiming left turns the gun around, so roll it to keep the right side up.
        Rotation = new Vector3(worm.FacesRight ? 0 : Mathf.Pi, 0, 0);
    }
}
