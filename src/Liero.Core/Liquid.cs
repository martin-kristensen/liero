namespace Liero.Core;

/// <summary>
/// Makes the water or the lava on a map flow down and spread out until its surface is level. Each cell of it looks for
/// its own way, and now and then whole pools are made level, also where it has to rise on the other side of a wall.
/// </summary>
internal sealed class Liquid
{
    /// <summary>How many cells to the side it can feel a drop, or is pushed by what is above it.</summary>
    private const int Reach = 24;

    /// <summary>Cells per step along the ground.</summary>
    private const int FlowSpeed = 2;

    /// <summary>Steps between making pools level.</summary>
    private const int LevelDelay = 6;

    private readonly Terrain _terrain;
    private readonly Cell _kind;
    private readonly int _delay;
    private readonly CellQueue _queue;

    /// <summary>The places where it has come to rest since the pools were made level.</summary>
    private readonly List<int> _rested = [];

    /// <summary>When each cell was last found in a pool, so none is counted twice.</summary>
    private readonly int[] _foundIn;
    private readonly List<int> _pool = [];
    private readonly List<int> _surface = [];
    private int _search;

    /// <param name="kind">Water or lava.</param>
    /// <param name="delay">Ticks for each step. The more, the thicker it is.</param>
    public Liquid(Terrain terrain, Cell kind, int delay)
    {
        _terrain = terrain;
        _kind = kind;
        _delay = delay;
        _queue = new CellQueue(terrain.Width, terrain.Height);
        _foundIn = new int[terrain.Width * terrain.Height];
        for (var y = 0; y < terrain.Height; y++)
        {
            for (var x = 0; x < terrain.Width; x++)
            {
                Wake(x, y);
            }
        }

        terrain.Changed += WakeAround;
    }

    /// <summary>Whether all of it lies still.</summary>
    public bool IsStill => _queue.IsEmpty && _rested.Count == 0;

    /// <summary>Lets it flow for one tick.</summary>
    public void Step(int tick)
    {
        if (tick % _delay != 0)
        {
            return;
        }

        _queue.Visit((x, y) => Flow(x, y, tick));
        if (tick / _delay % LevelDelay == 0 && _rested.Count > 0)
        {
            LevelPools();
        }
    }

    /// <summary>Stops following the map.</summary>
    public void Stop() => _terrain.Changed -= WakeAround;

    private void Flow(int x, int y, int tick)
    {
        if (_terrain[x, y] != _kind)
        {
            return;
        }

        if (IsOpen(x, y + 1))
        {
            Move(x, y, x, y + 1);
            return;
        }

        var first = (CellQueue.Hash(x, y, tick) & 1) == 0 ? -1 : 1;
        var isPushed = _terrain[x, y - 1] == _kind;
        var (way, other) = (FindWay(x, y, first, isPushed), FindWay(x, y, -first, isPushed));
        if (way == null || Math.Abs(other ?? int.MaxValue) < Math.Abs(way.Value))
        {
            way = other;
        }

        if (way is not { } distance)
        {
            _rested.Add(y * _terrain.Width + x);
        }
        else if (isPushed)
        {
            Move(x, y, x + distance, y);
        }
        else if (Math.Abs(distance) == 1)
        {
            Move(x, y, x + distance, y + 1);
        }
        else
        {
            Move(x, y, x + Math.Clamp(distance, -FlowSpeed, FlowSpeed), y);
        }
    }

    /// <summary>
    /// How far to this side there is a drop. A cell with more of it above is pushed, so for that, any open cell will do.
    /// </summary>
    private int? FindWay(int x, int y, int side, bool isPushed)
    {
        for (var distance = side; Math.Abs(distance) <= Reach; distance += side)
        {
            var isOpen = IsOpen(x + distance, y);
            if (isOpen && (isPushed || IsOpen(x + distance, y + 1)))
            {
                return distance;
            }

            if (!isOpen && !(isPushed && _terrain[x + distance, y] == _kind))
            {
                return null;
            }
        }

        return null;
    }

    private void Move(int fromX, int fromY, int toX, int toY)
    {
        _terrain[fromX, fromY] = Cell.Air;
        _terrain[toX, toY] = _kind;
    }

    private void LevelPools()
    {
        _search++;
        foreach (var start in _rested)
        {
            if (_foundIn[start] != _search && _terrain[start % _terrain.Width, start / _terrain.Width] == _kind)
            {
                FindPool(start);
                MakeLevel();
            }
        }

        _rested.Clear();
    }

    /// <summary>Finds all of it that is connected to this cell, and which of it has open air above it.</summary>
    private void FindPool(int start)
    {
        var width = _terrain.Width;
        var cells = _terrain.Cells;
        _pool.Clear();
        _surface.Clear();
        _foundIn[start] = _search;
        _pool.Add(start);
        for (var i = 0; i < _pool.Count; i++)
        {
            var place = _pool[i];

            // The edge of the map is rock, except in some small test maps.
            var x = place % width;
            if (place >= width)
            {
                Visit(place - width, cells);
                if (cells[place - width] == Cell.Air)
                {
                    _surface.Add(place);
                }
            }

            if (x > 0) Visit(place - 1, cells);
            if (x < width - 1) Visit(place + 1, cells);
            if (place + width < cells.Length) Visit(place + width, cells);
        }

        void Visit(int place, ReadOnlySpan<Cell> cells)
        {
            if (cells[place] == _kind && _foundIn[place] != _search)
            {
                _foundIn[place] = _search;
                _pool.Add(place);
            }
        }
    }

    /// <summary>Moves some of the highest cells in the pool to where the surface is lowest.</summary>
    private void MakeLevel()
    {
        // Sorted by height, since the places are counted row by row.
        _surface.Sort();
        var width = _terrain.Width;
        var most = 4 + _surface.Count / 4;
        for (var i = 0; i < Math.Min(most, _surface.Count / 2); i++)
        {
            var (high, low) = (_surface[i], _surface[^(i + 1)] - width);
            if (low / width <= high / width)
            {
                return;
            }

            Move(high % width, high / width, low % width, low / width);
        }
    }

    private bool IsOpen(int x, int y) => _terrain[x, y] == Cell.Air;

    /// <summary>A cell has changed, so what is in it or next to it may flow.</summary>
    private void WakeAround(int x, int y)
    {
        Wake(x, y);
        if (!IsOpen(x, y))
        {
            return;
        }

        for (var side = -1; side <= 1; side++)
        {
            Wake(x + side, y - 1);
            Wake(x + side, y);
        }

        Wake(x, y + 1);
        WakeAlong(x, y - 1, -1);
        WakeAlong(x, y - 1, 1);
    }

    /// <summary>What lies further away feels a new drop too, or a thin layer would be left.</summary>
    private void WakeAlong(int x, int y, int side)
    {
        for (var distance = 1; distance <= Reach && IsOpen(x + side * (distance - 1), y); distance++)
        {
            Wake(x + side * distance, y);
        }
    }

    private void Wake(int x, int y)
    {
        if (_terrain[x, y] == _kind)
        {
            _queue.Add(x, y);
        }
    }
}
