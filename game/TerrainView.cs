using System.Collections.Generic;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>Draws the terrain as blocks, with one mesh per chunk. Only changed chunks are rebuilt.</summary>
public partial class TerrainView : Node3D
{
    private const float Size = WorldSpace.CellSize;
    private const float Depth = 1.5f;
    private const float MaxBladeHeight = 0.14f;

    public static readonly StandardMaterial3D Material = new()
    {
        VertexColorUseAsAlbedo = true,
        VertexColorIsSrgb = true,
        Roughness = 1,
    };

    /// <summary>What cells looked like before they changed, with the newest change on top.</summary>
    private readonly Stack<Change> _changes = [];

    /// <summary>Used again for each chunk, since sand can change many of them all the time.</summary>
    private readonly MeshBuilder _mesh = new();

    private Terrain? _terrain;
    private int _tick;
    private TerrainColors _colors = null!;
    private Foliage _foliage = null!;
    private MeshInstance3D[,] _chunks = new MeshInstance3D[0, 0];
    private int[,] _drawnRevisions = new int[0, 0];

    /// <summary>For a new map.</summary>
    public void Start(Terrain terrain)
    {
        _terrain = terrain;
        _colors = new TerrainColors(terrain);
        _foliage = new Foliage(terrain, _colors);
        _changes.Clear();
        CreateChunks(terrain);
        _tick = 0;
        ShowChanges();
    }

    /// <summary>The world has moved on. What is different shows in the next picture, also when it moves many ticks until then.</summary>
    public void MoveTo(int tick) => _tick = tick;

    public override void _Process(double delta)
    {
        if (_terrain != null)
        {
            ShowChanges();
        }
    }

    /// <summary>
    /// Jumps to another tick of the same round. If it is earlier, the grass, plants and blood that were lost since then come back.
    /// </summary>
    /// <param name="terrain">The same map as it was then.</param>
    public void JumpTo(Terrain terrain, int tick)
    {
        _terrain = terrain;
        _tick = tick;
        while (_changes.TryPeek(out var change) && change.Tick > tick)
        {
            _changes.Pop();
            _colors.Restore(change.X, change.Y, change.Stain, change.HadGrass);
            _foliage.Restore(change.X, change.Y, change.HadPlant);
            _drawnRevisions[change.X / Terrain.ChunkSize, change.Y / Terrain.ChunkSize] = -1;
        }

        ShowChanges();
    }

    /// <summary>Draws the parts of the map that are different since the last time.</summary>
    private void ShowChanges()
    {
        var terrain = _terrain!;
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

        Remember(x, y);
        _colors.Stain(x, y, color);
        _drawnRevisions[x / Terrain.ChunkSize, y / Terrain.ChunkSize] = -1;
    }

    private void Remember(int x, int y) => _changes.Push(new Change(
        _tick, x, y, _colors.StainOn(x, y), _colors.HasGrassOnTop(x, y), _foliage.HasPlant(x, y)));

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
        _mesh.Clear();
        var startX = chunkX * Terrain.ChunkSize;
        var startY = chunkY * Terrain.ChunkSize;

        for (var y = startY; y < Mathf.Min(startY + Terrain.ChunkSize, terrain.Height); y++)
        {
            for (var x = startX; x < Mathf.Min(startX + Terrain.ChunkSize, terrain.Width); x++)
            {
                if (terrain.IsSolid(x, y))
                {
                    AddCell(_mesh, terrain, x, y);
                }
                else if (_colors.HasGrassOnTop(x, y) || _colors.StainOn(x, y) != null || _foliage.HasPlant(x, y))
                {
                    Remember(x, y);
                    _colors.Clear(x, y);
                    _foliage.Remove(x, y);
                }
            }
        }

        return _mesh.Build(Material);
    }

    /// <summary>Adds the front of a cell, plus each side that faces open air.</summary>
    private void AddCell(MeshBuilder mesh, Terrain terrain, int x, int y)
    {
        var color = _colors.ColorOf(terrain[x, y], x, y);
        var topLeft = new Vector3(x * Size, -y * Size, 0);
        var right = new Vector3(Size, 0, 0);
        var down = new Vector3(0, -Size, 0);
        var back = new Vector3(0, 0, -Depth);

        mesh.AddQuad(topLeft, right, down, Vector3.Back, color);
        if (!terrain.IsSolid(x, y - 1)) mesh.AddQuad(topLeft + back, right, -back, Vector3.Up, color);
        if (!terrain.IsSolid(x, y + 1)) mesh.AddQuad(topLeft + down, right, back, Vector3.Down, color);
        if (!terrain.IsSolid(x - 1, y)) mesh.AddQuad(topLeft + back, -back, down, Vector3.Left, color);
        if (!terrain.IsSolid(x + 1, y)) mesh.AddQuad(topLeft + right, back, down, Vector3.Right, color);
        if (_colors.HasGrassOnTop(x, y) && !terrain.IsSolid(x, y - 1)) AddBladeOfGrass(mesh, topLeft, color, TerrainColors.Random(x, y));
        _foliage.AddTo(mesh, terrain, x, y, topLeft);
    }

    private static void AddBladeOfGrass(MeshBuilder mesh, Vector3 ground, Color color, float random)
    {
        var up = new Vector3(0, random * MaxBladeHeight, 0);
        var width = new Vector3(Size * 0.6f, 0, 0);
        mesh.AddQuad(ground + up, width, -up, Vector3.Back, color.Lightened(0.15f));
    }

    private readonly record struct Change(int Tick, int X, int Y, Color? Stain, bool HadGrass, bool HadPlant);
}
