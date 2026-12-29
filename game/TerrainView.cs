using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>Draws the terrain as blocks, with one mesh per chunk. Only changed chunks are rebuilt.</summary>
public partial class TerrainView : Node3D
{
    private const float Size = WorldSpace.CellSize;
    private const float Depth = 1.5f;
    private const float MaxBladeHeight = 0.14f;

    private readonly StandardMaterial3D _material = new()
    {
        VertexColorUseAsAlbedo = true,
        VertexColorIsSrgb = true,
        Roughness = 1,
    };

    private Terrain? _terrain;
    private TerrainColors _colors = null!;
    private Foliage _foliage = null!;
    private MeshInstance3D[,] _chunks = new MeshInstance3D[0, 0];
    private int[,] _drawnRevisions = new int[0, 0];

    public void ShowTerrain(Terrain terrain)
    {
        if (_terrain != terrain)
        {
            _terrain = terrain;
            _colors = new TerrainColors(terrain);
            _foliage = new Foliage(terrain, _colors);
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

    /// <summary>Colors a cell of ground until it is destroyed. It shows the next time the terrain is shown.</summary>
    public void Stain(int x, int y, Color color)
    {
        if (_terrain == null || !_terrain.IsSolid(x, y) || x < 0 || y < 0 || x >= _terrain.Width || y >= _terrain.Height)
        {
            return;
        }

        _colors.Stain(x, y, color);
        _drawnRevisions[x / Terrain.ChunkSize, y / Terrain.ChunkSize] = -1;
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
                else
                {
                    _colors.Clear(x, y);
                    _foliage.Remove(x, y);
                }
            }
        }

        return mesh.Build(_material);
    }

    /// <summary>Adds the front of a cell, plus each side that faces open air.</summary>
    private void AddCell(MeshBuilder mesh, Terrain terrain, int x, int y)
    {
        var color = _colors[x, y];
        var topLeft = new Vector3(x * Size, -y * Size, 0);
        var right = new Vector3(Size, 0, 0);
        var down = new Vector3(0, -Size, 0);
        var back = new Vector3(0, 0, -Depth);

        mesh.AddQuad(topLeft, right, down, Vector3.Back, color);
        if (!terrain.IsSolid(x, y - 1)) mesh.AddQuad(topLeft + back, right, -back, Vector3.Up, color);
        if (!terrain.IsSolid(x, y + 1)) mesh.AddQuad(topLeft + down, right, back, Vector3.Down, color);
        if (!terrain.IsSolid(x - 1, y)) mesh.AddQuad(topLeft + back, -back, down, Vector3.Left, color);
        if (!terrain.IsSolid(x + 1, y)) mesh.AddQuad(topLeft + right, back, down, Vector3.Right, color);
        if (_colors.HasGrassOnTop(x, y)) AddBladeOfGrass(mesh, topLeft, color, TerrainColors.Random(x, y));
        _foliage.AddTo(mesh, terrain, x, y, topLeft);
    }

    private static void AddBladeOfGrass(MeshBuilder mesh, Vector3 ground, Color color, float random)
    {
        var up = new Vector3(0, random * MaxBladeHeight, 0);
        var width = new Vector3(Size * 0.6f, 0, 0);
        mesh.AddQuad(ground + up, width, -up, Vector3.Back, color.Lightened(0.15f));
    }
}
