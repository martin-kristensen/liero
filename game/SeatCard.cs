using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Liero.Core;
using Liero.Core.Network;

namespace Liero.Game;

/// <summary>
/// One worm in the lobby of a network game. People can change their own, and see the others. The card stays the same
/// when something changes, so nobody loses the button or the text they are at.
/// </summary>
public partial class SeatCard : PanelContainer
{
    private readonly Dictionary<Character, CharacterPicture> _pictures = [];

    private Label _name = null!;
    private LineEdit _nameEdit = null!;
    private Label _where = null!;
    private Button _controller = null!;
    private Button _character = null!;
    private Button _color = null!;
    private Button _team = null!;
    private Lobby _lobby = null!;
    private int _index;

    /// <summary>The player in this computer's settings, or null if it is someone else's worm.</summary>
    private PlayerSettings? _own;

    public override void _Ready()
    {
        _name = GetNode<Label>("%Name");
        _nameEdit = GetNode<LineEdit>("%NameEdit");
        _nameEdit.MaxLength = Person.LongestName;
        _nameEdit.TextChanged += SaveName;
        _where = GetNode<Label>("%Where");
        _controller = GetNode<Button>("%Controller");
        _controller.Pressed += ChangeController;
        _character = GetNode<Button>("%Character");
        _character.Pressed += ChangeCharacter;
        _color = GetNode<Button>("%Color");
        _color.Pressed += ChangeColor;
        _team = GetNode<Button>("%Team");
        _team.Pressed += () => Network.Instance.Side?.SwitchTeam(_index);
    }

    /// <summary>Only on the screen when it is a worm of this computer.</summary>
    public Button FirstButton => _controller;

    public void ShowSeat(Lobby lobby, int index)
    {
        _lobby = lobby;
        _index = index;
        var seat = lobby.Seats[index];
        var player = seat.ToPlayer();
        _own = seat.Owner == lobby.You ? LocalPeople.Players.ElementAtOrDefault(seat.Slot) : null;

        _name.Visible = _own == null;
        _name.Text = player.Name;
        _name.Modulate = player.Color.Lightened(0.4f);
        _nameEdit.Visible = _own != null;
        if (_own != null && !_nameEdit.HasFocus())
        {
            _nameEdit.Text = _own.Name;
        }

        TakePicture(player);
        var where = seat.Owner == HostTurns.Bot
            ? $"{BotLevel.All[player.BotLevelIndex].Name} bot"
            : seat.Owner == lobby.You ? "This computer" : seat.Computer;
        _where.Text = player.DamageTaken == 100 ? where : $"{where}\nTakes {player.DamageTaken} % damage";

        _controller.Visible = _own != null;
        _controller.Text = _own?.Controller?.Name ?? "No controller";
        _character.Visible = _own != null;
        _character.Text = player.Character.Name;
        _color.Visible = _own != null && !GameSettings.HasTeams;
        _color.Text = PlayerSettings.ColorNames[player.ColorIndex];

        // The host can also move bots.
        _team.Visible = GameSettings.HasTeams;
        _team.Text = GameSettings.TeamName(player.TeamIndex);
        var isAlone = lobby.Seats.Count(other => other.Team == seat.Team) == 1;
        _team.Disabled = isAlone || !(_own != null || lobby.You == HostTurns.Host);
    }

    /// <summary>The picture of a character is only made when someone has chosen it.</summary>
    private void TakePicture(PlayerSettings player)
    {
        if (!_pictures.TryGetValue(player.Character, out var picture))
        {
            picture = new CharacterPicture(player.Character);
            AddChild(picture);
            _pictures.Add(player.Character, picture);
        }

        picture.Take(player.Color);
        GetNode<TextureRect>("%Picture").Texture = picture.GetTexture();
    }

    private void SaveName(string text)
    {
        if (_own != null && text.Trim().Length > 0)
        {
            _own.Name = text.Trim();
            Network.Instance.Side?.PeopleChanged();
        }
    }

    private void ChangeController()
    {
        if (_own != null)
        {
            LocalPeople.ChangeController(_own);
            _controller.Text = _own.Controller!.Name;
        }
    }

    /// <summary>The next one that no teammate has.</summary>
    private void ChangeCharacter()
    {
        var taken = Others.Where(other => GameSettings.HasTeams && other.Team == _lobby.Seats[_index].Team)
            .Select(other => other.Person.CharacterIndex);
        Change(player => player.CharacterIndex = NextFree(_lobby.Seats[_index].Person.CharacterIndex, Character.All.Length, taken));
    }

    /// <summary>The next one that nobody has.</summary>
    private void ChangeColor() => Change(player => player.ColorIndex = NextFree(
        _lobby.Seats[_index].Person.ColorIndex, PlayerSettings.Colors.Length, Others.Select(other => other.Person.ColorIndex)));

    private IEnumerable<Seat> Others => _lobby.Seats.Where((_, index) => index != _index);

    private void Change(Action<PlayerSettings> change)
    {
        if (_own != null)
        {
            change(_own);
            Network.Instance.Side?.PeopleChanged();
        }
    }

    private static int NextFree(int current, int count, IEnumerable<int> taken) =>
        Enumerable.Range(1, count).Select(step => (current + step) % count).Except(taken).First();
}
