namespace Liero.Core;

/// <summary>
/// Poison in the air. It fills the open space around a place, but does not get through walls. It explodes when it
/// touches fire or lava.
/// </summary>
public sealed class Cloud
{
    /// <summary>How many cells the fire moves in a tick. It gets through the largest cloud in a quarter of a second.</summary>
    public const int FireSpeed = 5;

    /// <summary>Ticks until all of it has burned.</summary>
    internal const int BurnTime = 15;

    /// <summary>It stays a little longer after that, so the fire can be seen dying out.</summary>
    private const int GlowTime = 15;

    /// <summary>Ticks from when it is lit until nothing of the fire can be seen.</summary>
    public const int ShownBurnTime = BurnTime + GlowTime;

    private readonly int _radius;
    private readonly int _left;
    private readonly int _top;
    private readonly bool[] _cells;
    private (int X, int Y) _spark;

    internal Cloud(int id, Vector position, Worm owner, Weapon weapon, Shot shot, Terrain terrain)
    {
        Id = id;
        Position = position;
        Owner = owner;
        Weapon = weapon;
        Shot = shot;
        TicksLeft = weapon.CloudTime;
        _radius = weapon.CloudRadius;
        _left = Units.ToCell(position.X) - _radius;
        _top = Units.ToCell(position.Y) - _radius;
        _cells = new bool[Size * Size];
        Spread(terrain);
    }

    public int Id { get; }

    /// <summary>The middle.</summary>
    public Vector Position { get; }

    public int TicksLeft { get; private set; }

    /// <summary>How many cells wide and high the square around it is.</summary>
    public int Size => 2 * _radius + 1;

    /// <summary>Whether it has started to explode.</summary>
    public bool IsExploding => Fire != null;

    /// <summary>Ticks since it was lit.</summary>
    public int TicksBurned { get; private set; }

    /// <summary>Where it was lit, in cells from the top left of the square around it.</summary>
    public (int X, int Y) Spark => _spark;

    internal GasFire? Fire { get; private set; }

    /// <summary>A place where it touches lava, which lights it, or null.</summary>
    internal Vector? LavaPlace { get; private set; }

    /// <summary>Where it was lit.</summary>
    internal Vector SparkPosition => new(MiddleOf(_left + _spark.X), MiddleOf(_top + _spark.Y));

    internal Worm Owner { get; }

    internal Weapon Weapon { get; }

    internal Shot Shot { get; }

    /// <summary>Whether there is poison in a cell, counted from the top left of the square around the cloud.</summary>
    public bool IsFilled(int x, int y) => _cells[y * Size + x];

    internal bool Touches(Worm worm) => Touches(worm.Position);

    /// <summary>Whether it touches a worm that stands here.</summary>
    internal bool Touches(Vector feet) => AnyCellOf(feet, IsFilled);

    /// <summary>Whether the fire in it has got to this worm.</summary>
    internal bool Burns(Worm worm) => AnyCellOf(worm.Position, IsBurned);

    private bool AnyCellOf(Vector feet, Func<int, int, bool> isHit)
    {
        var worm = (Left: Units.ToCell(feet.X - Worm.Width / 2), Bottom: Units.ToCell(feet.Y - 1));
        for (var y = worm.Bottom - Worm.Height / Units.PerCell + 1; y <= worm.Bottom; y++)
        {
            for (var x = worm.Left; x < worm.Left + Worm.Width / Units.PerCell; x++)
            {
                if (IsInSquare(x - _left, y - _top) && isHit(x - _left, y - _top))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Whether there is poison in this place.</summary>
    internal bool Contains(Vector place)
    {
        var (x, y) = (Units.ToCell(place.X) - _left, Units.ToCell(place.Y) - _top);
        return IsInSquare(x, y) && IsFilled(x, y);
    }

    internal void Light(Vector place, GasFire fire)
    {
        Fire = fire;
        _spark = (Units.ToCell(place.X) - _left, Units.ToCell(place.Y) - _top);
    }

    /// <summary>A place where the fire in it has got to another cloud, or null.</summary>
    internal Vector? FindWayInto(Cloud other)
    {
        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
            {
                var place = new Vector(MiddleOf(_left + x), MiddleOf(_top + y));
                if (IsBurned(x, y) && other.Contains(place))
                {
                    return place;
                }
            }
        }

        return null;
    }

    /// <summary>The cells with poison in them, counted from the top left of the map.</summary>
    internal IEnumerable<(int X, int Y)> FindCells() =>
        from y in Enumerable.Range(0, Size)
        from x in Enumerable.Range(0, Size)
        where IsFilled(x, y)
        select (_left + x, _top + y);

    /// <summary>Returns false when it is gone.</summary>
    internal bool Step()
    {
        if (!IsExploding)
        {
            return --TicksLeft > 0;
        }

        TicksBurned++;
        return TicksBurned < BurnTime + GlowTime;
    }

    /// <summary>Fills all cells it can get to. Done again now and then, since the ground around it can change.</summary>
    internal void Spread(Terrain terrain)
    {
        Array.Clear(_cells);
        LavaPlace = null;
        var toVisit = new Queue<(int X, int Y)>();
        Visit(_radius, _radius);
        while (toVisit.TryDequeue(out var cell))
        {
            Visit(cell.X - 1, cell.Y);
            Visit(cell.X + 1, cell.Y);
            Visit(cell.X, cell.Y - 1);
            Visit(cell.X, cell.Y + 1);
        }

        void Visit(int x, int y)
        {
            var (awayX, awayY) = (x - _radius, y - _radius);
            if (awayX * awayX + awayY * awayY > _radius * _radius || IsFilled(x, y))
            {
                return;
            }

            var cell = terrain[_left + x, _top + y];
            if (cell == Cell.Lava)
            {
                LavaPlace ??= new Vector(MiddleOf(_left + x), MiddleOf(_top + y));
            }
            else if (cell != Cell.Water && !terrain.IsSolid(_left + x, _top + y))
            {
                _cells[y * Size + x] = true;
                toVisit.Enqueue((x, y));
            }
        }
    }

    internal void AddTo(ref Checksum checksum)
    {
        checksum.Add(Id);
        checksum.Add(Position.X);
        checksum.Add(Position.Y);
        checksum.Add(TicksLeft);
        checksum.Add(TicksBurned);
        checksum.Add(_spark.X);
        checksum.Add(_spark.Y);
        foreach (var isFilled in _cells)
        {
            checksum.Add(isFilled ? 1 : 0);
        }
    }

    private bool IsBurned(int x, int y)
    {
        var (awayX, awayY, reach) = (x - _spark.X, y - _spark.Y, TicksBurned * FireSpeed);
        return IsExploding && IsFilled(x, y) && awayX * awayX + awayY * awayY <= reach * reach;
    }

    private static int MiddleOf(int cell) => cell * Units.PerCell + Units.PerCell / 2;

    private bool IsInSquare(int x, int y) => x >= 0 && y >= 0 && x < Size && y < Size;
}
