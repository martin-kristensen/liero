using System.Collections.Generic;
using System.Linq;
using Godot;
using Liero.Core;
using Liero.Core.Network;

namespace Liero.Game;

/// <summary>
/// Connects Godot to the simulation: 60 times per second it reads the buttons, moves the world
/// one tick and shows the result.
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

    private readonly List<WormView> _wormViews = [];
    private readonly List<PlayerPanel> _panels = [];
    private readonly List<FlagView> _flagViews = [];
    private readonly Dictionary<Weapon, Texture2D> _weaponPictures = [];

    private World _world = null!;

    /// <summary>One for each player, or null for those that a person plays.</summary>
    private Bot?[] _bots = [];
    private (BotLevel? Level, bool IsGuard)[] _botRoles = [];
    private uint _seed;
    private Label _notice = null!;
    private double _waited;
    private double _newsLeft;

    /// <summary>See <see cref="Turn.Bots"/>.</summary>
    private int _networkBots;

    private Vector2I _backWallSize;
    private ItemNodes<Projectile> _projectiles = null!;
    private ItemNodes<Crate> _crates = null!;
    private ItemNodes<Cloud> _clouds = null!;
    private TerrainView _terrainView = null!;
    private WinSplash _winSplash = null!;
    private PauseMenu _pauseMenu = null!;
    private Effects _effects = null!;
    private Splatter _splatter = null!;
    private GameCamera _camera = null!;
    private Arrows _arrows = null!;
    private MiniMap _miniMap = null!;
    private PanelFader _panelFader = null!;
    private Sounds _sounds = null!;
    private Lighting _lighting = null!;

    private PlayerSettings[] Players { get; } = GameSettings.Players;

    [Export] public PackedScene WormScene { get; set; } = null!;

    [Export] public PackedScene CrateScene { get; set; } = null!;

    [Export] public PackedScene HealthCrateScene { get; set; } = null!;

    [Export] public PackedScene PowerUpCrateScene { get; set; } = null!;

    public override void _Ready()
    {
        _terrainView = GetNode<TerrainView>("TerrainView");
        _winSplash = GetNode<WinSplash>("Hud/WinSplash");
        _winSplash.NewRoundWanted += StartNewRound;
        _effects = GetNode<Effects>("Effects");
        _splatter = new Splatter(_terrainView);
        _sounds = GetNode<Sounds>("Sounds");
        _lighting = GetNode<Lighting>("Lighting");
        _camera = GetNode<GameCamera>("Camera3D");
        _arrows = GetNode<Arrows>("Hud/Arrows");
        _miniMap = GetNode<MiniMap>("Hud/MiniMap");
        _miniMap.Visible = GameSettings.ShowMiniMap;
        _panelFader = GetNode<PanelFader>("Hud/PanelFader");
        var projectileView = new ProjectileView();
        _projectiles = new ItemNodes<Projectile>(
            this,
            projectile => projectile.Id,
            projectileView.SceneFor,
            ProjectileView.Place);
        _crates = new ItemNodes<Crate>(
            this,
            crate => crate.Id,
            crate => crate.Kind switch
            {
                CrateKind.Health => HealthCrateScene,
                CrateKind.PowerUp => PowerUpCrateScene,
                _ => CrateScene,
            },
            (crate, node) => ShowCrate(crate, (CrateView)node));
        var cloudScene = GD.Load<PackedScene>("res://poison_cloud.tscn");
        _clouds = new ItemNodes<Cloud>(
            this,
            cloud => cloud.Id,
            _ => cloudScene,
            (cloud, node) => ((CloudView)node).ShowCloud(cloud));

        foreach (var weapon in Weapon.All)
        {
            _weaponPictures.Add(weapon, Pictures.Of(weapon));
        }

        for (var player = 0; player < Players.Length; player++)
        {
            AddPlayer(player);
        }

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
        _lighting.Clear();
        _world = new World(
            CreateMap(),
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
        _bots = new Bot?[Players.Length];
        _botRoles = new (BotLevel?, bool)[Players.Length];
        ChooseBots();
        ShowBackWall(_world.Terrain);

        _projectiles.Clear();
        _crates.Clear();
        _clouds.Clear();
        _splatter.Clear();
        AddFlags();
        _winSplash.Close();
        for (var player = 0; player < _panels.Count; player++)
        {
            _panels[player].Reset(_world.Worms[player]);
            _wormViews[player].Reset();
        }

        ShowWorld();
        _wormViews.ForEach(wormView => wormView.ResetPhysicsInterpolation());
        _camera.Follow(_wormViews, new Vector2(_world.Terrain.Width, _world.Terrain.Height) * WorldSpace.CellSize);
    }

    /// <summary>Bots take over the worms that nobody plays, and give them back when someone does.</summary>
    private void ChooseBots()
    {
        for (var player = 0; player < Players.Length; player++)
        {
            var role = (Level: BotOf(player), IsGuard: IsGuard(player));
            _world.SetAimSpeed(player, role.Level == null ? Players[player].AimSpeed : AimSpeed.Normal);
            if (role != _botRoles[player])
            {
                _botRoles[player] = role;
                _bots[player] = role.Level == null
                    ? null
                    : new Bot(_world, player, role.Level, _seed + (uint)player, role.IsGuard);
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
        && _world.Worms[player].Team.Members.TakeWhile(member => member != _world.Worms[player])
            .Count(member => BotOf(PlayerOf(member)!.Value) != null) == 1;

    private void OnGamepadChanged(long index, bool isConnected)
    {
        var gamepad = Controller.Gamepad((int)index);
        if (_match != null)
        {
            var isPlaying = _match.Lobby.Seats.Any(seat =>
                seat.Owner == _match.Lobby.You && GameSettings.AllPlayers[seat.Slot].Controller == gamepad);
            if (!isConnected && isPlaying && _world.Winner == null)
            {
                _pauseMenu.AskAfterLostGamepad();
            }

            return;
        }

        if (isConnected)
        {
            ChooseBots();
        }
        else if (_world.Winner == null && Players.Any(player => player.Controller == gamepad))
        {
            _pauseMenu.AskForControllers($"{gamepad.Name} is not connected any more.");
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_world.Winner != null && Input.IsActionJustPressed("new_round"))
        {
            StartNewRound();
            return;
        }

        _newsLeft -= delta;
        if (_match != null ? !StepNetwork(delta) : !StepAlone())
        {
            return;
        }

        ShowWorld();
        _sounds.SetFire(_world.Winner == null && _world.Projectiles.Any(flame => flame.Weapon.IsGroundFire));

        foreach (var gameEvent in _world.Events)
        {
            var player = PlayerOf(gameEvent.Worm);
            var blood = player is { } bleeding ? Players[bleeding].Color : Colors.Transparent;
            _effects.Show(gameEvent, blood);
            _splatter.Show(gameEvent, blood);
            _sounds.Play(gameEvent, player);
            _lighting.Show(gameEvent);
            if (gameEvent.Kind == GameEventKind.RoundWon)
            {
                _winSplash.Open(_world, Players, _weaponPictures);
            }

            if (gameEvent.Kind == GameEventKind.HealthPickedUp && player is { } healed)
            {
                _wormViews[healed].ShowHealing(gameEvent.Amount);
            }

            if (gameEvent.Kind == GameEventKind.WeaponFinished && player is { } killer)
            {
                _wormViews[killer].ShowFinished(gameEvent.Weapon!);
            }

            if (gameEvent.Kind == GameEventKind.WeaponBroughtBack && player is { } unlucky)
            {
                _wormViews[unlucky].ShowBroughtBack(gameEvent.Weapon!);
            }

            if (gameEvent.Kind == GameEventKind.WeaponLost && player is { } poorer)
            {
                _wormViews[poorer].ShowLost(gameEvent.Weapon!);
            }

            if (player is { } runner)
            {
                _wormViews[runner].ShowFlagEvent(gameEvent.Kind);
            }

            // When the worm switches to the weapon, its name is shown anyway.
            if (gameEvent.Kind == GameEventKind.WeaponPickedUp
                && player is { } armed
                && gameEvent.Worm?.Weapon != gameEvent.Weapon)
            {
                _wormViews[armed].ShowPickup(gameEvent.Weapon!);
            }

            if (gameEvent.PowerUp is { } powerUp && player is { } stronger)
            {
                _wormViews[stronger].ShowPowerUp(powerUp, gameEvent.Amount);
            }
        }

        _lighting.ShowWorld(_world);
        _splatter.Step(_world.Terrain);
    }

    private bool StepAlone()
    {
        _world.Step(_controls.Select((controls, player) => _bots[player]?.Think() ?? controls.Read()).ToArray());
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

        _world.Step(turn.Inputs.Select((input, player) => _bots[player]?.Think() ?? input).ToArray());
        if (_turns.WantsInputs)
        {
            _turns.AddInputs([.. _controls.Select(controls => controls.Read())]);
        }

        Network.Instance.SendTurns();
        if (_world.Tick % TicksBetweenChecks == 0)
        {
            Network.Instance.Side?.Compare(new WorldChecksum(_match!.Round, _world.Tick, _world.GetChecksum()));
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

    private void ShowCrate(Crate crate, CrateView view)
    {
        if (GameSettings.ShowCrateContents && crate.Weapon is { } weapon)
        {
            view.ShowContents(_weaponPictures[weapon]);
        }

        view.ShowCrate(crate);
    }

    /// <summary>It only depends on the size of the map, which is mostly the same as in the last round.</summary>
    private void ShowBackWall(Terrain terrain)
    {
        var size = new Vector2I(terrain.Width, terrain.Height);
        if (size != _backWallSize)
        {
            _backWallSize = size;
            GetNode<BackWall>("BackWall").Build(size.X, size.Y);
        }
    }

    private int? PlayerOf(Worm? worm)
    {
        for (var player = 0; player < _world.Worms.Count; player++)
        {
            if (_world.Worms[player] == worm)
            {
                return player;
            }
        }

        return null;
    }

    private void AddPlayer(int player)
    {
        var wormView = WormScene.Instantiate<WormView>();
        wormView.Name = $"Worm{player + 1}";
        AddChild(wormView);
        wormView.SetLooks(Players[player]);
        Lighting.AddWorm(wormView);
        _wormViews.Add(wormView);
        _sounds.SetVoice(player, Players[player].Voice);

        var panel = GetNode<PlayerPanel>($"Hud/Panel{player + 1}");
        panel.SetPlayer(Players[player]);
        panel.Show();
        _panels.Add(panel);
    }

    /// <summary>There are only flags in capture the flag, and they are in new places in each round.</summary>
    private void AddFlags()
    {
        _flagViews.ForEach(view => view.QueueFree());
        _flagViews.Clear();
        for (var i = 0; i < _world.Flags.Count; i++)
        {
            var view = new FlagView(_world.Flags[i], GameSettings.FlagColor(i));
            AddChild(view);
            _flagViews.Add(view);
        }
    }

    private void ShowWorld()
    {
        _terrainView.ShowTerrain(_world.Terrain);
        _projectiles.Show(_world.Projectiles);
        _crates.Show(_world.Crates);
        _clouds.Show(_world.Clouds);
        _arrows.ShowWorld(_world);
        for (var i = 0; i < _flagViews.Count; i++)
        {
            _flagViews[i].ShowFlag(_world.Flags[i]);
        }

        if (_miniMap.Visible)
        {
            _miniMap.ShowWorld(_world);
        }

        for (var player = 0; player < Players.Length; player++)
        {
            var worm = _world.Worms[player];
            _wormViews[player].ShowWorm(worm);
            _panels[player].ShowScore(worm, _world.Mode);
            _panels[player].ShowWorm(worm, _weaponPictures);
        }

        var onScreen = _wormViews
            .Where(wormView => wormView.Visible)
            .Select(wormView => _camera.UnprojectPosition(wormView.Position))
            .ToList();
        _panelFader.MakeWayFor(onScreen);
    }
}
