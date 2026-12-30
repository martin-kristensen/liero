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
    // In cells. It is wider and taller than most windows, so its edges are not seen.
    private const int Width = 300;
    private const int Height = 160;
    private const int GroundY = Height / 2;

    /// <summary>The ground is flat this far to each side of the middle, where the worms stand.</summary>
    private const int FlatPart = 24;

    /// <summary>How many cells it is from the middle to where the roof meets the ground.</summary>
    private const int CaveReach = 58;

    private const int CaveHeight = 25;

    /// <summary>How far each worm is from the middle. The ones on the left look right, and the other way around.</summary>
    private static readonly float[] WormPlaces = [-1.5f, 1.5f, -2.7f, 2.7f, -3.9f, 3.9f];

    private static readonly FastNoiseLite Bumps = new() { Seed = 5, Frequency = 0.05f };

    private readonly PosingWorm[] _worms = new PosingWorm[WormPlaces.Length];

    private Camera3D _camera = null!;

    /// <summary>How big everything is, in pixels for each Godot unit. A worm is one unit tall.</summary>
    [Export] public float PixelsPerUnit { get; set; } = 145;

    /// <summary>How far the ground is above the middle of the window, in pixels.</summary>
    [Export] public float GroundAboveMiddle { get; set; } = 6;

    public override void _Ready()
    {
        _camera = GetNode<Camera3D>("Camera3D");
        var cave = GetNode<Node3D>("Cave");
        cave.Position = new Vector3(-Width / 2, GroundY, 0) * WorldSpace.CellSize;
        cave.GetNode<TerrainView>("TerrainView").ShowTerrain(CreateTerrain());
        cave.GetNode<BackWall>("BackWall").Build(Width, Height);

        for (var i = 0; i < _worms.Length; i++)
        {
            var place = WormPlaces[i];
            _worms[i] = new PosingWorm(Weapon.Bazooka, facesRight: place < 0)
            {
                Position = new Vector3(place, 0, 0),
            };
            GetNode("Worms").AddChild(_worms[i]);
        }

        ShowLooks();
    }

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
        }
    }

    private static Terrain CreateTerrain()
    {
        var terrain = new Terrain(Width, Height, Cell.Dirt);
        for (var x = 0; x < Width; x++)
        {
            var fromMiddle = Mathf.Abs(x - Width / 2);
            var side = Mathf.Max(0, fromMiddle - FlatPart);
            var ground = GroundY - (int)(side * (0.15f + 0.5f * Bumps.GetNoise2D(x, 0)));

            // An arch, with some bumps in it.
            var reach = Mathf.Min(1, fromMiddle / (float)CaveReach);
            var arch = CaveHeight * Mathf.Sqrt(1 - reach * reach);
            var roof = GroundY - (int)(arch + 5 * Bumps.GetNoise2D(x, 100));
            for (var y = roof; y < ground && reach < 1; y++)
            {
                terrain[x, y] = Cell.Air;
            }
        }

        // Rocks where neither the title nor the buttons cover them.
        terrain.Fill(Width / 2 - 34, GroundY + 11, 4, Cell.Rock);
        terrain.Fill(Width / 2 + 37, GroundY + 17, 5, Cell.Rock);
        terrain.Fill(Width / 2 + 31, GroundY + 5, 2, Cell.Rock);
        terrain.Fill(Width / 2 - 40, GroundY + 21, 3, Cell.Rock);
        return terrain;
    }
}
