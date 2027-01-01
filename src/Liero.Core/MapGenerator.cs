namespace Liero.Core;

/// <summary>Creates a map from a seed. The same seed and settings always give the same map.</summary>
public static class MapGenerator
{
    /// <summary>All maps have a frame of rock this thick.</summary>
    internal const int BorderThickness = 3;

    /// <summary>How much of the caves can be filled with water, and how much with lava.</summary>
    private const int MostFilledPercent = 70;

    /// <summary>Water is not poured closer to lava than this, or most of it would boil away at once.</summary>
    private const int SafeFromLava = 40;

    /// <summary>In a small map with a lot of lava, there may be no such place.</summary>
    private const int PlacesToTry = 400;

    private const int CaveLength = 45;

    public static Terrain Create(uint seed, MapSettings settings)
    {
        var random = new SeededRandom(seed);
        var (width, height) = (settings.Size.Width, settings.Size.Height);
        var terrain = new Terrain(width, height, Cell.Dirt);

        var rock = 0;
        while (rock < width * height * settings.RockPercent / 100)
        {
            rock += terrain.Replace(
                random.Next(0, width), random.Next(0, height), random.Next(4, 11), Cell.Dirt, Cell.Rock);
        }

        var ground = width * height - rock;
        var open = 0;
        while (open < ground * (100 - settings.DirtPercent) / 100)
        {
            open += DigCave(terrain, random);
        }

        terrain.RemoveLoosePieces();
        AddBorder(terrain);
        if (settings.SandPercent > 0)
        {
            AddSand(terrain, settings.SandPercent, random);
        }

        if (settings.LavaPercent > 0)
        {
            Pour(terrain, Cell.Lava, settings.LavaPercent, random);
        }

        if (settings.WaterPercent > 0)
        {
            Pour(terrain, Cell.Water, settings.WaterPercent, random);
        }

        return terrain;
    }

    /// <summary>Pours water or lava into some of the caves. The rest of them always stay dry.</summary>
    private static void Pour(Terrain terrain, Cell liquid, int percent, SeededRandom random)
    {
        var open = terrain.Cells.Count(Cell.Air);
        var wanted = Math.Min(terrain.Width * terrain.Height * percent / 100, open * MostFilledPercent / 100);
        var poured = 0;
        for (var time = 0; poured < wanted; time++)
        {
            // A lot in the same place, so there are some pools instead of a puddle in each cave.
            var (x, y, radius) = (random.Next(0, terrain.Width), random.Next(0, terrain.Height), random.Next(12, 26));
            if (liquid == Cell.Lava || time > PlacesToTry || !terrain.HasNear(x, y, SafeFromLava, Cell.Lava))
            {
                poured += terrain.Replace(x, y, radius, Cell.Air, liquid);
            }
        }

        SettleLiquids(terrain);
        Cooling.CoolAll(terrain);
    }

    /// <summary>Lets all water and lava flow until it lies still.</summary>
    internal static void SettleLiquids(Terrain terrain)
    {
        var (water, lava) = (new Liquid(terrain, Cell.Water, delay: 1), new Liquid(terrain, Cell.Lava, delay: 1));
        var evaporation = new Evaporation(terrain, ticksToBoil: 1);
        var steam = new List<GameEvent>();
        for (var tick = 0; !water.IsStill || !lava.IsStill || !evaporation.IsOver; tick++)
        {
            water.Step(tick);
            lava.Step(tick);
            evaporation.Step(tick, steam);
        }

        water.Stop();
        lava.Stop();
        evaporation.Stop();
    }

    /// <summary>Turns some of the dirt into sand, and lets it fall to where it stays.</summary>
    private static void AddSand(Terrain terrain, int percent, SeededRandom random)
    {
        var dirt = 0;
        foreach (var cell in terrain.Cells)
        {
            dirt += cell == Cell.Dirt ? 1 : 0;
        }

        var sand = 0;
        while (sand < dirt * percent / 100)
        {
            // Wide and low, like layers in the ground.
            var (x, y) = (random.Next(0, terrain.Width), random.Next(0, terrain.Height));
            for (var step = random.Next(2, 7); step > 0; step--)
            {
                sand += terrain.Replace(x, y, random.Next(6, 12), Cell.Dirt, Cell.Sand);
                x += random.Next(5, 11);
                y += random.Next(-2, 3);
            }
        }

        terrain.RemoveLoosePieces();
        Sand.Settle(terrain);
    }

    /// <summary>Returns the number of cells it removed.</summary>
    private static int DigCave(Terrain terrain, SeededRandom random)
    {
        var x = random.Next(0, terrain.Width);
        var y = random.Next(0, terrain.Height);
        var removed = 0;

        for (var step = 0; step < CaveLength; step++)
        {
            removed += terrain.Replace(x, y, random.Next(5, 10), Cell.Dirt, Cell.Air);
            x += random.Next(-6, 7);
            y += random.Next(-4, 5);
        }

        return removed;
    }

    public static void AddBorder(Terrain terrain)
    {
        for (var y = 0; y < terrain.Height; y++)
        {
            for (var x = 0; x < terrain.Width; x++)
            {
                if (x < BorderThickness || x >= terrain.Width - BorderThickness
                    || y < BorderThickness || y >= terrain.Height - BorderThickness)
                {
                    terrain[x, y] = Cell.Rock;
                }
            }
        }
    }
}
