using System.Collections.Generic;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>
/// Drops of blood that fly from a worm and color the ground where they land. The drops themselves are not drawn,
/// since the blood in <see cref="Effects"/> flies the same way. All sizes are in cells, and times in ticks.
/// </summary>
public sealed class Splatter(TerrainView terrainView)
{
    private const int DropsPerDeath = 90;
    private const int DamagePerDrop = 3;

    private const float MinSpeed = 0.3f;
    private const float MaxSpeed = 1.6f;
    private const float Gravity = 0.06f;

    /// <summary>How much the hit throws the drops its own way, compared to a drop's own speed.</summary>
    private const float HitSpeed = 0.7f;

    private const int LongestTrickle = 5;

    private readonly List<Drop> _drops = [];

    public void Show(GameEvent gameEvent, Color color)
    {
        if (gameEvent.Kind == GameEventKind.WormHurt)
        {
            Throw(gameEvent, color, 1 + gameEvent.Amount / DamagePerDrop, maxSize: 1);
        }
        else if (gameEvent.Kind == GameEventKind.WormDied)
        {
            Throw(gameEvent, color, DropsPerDeath, maxSize: 2);
        }
    }

    public void Clear() => _drops.Clear();

    /// <summary>Moves all drops one tick. Everything outside the map is solid, so they all land in the end.</summary>
    public void Step(Terrain terrain) => _drops.RemoveAll(drop => Land(drop, terrain));

    private void Throw(GameEvent hit, Color color, int amount, int maxSize)
    {
        var start = new Vector2(hit.Position.X, hit.Position.Y) / Units.PerCell;
        var push = new Vector2(hit.HitDirection.X, hit.HitDirection.Y).Normalized() * HitSpeed;
        for (var i = 0; i < amount; i++)
        {
            var velocity = Vector2.Right.Rotated(GD.Randf() * Mathf.Tau) * (float)GD.RandRange(MinSpeed, MaxSpeed);
            _drops.Add(new Drop(start, velocity + push, color, GD.RandRange(0, maxSize)));
        }
    }

    /// <summary>Moves a drop in steps of at most one cell, so it cannot jump over thin ground.</summary>
    private bool Land(Drop drop, Terrain terrain)
    {
        drop.Velocity += new Vector2(0, Gravity);
        var steps = Mathf.CeilToInt(drop.Velocity.Length());
        for (var i = 0; i < steps; i++)
        {
            drop.Position += drop.Velocity / steps;
            var x = Mathf.FloorToInt(drop.Position.X);
            var y = Mathf.FloorToInt(drop.Position.Y);
            if (terrain.IsSolid(x, y))
            {
                AddSpot(drop, x, y);
                return true;
            }
        }

        return false;
    }

    /// <summary>Colors a round spot, and lets a little run down from it.</summary>
    private void AddSpot(Drop drop, int centerX, int centerY)
    {
        for (var dy = -drop.Size; dy <= drop.Size; dy++)
        {
            for (var dx = -drop.Size; dx <= drop.Size; dx++)
            {
                if (dx * dx + dy * dy <= drop.Size * drop.Size)
                {
                    terrainView.Stain(centerX + dx, centerY + dy, drop.Color);
                }
            }
        }

        var trickle = GD.RandRange(0, LongestTrickle);
        for (var dy = 1; dy <= trickle; dy++)
        {
            terrainView.Stain(centerX, centerY + drop.Size + dy, drop.Color);
        }
    }

    private sealed class Drop(Vector2 position, Vector2 velocity, Color color, int size)
    {
        public Vector2 Position { get; set; } = position;

        public Vector2 Velocity { get; set; } = velocity;

        public Color Color { get; } = color;

        /// <summary>The radius of the spot it makes. Zero is a single cell.</summary>
        public int Size { get; } = size;
    }
}
