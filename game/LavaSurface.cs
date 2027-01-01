using System.Collections.Generic;
using System.Linq;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>Finds where lava can be seen from above, for the light and the sparks that come from it.</summary>
public sealed class LavaSurface
{
    /// <summary>The surface is split into pieces that are at most this many cells wide and high.</summary>
    private const int PieceSize = 24;

    private readonly List<Vector3> _pieces = [];
    private Row[] _rows = [];
    private Terrain? _terrain;

    /// <summary>The middle of each piece.</summary>
    public IReadOnlyList<Vector3> Pieces => _pieces;

    /// <summary>
    /// Looks at one row of pieces in each tick, since the whole map at once would be slow, and it is fine if the light is
    /// a little behind. A new map is looked at at once.
    /// </summary>
    public void Update(World world)
    {
        var terrain = world.Terrain;
        if (_terrain != terrain)
        {
            _terrain = terrain;
            _rows = [.. Enumerable.Range(0, (terrain.Height + PieceSize - 1) / PieceSize).Select(row => new Row(terrain, row * PieceSize))];
            CollectPieces();
            return;
        }

        if (_rows[world.Tick % _rows.Length].Update())
        {
            CollectPieces();
        }
    }

    private void CollectPieces()
    {
        _pieces.Clear();
        foreach (var row in _rows)
        {
            _pieces.AddRange(row.Pieces);
        }
    }

    private static Vector3? FindMiddle(Terrain terrain, int left, int top)
    {
        var (sum, count) = (Vector2I.Zero, 0);
        for (var y = top; y < top + PieceSize; y++)
        {
            for (var x = left; x < left + PieceSize; x++)
            {
                if (terrain[x, y] == Cell.Lava && terrain[x, y - 1] == Cell.Air)
                {
                    sum += new Vector2I(x, y);
                    count++;
                }
            }
        }

        return count == 0 ? null : new Vector3((float)sum.X / count, (float)-sum.Y / count, 0) * WorldSpace.CellSize;
    }

    /// <summary>The pieces next to each other, from one side of the map to the other.</summary>
    private sealed class Row
    {
        private readonly Terrain _terrain;
        private readonly int _top;
        private int _revision;

        public Row(Terrain terrain, int top)
        {
            (_terrain, _top) = (terrain, top);
            FindPieces();
        }

        public List<Vector3> Pieces { get; } = [];

        /// <summary>Whether there can be a change.</summary>
        public bool Update()
        {
            if (_terrain.LavaRevision == _revision)
            {
                return false;
            }

            FindPieces();
            return true;
        }

        private void FindPieces()
        {
            _revision = _terrain.LavaRevision;
            Pieces.Clear();
            for (var left = 0; left < _terrain.Width; left += PieceSize)
            {
                if (FindMiddle(_terrain, left, _top) is { } middle)
                {
                    Pieces.Add(middle);
                }
            }
        }
    }
}
