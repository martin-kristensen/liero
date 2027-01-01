namespace Liero.Core;

/// <summary>Turns water that touches lava into steam. The lava stays, and no rock is made, so nobody can get locked in.</summary>
internal sealed class Evaporation
{
    /// <summary>The steam from a square of this many cells is told about in one event.</summary>
    private const int PuffSize = 10;

    private static readonly (int X, int Y)[] Sides = [(0, -1), (-1, 0), (1, 0), (0, 1)];

    private readonly Terrain _terrain;
    private readonly int _ticksToBoil;
    private readonly bool[] _isBoiling;
    private List<(int X, int Y)> _boiling = [];
    private List<(int X, int Y)> _next = [];

    /// <param name="ticksToBoil">Each tick, one in this many of the cells of water next to lava is gone.</param>
    public Evaporation(Terrain terrain, int ticksToBoil)
    {
        _terrain = terrain;
        _ticksToBoil = ticksToBoil;
        _isBoiling = new bool[terrain.Width * terrain.Height];
        for (var y = 0; y < terrain.Height; y++)
        {
            for (var x = 0; x < terrain.Width; x++)
            {
                Heat(x, y);
            }
        }

        terrain.Changed += HeatAround;
    }

    public bool IsOver => _next.Count == 0;

    /// <param name="events">Gets one event for each puff of steam.</param>
    public void Step(int tick, List<GameEvent> events)
    {
        if (IsOver)
        {
            return;
        }

        (_boiling, _next) = (_next, _boiling);
        var puffs = new Dictionary<(int X, int Y), int>();
        foreach (var (x, y) in _boiling)
        {
            _isBoiling[y * _terrain.Width + x] = false;
            if (!IsHeated(x, y))
            {
                continue;
            }

            if (CellQueue.Hash(x, y, tick) % _ticksToBoil != 0)
            {
                Heat(x, y);
                continue;
            }

            _terrain[x, y] = Cell.Air;
            var puff = (x / PuffSize, y / PuffSize);
            puffs[puff] = puffs.GetValueOrDefault(puff) + 1;
        }

        _boiling.Clear();
        events.AddRange(puffs.Select(puff => new GameEvent(
            GameEventKind.Evaporated,
            new Vector(MiddleOf(puff.Key.X), MiddleOf(puff.Key.Y)),
            Amount: puff.Value)));
    }

    /// <summary>Stops following the map.</summary>
    public void Stop() => _terrain.Changed -= HeatAround;

    private static int MiddleOf(int puff) => (puff * PuffSize + PuffSize / 2) * Units.PerCell;

    private void HeatAround(int x, int y)
    {
        Heat(x, y);
        if (_terrain[x, y] == Cell.Lava)
        {
            foreach (var side in Sides)
            {
                Heat(x + side.X, y + side.Y);
            }
        }
    }

    private void Heat(int x, int y)
    {
        if (_terrain[x, y] == Cell.Water && IsHeated(x, y) && !_isBoiling[y * _terrain.Width + x])
        {
            _isBoiling[y * _terrain.Width + x] = true;
            _next.Add((x, y));
        }
    }

    // This runs for each cell of sand, water and lava that moves, so it has to be quick.
    private bool IsHeated(int x, int y) =>
        _terrain[x, y] == Cell.Water
        && (_terrain[x, y - 1] == Cell.Lava
            || _terrain[x, y + 1] == Cell.Lava
            || _terrain[x - 1, y] == Cell.Lava
            || _terrain[x + 1, y] == Cell.Lava);
}
