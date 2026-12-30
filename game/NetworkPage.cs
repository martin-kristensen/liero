using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Liero.Core;
using Liero.Core.Network;

namespace Liero.Game;

/// <summary>
/// The menu page for playing with others on the same network. First everyone hosts or joins a game, and then they meet
/// in the lobby until the host starts.
/// </summary>
public partial class NetworkPage : Control
{
    private GameFinder? _finder;
    private IReadOnlyList<FoundGame> _shownGames = [];
    private List<SeatCard> _cards = [];
    private Label _status = null!;
    private Label _none = null!;
    private LineEdit _address = null!;
    private Button _back = null!;
    private bool _wasInLobby;

    /// <summary>In the lobby, only the button leaves, so nobody does it by accident.</summary>
    public bool CanGoBack => Network.Instance.Side == null;

    private static Network Net => Network.Instance;

    public override void _Ready()
    {
        _cards = [.. GetNode("%Seats").GetChildren().Cast<SeatCard>()];
        _status = GetNode<Label>("%Status");
        _none = GetNode<Label>("%None");
        _back = GetNode<Button>("%Back");
        _address = GetNode<LineEdit>("%Address");
        _address.Text = GameSettings.LastAddress;
        _address.TextSubmitted += _ => JoinTyped();
        GetNode<Button>("%Join").Pressed += JoinTyped;
        GetNode<Button>("%Host").Pressed += Net.Host;
        GetNode<Button>("%Leave").Pressed += Net.Leave;
        GetNode<Button>("%Start").Pressed += () => (Net.Side as NetworkHost)?.StartRound();
        SettingRows.AddChoices(
            GetNode("%People"), Enumerable.Range(1, GameSettings.MostPlayers), count => $"{count}", ChoosePeople);
        SettingRows.AddChoices(
            GetNode("%PlayerCount"),
            Enumerable.Range(GameSettings.FewestPlayers, GameSettings.MostPlayers - GameSettings.FewestPlayers + 1),
            count => $"{count}",
            ChoosePlayerCount);

        Net.Changed += ShowPage;
        VisibilityChanged += OnVisibilityChanged;
    }

    public override void _ExitTree()
    {
        Net.Changed -= ShowPage;
        StopLooking();
    }

    public override void _Process(double delta)
    {
        if (_finder == null)
        {
            return;
        }

        _finder.Poll(delta);
        if (!_finder.Games.SequenceEqual(_shownGames))
        {
            ShowGames(_finder.Games);
        }
    }

    private void OnVisibilityChanged()
    {
        if (!IsVisibleInTree())
        {
            StopLooking();
            Net.ForgetNotice();
            return;
        }

        // The host may just have changed the rules on another page.
        if (Net.Side is NetworkHost host)
        {
            host.PeopleChanged();
        }

        // It takes a moment, so it is done before anyone needs it.
        Task.Run(() => RulesCheck.Value);
        ShowPage();
    }

    private void ShowPage()
    {
        if (!IsVisibleInTree())
        {
            return;
        }

        var lobby = Net.Side?.Lobby;
        GetNode<Control>("%Choose").Visible = Net.Side == null;
        GetNode<Control>("%Lobby").Visible = lobby != null;
        GetNode<Control>("%Start").Visible = lobby != null && Net.Side!.IsHost;
        GetNode<Control>("%Leave").Visible = Net.Side != null;
        _back.Visible = Net.Side == null;
        GetNode<Label>("%Title").Text = lobby == null ? "Network game" : $"The game of {lobby.Host}";
        if (Net.Side == null)
        {
            _finder ??= new GameFinder();
            _status.Text = Net.Notice;
        }
        else
        {
            StopLooking();
            ShowLobby(lobby);
        }

        if (_wasInLobby != (lobby != null) || GetViewport().GuiGetFocusOwner()?.IsVisibleInTree() != true)
        {
            _wasInLobby = lobby != null;

            // The buttons are not on the screen yet when the page has just opened.
            Callable.From(GiveFocus).CallDeferred();
        }
    }

    private void GiveFocus()
    {
        // For a guest it is not the button that leaves, since the same key makes a worm jump.
        string[] names = ["%Start", "%Host"];
        var buttons = names.Select(name => GetNode<Button>(name)).Concat(_cards.Select(card => card.FirstButton));
        buttons.FirstOrDefault(button => button.IsVisibleInTree())?.GrabFocus();
    }

    private void ShowLobby(Lobby? lobby)
    {
        if (lobby == null)
        {
            _status.Text = "Connecting …";
            return;
        }

        for (var i = 0; i < _cards.Count; i++)
        {
            _cards[i].Visible = i < lobby.Seats.Length;
            if (_cards[i].Visible)
            {
                _cards[i].ShowSeat(lobby, i);
            }
        }

        GetNode<Label>("%Summary").Text = Describe(lobby);
        var isHost = Net.Side!.IsHost;
        GetNode<Control>("%Settings").Visible = isHost;
        GetNode<Control>("%Players").Visible = isHost;

        // There can be fewer controllers than people, and more people than chosen players.
        var controllers = Controller.AllConnected.Count();
        Choose("%People", GameSettings.NetworkPeople - 1, count => count < controllers);
        var people = lobby.Seats.Count(seat => seat.Owner != HostTurns.Bot);
        Choose("%PlayerCount", GameSettings.PlayerCount - GameSettings.FewestPlayers, i => i + GameSettings.FewestPlayers >= people);
        _status.Text = StatusOf(lobby);
    }

    private void Choose(string row, int chosen, Func<int, bool> canChoose)
    {
        var buttons = GetNode(row).GetChildren().Cast<Button>().ToList();
        for (var i = 0; i < buttons.Count; i++)
        {
            buttons[i].Disabled = !canChoose(i);
            buttons[i].SetPressedNoSignal(i == chosen);
        }
    }

    private static string Describe(Lobby lobby)
    {
        var mode = GameSettings.Mode switch
        {
            GameMode.GunGame => "Gun game",
            GameMode.CaptureTheFlag => $"Capture the flag to {GameSettings.FlagsToWin}",
            _ => $"Normal to {GameSettings.KillsToWin} {(GameSettings.KillsToWin == 1 ? "kill" : "kills")}",
        };
        return $"{mode}{(GameSettings.HasTeams ? " in teams" : "")}  ·  Map: {lobby.Map}";
    }

    private static string StatusOf(Lobby lobby)
    {
        if (lobby.Watching.Length > 0)
        {
            var help = GameSettings.Mode == GameMode.CaptureTheFlag && !GameSettings.HasTeams
                ? " Capture the flag needs teams for more than two." : "";
            return $"There is no place for {string.Join(" and ", lobby.Watching)}, who can only watch.{help}";
        }

        if (Net.Notice != "")
        {
            return Net.Notice;
        }

        if (!Net.Side!.IsHost)
        {
            return "The host starts the game.";
        }

        var addresses = GameFinder.OwnAddresses;
        return addresses.Count == 0
            ? "This computer has no network connection."
            : $"Others find this game under \"Network game\". They can also type {string.Join(" or ", addresses)}.";
    }

    private void ShowGames(IReadOnlyList<FoundGame> games)
    {
        _shownGames = games;
        var focused = (GetViewport().GuiGetFocusOwner() as Button)?.Name;
        var list = GetNode("%Games");
        foreach (var old in list.GetChildren().Where(child => child != _none))
        {
            list.RemoveChild(old);
            old.QueueFree();
        }

        _none.Visible = games.Count == 0;
        foreach (var game in games)
        {
            var people = game.IsPlaying ? "playing now" : game.People == 1 ? "1 person" : $"{game.People} people";
            var button = new Button
            {
                Name = game.Id,
                Text = $"{Network.CleanComputerName(game.Computer)}  ({people})",
                CustomMinimumSize = new Vector2(0, 46),
                Disabled = game.IsPlaying,
            };
            button.Pressed += () => Net.Join(game.Address);
            list.AddChild(button);
            if (button.Name == focused)
            {
                button.GrabFocus();
            }
        }
    }

    private void JoinTyped()
    {
        var address = _address.Text.Trim();
        if (address.Length > 0)
        {
            GameSettings.LastAddress = address;
            GameSettings.Save();
            Net.Join(address);
        }
    }

    private void ChoosePeople(int count)
    {
        GameSettings.NetworkPeople = count;
        LocalPeople.GiveControllers();
        Net.Side?.PeopleChanged();
    }

    private void ChoosePlayerCount(int count)
    {
        GameSettings.PlayerCount = count;
        Net.Side?.PeopleChanged();
    }

    private void StopLooking()
    {
        _finder?.Dispose();
        _finder = null;
        ShowGames([]);
    }
}
