namespace Liero.Core;

public enum Cell : byte
{
    Air,
    Dirt,
    Rock,

    /// <summary>Solid like dirt until it loses its support. See <see cref="Core.Sand"/>.</summary>
    Sand,

    /// <summary>Flows down and fills holes. Worms swim in it. See <see cref="Liquid"/>.</summary>
    Water,

    /// <summary>Flows like thick water, and burns what touches it. See <see cref="Liquid"/> and <see cref="Evaporation"/>.</summary>
    Lava,

    /// <summary>A grain of sand in the air. Nothing collides with it, and it is never in a saved map.</summary>
    FallingSand,
}

/// <summary>The map: a grid of cells. Cell (0, 0) is the top left corner.</summary>
public sealed class Terrain
{
    /// <summary>The map is drawn in square chunks, so a blast only redraws the chunks it touched.</summary>
    public const int ChunkSize = 25;

    /// <summary>Loose pieces of dirt with fewer cells than this disappear. A worm covers 60 cells.</summary>
    public const int MinLoosePiece = 60;

    private readonly Cell[] _cells;
    private readonly int[] _chunkRevisions;
    private readonly int[] _chunkLiquidRevisions;

    public Terrain(int width, int height, Cell fill = Cell.Air)
    {
        Width = width;
        Height = height;
        ChunksWide = (width + ChunkSize - 1) / ChunkSize;
        ChunksHigh = (height + ChunkSize - 1) / ChunkSize;
        _cells = new Cell[width * height];
        _chunkRevisions = new int[ChunksWide * ChunksHigh];
        _chunkLiquidRevisions = new int[ChunksWide * ChunksHigh];
        Array.Fill(_cells, fill);
    }

    public int Width { get; }
    public int Height { get; }
    public int ChunksWide { get; }
    public int ChunksHigh { get; }

    /// <summary>Everything outside the map counts as rock, so nothing can leave it.</summary>
    public Cell this[int x, int y]
    {
        get => Contains(x, y) ? _cells[y * Width + x] : Cell.Rock;
        set
        {
            if (!Contains(x, y) || _cells[y * Width + x] == value)
            {
                return;
            }

            var before = this[x, y];
            _cells[y * Width + x] = value;

            // Grains in the air are not a part of the map that is drawn, and water and lava are drawn apart from the ground.
            if (IsGround(before) || IsGround(value))
            {
                MarkChanged(x, y);
            }

            if (IsLiquid(before) || IsLiquid(value))
            {
                WaterRevision += before == Cell.Water || value == Cell.Water ? 1 : 0;
                LavaRevision += before == Cell.Lava || value == Cell.Lava ? 1 : 0;
                _chunkLiquidRevisions[y / ChunkSize * ChunksWide + x / ChunkSize]++;
            }

            Changed?.Invoke(x, y);
        }
    }

    /// <summary>A cell has changed.</summary>
    internal event Action<int, int>? Changed;

    /// <summary>Goes up each time water has moved.</summary>
    public int WaterRevision { get; private set; }

    /// <summary>Goes up each time lava has moved.</summary>
    public int LavaRevision { get; private set; }

    public bool IsSolid(int x, int y) => IsGround(this[x, y]);

    public bool IsWater(Vector position) => this[Units.ToCell(position.X), Units.ToCell(position.Y)] == Cell.Water;

    public bool IsLava(Vector position) => this[Units.ToCell(position.X), Units.ToCell(position.Y)] == Cell.Lava;

    /// <summary>Whether there is lava here that hurts. A single drop is hard to see, so it does not.</summary>
    internal bool HasHotLava(int x, int y) =>
        this[x, y] == Cell.Lava
        && (this[x - 1, y] == Cell.Lava
            || this[x + 1, y] == Cell.Lava
            || this[x, y - 1] == Cell.Lava
            || this[x, y + 1] == Cell.Lava);

    /// <summary>Whether there is ground here that a shovel can remove.</summary>
    public bool CanDig(int x, int y) => this[x, y] is Cell.Dirt or Cell.Sand;

    /// <summary>
    /// Whether a box of this size fits here without touching ground. The position is the middle of
    /// the box's bottom edge.
    /// </summary>
    public bool HasRoom(Vector position, int width, int height)
    {
        var left = Units.ToCell(position.X - width / 2);
        var right = Units.ToCell(position.X + width / 2 - 1);
        var top = Units.ToCell(position.Y - height);
        var bottom = Units.ToCell(position.Y - 1);

        for (var y = top; y <= bottom; y++)
        {
            for (var x = left; x <= right; x++)
            {
                if (IsSolid(x, y))
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>
    /// Returns where a box goes that stands on the ground with sand in its bottom row: one cell up, if there is room.
    /// The sand below it then holds it.
    /// </summary>
    internal Vector LiftBySand(Vector position, int width, int height)
    {
        var left = Units.ToCell(position.X - width / 2);
        var right = Units.ToCell(position.X + width / 2 - 1);
        var bottom = Units.ToCell(position.Y - 1);
        var sand = Enumerable.Range(left, right - left + 1)
            .Where(x => this[x, bottom] is Cell.Sand or Cell.FallingSand && IsSolid(x, bottom + 1))
            .ToList();
        var lifted = position with { Y = position.Y - Units.PerCell };
        if (sand.Count * 2 < right - left + 1
            || HasRoom(position with { Y = position.Y + 1 }, width, height)
            || !HasRoom(lifted, width, height))
        {
            return position;
        }

        sand.ForEach(x => this[x, bottom] = Cell.Sand);
        return lifted;
    }

    /// <summary>Goes up each time the ground in the chunk, or how it looks from the side, may have changed.</summary>
    public int ChunkRevision(int chunkX, int chunkY) => _chunkRevisions[chunkY * ChunksWide + chunkX];

    /// <summary>
    /// Removes the dirt and sand in a circle, and small pieces it cuts loose. Rock survives. Returns the
    /// number of cells removed from the circle. Cells from the floor down are kept, if there is one.
    /// </summary>
    public int Blast(int centerX, int centerY, int radius, int floorY = int.MaxValue)
    {
        var removed = 0;
        foreach (var (x, y) in Circle(centerX, centerY, radius))
        {
            if (y < floorY && Remove(x, y))
            {
                removed++;
            }
        }

        RemoveLoosePieces(centerX, centerY, radius);
        return removed;
    }

    /// <summary>
    /// Removes the dirt and sand closest to some open cells, and small pieces it cuts loose. Returns the number of cells removed.
    /// </summary>
    internal int BlastAround(IReadOnlyCollection<(int X, int Y)> cells, int depth)
    {
        var removed = 0;
        foreach (var (x, y) in cells)
        {
            removed += Circle(x, y, depth).Count(cell => Remove(cell.X, cell.Y));
        }

        if (removed > 0)
        {
            var (left, right) = (cells.Min(cell => cell.X), cells.Max(cell => cell.X));
            var (top, bottom) = (cells.Min(cell => cell.Y), cells.Max(cell => cell.Y));
            RemoveLoosePieces((left + right) / 2, (top + bottom) / 2, Math.Max(right - left, bottom - top) / 2 + depth + 1);
        }

        return removed;
    }

    /// <summary>
    /// Removes small pieces of dirt that no longer touch any other dirt or rock. Sand does not hold them. Only looks around the
    /// circle that was just dug, since nothing else can have come loose.
    /// </summary>
    internal void RemoveLoosePieces(int centerX, int centerY, int radius)
    {
        var attached = new HashSet<(int X, int Y)>();

        for (var y = centerY - radius - 1; y <= centerY + radius + 1; y++)
        {
            for (var x = centerX - radius - 1; x <= centerX + radius + 1; x++)
            {
                if (this[x, y] == Cell.Dirt && !attached.Contains((x, y)))
                {
                    RemoveIfLoose(x, y, attached);
                }
            }
        }
    }

    /// <summary>Does the same for the whole map. Much faster than doing it circle by circle.</summary>
    internal void RemoveLoosePieces()
    {
        var seen = new bool[_cells.Length];
        var piece = new List<int>();
        for (var start = 0; start < _cells.Length; start++)
        {
            if (_cells[start] != Cell.Dirt || seen[start])
            {
                continue;
            }

            piece.Clear();
            var isAttached = false;
            Visit(start % Width, start / Width);
            for (var i = 0; i < piece.Count; i++)
            {
                var (x, y) = (piece[i] % Width, piece[i] / Width);
                Visit(x - 1, y);
                Visit(x + 1, y);
                Visit(x, y - 1);
                Visit(x, y + 1);
            }

            if (!isAttached && piece.Count < MinLoosePiece)
            {
                piece.ForEach(cell => this[cell % Width, cell / Width] = Cell.Air);
            }

            void Visit(int x, int y)
            {
                var ground = this[x, y];
                isAttached |= ground == Cell.Rock;
                if (ground == Cell.Dirt && !seen[y * Width + x])
                {
                    seen[y * Width + x] = true;
                    piece.Add(y * Width + x);
                }
            }
        }
    }

    /// <summary>
    /// Fills the air in a circle with dirt, except where something is in the way. Returns the number of cells filled.
    /// </summary>
    internal int AddDirt(int centerX, int centerY, int radius, Func<int, int, bool> isTaken)
    {
        var added = 0;
        foreach (var (x, y) in SmoothCircle(centerX, centerY, radius))
        {
            if (this[x, y] is Cell.Air or Cell.Water or Cell.Lava && !isTaken(x, y))
            {
                this[x, y] = Cell.Dirt;
                added++;
            }
        }

        RemoveLoosePieces(centerX, centerY, radius);
        return added;
    }

    public void Fill(int centerX, int centerY, int radius, Cell value)
    {
        foreach (var (x, y) in Circle(centerX, centerY, radius))
        {
            this[x, y] = value;
        }
    }

    /// <summary>Goes up each time water or lava in the chunk has moved.</summary>
    public int ChunkLiquidRevision(int chunkX, int chunkY) => _chunkLiquidRevisions[chunkY * ChunksWide + chunkX];

    /// <summary>Gives one byte for each cell, row by row: 255 for this kind, and 0 for all others.</summary>
    public void CopyTo(Span<byte> mask, Cell kind)
    {
        for (var i = 0; i < _cells.Length; i++)
        {
            mask[i] = _cells[i] == kind ? byte.MaxValue : (byte)0;
        }
    }

    /// <summary>Whether there is any of this kind in a circle.</summary>
    internal bool HasNear(int centerX, int centerY, int radius, Cell kind) =>
        Circle(centerX, centerY, radius).Any(cell => this[cell.X, cell.Y] == kind);

    /// <summary>Changes one kind of cell in a circle to another. Returns the number of cells changed.</summary>
    internal int Replace(int centerX, int centerY, int radius, Cell from, Cell to)
    {
        var changed = 0;
        foreach (var (x, y) in SmoothCircle(centerX, centerY, radius))
        {
            if (Contains(x, y) && this[x, y] == from)
            {
                this[x, y] = to;
                changed++;
            }
        }

        return changed;
    }

    public Terrain Copy()
    {
        var copy = new Terrain(Width, Height);
        _cells.CopyTo(copy._cells, 0);
        return copy;
    }

    /// <summary>Whether it has the same size and the same ground.</summary>
    public bool LooksLike(Terrain other) => Width == other.Width && Cells.SequenceEqual(other.Cells);

    internal ReadOnlySpan<Cell> Cells => _cells;

    /// <summary>
    /// Whether this is in a circle, seen from its middle. A circle on a grid has a single cell that sticks out at the top,
    /// the bottom and each side. Worms get stuck on those, so they are left out, except when the circle is tiny.
    /// </summary>
    internal static bool IsInSmoothCircle(int x, int y, int radius) =>
        x * x + y * y <= radius * radius && (radius < 3 || Math.Max(Math.Abs(x), Math.Abs(y)) < radius);

    /// <summary>For new ground. What digs uses the whole circle.</summary>
    private static IEnumerable<(int X, int Y)> SmoothCircle(int centerX, int centerY, int radius) =>
        Circle(centerX, centerY, radius).Where(cell => IsInSmoothCircle(cell.X - centerX, cell.Y - centerY, radius));

    private static IEnumerable<(int X, int Y)> Circle(int centerX, int centerY, int radius)
    {
        for (var dy = -radius; dy <= radius; dy++)
        {
            for (var dx = -radius; dx <= radius; dx++)
            {
                if (dx * dx + dy * dy <= radius * radius)
                {
                    yield return (centerX + dx, centerY + dy);
                }
            }
        }
    }

    /// <summary>
    /// Spreads out from one cell to find the piece it belongs to. Stops as soon as the piece turns
    /// out to be big enough or fastened to rock, and remembers those cells as attached.
    /// </summary>
    private void RemoveIfLoose(int startX, int startY, HashSet<(int X, int Y)> attached)
    {
        var piece = new HashSet<(int X, int Y)> { (startX, startY) };
        var toVisit = new Queue<(int X, int Y)>(piece);

        while (toVisit.TryDequeue(out var cell))
        {
            (int X, int Y)[] neighbours =
                [(cell.X - 1, cell.Y), (cell.X + 1, cell.Y), (cell.X, cell.Y - 1), (cell.X, cell.Y + 1)];

            foreach (var next in neighbours)
            {
                var ground = this[next.X, next.Y];
                if (ground is not (Cell.Dirt or Cell.Rock) || !piece.Add(next))
                {
                    continue;
                }

                if (ground == Cell.Rock || attached.Contains(next) || piece.Count >= MinLoosePiece)
                {
                    attached.UnionWith(piece);
                    return;
                }

                toVisit.Enqueue(next);
            }
        }

        foreach (var (x, y) in piece)
        {
            this[x, y] = Cell.Air;
        }
    }

    private bool Remove(int x, int y)
    {
        if (this[x, y] is not (Cell.Dirt or Cell.Sand or Cell.FallingSand))
        {
            return false;
        }

        this[x, y] = Cell.Air;
        return true;
    }

    internal static bool IsLiquid(Cell cell) => cell is Cell.Water or Cell.Lava;

    private static bool IsGround(Cell cell) => cell is Cell.Dirt or Cell.Rock or Cell.Sand;

    private bool Contains(int x, int y) => x >= 0 && x < Width && y >= 0 && y < Height;

    private void MarkChanged(int x, int y)
    {
        var chunkX = x / ChunkSize;
        var chunkY = y / ChunkSize;
        Touch(chunkX, chunkY);

        // A cell on the edge of its chunk also exposes the side of its neighbour in the next chunk.
        if (x % ChunkSize == 0) Touch(chunkX - 1, chunkY);
        if (x % ChunkSize == ChunkSize - 1) Touch(chunkX + 1, chunkY);
        if (y % ChunkSize == 0) Touch(chunkX, chunkY - 1);
        if (y % ChunkSize == ChunkSize - 1) Touch(chunkX, chunkY + 1);
    }

    private void Touch(int chunkX, int chunkY)
    {
        if (chunkX >= 0 && chunkX < ChunksWide && chunkY >= 0 && chunkY < ChunksHigh)
        {
            _chunkRevisions[chunkY * ChunksWide + chunkX]++;
        }
    }
}
