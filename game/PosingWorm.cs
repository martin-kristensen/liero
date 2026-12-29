using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>A worm that stands still with a weapon, for the menu and the win splash. It blinks and breathes.</summary>
public partial class PosingWorm : Node3D
{
    private readonly GunView _guns = GD.Load<PackedScene>("res://guns.tscn").Instantiate<GunView>();

    // A tiny world where nothing happens, so the worm moves like in the game.
    private readonly World _world;

    private WormModel? _model;
    private Character? _character;

    /// <param name="weapon">What it holds. Without one it holds the shovel.</param>
    public PosingWorm(Weapon? weapon, bool facesRight)
    {
        _world = new World(
            new Terrain(60, 60, Cell.Rock),
            playerCount: 1,
            startingWeapons: weapon == null ? [] : [weapon],
            crateWeapons: [],
            weaponCrates: CrateDrops.None,
            healthCrates: CrateDrops.None,
            powerUpCrates: CrateDrops.None);
        _world.Step(facesRight ? PlayerInput.None : PlayerInput.Left);
    }

    public override void _Ready()
    {
        var worm = _world.Worms[0];
        var hands = new Node3D
        {
            Position = new Vector3(0, 0.5f, 0.1f),
            Rotation = new Vector3(0, 0, worm.FacesRight ? 0 : Mathf.Pi),
        };
        AddChild(hands);
        hands.AddChild(_guns);
        _guns.ShowWorm(worm);
    }

    public override void _PhysicsProcess(double delta)
    {
        _world.Step(PlayerInput.None);
        _model?.ShowWorm(_world.Worms[0]);
    }

    public void SetLooks(PlayerSettings player)
    {
        if (_model == null || _character != player.Character)
        {
            _model?.QueueFree();
            _character = player.Character;
            _model = _character.CreateModel();
            _model.Position = WormView.ModelPlace;
            AddChild(_model);
        }

        _model.SetColor(player.Color);
    }
}
