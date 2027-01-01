namespace Liero.Core;

/// <summary>
/// Turns small pools of lava into dirt when they have been still for a while, since they hurt but are hard to see.
/// </summary>
internal sealed class Cooling
{
    private const int TicksToCool = 5 * World.TicksPerSecond;

    /// <summary>A pool with more cells than this stays, unless it is thin everywhere.</summary>
    private const int MostCells = 60;

    private readonly Terrain _terrain;

    /// <summary>When lava in each cell, or something next to it, has changed.</summary>
    private readonly int[] _changedAt;
    private readonly Queue<(int Tick, int Place)> _changes = [];

    /// <summary>The search that found each cell last, and the latest step where it was found to be in a large pool.</summary>
    private readonly int[] _foundIn;
    private readonly int[] _largeIn;
    private readonly List<int> _pool = [];
    private int _search;
    private int _step;
    private int _tick;

    public Cooling(Terrain terrain)
    {
        _terrain = terrain;
        _changedAt = new int[terrain.Width * terrain.Height];
        _foundIn = new int[_changedAt.Length];
        _largeIn = new int[_changedAt.Length];
        Array.Fill(_changedAt, -1);
        for (var place = 0; place < _changedAt.Length; place++)
        {
            NoteChange(place);
        }

        terrain.Changed += NoteChangeAround;
    }

    /// <summary>Cools all small pools on a new map at once.</summary>
    public static void CoolAll(Terrain terrain)
    {
        var cooling = new Cooling(terrain);
        cooling.Step(TicksToCool, (_, _) => false);
        terrain.Changed -= cooling.NoteChangeAround;
    }

    /// <param name="isTaken">Whether something is in this cell, so it can not become dirt yet.</param>
    public void Step(int tick, Func<int, int, bool> isTaken)
    {
        _tick = tick;
        _step++;
        while (_changes.TryPeek(out var change) && change.Tick <= tick - TicksToCool)
        {
            _changes.Dequeue();

            // If a part of the pool has changed later, that change comes later in the queue.
            if (_changedAt[change.Place] == change.Tick
                && FindSmallPool(change.Place)
                && _pool.All(place => _changedAt[place] <= tick - TicksToCool))
            {
                Cool(isTaken);
            }
        }
    }

    private void Cool(Func<int, int, bool> isTaken)
    {
        foreach (var place in _pool)
        {
            var (x, y) = (place % _terrain.Width, place / _terrain.Width);
            if (isTaken(x, y))
            {
                NoteChange(place);
            }
            else
            {
                _terrain[x, y] = Cell.Dirt;
            }
        }
    }

    /// <summary>Finds the lava that is connected to this cell. Gives up and returns false as soon as it is too much.</summary>
    private bool FindSmallPool(int start)
    {
        _pool.Clear();
        _search++;
        var isLarge = false;
        var isDeep = false;
        Visit(start);
        for (var i = 0; i < _pool.Count && !isLarge; i++)
        {
            var place = _pool[i];
            var (x, y) = (place % _terrain.Width, place / _terrain.Width);
            isDeep |= IsLava(x, y + 1) && IsLava(x, y + 2) && IsLava(x, y + 3);
            if (x > 0) Visit(place - 1);
            if (x < _terrain.Width - 1) Visit(place + 1);
            if (y > 0) Visit(place - _terrain.Width);
            if (y < _terrain.Height - 1) Visit(place + _terrain.Width);
            isLarge |= isDeep && _pool.Count > MostCells;
        }

        if (isLarge)
        {
            // So the rest of the pool is quick to check.
            foreach (var place in _pool)
            {
                _largeIn[place] = _step;
            }
        }

        return !isLarge && _pool.Count > 0;

        void Visit(int place)
        {
            if (_foundIn[place] == _search || !IsLava(place % _terrain.Width, place / _terrain.Width))
            {
                return;
            }

            _foundIn[place] = _search;
            _pool.Add(place);
            isLarge |= _largeIn[place] == _step;
        }
    }

    private bool IsLava(int x, int y) => _terrain[x, y] == Cell.Lava;

    private void NoteChangeAround(int x, int y)
    {
        var place = y * _terrain.Width + x;
        NoteChange(place);
        if (x > 0) NoteChange(place - 1);
        if (x < _terrain.Width - 1) NoteChange(place + 1);
        if (y > 0) NoteChange(place - _terrain.Width);
        if (y < _terrain.Height - 1) NoteChange(place + _terrain.Width);
    }

    private void NoteChange(int place)
    {
        if (_changedAt[place] != _tick && _terrain.Cells[place] == Cell.Lava)
        {
            _changedAt[place] = _tick;
            _changes.Enqueue((_tick, place));
        }
    }
}
