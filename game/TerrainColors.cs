using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>
/// Picks the color of every cell when a map starts. Grass only grows where the map was open from the
/// start, so freshly dug tunnels show bare dirt. Blood colors the ground until that ground is gone.
/// </summary>
public sealed class TerrainColors
{
    private const int MaxGrassDepth = 3;

    /// <summary>How much of the ground is covered by blood. A little still shines through.</summary>
    private const float StainStrength = 0.8f;

    private static readonly Color DryDirt = new(0.62f, 0.41f, 0.24f);
    private static readonly Color WetDirt = new(0.42f, 0.26f, 0.16f);
    private static readonly Color Pebble = new(0.66f, 0.55f, 0.42f);
    private static readonly Color LightSand = new(0.93f, 0.79f, 0.5f);
    private static readonly Color DarkSand = new(0.82f, 0.65f, 0.38f);
    private static readonly Color LightRock = new(0.6f, 0.62f, 0.67f);
    private static readonly Color DarkRock = new(0.38f, 0.4f, 0.46f);
    private static readonly Color Grass = new(0.3f, 0.52f, 0.2f);

    private static readonly FastNoiseLite Patches = new() { Seed = 1, Frequency = 0.025f };
    private static readonly FastNoiseLite Cracks = new()
    {
        Seed = 2,
        Frequency = 0.05f,
        FractalType = FastNoiseLite.FractalTypeEnum.Ridged,
        FractalOctaves = 2,
    };

    private readonly Color[,] _colors;
    private readonly Color?[,] _stains;
    private readonly bool[,] _hasGrassOnTop;

    public TerrainColors(Terrain terrain)
    {
        _colors = new Color[terrain.Width, terrain.Height];
        _stains = new Color?[terrain.Width, terrain.Height];
        _hasGrassOnTop = new bool[terrain.Width, terrain.Height];

        for (var x = 0; x < terrain.Width; x++)
        {
            // How many cells below open air we are. The top of the map is rock, so it starts deep.
            var depth = MaxGrassDepth;
            for (var y = 0; y < terrain.Height; y++)
            {
                depth = terrain.IsSolid(x, y) ? depth + 1 : 0;
                var isDirt = terrain[x, y] == Cell.Dirt;
                _hasGrassOnTop[x, y] = isDirt && depth == 1;
                _colors[x, y] = terrain[x, y] == Cell.Rock ? RockColor(x, y)
                    : isDirt && depth <= GrassDepth(x) ? GrassColor(x, y)
                    // Air gets a color too, for when a dirt gun fills it.
                    : DirtColor(x, y);
            }
        }
    }

    /// <summary>The color of a cell of this kind. Sand moves, so its color cannot be picked when the map starts.</summary>
    public Color ColorOf(Cell kind, int x, int y)
    {
        var color = kind == Cell.Sand ? SandColor(x, y) : _colors[x, y];
        return _stains[x, y] is { } stain ? color.Lerp(stain, StainStrength) : color;
    }

    public bool HasGrassOnTop(int x, int y) => _hasGrassOnTop[x, y];

    public Color? StainOn(int x, int y) => _stains[x, y];

    public void Stain(int x, int y, Color color) => _stains[x, y] = color.Darkened(0.1f + Random(x, y) * 0.25f);

    /// <summary>For a cell that is destroyed, so new dirt from a dirt gun is clean and bare.</summary>
    public void Clear(int x, int y)
    {
        _stains[x, y] = null;
        _hasGrassOnTop[x, y] = false;
    }

    /// <summary>Takes back what <see cref="Stain"/> or <see cref="Clear"/> did.</summary>
    public void Restore(int x, int y, Color? stain, bool hasGrassOnTop)
    {
        _stains[x, y] = stain;
        _hasGrassOnTop[x, y] = hasGrassOnTop;
    }

    /// <summary>A number from 0 to 1 that looks random, but is always the same for the same cell.</summary>
    public static float Random(int x, int y)
    {
        var hash = unchecked((uint)(x * 73856093) ^ (uint)(y * 19349663));
        hash = unchecked((hash ^ (hash >> 13)) * 1274126177);
        return (hash >> 24) / 255f;
    }

    public static Color SandColor(int x, int y)
    {
        // Like ripples in the sand.
        var darkness = Mathf.Clamp(0.5f + Patches.GetNoise2D(x * 1.5f, y * 5), 0, 1);
        return LightSand.Lerp(DarkSand, darkness).Darkened(Random(x, y) * 0.12f);
    }

    private static int GrassDepth(int x) => 1 + (int)(Random(x, 0) * (MaxGrassDepth - 0.01f));

    private static Color GrassColor(int x, int y) => Grass.Darkened(Random(x, y) * 0.3f);

    private static Color DirtColor(int x, int y)
    {
        // Stretched sideways, so the patches look like layers in the ground.
        var wetness = Mathf.Clamp(0.5f + Patches.GetNoise2D(x, y * 2.5f), 0, 1);
        var color = Random(x, y) > 0.985f ? Pebble : DryDirt.Lerp(WetDirt, wetness);
        return color.Darkened(Random(x, y) * 0.15f);
    }

    private static Color RockColor(int x, int y)
    {
        var crack = Mathf.Clamp(Cracks.GetNoise2D(x, y), 0, 1);
        return LightRock.Lerp(DarkRock, crack * crack).Darkened(Random(x, y) * 0.12f);
    }
}
