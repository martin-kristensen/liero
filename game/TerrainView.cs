using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>Draws the terrain as blocks, with one mesh per chunk. Only changed chunks are rebuilt.</summary>
public partial class TerrainView : Node3D
{
    private const float Size = WorldSpace.CellSize;
    private const float Depth = 1.5f;

    private static readonly Color DirtColor = new(0.55f, 0.35f, 0.2f);
    private static readonly Color RockColor = new(0.5f, 0.52f, 0.56f);

    private readonly StandardMaterial3D _material = new()
    {
        VertexColorUseAsAlbedo = true,
        VertexColorIsSrgb = true,
        Roughness = 1,
    };

    private Terrain? _terrain;
    private MeshInstance3D[,] _chunks = new MeshInstance3D[0, 0];
    private int[,] _drawnRevisions = new int[0, 0];

    public void ShowTerrain(Terrain terrain)
    {
        if (_terrain != terrain)
        {
            _terrain = terrain;
            CreateChunks(terrain);
        }

        for (var chunkY = 0; chunkY < terrain.ChunksHigh; chunkY++)
        {
            for (var chunkX = 0; chunkX < terrain.ChunksWide; chunkX++)
            {
                var revision = terrain.ChunkRevision(chunkX, chunkY);
                if (_drawnRevisions[chunkX, chunkY] != revision)
                {
                    _drawnRevisions[chunkX, chunkY] = revision;
                    _chunks[chunkX, chunkY].Mesh = BuildMesh(terrain, chunkX, chunkY);
                }
            }
        }
    }

    /// <summary>Starts over with empty chunks, for the first map or a new one.</summary>
    private void CreateChunks(Terrain terrain)
    {
        foreach (var chunk in _chunks)
        {
            chunk.QueueFree();
        }

        _chunks = new MeshInstance3D[terrain.ChunksWide, terrain.ChunksHigh];
        _drawnRevisions = new int[terrain.ChunksWide, terrain.ChunksHigh];

        for (var chunkY = 0; chunkY < terrain.ChunksHigh; chunkY++)
        {
            for (var chunkX = 0; chunkX < terrain.ChunksWide; chunkX++)
            {
                _drawnRevisions[chunkX, chunkY] = -1;
                _chunks[chunkX, chunkY] = new MeshInstance3D();
                AddChild(_chunks[chunkX, chunkY]);
            }
        }
    }

    private ArrayMesh? BuildMesh(Terrain terrain, int chunkX, int chunkY)
    {
        var mesh = new MeshBuilder();
        var startX = chunkX * Terrain.ChunkSize;
        var startY = chunkY * Terrain.ChunkSize;

        for (var y = startY; y < Mathf.Min(startY + Terrain.ChunkSize, terrain.Height); y++)
        {
            for (var x = startX; x < Mathf.Min(startX + Terrain.ChunkSize, terrain.Width); x++)
            {
                if (terrain.IsSolid(x, y))
                {
                    AddCell(mesh, terrain, x, y);
                }
            }
        }

        return mesh.Build(_material);
    }

    /// <summary>Adds the front of a cell, plus each side that faces open air.</summary>
    private static void AddCell(MeshBuilder mesh, Terrain terrain, int x, int y)
    {
        var color = CellColor(terrain[x, y], x, y);
        var topLeft = new Vector3(x * Size, -y * Size, 0);
        var right = new Vector3(Size, 0, 0);
        var down = new Vector3(0, -Size, 0);
        var back = new Vector3(0, 0, -Depth);

        mesh.AddQuad(topLeft, right, down, Vector3.Back, color);
        if (!terrain.IsSolid(x, y - 1)) mesh.AddQuad(topLeft + back, right, -back, Vector3.Up, color);
        if (!terrain.IsSolid(x, y + 1)) mesh.AddQuad(topLeft + down, right, back, Vector3.Down, color);
        if (!terrain.IsSolid(x - 1, y)) mesh.AddQuad(topLeft + back, -back, down, Vector3.Left, color);
        if (!terrain.IsSolid(x + 1, y)) mesh.AddQuad(topLeft + right, back, down, Vector3.Right, color);
    }

    /// <summary>Gives each cell a slightly different shade, so single blocks can be seen.</summary>
    private static Color CellColor(Cell cell, int x, int y)
    {
        var hash = unchecked((uint)(x * 73856093) ^ (uint)(y * 19349663));
        hash = unchecked((hash ^ (hash >> 13)) * 1274126177);
        var noise = hash >> 28;
        return (cell == Cell.Rock ? RockColor : DirtColor).Darkened(noise / 15f * 0.2f);
    }
}
