namespace Liero.Core;

/// <summary>
/// Finds the way for a bot. It splits the map into squares and works out how hard it is to get to the goal from each
/// of them. Digging takes longer than walking, and going up is harder than going down.
/// </summary>
internal sealed class BotMap
{
    /// <summary>The width and height of a square, in cells.</summary>
    public const int SquareSize = 5;

    private const int StraightCost = 10;
    private const int DiagonalCost = 14;
    private const int ClimbCost = 8;
    private const int DirtCost = 30;

    /// <summary>Swimming is slower than running.</summary>
    private const int WaterCost = 8;

    /// <summary>It would rather dig a long way around lava.</summary>
    private const int LavaCost = 600;

    /// <summary>In the air above lava, where it can fall in.</summary>
    private const int OverLavaCost = 30;

    /// <summary>Digging straight up is slow, since there is nothing to stand on. A slope is better.</summary>
    private const int DigUpCost = 60;

    /// <summary>Not impossible, so there is always an answer, but it goes a long way around to avoid it.</summary>
    private const int RockCost = 600;

    private static readonly (int X, int Y)[] Directions =
        [(-1, -1), (0, -1), (1, -1), (-1, 0), (1, 0), (-1, 1), (0, 1), (1, 1)];

    private readonly Terrain _terrain;
    private readonly int _wide;
    private readonly int _high;
    private readonly bool[] _isRock;
    private readonly bool[] _isDirt;
    private readonly bool[] _isWater;
    private readonly bool[] _isLava;
    private readonly bool[] _isOverLava;
    private readonly int[] _cost;

    public BotMap(Terrain terrain)
    {
        _terrain = terrain;
        _wide = (terrain.Width + SquareSize - 1) / SquareSize;
        _high = (terrain.Height + SquareSize - 1) / SquareSize;
        _isRock = new bool[_wide * _high];
        _isDirt = new bool[_wide * _high];
        _isWater = new bool[_wide * _high];
        _isLava = new bool[_wide * _high];
        _isOverLava = new bool[_wide * _high];
        _cost = new int[_wide * _high];

        // Nothing in the game changes rock, so once is enough.
        for (var square = 0; square < _isRock.Length; square++)
        {
            _isRock[square] = HasInTheWay(MiddleOf(square), (x, y) => terrain[x, y] == Cell.Rock);
        }
    }

    /// <summary>Works out the cost from everywhere that is closer to the goal than the start is.</summary>
    public void FindWays(Vector goal, Vector start)
    {
        // From the bottom up, since what is above lava depends on what is below.
        for (var square = _isDirt.Length - 1; square >= 0; square--)
        {
            var below = square + _wide;
            _isDirt[square] = Has(square, _terrain.CanDig);
            _isWater[square] = _terrain.IsWater(MiddleOf(square));
            _isLava[square] = Has(square, (x, y) => _terrain[x, y] == Cell.Lava);
            _isOverLava[square] = below < _isDirt.Length
                && (_isLava[below] || (_isOverLava[below] && !_isDirt[below] && !_isRock[below]));
        }

        Array.Fill(_cost, int.MaxValue);
        var end = SquareAt(goal);
        var from = SquareAt(start);
        var toVisit = new PriorityQueue<int, int>();
        _cost[end] = 0;
        toVisit.Enqueue(end, 0);
        while (toVisit.TryDequeue(out var square, out var cost))
        {
            if (cost > _cost[square])
            {
                continue;
            }

            if (square == from)
            {
                return;
            }

            foreach (var direction in Directions)
            {
                // Backwards, since we start at the goal.
                if (Neighbour(square, -direction.X, -direction.Y) is { } before)
                {
                    var total = cost + CostOfStep(direction, square);
                    if (total < _cost[before])
                    {
                        _cost[before] = total;
                        toVisit.Enqueue(before, total);
                    }
                }
            }
        }
    }

    /// <summary>The middles of the next squares on the way from here, which are fewer close to the goal.</summary>
    public List<Vector> WayFrom(Vector position, int length)
    {
        var way = new List<Vector>();
        var square = SquareAt(position);
        while (way.Count < length && _cost[square] > 0)
        {
            var best = -1;
            var bestCost = int.MaxValue;
            foreach (var direction in Directions)
            {
                if (Neighbour(square, direction.X, direction.Y) is { } next && _cost[next] < int.MaxValue)
                {
                    var cost = _cost[next] + CostOfStep(direction, next);
                    if (cost < bestCost)
                    {
                        (best, bestCost) = (next, cost);
                    }
                }
            }

            if (best < 0 || _cost[best] >= _cost[square])
            {
                break;
            }

            square = best;
            way.Add(MiddleOf(square));
        }

        return way;
    }

    /// <summary>Whether there is dirt or sand where a worm with its middle here would be.</summary>
    public bool NeedsDigging(Vector center) => HasInTheWay(center, _terrain.CanDig);

    private int CostOfStep((int X, int Y) direction, int to)
    {
        var isDiagonal = direction.X != 0 && direction.Y != 0;
        var cost = isDiagonal ? DiagonalCost : StraightCost;
        if (direction.Y < 0)
        {
            cost += ClimbCost;
        }

        if (_isWater[to])
        {
            cost += WaterCost;
        }

        if (_isLava[to])
        {
            cost += LavaCost;
        }
        else if (_isOverLava[to] && !_isDirt[to])
        {
            cost += OverLavaCost;
        }

        if (_isDirt[to])
        {
            cost += direction is (0, < 0) ? DigUpCost : DirtCost;
        }

        return _isRock[to] ? cost + RockCost : cost;
    }

    private bool Has(int square, Func<int, int, bool> isWanted)
    {
        var left = square % _wide * SquareSize;
        var top = square / _wide * SquareSize;

        // Every other cell is enough.
        for (var y = top; y < top + SquareSize; y += 2)
        {
            for (var x = left; x < left + SquareSize; x += 2)
            {
                if (isWanted(x, y))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool HasInTheWay(Vector center, Func<int, int, bool> isInTheWay)
    {
        var left = Units.ToCell(center.X - Worm.Width / 2);
        var top = Units.ToCell(center.Y - Worm.Height / 2);
        for (var y = top; y < top + Worm.Height / Units.PerCell; y++)
        {
            for (var x = left; x < left + Worm.Width / Units.PerCell; x++)
            {
                if (isInTheWay(x, y))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private int SquareAt(Vector position) =>
        Math.Clamp(Units.ToCell(position.Y) / SquareSize, 0, _high - 1) * _wide
        + Math.Clamp(Units.ToCell(position.X) / SquareSize, 0, _wide - 1);

    private Vector MiddleOf(int square) => new(
        (square % _wide * SquareSize * 2 + SquareSize) * Units.PerCell / 2,
        (square / _wide * SquareSize * 2 + SquareSize) * Units.PerCell / 2);

    private int? Neighbour(int square, int x, int y)
    {
        var column = square % _wide + x;
        var row = square / _wide + y;
        return column >= 0 && column < _wide && row >= 0 && row < _high ? row * _wide + column : null;
    }
}
