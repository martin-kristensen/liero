namespace Liero.Core;

/// <summary>A rocket or bullet in the air.</summary>
public sealed class Projectile(int id, Worm owner, Weapon weapon, Vector position, Vector velocity)
{
    private Worm? _hitWorm;

    /// <summary>Lets the drawing code recognise the same projectile from tick to tick.</summary>
    public int Id { get; } = id;

    public Worm Owner { get; } = owner;

    public Weapon Weapon { get; } = weapon;

    public Vector Position { get; private set; } = position;

    public Vector Velocity { get; private set; } = velocity;

    /// <summary>Flies one tick. Returns true if it hit something and must explode.</summary>
    internal bool Step(Terrain terrain, IReadOnlyList<Worm> worms)
    {
        Velocity = Velocity with { Y = Velocity.Y + Weapon.Gravity };
        var start = Position;

        // Check the whole path in steps of at most one cell, so a fast shot cannot skip a thin wall.
        var steps = Math.Max(Math.Abs(Velocity.X), Math.Abs(Velocity.Y)) / Units.PerCell + 1;
        for (var step = 1; step <= steps; step++)
        {
            Position = new Vector(start.X + Velocity.X * step / steps, start.Y + Velocity.Y * step / steps);

            _hitWorm = FindHitWorm(worms);
            if (_hitWorm != null || terrain.IsSolid(Units.ToCell(Position.X), Units.ToCell(Position.Y)))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>How much an explosion at the current position hurts this worm.</summary>
    internal int DamageTo(Worm worm)
    {
        var radius = Weapon.BlastRadius * Units.PerCell;
        var distance = Position.DistanceTo(worm.Center);
        var blastDamage = distance >= radius ? 0 : Weapon.BlastDamage * (radius - distance) / radius;
        return blastDamage + (worm == _hitWorm ? Weapon.HitDamage : 0);
    }

    internal void AddTo(ref Checksum checksum)
    {
        checksum.Add(Id);
        checksum.Add(Position.X);
        checksum.Add(Position.Y);
        checksum.Add(Velocity.X);
        checksum.Add(Velocity.Y);
    }

    /// <summary>A shot starts inside its owner, so it flies through that worm.</summary>
    private Worm? FindHitWorm(IReadOnlyList<Worm> worms)
    {
        foreach (var worm in worms)
        {
            if (worm != Owner && worm.IsAlive && worm.Contains(Position))
            {
                return worm;
            }
        }

        return null;
    }
}
