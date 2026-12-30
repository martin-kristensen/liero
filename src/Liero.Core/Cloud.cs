namespace Liero.Core;

/// <summary>Poison in the air. It fills the open space around a place, but does not get through walls.</summary>
public sealed class Cloud
{
    private readonly int _radius;
    private readonly int _left;
    private readonly int _top;
    private readonly bool[] _cells;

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

    internal Worm Owner { get; }

    internal Weapon Weapon { get; }

    internal Shot Shot { get; }

    /// <summary>Whether there is poison in a cell, counted from the top left of the square around the cloud.</summary>
    public bool IsFilled(int x, int y) => _cells[y * Size + x];

    internal bool Touches(Worm worm) => Touches(worm.Position);

    /// <summary>Whether it touches a worm that stands here.</summary>
    internal bool Touches(Vector feet)
    {
        var worm = (Left: Units.ToCell(feet.X - Worm.Width / 2), Bottom: Units.ToCell(feet.Y - 1));
        for (var y = worm.Bottom - Worm.Height / Units.PerCell + 1; y <= worm.Bottom; y++)
        {
            for (var x = worm.Left; x < worm.Left + Worm.Width / Units.PerCell; x++)
            {
                if (IsInSquare(x - _left, y - _top) && IsFilled(x - _left, y - _top))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Returns false when it is gone.</summary>
    internal bool Step() => --TicksLeft > 0;

    /// <summary>Fills all cells it can get to. Done again now and then, since the ground around it can change.</summary>
    internal void Spread(Terrain terrain)
    {
        Array.Clear(_cells);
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
            if (awayX * awayX + awayY * awayY <= _radius * _radius
                && !IsFilled(x, y)
                && !terrain.IsSolid(_left + x, _top + y))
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
        foreach (var isFilled in _cells)
        {
            checksum.Add(isFilled ? 1 : 0);
        }
    }

    private bool IsInSquare(int x, int y) => x >= 0 && y >= 0 && x < Size && y < Size;
}
