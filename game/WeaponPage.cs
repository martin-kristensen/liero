using System.Collections.Generic;
using System.Linq;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>The menu page with a checklist of the weapons in the game.</summary>
public partial class WeaponPage : Control
{
    /// <summary>A little smaller than elsewhere, so all weapons fit on the page.</summary>
    private const int PictureWidth = WeaponPicture.Width * 2 / 3;

    private readonly List<CheckBox> _weapons = [];

    public override void _Ready()
    {
        foreach (var weapon in Weapon.All)
        {
            AddWeapon(weapon);
        }

        KeepOneWeapon();
    }

    private void AddWeapon(Weapon weapon)
    {
        var picture = new WeaponPicture(weapon);
        AddChild(picture);

        var checkBox = new CheckBox
        {
            Name = weapon.Name.Replace(" ", ""),
            Text = weapon.Name,
            Icon = picture.GetTexture(),
            ButtonPressed = !GameSettings.WeaponsLeftOut.Contains(weapon),
        };
        checkBox.AddThemeConstantOverride("icon_max_width", PictureWidth);
        checkBox.Toggled += isOn => ChooseWeapon(weapon, isOn);
        _weapons.Add(checkBox);
        GetNode("%Weapons").AddChild(checkBox);
    }

    private void ChooseWeapon(Weapon weapon, bool isOn)
    {
        if (isOn)
        {
            GameSettings.WeaponsLeftOut.Remove(weapon);
        }
        else
        {
            GameSettings.WeaponsLeftOut.Add(weapon);
        }

        KeepOneWeapon();
    }

    /// <summary>The last weapon cannot be turned off, since nobody could win without any.</summary>
    private void KeepOneWeapon()
    {
        var chosen = _weapons.Where(checkBox => checkBox.ButtonPressed).ToList();
        foreach (var checkBox in _weapons)
        {
            checkBox.Disabled = chosen.Count == 1 && checkBox == chosen[0];
        }
    }
}
