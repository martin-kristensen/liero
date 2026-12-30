using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>The part of the menu where one player picks a name, a character, a color, a voice and how to play.</summary>
public partial class PlayerSetup : PanelContainer
{
    private const int LongestName = 12;

    private readonly Button[] _colorButtons = new Button[PlayerSettings.Colors.Length];

    private readonly Texture2D _takenCross = GD.Load<Texture2D>("res://taken.svg");

    private readonly List<CharacterPicture> _characterPictures = [];

    private Label _heading = null!;
    private LineEdit _name = null!;
    private PlayerSettings _settings = null!;

    public event Action? ColorChanged;

    /// <summary>Also raised for the voice that is already chosen, so it can be heard again.</summary>
    public event Action<Voice>? VoiceTried;

    public void Open(PlayerSettings settings, int playerNumber)
    {
        _settings = settings;
        _heading = GetNode<Label>("%Heading");
        _heading.Text = $"Player {playerNumber}";
        _heading.Modulate = settings.Color.Lightened(0.4f);

        _name = GetNode<LineEdit>("%NameEdit");
        _name.MaxLength = LongestName;
        _name.Text = settings.Name;
        _name.PlaceholderText = _heading.Text;
        _name.TextChanged += _ => SaveName();

        AddPlayedByButtons();
        AddCharacterButtons();
        AddColorButtons();
        AddVoiceButtons();

        var autoWeaponSwap = GetNode<CheckBox>("%AutoWeaponSwap");
        autoWeaponSwap.ButtonPressed = settings.AutoWeaponSwap;
        autoWeaponSwap.Toggled += isOn => settings.AutoWeaponSwap = isOn;

        SettingRows.AddSlider(
            GetNode("%Handicap"),
            "Damage taken",
            (PlayerSettings.LeastDamageTaken, PlayerSettings.MostDamageTaken, Step: 10),
            settings.DamageTaken,
            percent => $"{percent} %",
            percent => settings.DamageTaken = percent);
    }

    /// <summary>
    /// Crosses out the color of the other player. Two worms with the same color would be impossible to tell apart.
    /// </summary>
    public void BlockColor(int colorIndex)
    {
        for (var i = 0; i < _colorButtons.Length; i++)
        {
            var isTaken = i == colorIndex;
            _colorButtons[i].Disabled = isTaken;
            _colorButtons[i].Icon = isTaken ? _takenCross : null;
        }
    }

    private void SaveName()
    {
        var name = _name.Text.Trim();
        _settings.Name = name.Length > 0 ? name : _name.PlaceholderText;
    }

    private void AddPlayedByButtons()
    {
        var onlyOne = new ButtonGroup();
        string[] choices = ["Person", .. BotLevel.All.Select(level => $"{level.Name} bot")];
        for (var i = 0; i < choices.Length; i++)
        {
            var index = i;
            var button = new Button
            {
                Name = choices[i].Replace(" ", ""),
                Text = choices[i],
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                ToggleMode = true,
                ButtonGroup = onlyOne,
                ButtonPressed = i == _settings.PlayedByIndex,
            };
            button.Pressed += () => _settings.PlayedByIndex = index;
            GetNode("%PlayedBy").AddChild(button);
        }
    }

    private void AddCharacterButtons()
    {
        var onlyOne = new ButtonGroup();
        for (var i = 0; i < Character.All.Length; i++)
        {
            var index = i;
            var character = Character.All[i];
            var picture = new CharacterPicture(character);
            AddChild(picture);
            picture.SetColor(_settings.Color);
            _characterPictures.Add(picture);

            var button = new Button
            {
                Name = character.Name,
                Text = character.Name,
                Icon = picture.GetTexture(),
                IconAlignment = HorizontalAlignment.Center,
                VerticalIconAlignment = VerticalAlignment.Top,
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                ToggleMode = true,
                ButtonGroup = onlyOne,
                ButtonPressed = i == _settings.CharacterIndex,
            };
            button.AddThemeConstantOverride("icon_max_width", CharacterPicture.Width);
            button.AddThemeFontSizeOverride("font_size", 14);
            button.Pressed += () => _settings.CharacterIndex = index;
            GetNode("%Characters").AddChild(button);
        }
    }

    private void AddColorButtons()
    {
        var onlyOne = new ButtonGroup();
        for (var i = 0; i < _colorButtons.Length; i++)
        {
            var index = i;
            var color = PlayerSettings.Colors[i];
            var button = new Button
            {
                Name = $"Color{i + 1}",
                CustomMinimumSize = new Vector2(42, 42),
                IconAlignment = HorizontalAlignment.Center,
                ToggleMode = true,
                ButtonGroup = onlyOne,
                ButtonPressed = i == _settings.ColorIndex,
            };
            button.AddThemeStyleboxOverride("normal", ColorBox(color, Colors.Transparent));
            button.AddThemeStyleboxOverride("hover", ColorBox(color.Lightened(0.2f), Colors.Transparent));
            button.AddThemeStyleboxOverride("pressed", ColorBox(color, Colors.White));
            button.AddThemeStyleboxOverride("hover_pressed", ColorBox(color, Colors.White));
            button.AddThemeStyleboxOverride("disabled", ColorBox(color.Darkened(0.5f), Colors.Transparent));
            button.AddThemeColorOverride("icon_disabled_color", Colors.White);
            button.Pressed += () =>
            {
                _settings.ColorIndex = index;
                _heading.Modulate = color.Lightened(0.4f);
                _characterPictures.ForEach(picture => picture.SetColor(color));
                ColorChanged?.Invoke();
            };

            _colorButtons[i] = button;
            GetNode("%Colors").AddChild(button);
        }
    }

    private void AddVoiceButtons()
    {
        var onlyOne = new ButtonGroup();
        for (var i = 0; i < Voice.All.Length; i++)
        {
            var index = i;
            var button = new Button
            {
                Name = Voice.All[i].Name,
                Text = Voice.All[i].Name,
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                ToggleMode = true,
                ButtonGroup = onlyOne,
                ButtonPressed = i == _settings.VoiceIndex,
            };
            button.Pressed += () => _settings.VoiceIndex = index;
            button.ButtonDown += () => VoiceTried?.Invoke(Voice.All[index]);
            GetNode("%Voices").AddChild(button);
        }
    }

    private static StyleBoxFlat ColorBox(Color color, Color border)
    {
        var box = new StyleBoxFlat { BgColor = color, BorderColor = border };
        box.SetBorderWidthAll(4);
        box.SetCornerRadiusAll(8);
        return box;
    }
}
