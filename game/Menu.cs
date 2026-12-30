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
    private Control? _openPage;
    private Button? _openedWith;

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
        _controllerPage = GetNode<ControllerPage>("ControllerPage");
        _keyPage = GetNode<KeyPage>("KeyPage");
        GetNode<PlayerPage>("PlayerPage").VoiceTried += GetNode<Sounds>("Sounds").TryVoice;

        var start = GetNode<Button>("%Start");
        start.Pressed += StartGame;
        start.GrabFocus();
        GetNode<Button>("%Quit").Pressed += Quit;
        GetNode<Button>("%MapEditor").Pressed += () => GetTree().ChangeSceneToFile("res://map_editor.tscn");
    }

    public override void _Process(double delta)
    {
        if (!_keyPage.IsTakingInput
            && !_controllerPage.IsTakingInput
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
        var page = GetNode<Control>(pageName);
        var button = GetNode<Button>(buttonName);
        button.Pressed += () => Open(page, button);
        BackButtonOf(page).Pressed += GoBack;
    }

    private void Open(Control page, Button openedWith)
    {
        _openPage = page;
        _openedWith = openedWith;
        _mainPage.Hide();
        _shade.Show();
        page.Show();
        BackButtonOf(page).GrabFocus();
    }

    private void GoBack()
    {
        if (_openPage == null)
        {
            return;
        }

        GameSettings.Save();
        _openPage.Hide();
        _openPage = null;
        _mainPage.Show();
        _shade.Hide();
        GetNode<MenuCave>("MenuCave").ShowLooks();
        _openedWith?.GrabFocus();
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
