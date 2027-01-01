using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>
/// Makes the map behind the menu: a cave with flat ground for the worms, a ledge on each side, and pools of water and lava.
/// The places are in cells from the middle of the ground. The title covers the top, and the buttons most of the ground.
/// </summary>
public static class MenuTerrain
{
    // It is wider and taller than most windows, so its edges are not seen.
    public const int Width = 300;
    public const int Height = 160;
    public const int GroundY = Height / 2;
    private const int MiddleX = Width / 2;

    /// <summary>The ground is flat this far to each side of the middle, where the worms stand.</summary>
    private const int FlatPart = 43;

    /// <summary>How many cells it is from the middle to where the roof meets the ground.</summary>
    private const int CaveReach = 72;

    private const int CaveHeight = 28;
    private const int LedgeStart = 27;
    private const int LedgeTop = -18;

    private static readonly FastNoiseLite Bumps = new() { Seed = 5, Frequency = 0.05f };

    public static Terrain Create()
    {
        var terrain = new Terrain(Width, Height, Cell.Dirt);
        for (var x = -MiddleX; x < MiddleX; x++)
        {
            AddCave(terrain, x);
            AddLedge(terrain, x);
        }

        AddSand(terrain);
        AddRocks(terrain);
        AddPools(terrain);
        return terrain;
    }

    /// <summary>One column of the cave: an arch with some bumps in it.</summary>
    private static void AddCave(Terrain terrain, int x)
    {
        var fromMiddle = Mathf.Abs(x);
        if (fromMiddle >= CaveReach)
        {
            return;
        }

        var side = Mathf.Max(0, fromMiddle - FlatPart);
        var ground = -(int)(side * (0.1f + 0.3f * Bumps.GetNoise2D(x, 0)));
        var reach = fromMiddle / (float)CaveReach;
        var roof = -(int)(CaveHeight * Mathf.Sqrt(1 - reach * reach) + 5 * Bumps.GetNoise2D(x, 100));
        FillColumn(terrain, x, roof, ground, Cell.Air);
    }

    /// <summary>One column of the ledges. They are thin at the end, so there is room for a worm below.</summary>
    private static void AddLedge(Terrain terrain, int x)
    {
        var inwards = Mathf.Abs(x) - LedgeStart;
        if (inwards >= 0)
        {
            var thickness = 2 + Mathf.Sqrt(inwards) * 1.3f + 2 * Bumps.GetNoise2D(x, 200);
            FillColumn(terrain, x, LedgeTop, LedgeTop + (int)thickness, Cell.Dirt);
        }
    }

    private static void AddSand(Terrain terrain)
    {
        AddBlob(terrain, -34, 22, 6, Cell.Sand);
        AddBlob(terrain, -46, 24, 7, Cell.Sand);

        // A heap on the right ledge.
        const int Middle = 41;
        const int HeapHeight = 7;
        for (var x = Middle - HeapHeight; x <= Middle + HeapHeight; x++)
        {
            FillColumn(terrain, x, LedgeTop - HeapHeight + Mathf.Abs(x - Middle), LedgeTop, Cell.Sand);
        }
    }

    private static void AddRocks(Terrain terrain)
    {
        AddBlob(terrain, -37, 4, 4, Cell.Rock);
        AddBlob(terrain, 36, 22, 4, Cell.Rock);
        AddBlob(terrain, 46, 23, 6, Cell.Rock);
        AddBlob(terrain, -31, LedgeTop + 2, 3, Cell.Rock);
        AddBlob(terrain, 31, LedgeTop + 1, 3, Cell.Rock);
    }

    private static void AddPools(Terrain terrain)
    {
        // Between the worms, on the ledge, and in a cave on each side of the buttons.
        AddPool(terrain, 0, 0, halfWidth: 7, depth: 4, Cell.Lava);
        AddPool(terrain, -43, LedgeTop, halfWidth: 9, depth: 4, Cell.Water);
        AddCavePool(terrain, -42, 12, Cell.Lava);
        AddCavePool(terrain, 42, 12, Cell.Water);
    }

    private static void AddCavePool(Terrain terrain, int x, int y, Cell liquid)
    {
        AddBlob(terrain, x, y, 9, Cell.Air);
        AddBlob(terrain, x, y, 9, liquid, from: y + 1);
    }

    /// <summary>It is deepest in the middle.</summary>
    private static void AddPool(Terrain terrain, int middle, int surface, int halfWidth, int depth, Cell liquid)
    {
        for (var x = -halfWidth; x <= halfWidth; x++)
        {
            var part = x / (halfWidth + 1f);
            FillColumn(terrain, middle + x, surface, surface + Mathf.CeilToInt(depth * (1 - part * part)), liquid);
        }
    }

    /// <summary>A round shape, without single blocks that stick out.</summary>
    /// <param name="from">Nothing changes above this.</param>
    private static void AddBlob(Terrain terrain, int centerX, int centerY, int radius, Cell cell, int from = -GroundY)
    {
        for (var x = 1 - radius; x < radius; x++)
        {
            var half = Mathf.CeilToInt(Mathf.Sqrt(radius * radius - x * x)) - 1;
            FillColumn(terrain, centerX + x, Mathf.Max(from, centerY - half), centerY + half + 1, cell);
        }
    }

    private static void FillColumn(Terrain terrain, int x, int top, int bottom, Cell cell)
    {
        for (var y = top; y < bottom; y++)
        {
            terrain[MiddleX + x, GroundY + y] = cell;
        }
    }
}
