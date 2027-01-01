namespace Liero.Core;

/// <summary>
/// The rules for building a map by hand: painting with a round brush, changing the size, and undoing. The frame of
/// rock around the map is always there.
/// </summary>
public sealed class MapBuilder
{
    /// <summary>Each step keeps a copy of the map, which is less than half a megabyte.</summary>
    public const int MostUndoSteps = 50;

    private readonly LinkedList<Terrain> _undo = [];
    private readonly Stack<Terrain> _redo = [];
    private Terrain? _beforeStroke;
    private Terrain _saved;

    public MapBuilder(Terrain terrain)
    {
        Terrain = WithBorder(terrain);
        _saved = Terrain.Copy();
    }

    /// <summary>The map as it looks now. It is another object after undoing or changing the size.</summary>
    public Terrain Terrain { get; private set; }

    public bool CanUndo => _undo.Count > 0 && !IsPainting;

    public bool CanRedo => _redo.Count > 0 && !IsPainting;

    public bool IsPainting => _beforeStroke != null;

    public bool HasUnsavedChanges => !Terrain.LooksLike(_saved);

    public void MarkSaved() => _saved = Terrain.Copy();

    /// <summary>Everything painted until the stroke ends is undone in one step.</summary>
    public void StartStroke() => _beforeStroke ??= Terrain.Copy();

    /// <summary>Paints a line with a round brush, so a fast mouse leaves no gaps.</summary>
    public void Paint((int X, int Y) from, (int X, int Y) to, int radius, Cell cell)
    {
        var steps = Math.Max(1, Math.Max(Math.Abs(to.X - from.X), Math.Abs(to.Y - from.Y)));
        for (var step = 0; step <= steps; step++)
        {
            PaintSpot(from.X + (to.X - from.X) * step / steps, from.Y + (to.Y - from.Y) * step / steps, radius, cell);
        }
    }

    /// <summary>A stroke that changed nothing cannot be undone.</summary>
    public void EndStroke()
    {
        if (_beforeStroke is { } before)
        {
            _beforeStroke = null;
            Remember(before);
        }
    }

    /// <summary>Starts over with another map.</summary>
    public void Replace(Terrain terrain)
    {
        EndStroke();
        var before = Terrain;
        Terrain = WithBorder(terrain);
        Remember(before);
    }

    /// <summary>Keeps the middle of the map in the middle. New ground is dirt, and what is outside is lost.</summary>
    public void Resize(MapSize size)
    {
        var resized = new Terrain(size.Width, size.Height, Cell.Dirt);
        var moveX = (size.Width - Terrain.Width) / 2;
        var moveY = (size.Height - Terrain.Height) / 2;

        // Without the old frame, so it does not end up in the middle of the map.
        const int Border = MapGenerator.BorderThickness;
        for (var y = Border; y < Terrain.Height - Border; y++)
        {
            for (var x = Border; x < Terrain.Width - Border; x++)
            {
                resized[x + moveX, y + moveY] = Terrain[x, y];
            }
        }

        Replace(resized);
    }

    public void Undo()
    {
        if (CanUndo)
        {
            _redo.Push(Terrain);
            Terrain = _undo.Last!.Value;
            _undo.RemoveLast();
        }
    }

    public void Redo()
    {
        if (CanRedo)
        {
            _undo.AddLast(Terrain);
            Terrain = _redo.Pop();
        }
    }

    private static Terrain WithBorder(Terrain terrain)
    {
        var copy = terrain.Copy();
        MapGenerator.AddBorder(copy);
        return copy;
    }

    private void PaintSpot(int centerX, int centerY, int radius, Cell cell)
    {
        const int Border = MapGenerator.BorderThickness;
        for (var y = Math.Max(Border, centerY - radius); y <= Math.Min(Terrain.Height - Border - 1, centerY + radius); y++)
        {
            for (var x = Math.Max(Border, centerX - radius); x <= Math.Min(Terrain.Width - Border - 1, centerX + radius); x++)
            {
                var (dx, dy) = (x - centerX, y - centerY);
                if (Terrain.IsInSmoothCircle(dx, dy, radius))
                {
                    Terrain[x, y] = cell;
                }
            }
        }
    }

    private void Remember(Terrain before)
    {
        if (before.LooksLike(Terrain))
        {
            return;
        }

        _redo.Clear();
        _undo.AddLast(before);
        if (_undo.Count > MostUndoSteps)
        {
            _undo.RemoveFirst();
        }
    }
}
