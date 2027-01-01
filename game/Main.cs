using System.Collections.Generic;
using System.Linq;
using Godot;
using Liero.Core;
using Liero.Core.Network;

namespace Liero.Game;

/// <summary>
/// Connects Godot to the simulation: 60 times per second it reads the buttons, moves the world
/// one tick and lets <see cref="WorldView"/> show the result.
/// </summary>
public partial class Main : Node3D
{
    /// <summary>How long a network match can wait before it says for what.</summary>
    private const double SecondsBeforeNotice = 0.5;

    private const double SecondsOfNews = 4;

    /// <summary>How often the computers in a network match check that they agree.</summary>
    private const int TicksBetweenChecks = 60;

    /// <summary>The players on this computer.</summary>
    private readonly PlayerControls[] _controls = CreateControls();

    /// <summary>Null when all players are on this computer.</summary>
    private readonly ITurns? _turns = Network.Instance.Side?.Turns;

    private readonly MatchStart? _match = Network.Instance.Side?.Match;

    private Recording _recording = null!;

    /// <summary>One for each player, or null for those that a person plays.</summary>
    private Bot?[] _bots = [];
    private (BotLevel? Level, bool IsGuard)[] _botRoles = [];
    private uint _seed;
    private Label _notice = null!;
    private double _waited;
    private double _newsLeft;

    /// <summary>See <see cref="Turn.Bots"/>.</summary>
    private int _networkBots;

    private bool _isOver;
    private WorldView _view = null!;
    private InstantReplay _replay = null!;
    private WinSplash _winSplash = null!;
    private PauseMenu _pauseMenu = null!;

    private World World => _recording.World;

    private PlayerSettings[] Players { get; } = GameSettings.Players;

    public override void _Ready()
    {
        _view = GetNode<WorldView>("WorldView");
        _view.AddPlayers(Players);
        _winSplash = GetNode<WinSplash>("Hud/WinSplash");
        _winSplash.NewRoundWanted += StartNewRound;
        _replay = GetNode<InstantReplay>("Hud/InstantReplay");
        _replay.Finished += () => _winSplash.Open(World, Players, _view.WeaponPictures);
        _pauseMenu = GetNode<PauseMenu>("Hud/PauseMenu");
        _pauseMenu.ControllersAssigned += ChooseBots;
        _notice = GetNode<Label>("Hud/Notice");
        Network.Instance.News += ShowNews;
        Input.JoyConnectionChanged += OnGamepadChanged;

        // Closing the window must not lose a map that is not saved.
        GetTree().AutoAcceptQuit = !MapTrial.IsOn;
        StartRound();
    }

    public override void _ExitTree()
    {
        GetTree().AutoAcceptQuit = true;
        Input.JoyConnectionChanged -= OnGamepadChanged;
        Network.Instance.News -= ShowNews;
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest && MapTrial.IsOn)
        {
            MapTrial.WantsToQuit = true;
            GetTree().Paused = false;
            GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, MapTrial.ReturnScene);
        }
    }

    /// <summary>For a network match, only the ones on this computer, wherever they are among the players.</summary>
    private static PlayerControls[] CreateControls()
    {
        if (Network.Instance.Side?.Match is not { } match)
        {
            return [.. GameSettings.Players.Select((_, player) => new PlayerControls(player + 1))];
        }

        return [.. match.Lobby.Seats.Where(seat => seat.Owner == match.Lobby.You).Select(seat => new PlayerControls(seat.Slot + 1))];
    }

    private void StartNewRound()
    {
        switch (Network.Instance.Side)
        {
            case null:
                StartRound();
                break;
            case NetworkHost host:
                host.StartRound();
                break;
        }
    }

    private Terrain CreateMap() =>
        (_match == null ? null : TerrainPacker.Unpack(_match.Map)) ?? MapTrial.CopyMap() ?? GameSettings.CreateMap(_seed);

    private void StartRound()
    {
        _seed = _match?.Seed ?? GD.Randi();
        GD.Print($"Map seed: {_seed}");
        var map = CreateMap();
        _recording = new Recording(() => CreateWorld(map.Copy()));
        _bots = new Bot?[Players.Length];
        _botRoles = new (BotLevel?, bool)[Players.Length];
        ChooseBots();
        _isOver = false;
        _replay.Stop();
        _winSplash.Close();
        _view.Start(World);
    }

    private World CreateWorld(Terrain map) => new(
        map,
        Players.Length,
        _seed,
        GameSettings.KillsToWin,
        GameSettings.StartingWeapons,
        GameSettings.CrateWeapons,
        GameSettings.HealthPerCrate,
        GameSettings.WeaponCrates,
        GameSettings.HealthCrates,
        GameSettings.PowerUpCrates,
        GameSettings.StartWithAllPowerUps,
        [.. Players.Select(player => player.AutoWeaponSwap)],
        GameSettings.CratesCanBreak,
        GameSettings.Mode,
        GameSettings.FlagsToWin,
        GameSettings.WeaponsOnDeath,
        GameSettings.FallsHurt,
        [.. Players.Select(player => player.DamageTaken)],
        GameSettings.KnockBack,
        GameSettings.HasTeams ? [.. Players.Select(player => player.TeamIndex)] : null,
        GameSettings.FriendlyFire);

    /// <summary>Bots take over the worms that nobody plays, and give them back when someone does.</summary>
    private void ChooseBots()
    {
        for (var player = 0; player < Players.Length; player++)
        {
            var role = (Level: BotOf(player), IsGuard: IsGuard(player));
            _recording.SetAimSpeed(player, role.Level == null ? Players[player].AimSpeed : AimSpeed.Normal);
            if (role != _botRoles[player])
            {
                _botRoles[player] = role;
                _bots[player] = role.Level == null
                    ? null
                    : new Bot(World, player, role.Level, _seed + (uint)player, role.IsGuard);
            }
        }
    }

    /// <summary>In a network match, the turns say who is a bot, so all computers change it in the same tick.</summary>
    private BotLevel? BotOf(int player) => _match == null
        ? Players[player].Bot
        : (_networkBots & (1 << player)) != 0 ? BotLevel.All[Players[player].BotLevelIndex] : null;

    /// <summary>With two bots or more in a team, the second one guards their flag.</summary>
    private bool IsGuard(int player) =>
        BotOf(player) != null
        && World.Worms[player].Team.Members.TakeWhile(member => member != World.Worms[player])
            .Count(member => BotOf(PlayerOf(member)!.Value) != null) == 1;

    private void OnGamepadChanged(long index, bool isConnected)
    {
        var gamepad = Controller.Gamepad((int)index);
        if (_match != null)
        {
            var isPlaying = _match.Lobby.Seats.Any(seat =>
                seat.Owner == _match.Lobby.You && GameSettings.AllPlayers[seat.Slot].Controller == gamepad);
            if (!isConnected && isPlaying && World.Winner == null)
            {
                _pauseMenu.AskAfterLostGamepad();
            }

            return;
        }

        if (isConnected)
        {
            ChooseBots();
        }
        else if (World.Winner == null && Players.Any(player => player.Controller == gamepad))
        {
            _pauseMenu.AskForControllers($"{gamepad.Name} is not connected any more.");
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (World.Winner != null && Input.IsActionJustPressed("new_round"))
        {
            StartNewRound();
            return;
        }

        _newsLeft -= delta;
        if (_replay.IsOn)
        {
            // The other computers may show something else now, and must not wait for this one.
            for (var i = 0; i < _replay.Slowness && _match != null; i++)
            {
                StepNetwork(delta);
            }

            _replay.Step();
            return;
        }

        if (_match != null ? !StepNetwork(delta) : !StepAlone())
        {
            return;
        }

        _view.Show(World);
        if (World.Winner != null && !_isOver)
        {
            _isOver = true;
            _replay.Start(_recording, _view, _controls);
        }
    }

    private bool StepAlone()
    {
        _recording.Step(_controls.Select((controls, player) => _bots[player]?.Think() ?? controls.Read()).ToArray());
        return true;
    }

    /// <summary>Returns false when it has to wait for another computer.</summary>
    private bool StepNetwork(double delta)
    {
        if (!_turns!.TryTake(out var turn))
        {
            _waited += delta;
            ShowNotice();
            return false;
        }

        _waited = 0;
        ShowNotice();
        if (turn.Bots != _networkBots)
        {
            _networkBots = turn.Bots;
            ChooseBots();
        }

        _recording.Step(turn.Inputs.Select((input, player) => _bots[player]?.Think() ?? input).ToArray());
        if (_turns.WantsInputs)
        {
            _turns.AddInputs([.. _controls.Select(controls => controls.Read())]);
        }

        Network.Instance.SendTurns();
        if (World.Tick % TicksBetweenChecks == 0)
        {
            Network.Instance.Side?.Compare(new WorldChecksum(_match!.Round, World.Tick, World.GetChecksum()));
        }

        return true;
    }

    private void ShowNews(string news)
    {
        _notice.Text = news;
        _newsLeft = SecondsOfNews;
    }

    private void ShowNotice()
    {
        if (_waited > SecondsBeforeNotice && Network.Instance.Side is { } side)
        {
            _notice.Text = $"Waiting for {side.WaitingFor} …";
        }

        _notice.Visible = _waited > SecondsBeforeNotice || _newsLeft > 0;
    }

    private int? PlayerOf(Worm worm)
    {
        for (var player = 0; player < World.Worms.Count; player++)
        {
            if (World.Worms[player] == worm)
            {
                return player;
            }
        }

        return null;
    }
}
