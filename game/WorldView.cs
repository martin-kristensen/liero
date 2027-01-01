using System.Collections.Generic;
using System.Linq;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>Shows a world on the screen and lets it be heard: the map, the worms, what flies around and the panels.</summary>
public partial class WorldView : Node3D
{
    private readonly List<WormView> _wormViews = [];
    private readonly List<PlayerPanel> _panels = [];
    private readonly List<FlagView> _flagViews = [];
    private readonly Dictionary<Weapon, Texture2D> _weaponPictures = [];
    private readonly LavaSurface _lavaSurface = new();

    private World _world = null!;
    private PlayerSettings[] _players = [];
    private Vector2I _backWallSize;
    private ItemNodes<Projectile> _projectiles = null!;
    private ItemNodes<Crate> _crates = null!;
    private ItemNodes<Cloud> _clouds = null!;
    private Splatter _splatter = null!;
    private FallingSandView _fallingSand = null!;
    private LiquidView _water = null!;
    private LiquidView _lava = null!;

    [Export] public PackedScene WormScene { get; set; } = null!;

    [Export] public PackedScene CrateScene { get; set; } = null!;

    [Export] public PackedScene HealthCrateScene { get; set; } = null!;

    [Export] public PackedScene PowerUpCrateScene { get; set; } = null!;

    [Export] public TerrainView Terrain { get; set; } = null!;

    [Export] public BackWall BackWall { get; set; } = null!;

    [Export] public GameCamera Camera { get; set; } = null!;

    [Export] public Lighting Lighting { get; set; } = null!;

    [Export] public Effects Effects { get; set; } = null!;

    [Export] public Sounds Sounds { get; set; } = null!;

    [Export] public Arrows Arrows { get; set; } = null!;

    [Export] public MiniMap MiniMap { get; set; } = null!;

    [Export] public PanelFader PanelFader { get; set; } = null!;

    /// <summary>One for each player.</summary>
    [Export] public PlayerPanel[] Panels { get; set; } = [];

    /// <summary>Whether there is a sound when someone wins. It is on again in each new round.</summary>
    public bool CheersWinner { get; set; }

    public IReadOnlyDictionary<Weapon, Texture2D> WeaponPictures => _weaponPictures;

    /// <summary>Call this once, before anything is shown.</summary>
    public void AddPlayers(PlayerSettings[] players)
    {
        _players = players;
        _splatter = new Splatter(Terrain);
        _fallingSand = new FallingSandView();
        AddChild(_fallingSand);
        _water = new LiquidView(Cell.Water, "res://water.gdshader");
        AddChild(_water);
        _lava = new LiquidView(Cell.Lava, "res://lava.gdshader");
        AddChild(_lava);
        MiniMap.Visible = GameSettings.ShowMiniMap;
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

        for (var player = 0; player < players.Length; player++)
        {
            AddPlayer(player);
        }
    }

    /// <summary>Shows the start of a new round.</summary>
    public void Start(World world)
    {
        CheersWinner = true;
        Terrain.Start(world.Terrain);
        ShowBackWall(world.Terrain);
        AddFlags(world);
        ShowAtOnce(world);
    }

    /// <summary>Shows another moment of the same round.</summary>
    public void JumpTo(World world)
    {
        Terrain.JumpTo(world.Terrain, world.Tick);
        ShowAtOnce(world);
    }

    /// <summary>Call this each time the world has moved one tick.</summary>
    public void Show(World world)
    {
        ShowWorld(world);
        Sounds.SetFire(world.Winner == null && world.Projectiles.Any(flame => flame.Weapon.IsGroundFire));
        foreach (var gameEvent in world.Events)
        {
            ShowEvent(gameEvent);
        }

        _lavaSurface.Update(world.Terrain, world.Tick);
        Effects.AddLavaSparks(_lavaSurface);
        Lighting.ShowWorld(world, _lavaSurface);
        _splatter.Step(world.Terrain);
    }

    private void AddPlayer(int player)
    {
        var wormView = WormScene.Instantiate<WormView>();
        wormView.Name = $"Worm{player + 1}";
        AddChild(wormView);
        wormView.SetLooks(_players[player]);
        Lighting.AddWorm(wormView);
        _wormViews.Add(wormView);
        Sounds.SetVoice(player, _players[player].Voice);

        var panel = Panels[player];
        panel.SetPlayer(_players[player]);
        panel.Show();
        _panels.Add(panel);
    }

    /// <summary>Forgets what was on the screen, so nothing glides over from there.</summary>
    private void ShowAtOnce(World world)
    {
        _water.Start(world.Terrain);
        _lava.Start(world.Terrain);
        _projectiles.Clear();
        _crates.Clear();
        _clouds.Clear();
        _splatter.Clear();
        Effects.Clear();
        Lighting.Clear();
        for (var player = 0; player < _players.Length; player++)
        {
            _panels[player].Reset(world.Worms[player]);
            _wormViews[player].Reset();
        }

        ShowWorld(world);
        _wormViews.ForEach(wormView => wormView.ResetPhysicsInterpolation());
        Camera.Follow(_wormViews, new Vector2(world.Terrain.Width, world.Terrain.Height) * WorldSpace.CellSize);
    }

    private void ShowWorld(World world)
    {
        _world = world;
        Terrain.MoveTo(world.Tick);
        _fallingSand.ShowSand(world.Sand);
        _projectiles.Show(world.Projectiles);
        _crates.Show(world.Crates);
        _clouds.Show(world.Clouds);
        Arrows.ShowWorld(world);
        for (var i = 0; i < _flagViews.Count; i++)
        {
            _flagViews[i].ShowFlag(world.Flags[i]);
        }

        if (MiniMap.Visible)
        {
            MiniMap.ShowWorld(world);
        }

        for (var player = 0; player < _players.Length; player++)
        {
            var worm = world.Worms[player];
            _wormViews[player].ShowWorm(worm);
            _panels[player].ShowScore(worm, world.Mode);
            _panels[player].ShowWorm(worm, _weaponPictures);
        }

        var onScreen = _wormViews
            .Where(wormView => wormView.Visible)
            .Select(wormView => Camera.UnprojectPosition(wormView.Position))
            .ToList();
        PanelFader.MakeWayFor(onScreen);
    }

    private void ShowEvent(GameEvent gameEvent)
    {
        var player = PlayerOf(gameEvent.Worm);
        var blood = player is { } bleeding ? _players[bleeding].Color : Colors.Transparent;
        Effects.Show(gameEvent, blood);
        _splatter.Show(gameEvent, blood);
        Lighting.Show(gameEvent);

        if (CheersWinner || gameEvent.Kind != GameEventKind.RoundWon)
        {
            Sounds.Play(gameEvent, player);
        }

        if (player is { } number)
        {
            ShowText(gameEvent, _wormViews[number]);
        }
    }

    /// <summary>Some events are told with a text above the worm.</summary>
    private static void ShowText(GameEvent gameEvent, WormView wormView)
    {
        switch (gameEvent.Kind)
        {
            case GameEventKind.HealthPickedUp:
                wormView.ShowHealing(gameEvent.Amount);
                break;
            case GameEventKind.WeaponFinished:
                wormView.ShowFinished(gameEvent.Weapon!);
                break;
            case GameEventKind.WeaponBroughtBack:
                wormView.ShowBroughtBack(gameEvent.Weapon!);
                break;
            case GameEventKind.WeaponLost:
                wormView.ShowLost(gameEvent.Weapon!);
                break;

            // When the worm switches to the weapon, its name is shown anyway.
            case GameEventKind.WeaponPickedUp when gameEvent.Worm?.Weapon != gameEvent.Weapon:
                wormView.ShowPickup(gameEvent.Weapon!);
                break;
            case GameEventKind.PowerUpPickedUp when gameEvent.PowerUp is { } powerUp:
                wormView.ShowPowerUp(powerUp, gameEvent.Amount);
                break;
            default:
                wormView.ShowFlagEvent(gameEvent.Kind);
                break;
        }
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
            BackWall.Build(size.X, size.Y);
        }
    }

    /// <summary>There are only flags in capture the flag, and they are in new places in each round.</summary>
    private void AddFlags(World world)
    {
        _flagViews.ForEach(view => view.QueueFree());
        _flagViews.Clear();
        for (var i = 0; i < world.Flags.Count; i++)
        {
            var view = new FlagView(world.Flags[i], GameSettings.FlagColor(i));
            AddChild(view);
            _flagViews.Add(view);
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
}
