namespace Liero.Core;

/// <summary>
/// The cells that may move, so the rest of the map costs no time. They are visited from the bottom up, so a cell makes
/// room for the one above it.
/// </summary>
internal sealed class CellQueue
{
    private readonly int _width;

    /// <summary>The places for each row. What is added to the current row, or one below it, waits for the next step.</summary>
    private readonly List<int>[] _rows;
    private readonly List<int>[] _nextRows;
    private readonly bool[] _isWaiting;

    /// <summary>The row that is visited now, or above the map between two steps.</summary>
    private int _row = -1;

    public CellQueue(int width, int height)
    {
        _width = width;
        _rows = CreateRows(height);
        _nextRows = CreateRows(height);
        _isWaiting = new bool[width * height];
    }

    public bool IsEmpty => _nextRows.All(row => row.Count == 0);

    public void Add(int x, int y)
    {
        var place = y * _width + x;
        if (!_isWaiting[place])
        {
            _isWaiting[place] = true;
            (y < _row ? _rows : _nextRows)[y].Add(x);
        }
    }

    public void Visit(Action<int, int> visit)
    {
        for (var y = 0; y < _rows.Length; y++)
        {
            (_rows[y], _nextRows[y]) = (_nextRows[y], _rows[y]);
        }

        for (_row = _rows.Length - 1; _row >= 0; _row--)
        {
            var row = _rows[_row];
            foreach (var x in row)
            {
                _isWaiting[_row * _width + x] = false;
                visit(x, _row);
            }

            row.Clear();
        }
    }

    /// <summary>Looks random, but is the same on all computers.</summary>
    public static uint Hash(int x, int y, int tick)
    {
        var hash = unchecked((uint)(x * 73856093) ^ (uint)(y * 19349663) ^ (uint)(tick * 83492791));
        hash = unchecked((hash ^ (hash >> 13)) * 1274126177);
        return hash ^ (hash >> 16);
    }

    private static List<int>[] CreateRows(int count) => [.. Enumerable.Range(0, count).Select(_ => new List<int>())];
}
