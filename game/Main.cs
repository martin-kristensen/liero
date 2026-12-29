using System.Collections.Generic;
using System.Linq;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>
/// Connects Godot to the simulation: 60 times per second it reads the buttons, moves the world
/// one tick and shows the result.
/// </summary>
public partial class Main : Node3D
{
    private readonly PlayerControls[] _controls = [new(playerNumber: 1), new(playerNumber: 2)];
    private readonly List<WormView> _wormViews = [];
    private readonly List<PlayerPanel> _panels = [];
    private readonly Dictionary<Weapon, Texture2D> _weaponPictures = [];

    private World _world = null!;
    private ItemNodes<Projectile> _projectiles = null!;
    private ItemNodes<Crate> _crates = null!;
    private TerrainView _terrainView = null!;
    private Label _winMessage = null!;
    private Effects _effects = null!;
    private Splatter _splatter = null!;
    private GameCamera _camera = null!;
    private CrateArrows _crateArrows = null!;
    private MiniMap _miniMap = null!;
    private PanelFader _panelFader = null!;
    private Sounds _sounds = null!;

    private static PlayerSettings[] Players => GameSettings.Players;

    [Export] public PackedScene WormScene { get; set; } = null!;

    [Export] public PackedScene CrateScene { get; set; } = null!;

    [Export] public PackedScene HealthCrateScene { get; set; } = null!;

    [Export] public PackedScene PowerUpCrateScene { get; set; } = null!;

    public override void _Ready()
    {
        _terrainView = GetNode<TerrainView>("TerrainView");
        GetNode<BackWall>("BackWall").Build(GameSettings.Map.Size.Width, GameSettings.Map.Size.Height);
        _winMessage = GetNode<Label>("Hud/WinMessage");
        _effects = GetNode<Effects>("Effects");
        _splatter = new Splatter(_terrainView);
        _sounds = GetNode<Sounds>("Sounds");
        _camera = GetNode<GameCamera>("Camera3D");
        _crateArrows = GetNode<CrateArrows>("Hud/CrateArrows");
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
            (crate, node) => node.Position = WorldSpace.ToGodot(crate.Position));

        foreach (var weapon in Weapon.All)
        {
            var picture = new WeaponPicture(weapon);
            AddChild(picture);
            _weaponPictures.Add(weapon, picture.GetTexture());
        }

        for (var player = 0; player < Players.Length; player++)
        {
            AddPlayer(player);
        }

        StartRound();
    }

    private void StartRound()
    {
        var seed = GD.Randi();
        GD.Print($"Map seed: {seed}");
        _world = new World(
            seed,
            Players.Length,
            GameSettings.KillsToWin,
            GameSettings.StartingWeapons,
            GameSettings.CrateWeapons,
            GameSettings.HealthPerCrate,
            GameSettings.WeaponCrates,
            GameSettings.HealthCrates,
            GameSettings.PowerUpCrates,
            GameSettings.StartWithAllPowerUps,
            [.. Players.Select(player => player.AutoWeaponSwap)],
            GameSettings.Map);

        _projectiles.Clear();
        _crates.Clear();
        _splatter.Clear();
        for (var player = 0; player < _panels.Count; player++)
        {
            _panels[player].Reset(_world.Worms[player]);
        }

        ShowWorld();
        _wormViews.ForEach(wormView => wormView.ResetPhysicsInterpolation());
        _camera.Follow(_wormViews, new Vector2(_world.Terrain.Width, _world.Terrain.Height) * WorldSpace.CellSize);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_world.Winner != null && Input.IsActionJustPressed("new_round"))
        {
            StartRound();
            return;
        }

        _world.Step(_controls.Select(controls => controls.Read()).ToArray());
        ShowWorld();

        foreach (var gameEvent in _world.Events)
        {
            var player = PlayerOf(gameEvent.Worm);
            var blood = player is { } bleeding ? Players[bleeding].Color : Colors.Transparent;
            _effects.Show(gameEvent, blood);
            _splatter.Show(gameEvent, blood);
            _sounds.Play(gameEvent, player);
            if (gameEvent.Kind == GameEventKind.HealthPickedUp && player is { } healed)
            {
                _wormViews[healed].ShowHealing(gameEvent.Amount);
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

        _splatter.Step(_world.Terrain);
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
        wormView.SetColor(Players[player].Color);
        _wormViews.Add(wormView);
        _sounds.SetVoice(player, Players[player].Voice);

        var panel = GetNode<PlayerPanel>($"Hud/Panel{player + 1}");
        panel.SetPlayer(Players[player]);
        _panels.Add(panel);
    }

    private void ShowWorld()
    {
        _terrainView.ShowTerrain(_world.Terrain);
        _projectiles.Show(_world.Projectiles);
        _crates.Show(_world.Crates);
        _crateArrows.ShowCrates(_world.Crates);
        if (_miniMap.Visible)
        {
            _miniMap.ShowWorld(_world);
        }

        for (var player = 0; player < Players.Length; player++)
        {
            var worm = _world.Worms[player];
            _wormViews[player].ShowWorm(worm);
            _panels[player].ShowWorm(worm, GameSettings.KillsToWin, _weaponPictures);
        }

        var onScreen = _wormViews
            .Where(wormView => wormView.Visible)
            .Select(wormView => _camera.UnprojectPosition(wormView.Position))
            .ToList();
        _panelFader.MakeWayFor(onScreen);

        ShowWinner();
    }

    private void ShowWinner()
    {
        _winMessage.Visible = _world.Winner != null;
        for (var player = 0; player < Players.Length; player++)
        {
            if (_world.Worms[player] == _world.Winner)
            {
                _winMessage.Text = $"{Players[player].Name} wins!\nPress R for a new round, or Esc for the menu";
                _winMessage.Modulate = Players[player].Color.Lightened(0.4f);
            }
        }
    }
}
