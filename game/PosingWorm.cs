using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>A worm that stands still with a weapon, for the menu and the win splash. It blinks and breathes.</summary>
public partial class PosingWorm : Node3D
{
    private readonly WormModel _model = GD.Load<PackedScene>("res://worm_model.tscn").Instantiate<WormModel>();
    private readonly GunView _guns = GD.Load<PackedScene>("res://guns.tscn").Instantiate<GunView>();

    // A tiny world where nothing happens, so the worm moves like in the game.
    private readonly World _world;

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
        _model.Position = new Vector3(0, 0, -0.3f);
        AddChild(_model);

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
        _model.ShowWorm(_world.Worms[0]);
    }

    public void SetColor(Color color) => _model.SetColor(color);
}
