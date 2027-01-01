using System;
using System.Linq;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>
/// The cave behind the menu, made of the same blocks as the maps. The players' worms face each other in it, in
/// the colors they chose.
/// </summary>
public partial class MenuCave : Node3D
{
    /// <summary>How far each worm is from the middle. The ones on the left look right, and the other way around.</summary>
    private static readonly float[] WormPlaces = [-1.5f, 1.5f, -2.7f, 2.7f, -3.9f, 3.9f];

    private static readonly Vector3 WormMiddle = new(0, 0.5f, 0);

    private readonly PosingWorm[] _worms = new PosingWorm[WormPlaces.Length];

    private readonly LavaSurface _lava = new();

    private Camera3D _camera = null!;
    private Lighting _lighting = null!;
    private Effects _effects = null!;

    /// <summary>How big everything is, in pixels for each Godot unit. A worm is one unit tall.</summary>
    [Export] public float PixelsPerUnit { get; set; } = 145;

    /// <summary>How far the ground is above the middle of the window, in pixels.</summary>
    [Export] public float GroundAboveMiddle { get; set; } = 6;

    public override void _Ready()
    {
        _camera = GetNode<Camera3D>("Camera3D");
        _lighting = GetNode<Lighting>("Cave/Lighting");
        _effects = GetNode<Effects>("Cave/Effects");
        AddCave();

        // Each holds something else, and it is different every time the menu opens.
        var weapons = Weapon.All.ToArray();
        Random.Shared.Shuffle(weapons);
        for (var i = 0; i < _worms.Length; i++)
        {
            var place = WormPlaces[i];
            _worms[i] = new PosingWorm(weapons[i], facesRight: place < 0)
            {
                Position = new Vector3(place, 0, 0),
            };
            GetNode("Worms").AddChild(_worms[i]);
        }

        ShowLooks();
    }

    private void AddCave()
    {
        var terrain = MenuTerrain.Create();
        var cave = GetNode<Node3D>("Cave");
        cave.Position = new Vector3(-MenuTerrain.Width / 2, MenuTerrain.GroundY, 0) * WorldSpace.CellSize;
        cave.GetNode<TerrainView>("TerrainView").Start(terrain);
        cave.GetNode<BackWall>("BackWall").Build(MenuTerrain.Width, MenuTerrain.Height);
        AddLiquid(new LiquidView(Cell.Water, "res://water.gdshader"));
        AddLiquid(new LiquidView(Cell.Lava, "res://lava.gdshader"));
        _lava.Update(terrain, tick: 0);

        void AddLiquid(LiquidView liquid)
        {
            cave.AddChild(liquid);
            liquid.Start(terrain);
        }
    }

    public override void _PhysicsProcess(double delta) => _effects.AddLavaSparks(_lava);

    /// <summary>Everything keeps its size when the window changes, so the worms stay above the buttons.</summary>
    public override void _Process(double delta)
    {
        var height = GetViewport().GetVisibleRect().Size.Y / PixelsPerUnit;
        var distance = height / 2 / Mathf.Tan(Mathf.DegToRad(_camera.Fov / 2));
        _camera.Position = new Vector3(0, -GroundAboveMiddle / PixelsPerUnit, distance);
    }

    public void ShowLooks()
    {
        foreach (var worm in _worms)
        {
            worm.Hide();
        }

        var players = GameSettings.Players;
        for (var player = 0; player < players.Length; player++)
        {
            // Teams face each other, and the others take turns on both sides.
            var team = players[player].TeamIndex;
            var place = GameSettings.HasTeams
                ? team + 2 * players.Take(player).Count(other => other.TeamIndex == team)
                : player;
            _worms[place].Show();
            _worms[place].SetLooks(players[player]);
            Lighting.AddWorm(_worms[place]);
        }

        var cave = GetNode<Node3D>("Cave").Position;
        _lighting.ShowCave(_worms.Where(worm => worm.Visible).Select(worm => worm.Position + WormMiddle - cave), _lava);
    }
}
