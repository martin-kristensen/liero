using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>The part of the menu where one player picks a name, a character, a color and a voice.</summary>
public partial class PlayerSetup : PanelContainer
{
    private const int PictureWidth = 48;

    /// <summary>The same as around the textured buttons.</summary>
    private static readonly Color Outline = new("1b110d");

    private readonly Button[] _colorButtons = new Button[PlayerSettings.Colors.Length];

    private readonly List<Button> _characterButtons = [];
    private readonly List<Button> _teamButtons = [];

    private readonly Texture2D _takenCross = GD.Load<Texture2D>("res://taken.svg");
    private readonly Texture2D _chosenCheck = GD.Load<Texture2D>("res://chosen.svg");

    private Label _heading = null!;
    private LineEdit _name = null!;
    private PlayerSettings _settings = null!;

    /// <summary>Raised for a new color, character or team, since all of them decide what the others can pick.</summary>
    public event Action? LooksChanged;

    /// <summary>Also raised for the voice that is already chosen, so it can be heard again.</summary>
    public event Action<Voice>? VoiceTried;

    public void Open(int player)
    {
        var settings = GameSettings.AllPlayers[player];
        _settings = settings;
        _heading = GetNode<Label>("%Heading");
        _heading.Text = $"Player {player + 1}";

        _name = GetNode<LineEdit>("%NameEdit");
        _name.MaxLength = Person.LongestName;
        _name.Text = settings.Name;
        _name.TextChanged += _ => SaveName();

        AddCharacterButtons();
        AddTeamButtons();
        AddColorButtons();
        AddVoiceButtons();
        AddAimSpeedButtons();
        ShowLooks();
        VisibilityChanged += ShowPictures;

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
    /// Shows what this player looks like now, and crosses out what the others have. Two worms that look the same would
    /// be impossible to tell apart: without teams they need their own color, and in a team their own character.
    /// </summary>
    public void ShowLooks()
    {
        var others = GameSettings.AllPlayers.Take(GameSettings.PlayerCount).Where(other => other != _settings).ToList();
        var hasTeams = GameSettings.HasTeams;
        var teammates = others.Where(other => hasTeams && other.TeamIndex == _settings.TeamIndex).ToList();
        _heading.Modulate = _settings.Color.Lightened(0.4f);
        ShowName();
        ShowPictures();

        Block(_characterButtons, [.. teammates.Select(other => other.CharacterIndex)]);
        _characterButtons[_settings.CharacterIndex].ButtonPressed = true;

        GetNode<Label>("%ColorLabel").Text = hasTeams ? "Team color" : "Color";
        Block(
            _colorButtons,
            hasTeams ? [GameSettings.TeamColors[1 - _settings.TeamIndex]] : [.. others.Select(other => other.ColorIndex)]);
        _colorButtons[hasTeams ? GameSettings.TeamColors[_settings.TeamIndex] : _settings.ColorIndex].ButtonPressed = true;
        foreach (var button in _colorButtons)
        {
            button.GetNode<Control>("Check").Visible = button.ButtonPressed;
        }

        GetNode<Control>("%TeamRow").Visible = hasTeams;
        for (var team = 0; team < _teamButtons.Count; team++)
        {
            _teamButtons[team].Text = GameSettings.TeamName(team);

            // Someone has to stay in each team.
            _teamButtons[team].Disabled = team != _settings.TeamIndex && teammates.Count == 0;
        }

        _teamButtons[_settings.TeamIndex].ButtonPressed = true;
    }

    private void Block(IReadOnlyList<Button> buttons, IReadOnlyCollection<int> taken)
    {
        for (var i = 0; i < buttons.Count; i++)
        {
            buttons[i].Disabled = taken.Contains(i);
            buttons[i].GetNode<Control>("Cross").Visible = taken.Contains(i);
        }
    }

    /// <summary>It lies on top of the button, so there can be a picture under it.</summary>
    private static void AddMark(Button button, string name, Texture2D picture)
    {
        var mark = new TextureRect
        {
            Name = name,
            Texture = picture,
            StretchMode = TextureRect.StretchModeEnum.KeepCentered,
            MouseFilter = MouseFilterEnum.Ignore,
            Visible = false,
        };
        button.AddChild(mark);
        mark.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    /// <summary>Only for a player who is shown, since each color needs its own pictures.</summary>
    private void ShowPictures()
    {
        if (!IsVisibleInTree())
        {
            return;
        }

        for (var i = 0; i < _characterButtons.Count; i++)
        {
            _characterButtons[i].Icon = Pictures.Of(Character.All[i], _settings.Color);
        }
    }

    private void ShowName()
    {
        _name.PlaceholderText = _settings.ColorName;
        if (!_settings.HasOwnName && _name.Text.Length > 0)
        {
            _name.Text = _settings.Name;
        }
    }

    private void SaveName()
    {
        var name = _name.Text.Trim();
        _settings.Name = name.Length > 0 ? name : _settings.ColorName;
    }

    private void AddCharacterButtons()
    {
        var onlyOne = new ButtonGroup();
        for (var i = 0; i < Character.All.Length; i++)
        {
            var index = i;
            var character = Character.All[i];
            var button = new Button
            {
                Name = character.Name,
                Text = character.Name,
                IconAlignment = HorizontalAlignment.Center,
                VerticalIconAlignment = VerticalAlignment.Top,
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                ToggleMode = true,
                ButtonGroup = onlyOne,
            };
            button.AddThemeConstantOverride("icon_max_width", PictureWidth);
            button.AddThemeFontSizeOverride("font_size", 14);
            button.AddThemeColorOverride("icon_disabled_color", new Color(1, 1, 1, 0.25f));
            button.Pressed += () =>
            {
                _settings.CharacterIndex = index;
                LooksChanged?.Invoke();
            };
            AddMark(button, "Cross", _takenCross);
            _characterButtons.Add(button);
            GetNode("%Characters").AddChild(button);
        }
    }

    private void AddTeamButtons()
    {
        var onlyOne = new ButtonGroup();
        for (var i = 0; i < GameSettings.TeamColors.Length; i++)
        {
            var team = i;
            var button = new Button
            {
                Name = $"Team{i + 1}",
                CustomMinimumSize = new Vector2(0, 40),
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                ToggleMode = true,
                ButtonGroup = onlyOne,
            };
            button.Pressed += () =>
            {
                _settings.TeamIndex = team;
                GameSettings.MakeTeamsWork(newest: _settings);
                LooksChanged?.Invoke();
            };
            _teamButtons.Add(button);
            GetNode("%Teams").AddChild(button);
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
                CustomMinimumSize = new Vector2(42, 29),
                ToggleMode = true,
                ButtonGroup = onlyOne,
            };
            button.AddThemeStyleboxOverride("normal", ColorBox(color));
            button.AddThemeStyleboxOverride("hover", ColorBox(color.Lightened(0.2f)));
            button.AddThemeStyleboxOverride("pressed", ColorBox(color));
            button.AddThemeStyleboxOverride("hover_pressed", ColorBox(color));
            button.AddThemeStyleboxOverride("disabled", ColorBox(color.Darkened(0.5f)));
            button.Pressed += () =>
            {
                if (GameSettings.HasTeams)
                {
                    GameSettings.TeamColors[_settings.TeamIndex] = index;
                }
                else
                {
                    _settings.ChangeColor(index);
                }

                LooksChanged?.Invoke();
            };
            AddMark(button, "Cross", _takenCross);
            AddMark(button, "Check", _chosenCheck);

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

    private void AddAimSpeedButtons()
    {
        var row = GetNode("%AimSpeeds");
        SettingRows.AddChoices(
            row, AimSpeed.All, speed => speed.Name, speed => _settings.AimSpeedIndex = AimSpeed.All.IndexOf(speed));
        row.GetChild<Button>(_settings.AimSpeedIndex).ButtonPressed = true;
        foreach (var button in row.GetChildren().Cast<Button>())
        {
            button.CustomMinimumSize = default;
        }
    }

    private static StyleBoxFlat ColorBox(Color color)
    {
        var box = new StyleBoxFlat { BgColor = color, BorderColor = Outline };
        box.SetBorderWidthAll(3);
        return box;
    }
}
