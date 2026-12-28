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
    private static readonly (string Name, Color Color, string Keys)[] Players =
    [
        ("Green", new Color(0.48f, 0.85f, 0.3f), "A/D run   W/S aim   Space jump, rope   F fire   G weapon   Shift+W/S climb"),
        ("Blue", new Color(0.3f, 0.6f, 1f), "Arrows run, aim   Enter jump, rope   . fire   , weapon   N+Up/Down climb"),
    ];

    private readonly PlayerControls[] _controls = [new(playerNumber: 1), new(playerNumber: 2)];
    private readonly List<WormView> _wormViews = [];
    private readonly List<Label> _scores = [];

    private World _world = null!;
    private ItemNodes<Projectile> _projectiles = null!;
    private ItemNodes<Crate> _crates = null!;
    private TerrainView _terrainView = null!;
    private Label _winMessage = null!;
    private Effects _effects = null!;
    private Sounds _sounds = null!;

    [Export] public PackedScene WormScene { get; set; } = null!;

    [Export] public PackedScene RocketScene { get; set; } = null!;

    [Export] public PackedScene BulletScene { get; set; } = null!;

    [Export] public PackedScene CrateScene { get; set; } = null!;

    [Export] public int KillsToWin { get; set; } = World.DefaultKillsToWin;

    /// <summary>For testing: both players carry every weapon from the start.</summary>
    [Export] public bool StartWithAllWeapons { get; set; }

    public override void _Ready()
    {
        _terrainView = GetNode<TerrainView>("TerrainView");
        _winMessage = GetNode<Label>("Hud/WinMessage");
        _effects = GetNode<Effects>("Effects");
        _sounds = GetNode<Sounds>("Sounds");
        _projectiles = new ItemNodes<Projectile>(
            this,
            projectile => projectile.Id,
            projectile => projectile.Weapon == Weapon.Bazooka ? RocketScene : BulletScene,
            PlaceProjectile);
        _crates = new ItemNodes<Crate>(
            this,
            crate => crate.Id,
            _ => CrateScene,
            (crate, node) => node.Position = WorldSpace.ToGodot(crate.Position));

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
        var startingWeapons = StartWithAllWeapons ? Weapon.AtStart.AddRange(Weapon.InCrates) : Weapon.AtStart;
        _world = new World(seed, Players.Length, KillsToWin, startingWeapons);

        _projectiles.Clear();
        _crates.Clear();

        ShowWorld();
        _wormViews.ForEach(wormView => wormView.ResetPhysicsInterpolation());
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
            _effects.Show(gameEvent);
            _sounds.Play(gameEvent);
        }
    }

    private void AddPlayer(int player)
    {
        var wormView = WormScene.Instantiate<WormView>();
        wormView.Name = $"Worm{player + 1}";
        AddChild(wormView);
        wormView.SetColor(Players[player].Color);
        _wormViews.Add(wormView);

        var score = GetNode<Label>($"Hud/Score{player + 1}");
        score.Modulate = Players[player].Color.Lightened(0.4f);
        _scores.Add(score);
    }

    private void ShowWorld()
    {
        _terrainView.ShowTerrain(_world.Terrain);
        _projectiles.Show(_world.Projectiles);
        _crates.Show(_world.Crates);

        for (var player = 0; player < Players.Length; player++)
        {
            var worm = _world.Worms[player];
            _wormViews[player].ShowWorm(worm);
            _scores[player].Text =
                $"{Players[player].Name}   Health {worm.Health}   Kills {worm.Kills}   {worm.Weapon.Name}\n{Players[player].Keys}";
        }

        ShowWinner();
    }

    private void ShowWinner()
    {
        _winMessage.Visible = _world.Winner != null;
        for (var player = 0; player < Players.Length; player++)
        {
            if (_world.Worms[player] == _world.Winner)
            {
                _winMessage.Text = $"{Players[player].Name} wins!\nPress R for a new round";
                _winMessage.Modulate = Players[player].Color.Lightened(0.4f);
            }
        }
    }

    private static void PlaceProjectile(Projectile projectile, Node3D node)
    {
        node.Position = WorldSpace.ToGodot(projectile.Position);
        node.Rotation = new Vector3(0, 0, Mathf.Atan2(-projectile.Velocity.Y, projectile.Velocity.X));
    }
}
