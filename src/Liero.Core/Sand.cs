namespace Liero.Core;

/// <summary>
/// Makes the sand on a map fall and slide, so it forms slopes instead of walls. Sand that has lost its support lets go
/// grain by grain, so a tunnel fills up slowly. Only sand that may move costs any time.
/// </summary>
public sealed class Sand
{
    /// <summary>Each tick, one in this many of the grains that can fall lets go.</summary>
    private const int TicksToLetGo = 16;

    private readonly Terrain _terrain;

    /// <summary>The places of grains to look at, for each row. What is found in a row below the current one waits for the next tick.</summary>
    private readonly List<int>[] _rows;
    private readonly List<int>[] _nextRows;
    private readonly bool[] _isWaiting;
    private readonly List<(int X, int Y)> _falling = [];

    /// <summary>The row that is looked at now, or below the map between two ticks.</summary>
    private int _row;

    public Sand(Terrain terrain)
    {
        _terrain = terrain;
        _rows = CreateRows(terrain.Height);
        _nextRows = CreateRows(terrain.Height);
        _isWaiting = new bool[terrain.Width * terrain.Height];
        _row = -1;
        for (var y = 0; y < terrain.Height; y++)
        {
            for (var x = 0; x < terrain.Width; x++)
            {
                Wake(x, y);
            }
        }

        terrain.SandMayFall += WakeAround;
    }

    /// <summary>The grains in the air. Nothing collides with them.</summary>
    public IReadOnlyList<(int X, int Y)> Falling => _falling;

    /// <summary>Moves the sand one tick, from the bottom up, so a grain makes room for the one above it.</summary>
    /// <param name="isTaken">Whether something is in this cell, so a grain there must not turn into solid ground.</param>
    public void Step(int tick, Func<int, int, bool> isTaken)
    {
        _falling.Clear();
        for (var y = 0; y < _rows.Length; y++)
        {
            (_rows[y], _nextRows[y]) = (_nextRows[y], _rows[y]);
        }

        for (_row = _rows.Length - 1; _row >= 0; _row--)
        {
            var row = _rows[_row];
            foreach (var x in row)
            {
                _isWaiting[_row * _terrain.Width + x] = false;
                MoveGrain(x, _row, tick, isTaken);
            }

            row.Clear();
        }
    }

    /// <summary>Lets all sand fall until it lies still, for a new map.</summary>
    public static void Settle(Terrain terrain)
    {
        var sand = new Sand(terrain);
        for (var tick = 0; sand._nextRows.Any(row => row.Count > 0); tick++)
        {
            sand.Step(tick, (_, _) => false);
        }

        terrain.SandMayFall -= sand.WakeAround;
    }

    private static List<int>[] CreateRows(int count) => [.. Enumerable.Range(0, count).Select(_ => new List<int>())];

    private void MoveGrain(int x, int y, int tick, Func<int, int, bool> isTaken)
    {
        var grain = _terrain[x, y];
        if (grain is not (Cell.Sand or Cell.FallingSand))
        {
            return;
        }

        var way = FindWayDown(x, y, tick);
        if (grain == Cell.Sand && way != null && !LetsGo(x, y, tick))
        {
            Wait(x, y);
        }
        else if (way is { } side)
        {
            _terrain[x, y] = Cell.Air;
            _terrain[x + side, y + 1] = Cell.FallingSand;
            _falling.Add((x + side, y + 1));
            Wait(x + side, y + 1);
        }
        else if (grain == Cell.FallingSand && isTaken(x, y))
        {
            _falling.Add((x, y));
            Wait(x, y);
        }
        else
        {
            _terrain[x, y] = Cell.Sand;
        }
    }

    /// <summary>How far to the side a grain goes when it falls, or null if it cannot.</summary>
    private int? FindWayDown(int x, int y, int tick)
    {
        if (_terrain[x, y + 1] == Cell.Air)
        {
            return 0;
        }

        // Not always the same side first, or all heaps would lean.
        var first = (Hash(x, y, tick) & 1) == 0 ? -1 : 1;
        return CanSlide(x, y, first) ? first : CanSlide(x, y, -first) ? -first : null;
    }

    private bool CanSlide(int x, int y, int side) =>
        _terrain[x + side, y] == Cell.Air && _terrain[x + side, y + 1] == Cell.Air;

    private static bool LetsGo(int x, int y, int tick) => (Hash(x, y, tick) >> 8) % TicksToLetGo == 0;

    /// <summary>Looks random, but is the same on all computers.</summary>
    private static uint Hash(int x, int y, int tick)
    {
        var hash = unchecked((uint)(x * 73856093) ^ (uint)(y * 19349663) ^ (uint)(tick * 83492791));
        hash = unchecked((hash ^ (hash >> 13)) * 1274126177);
        return hash ^ (hash >> 16);
    }

    /// <summary>A cell has changed, so the sand in it, above it or beside it may fall.</summary>
    private void WakeAround(int x, int y)
    {
        Wake(x, y);
        Wake(x - 1, y);
        Wake(x + 1, y);
        Wake(x - 1, y - 1);
        Wake(x, y - 1);
        Wake(x + 1, y - 1);
    }

    private void Wake(int x, int y)
    {
        if (_terrain[x, y] is Cell.Sand or Cell.FallingSand)
        {
            Wait(x, y);
        }
    }

    private void Wait(int x, int y)
    {
        var place = y * _terrain.Width + x;
        if (!_isWaiting[place])
        {
            _isWaiting[place] = true;
            (y < _row ? _rows : _nextRows)[y].Add(x);
        }
    }
}
