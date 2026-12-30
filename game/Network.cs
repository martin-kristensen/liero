using System;
using System.Linq;
using Godot;

namespace Liero.Game;

/// <summary>
/// The connection to other computers. Godot starts it together with the game and never removes it, so the connection
/// stays when the scene changes, and also while the game is paused.
/// </summary>
public partial class Network : Node
{
    /// <summary>Where others can reach this computer. This is all its networks.</summary>
    public const string ListenAddress = "*";

    private const int LongestComputerName = 20;

    /// <summary>So the last turns are still sent again when the match is waiting.</summary>
    private bool _hasSentTurns;

    /// <summary>Whether a game was left just now, and the menu has not shown the page since.</summary>
    private bool _hasLeft;

    public static Network Instance { get; private set; } = null!;

    public static string ComputerName { get; } = CleanComputerName(System.Environment.MachineName);

    /// <summary>The game that is hosted or joined, or null.</summary>
    public NetworkSide? Side { get; private set; }

    /// <summary>Why a game ended, for the page in the menu.</summary>
    public string Notice { get; private set; } = "";

    /// <summary>Whether the menu should start on the page for network games.</summary>
    public bool WantsPage => Side != null || _hasLeft || Notice != "";

    /// <summary>The game was joined or left, or something in the lobby is new.</summary>
    public event Action? Changed;

    /// <summary>See <see cref="NetworkSide.News"/>.</summary>
    public event Action<string>? News;

    public static string CleanComputerName(string? name)
    {
        var clean = string.Concat((name ?? "").Where(letter => !char.IsControl(letter)).Take(LongestComputerName)).Trim();
        return clean.Length > 0 ? clean : "Computer";
    }

    /// <summary>Already here, since the first scene can be made before this is in the tree.</summary>
    public Network()
    {
        Instance = this;
        ProcessMode = ProcessModeEnum.Always;
    }

    public override void _ExitTree() => Side?.Dispose();

    public override void _Process(double delta) => Side?.Poll(delta);

    public override void _PhysicsProcess(double delta)
    {
        Side?.Poll(0);
        if (!_hasSentTurns)
        {
            Side?.SendTurns();
        }

        _hasSentTurns = false;
    }

    public void SendTurns()
    {
        Side?.SendTurns();
        _hasSentTurns = true;
    }

    public void Host()
    {
        LocalPeople.GiveControllers();
        Use(NetworkHost.Open(), "This computer already hosts a game, in another window or another program.");
    }

    public void Join(string address)
    {
        LocalPeople.GiveControllers();
        Use(NetworkGuest.Join(address), $"\"{address}\" is not an address.");
    }

    public void Leave() => Close("");

    public void ForgetNotice()
    {
        Notice = "";
        _hasLeft = false;
    }

    private void Use(NetworkSide? side, string problem)
    {
        Side = side;
        Notice = side == null ? problem : "";
        if (side != null)
        {
            side.LobbyChanged += () => Changed?.Invoke();
            side.News += news => News?.Invoke(news);
            side.MatchStarted += OnMatchStarted;
            side.MatchEnded += OnMatchEnded;

            // Not while it is still reading what came in.
            side.Closed += reason => Callable.From(() => Close(reason)).CallDeferred();
        }

        Changed?.Invoke();
    }

    private void OnMatchStarted()
    {
        GameSettings.MatchPlayers = Side!.Match!.Lobby.CreatePlayers();
        ShowScene("res://main.tscn");
    }

    private void OnMatchEnded(string reason)
    {
        Notice = reason;
        GameSettings.MatchPlayers = null;
        ShowScene("res://menu.tscn");
    }

    private void Close(string reason)
    {
        if (Side == null)
        {
            return;
        }

        // The pages in the menu may still show the rules of the host.
        var isMenuWrong = Side.Match != null || Side is { IsHost: false, Lobby: not null };
        Side.Dispose();
        Side = null;
        Notice = reason;
        GameSettings.MatchPlayers = null;
        GameSettings.GiveBack();
        if (isMenuWrong)
        {
            _hasLeft = true;
            ShowScene("res://menu.tscn");
        }

        Changed?.Invoke();
    }

    private void ShowScene(string scene)
    {
        GetTree().Paused = false;
        GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, scene);
    }
}
