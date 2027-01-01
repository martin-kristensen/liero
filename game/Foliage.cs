using System;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>
/// Small plants on the grass, chosen when a map starts. They are only for show: worms and shots go through them. A
/// plant is gone for good when the ground below it is destroyed, or when a dirt gun buries it.
/// </summary>
public sealed class Foliage
{
    /// <summary>Plants are made of small blocks, half as wide as a cell.</summary>
    private const float Block = WorldSpace.CellSize / 2;

    /// <summary>How many cells of open air a plant needs above it.</summary>
    private const int RoomAbove = 6;

    private const int LeastSpace = 3;
    private const float Share = 0.145f;

    // Behind the worms and shots, but not so far back that the ground hides it.
    private const float NearestDepth = 0.55f;
    private const float FurthestDepth = 1.1f;

    private static readonly Color Leaf = new(0.33f, 0.62f, 0.22f);
    private static readonly Color Stalk = new(0.93f, 0.88f, 0.76f);
    private static readonly Color Spot = new(1, 0.97f, 0.92f);
    private static readonly Color Pollen = new(1, 0.8f, 0.2f);
    private static readonly Color Bell = new(0.5f, 0.5f, 0.95f);
    private static readonly Color[] Petals =
    [
        new(1, 1, 1),
        new(1, 0.55f, 0.75f),
        new(1, 0.85f, 0.3f),
        new(0.8f, 0.5f, 1),
        new(1, 0.4f, 0.3f),
    ];

    private static readonly Color[] Caps = [new(0.85f, 0.18f, 0.14f), new(0.68f, 0.42f, 0.24f)];

    /// <summary>Tufts of grass are in the list more than once, since there are more of them.</summary>
    private static readonly Action<Plant>[] Kinds =
        [AddTuft, AddTuft, AddTuft, AddFlower, AddFlower, AddBluebell, AddMushroom, AddMushroom];

    private readonly bool[,] _hasPlant;

    public Foliage(Terrain terrain, TerrainColors colors)
    {
        _hasPlant = new bool[terrain.Width, terrain.Height];
        for (var y = 0; y < terrain.Height; y++)
        {
            var last = -LeastSpace;
            for (var x = 0; x < terrain.Width; x++)
            {
                if (colors.HasGrassOnTop(x, y) && x - last >= LeastSpace && HasRoom(terrain, x, y)
                    && Random(x, y, 1) < Share)
                {
                    _hasPlant[x, y] = true;
                    last = x;
                }
            }
        }
    }

    /// <summary>Adds the plant that stands on this cell, if there is one.</summary>
    /// <param name="ground">The top left corner of the cell's front.</param>
    public void AddTo(MeshBuilder mesh, Terrain terrain, int x, int y, Vector3 ground)
    {
        if (!_hasPlant[x, y])
        {
            return;
        }

        if (terrain.IsSolid(x, y - 1))
        {
            _hasPlant[x, y] = false;
            return;
        }

        var depth = Mathf.Lerp(NearestDepth, FurthestDepth, Random(x, y, 2));
        var root = ground + new Vector3(WorldSpace.CellSize / 2, 0, -depth);
        Kinds[(int)(Random(x, y, 3) * (Kinds.Length - 0.01f))](new Plant(mesh, root, x, y));
    }

    public bool HasPlant(int x, int y) => _hasPlant[x, y];

    public void Restore(int x, int y, bool hasPlant) => _hasPlant[x, y] = hasPlant;

    /// <summary>For a cell that is destroyed.</summary>
    public void Remove(int x, int y) => _hasPlant[x, y] = false;

    private static bool HasRoom(Terrain terrain, int x, int y)
    {
        for (var above = 1; above <= RoomAbove; above++)
        {
            if (terrain.IsSolid(x, y - above))
            {
                return false;
            }
        }

        return true;
    }

    private static void AddTuft(Plant plant)
    {
        plant.Add(-2, 0, 1, plant.Pick(4, 2, 4), Leaf.Darkened(0.15f));
        plant.Add(-1, 0, 1, plant.Pick(5, 4, 7), Leaf);
        plant.Add(0, 0, 1, plant.Pick(6, 3, 5), Leaf.Darkened(0.1f));
        plant.Add(1, 0, 1, plant.Pick(7, 4, 6), Leaf.Lightened(0.1f));
        plant.Add(2, 0, 1, plant.Pick(8, 2, 4), Leaf.Darkened(0.05f));
    }

    private static void AddFlower(Plant plant)
    {
        var height = plant.Pick(4, 4, 7);
        var petals = Petals[plant.Pick(5, 0, Petals.Length - 1)];
        plant.Add(0, 0, 1, height, Leaf);
        plant.Add(plant.Pick(6, 0, 1) * 2 - 1, 1, 1, 1, Leaf.Lightened(0.1f));
        plant.Add(-1, height, 1, 1, petals);
        plant.Add(1, height, 1, 1, petals);
        plant.Add(0, height - 1, 1, 1, petals.Darkened(0.08f), forwards: 1);
        plant.Add(0, height + 1, 1, 1, petals);
        plant.Add(0, height, 1, 1, Pollen, forwards: 1);
    }

    /// <summary>A bent stalk with bells that hang from it.</summary>
    private static void AddBluebell(Plant plant)
    {
        var height = plant.Pick(4, 5, 7);
        plant.Add(0, 0, 1, height, Leaf.Darkened(0.1f));
        plant.Add(1, height, 2, 1, Leaf.Darkened(0.1f));
        plant.Add(2, height - 2, 1, 2, Bell);
        plant.Add(-1, height - 3, 1, 2, Bell.Lightened(0.12f));
        plant.Add(1, height - 4, 1, 1, Bell.Darkened(0.1f));
    }

    private static void AddMushroom(Plant plant)
    {
        var height = plant.Pick(4, 2, 4);
        var cap = Caps[plant.Pick(5, 0, Caps.Length - 1)];
        plant.Add(0, 0, 1, height, Stalk);
        plant.Add(-2, height, 5, 1, cap, thickness: 5);
        plant.Add(-1, height + 1, 3, 1, cap.Lightened(0.08f), thickness: 3);
        if (cap == Caps[0])
        {
            plant.Add(-1, height, 1, 1, Spot, forwards: 3);
            plant.Add(1, height + 1, 1, 1, Spot, forwards: 2);
        }

        // A little one beside it.
        if (plant.Pick(6, 0, 2) == 0)
        {
            plant.Add(4, 0, 1, 1, Stalk);
            plant.Add(3, 1, 3, 1, cap, thickness: 3);
        }
    }

    /// <summary>A number from 0 to 1 that is always the same for the same cell and use.</summary>
    private static float Random(int x, int y, int use) => TerrainColors.Random(x + use * 1009, y + use * 2003);

    /// <summary>One plant while it is being built. All sizes are in blocks, counted from its root.</summary>
    private readonly record struct Plant(MeshBuilder Mesh, Vector3 Root, int X, int Y)
    {
        /// <summary>A number in this range, which is always the same for the same plant and use.</summary>
        public int Pick(int use, int least, int most) =>
            least + (int)(Random(X, Y, use) * (most - least + 0.99f));

        /// <param name="forwards">How many blocks it sticks out towards the screen.</param>
        public void Add(int left, int bottom, int width, int height, Color color, int thickness = 1, int forwards = 0)
        {
            var size = new Vector3(width, height, thickness) * Block;
            var corner = Root + new Vector3(left - 0.5f, bottom, forwards + thickness / 2f) * Block;
            Mesh.AddBox(corner + new Vector3(0, size.Y, 0), size, color);
        }
    }
}
