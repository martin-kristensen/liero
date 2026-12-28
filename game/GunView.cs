using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>Shows the gun or shovel the worm is holding, and moves it when it fires or digs.</summary>
public partial class GunView : Node3D
{
    private const float Kick = 0.16f;
    private const float Thrust = 0.35f;

    private float _kick;
    private int _previousCooldown;
    private int _previousDigCooldown;

    public void ShowWorm(Worm worm)
    {
        // The shovel comes out while digging, and when there is nothing else to hold.
        var digs = worm.DigCooldown > 0 || worm.Weapon == null;
        GetNode<Node3D>("Shovel").Visible = digs;
        ShowIf("LightMachineGun", Weapon.MachineGun);
        ShowIf("Bazooka", Weapon.Bazooka);
        ShowIf("HeavyMachineGun", Weapon.HeavyMachineGun);
        ShowIf("Shotgun", Weapon.Shotgun);
        ShowIf("HeavyShotgun", Weapon.HeavyShotgun);

        // These leave the worm's hands when used, so they are only there when the next one is ready.
        var isReady = worm.HeldWeapon?.CooldownLeft == 0;
        ShowIf("Grenade", Weapon.Grenade, isReady);
        ShowIf("Mine", Weapon.Mine, isReady);

        void ShowIf(string model, Weapon weapon, bool isThere = true) =>
            GetNode<Node3D>(model).Visible = !digs && worm.Weapon == weapon && isThere;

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
