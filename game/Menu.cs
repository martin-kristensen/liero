using System.Collections.Generic;
using Godot;

namespace Liero.Game;

/// <summary>The first screen. It opens the pages with settings, and starts the game.</summary>
public partial class Menu : Control
{
    private Control _mainPage = null!;

    /// <summary>Darkens the cave behind a page with settings, so the page is easy to read.</summary>
    private Control _shade = null!;

    private KeyPage _keyPage = null!;
    private ControllerPage _controllerPage = null!;
    private NetworkPage _networkPage = null!;
    private ReplaysPage _replaysPage = null!;

    /// <summary>The page on the screen comes last, after the one it was opened from.</summary>
    private readonly Stack<(Control Page, Button OpenedWith)> _open = [];

    public override void _Ready()
    {
        _mainPage = GetNode<Control>("MainPage");
        _shade = GetNode<Control>("%Shade");
        AddPage("GamePage", "%GameSettings");
        AddPage("RulesPage", "%RulesSettings");
        AddPage("MapPage", "%MapSettings");
        AddPage("PlayerPage", "%PlayerSettings");
        AddPage("WeaponPage", "%WeaponSettings");
        AddPage("KeyPage", "%KeySettings");
        AddPage("SoundPage", "%SoundSettings");
        AddPage("ControllerPage", "%AssignControllers");
        AddPage("CreditsPage", "%Credits");
        AddPage("NetworkPage", "%NetworkGame");
        AddPage("ReplaysPage", "%Replays");
        _replaysPage = GetNode<ReplaysPage>("ReplaysPage");
        _networkPage = GetNode<NetworkPage>("NetworkPage");

        // The host can also change the rules from the lobby.
        AddButton("GamePage", _networkPage.GetNode<Button>("%GameSettings"));
        AddButton("RulesPage", _networkPage.GetNode<Button>("%RulesSettings"));
        AddButton("MapPage", _networkPage.GetNode<Button>("%MapSettings"));
        AddButton("WeaponPage", _networkPage.GetNode<Button>("%WeaponSettings"));
        _controllerPage = GetNode<ControllerPage>("ControllerPage");
        _keyPage = GetNode<KeyPage>("KeyPage");
        GetNode<PlayerPage>("PlayerPage").VoiceTried += GetNode<Sounds>("Sounds").TryVoice;

        GetNode<Label>("%Version").Text = $"Version {GameVersion.Current}";

        var start = GetNode<Button>("%Start");
        start.Pressed += StartGame;
        start.GrabFocus();
        GetNode<Button>("%Quit").Pressed += Quit;
        GetNode<Button>("%MapEditor").Pressed += () => GetTree().ChangeSceneToFile("res://map_editor.tscn");
        if (Network.Instance.WantsPage)
        {
            Open(_networkPage, GetNode<Button>("%NetworkGame"));
        }
        else if (ReplayScreen.WantsPage)
        {
            ReplayScreen.WantsPage = false;
            Open(_replaysPage, GetNode<Button>("%Replays"));
        }
    }

    public override void _Process(double delta)
    {
        if (!_keyPage.IsTakingInput
            && !_controllerPage.IsTakingInput
            && !_replaysPage.IsTakingInput
            && !MenuMoves.IsTakingInput
            && (Input.IsActionJustPressed("pause") || Input.IsActionJustPressed("ui_cancel")))
        {
            GoBack();
        }
    }

    public override void _Notification(int what)
    {
        // The window was closed with the X.
        if (what == NotificationWMCloseRequest)
        {
            GameSettings.Save();
        }
    }

    private static Button BackButtonOf(Control page) => page.GetNode<Button>("%Back");

    private void AddPage(string pageName, string buttonName)
    {
        AddButton(pageName, GetNode<Button>(buttonName));
        BackButtonOf(GetNode<Control>(pageName)).Pressed += GoBack;
    }

    private void AddButton(string pageName, Button button)
    {
        var page = GetNode<Control>(pageName);
        button.Pressed += () => Open(page, button);
    }

    private void Open(Control page, Button openedWith)
    {
        (_open.TryPeek(out var under) ? under.Page : _mainPage).Hide();
        _open.Push((page, openedWith));
        _shade.Show();
        page.Show();
        if (page != _networkPage)
        {
            MenuMoves.FocusFirst(page, BackButtonOf(page));
        }
    }

    private void GoBack()
    {
        if (!_open.TryPeek(out var top) || (top.Page == _networkPage && !_networkPage.CanGoBack))
        {
            return;
        }

        GameSettings.Save();
        _open.Pop();
        top.Page.Hide();
        var isMain = _open.Count == 0;
        (isMain ? _mainPage : _open.Peek().Page).Show();
        _shade.Visible = !isMain;
        GetNode<MenuCave>("MenuCave").ShowLooks();
        top.OpenedWith.GrabFocus();
    }

    private void StartGame()
    {
        GameSettings.Save();
        GetTree().ChangeSceneToFile("res://main.tscn");
    }

    private void Quit()
    {
        GameSettings.Save();
        GetTree().Quit();
    }
}
