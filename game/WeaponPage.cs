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

    private Button _chooseAll = null!;

    public override void _Ready()
    {
        _chooseAll = GetNode<Button>("%ChooseAll");
        _chooseAll.Pressed += ChooseAll;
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

    /// <summary>Turns all of them on, or off when they are on already. The first one always stays.</summary>
    private void ChooseAll()
    {
        var isOn = !HasAll;
        foreach (var checkBox in _weapons)
        {
            checkBox.ButtonPressed = isOn || checkBox == _weapons[0];
        }
    }

    private bool HasAll => _weapons.All(checkBox => checkBox.ButtonPressed);

    /// <summary>The last weapon cannot be turned off, since nobody could win without any.</summary>
    private void KeepOneWeapon()
    {
        var chosen = _weapons.Where(checkBox => checkBox.ButtonPressed).ToList();
        foreach (var checkBox in _weapons)
        {
            checkBox.Disabled = chosen.Count == 1 && checkBox == chosen[0];
        }

        _chooseAll.Text = HasAll ? "Deselect all" : "Select all";
    }
}
