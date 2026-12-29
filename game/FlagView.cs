using System.Linq;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>Draws a flag in the color of its owner, and the platform it belongs on, which stays when it is taken.</summary>
public partial class FlagView : Node3D
{
    private const float Cell = WorldSpace.CellSize;
    private const float PoleHeight = 14 * Cell;
    private const float ClothWidth = 9 * Cell;
    private const float ClothHeight = 6 * Cell;
    private const int ClothPieces = 5;
    private const float WaveSize = 0.09f;
    private const float WaveSpeed = 6;

    /// <summary>In the middle of the ground, so worms run in front of it.</summary>
    private const float Depth = -0.75f;

    /// <summary>On the back of a worm, it leans backwards.</summary>
    private const float CarriedLean = 20;

    private static readonly Color PoleColor = new(0.85f, 0.8f, 0.7f);
    private static readonly Color StoneColor = new(0.5f, 0.5f, 0.55f);

    private readonly Node3D _flag = new();
    private readonly MeshInstance3D[] _cloth = new MeshInstance3D[ClothPieces];
    private Worm? _carrier;
    private bool _wasHome = true;
    private bool _facesRight = true;
    private double _time;

    /// <param name="flag">Only where it belongs is used.</param>
    public FlagView(Flag flag, Color color)
    {
        var home = WorldSpace.ToGodot(flag.Home);
        var width = (float)Flag.PlatformWidth / Units.PerCell * Cell;

        // A little bigger than the rock inside it, so it covers it.
        AddBox(this, home + new Vector3(0, -1.5f * Cell, Depth), new Vector3(width + 0.04f, 3 * Cell + 0.04f, 1.56f), color);
        AddBox(this, home + new Vector3(0, -4.5f * Cell, Depth), new Vector3(width + 0.02f, 3 * Cell, 1.53f), StoneColor);

        AddChild(_flag);
        AddBox(_flag, new Vector3(0, PoleHeight / 2, 0), new Vector3(Cell, PoleHeight, Cell), PoleColor);
        for (var i = 0; i < ClothPieces; i++)
        {
            var place = new Vector3((i + 0.5f) * ClothWidth / ClothPieces + Cell / 2, PoleHeight - ClothHeight / 2, 0);
            var size = new Vector3(ClothWidth / ClothPieces, ClothHeight, Cell / 2);
            _cloth[i] = AddBox(_flag, place, size, i % 2 == 0 ? color : color.Lightened(0.12f));
        }

        ShowFlag(flag);
    }

    public void ShowFlag(Flag flag)
    {
        var isMoved = flag.Carrier != _carrier || flag.IsHome != _wasHome;
        _carrier = flag.Carrier;
        _wasHome = flag.IsHome;
        var position = WorldSpace.ToGodot(flag.Position);
        if (flag.Carrier is { } carrier)
        {
            // It flies out behind the worm.
            isMoved |= carrier.FacesRight != _facesRight;
            _facesRight = carrier.FacesRight;
            var back = carrier.FacesRight ? -1 : 1;
            _flag.Position = position + new Vector3(back * 2 * Cell, 2 * Cell, WormView.ModelPlace.Z - 0.35f);
            _flag.RotationDegrees = new Vector3(0, carrier.FacesRight ? 180 : 0, -CarriedLean);
        }
        else
        {
            _flag.Position = position + new Vector3(0, 0, Depth);
            _flag.RotationDegrees = new Vector3(0, 0, flag.IsHome ? 0 : -CarriedLean);
        }

        if (isMoved && IsInsideTree())
        {
            // Appear at the new place, instead of sliding over from the old one.
            _flag.ResetPhysicsInterpolation();
        }
    }

    public override void _Process(double delta)
    {
        _time += delta;
        foreach (var (piece, i) in _cloth.Select((piece, i) => (piece, i)))
        {
            // More further out, since the pole holds the other end.
            var wave = Mathf.Sin((float)_time * WaveSpeed - i * 1.1f) * WaveSize * (i + 1) / ClothPieces;
            piece.Position = piece.Position with { Y = PoleHeight - ClothHeight / 2 + wave };
        }
    }

    private static MeshInstance3D AddBox(Node parent, Vector3 middle, Vector3 size, Color color)
    {
        var box = new MeshInstance3D
        {
            Position = middle,
            Mesh = new BoxMesh { Size = size },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = color, Roughness = 0.8f },
        };
        parent.AddChild(box);
        return box;
    }
}
