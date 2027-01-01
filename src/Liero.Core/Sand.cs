namespace Liero.Core;

/// <summary>
/// Makes the sand on a map fall and slide, so it forms slopes instead of walls. Sand that has lost its support lets go
/// grain by grain, so a tunnel fills up slowly. It sinks in water and lava, which then go up.
/// </summary>
public sealed class Sand
{
    /// <summary>Each tick, one in this many of the grains that can fall lets go.</summary>
    private const int TicksToLetGo = 16;

    private readonly Terrain _terrain;
    private readonly CellQueue _queue;
    private readonly List<(int X, int Y)> _falling = [];

    public Sand(Terrain terrain)
    {
        _terrain = terrain;
        _queue = new CellQueue(terrain.Width, terrain.Height);
        for (var y = 0; y < terrain.Height; y++)
        {
            for (var x = 0; x < terrain.Width; x++)
            {
                Wake(x, y);
            }
        }

        terrain.Changed += WakeAround;
    }

    /// <summary>The grains that are on their way down. Nothing collides with them.</summary>
    public IReadOnlyList<(int X, int Y)> Falling => _falling;

    /// <summary>Moves the sand one tick.</summary>
    /// <param name="isTaken">Whether something is in this cell, so a grain there must not turn into solid ground.</param>
    public void Step(int tick, Func<int, int, bool> isTaken)
    {
        _falling.Clear();
        _queue.Visit((x, y) => MoveGrain(x, y, tick, isTaken));
    }

    /// <summary>Lets all sand fall until it lies still, for a new map.</summary>
    public static void Settle(Terrain terrain)
    {
        var sand = new Sand(terrain);
        for (var tick = 0; !sand._queue.IsEmpty; tick++)
        {
            sand.Step(tick, (_, _) => false);
        }

        terrain.Changed -= sand.WakeAround;
    }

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
            _queue.Add(x, y);
        }
        else if (way is { } side)
        {
            _terrain[x, y] = _terrain[x + side, y + 1];
            _terrain[x + side, y + 1] = Cell.FallingSand;
            _falling.Add((x + side, y + 1));
            _queue.Add(x + side, y + 1);
        }
        else if (grain == Cell.FallingSand && isTaken(x, y))
        {
            _falling.Add((x, y));
            _queue.Add(x, y);
        }
        else
        {
            _terrain[x, y] = Cell.Sand;
        }
    }

    /// <summary>How far to the side a grain goes when it falls, or null if it cannot.</summary>
    private int? FindWayDown(int x, int y, int tick)
    {
        if (HasNoGround(x, y + 1))
        {
            return 0;
        }

        // Not always the same side first, or all heaps would lean.
        var first = (CellQueue.Hash(x, y, tick) & 1) == 0 ? -1 : 1;
        return CanSlide(x, y, first) ? first : CanSlide(x, y, -first) ? -first : null;
    }

    private bool CanSlide(int x, int y, int side) => HasNoGround(x + side, y) && HasNoGround(x + side, y + 1);

    private bool HasNoGround(int x, int y) => _terrain[x, y] is Cell.Air or Cell.Water or Cell.Lava;

    private static bool LetsGo(int x, int y, int tick) => (CellQueue.Hash(x, y, tick) >> 8) % TicksToLetGo == 0;

    /// <summary>A cell has changed, so the sand in it, above it or beside it may fall.</summary>
    private void WakeAround(int x, int y)
    {
        Wake(x, y);
        if (!HasNoGround(x, y))
        {
            return;
        }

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
            _queue.Add(x, y);
        }
    }
}
