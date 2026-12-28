namespace Liero.Core;

public enum Cell : byte
{
    Air,
    Dirt,
    Rock,
}

/// <summary>The map: a grid of cells. Cell (0, 0) is the top left corner.</summary>
public sealed class Terrain
{
    /// <summary>The map is drawn in square chunks, so a blast only redraws the chunks it touched.</summary>
    public const int ChunkSize = 25;

    private readonly Cell[] _cells;
    private readonly int[] _chunkRevisions;

    public Terrain(int width, int height, Cell fill = Cell.Air)
    {
        Width = width;
        Height = height;
        ChunksWide = (width + ChunkSize - 1) / ChunkSize;
        ChunksHigh = (height + ChunkSize - 1) / ChunkSize;
        _cells = new Cell[width * height];
        _chunkRevisions = new int[ChunksWide * ChunksHigh];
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

            _cells[y * Width + x] = value;
            MarkChanged(x, y);
        }
    }

    public bool IsSolid(int x, int y) => this[x, y] != Cell.Air;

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

    /// <summary>Goes up each time the look of the chunk may have changed.</summary>
    public int ChunkRevision(int chunkX, int chunkY) => _chunkRevisions[chunkY * ChunksWide + chunkX];

    /// <summary>Removes the dirt in a circle. Rock survives.</summary>
    public void Blast(int centerX, int centerY, int radius)
    {
        foreach (var (x, y) in Circle(centerX, centerY, radius))
        {
            if (this[x, y] == Cell.Dirt)
            {
                this[x, y] = Cell.Air;
            }
        }
    }

    public void Fill(int centerX, int centerY, int radius, Cell value)
    {
        foreach (var (x, y) in Circle(centerX, centerY, radius))
        {
            this[x, y] = value;
        }
    }

    internal ReadOnlySpan<Cell> Cells => _cells;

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
