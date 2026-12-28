using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>The uneven cave wall seen through the tunnels. It is only for show and never changes.</summary>
public partial class BackWall : MeshInstance3D
{
    // Twice as big as the terrain's cells, and further away, so it is not mistaken for ground.
    private const float BlockSize = WorldSpace.CellSize * 2;
    private const int BlocksWide = MapGenerator.Width / 2;
    private const int BlocksHigh = MapGenerator.Height / 2;
    private const float NearestDepth = 1.5f;
    private const float Roughness = 1.6f;
    private const int Steps = 6;

    private static readonly Color NearColor = new(0.3f, 0.22f, 0.2f);
    private static readonly Color FarColor = new(0.13f, 0.11f, 0.15f);

    private static readonly FastNoiseLite Bumps = new() { Seed = 3, Frequency = 0.045f };

    public override void _Ready()
    {
        var mesh = new MeshBuilder();
        for (var y = 0; y < BlocksHigh; y++)
        {
            for (var x = 0; x < BlocksWide; x++)
            {
                AddBlock(mesh, x, y);
            }
        }

        Mesh = mesh.Build(new StandardMaterial3D
        {
            VertexColorUseAsAlbedo = true,
            VertexColorIsSrgb = true,
            Roughness = 1,
        });
    }

    /// <summary>Adds the front of a block, plus each side that sticks out from its neighbour.</summary>
    private static void AddBlock(MeshBuilder mesh, int x, int y)
    {
        var distance = Distance(x, y);
        var color = NearColor.Lerp(FarColor, distance).Darkened(TerrainColors.Random(x, y) * 0.15f);
        var topLeft = new Vector3(x * BlockSize, -y * BlockSize, -NearestDepth - distance * Roughness);
        var right = new Vector3(BlockSize, 0, 0);
        var down = new Vector3(0, -BlockSize, 0);

        Vector3 BackTo(int neighbourX, int neighbourY) =>
            new(0, 0, (distance - Distance(neighbourX, neighbourY)) * Roughness);

        mesh.AddQuad(topLeft, right, down, Vector3.Back, color);
        if (BackTo(x, y - 1) is { Z: < 0 } up) mesh.AddQuad(topLeft + up, right, -up, Vector3.Up, color);
        if (BackTo(x, y + 1) is { Z: < 0 } below) mesh.AddQuad(topLeft + down, right, below, Vector3.Down, color);
        if (BackTo(x - 1, y) is { Z: < 0 } left) mesh.AddQuad(topLeft + left, -left, down, Vector3.Left, color);
        if (BackTo(x + 1, y) is { Z: < 0 } side) mesh.AddQuad(topLeft + right, side, down, Vector3.Right, color);
    }

    /// <summary>From 0 (nearest) to 1 (furthest away), in a few clear steps.</summary>
    private static float Distance(int x, int y)
    {
        var bump = Mathf.Clamp(0.5f + Bumps.GetNoise2D(x, y), 0, 1);
        return Mathf.Round(bump * Steps) / Steps;
    }
}
