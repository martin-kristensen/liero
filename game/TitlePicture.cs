using System.Linq;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>Both players' worms facing each other on the main screen, in the colors they chose.</summary>
public partial class TitlePicture : SubViewportContainer
{
    private const float Distance = 1.3f;

    private readonly WormModel[] _models = new WormModel[GameSettings.Players.Length];

    // A tiny world where nothing happens, so the worms blink and breathe like in the game.
    private readonly World _world = new(
        new Terrain(120, 60, Cell.Rock),
        GameSettings.Players.Length,
        startingWeapons: [Weapon.Bazooka],
        crateWeapons: [],
        healthCrates: CrateDrops.None);

    public override void _Ready()
    {
        Stretch = true;
        var picture = new SubViewport { OwnWorld3D = true, TransparentBg = true, Msaa3D = Viewport.Msaa.Msaa4X };
        AddChild(picture);
        picture.AddChild(MenuLight.Create());
        picture.AddChild(new Camera3D
        {
            Projection = Camera3D.ProjectionType.Orthogonal,
            Size = 1.35f,
            Position = new Vector3(0, 0.52f, 10),
            Environment = MenuLight.CreateEnvironment(),
        });

        // The second worm turns around to face the first.
        _world.Step(PlayerInput.None, PlayerInput.Left);
        for (var player = 0; player < _models.Length; player++)
        {
            AddWorm(picture, player);
        }

        ShowColors();
    }

    public override void _PhysicsProcess(double delta)
    {
        _world.Step(PlayerInput.None, PlayerInput.None);
        for (var player = 0; player < _models.Length; player++)
        {
            _models[player].ShowWorm(_world.Worms[player]);
        }
    }

    public void ShowColors()
    {
        for (var player = 0; player < _models.Length; player++)
        {
            _models[player].SetColor(GameSettings.Players[player].Color);
        }
    }

    private void AddWorm(Node picture, int player)
    {
        var worm = _world.Worms[player];
        var place = new Node3D { Position = new Vector3(worm.FacesRight ? -Distance : Distance, 0, 0) };
        picture.AddChild(place);

        _models[player] = GD.Load<PackedScene>("res://worm_model.tscn").Instantiate<WormModel>();
        _models[player].Position = new Vector3(0, 0, -0.3f);
        place.AddChild(_models[player]);

        var hands = new Node3D
        {
            Position = new Vector3(0, 0.5f, 0.1f),
            Rotation = new Vector3(0, 0, worm.FacesRight ? 0 : Mathf.Pi),
        };
        place.AddChild(hands);
        var guns = GD.Load<PackedScene>("res://guns.tscn").Instantiate<GunView>();
        hands.AddChild(guns);
        guns.ShowWorm(worm);
    }
}
