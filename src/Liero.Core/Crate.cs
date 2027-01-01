namespace Liero.Core;

public enum CrateKind
{
    Weapon,
    Health,
    PowerUp,
}

/// <summary>A crate with a weapon, health or a power-up in it. It falls to the ground and waits for a worm to touch it.</summary>
public sealed class Crate(int id, CrateKind kind, Weapon? weapon, Vector position)
{
    public const int Size = 8 * Units.PerCell;

    /// <summary>Twice as much as a worm, so it takes a while to destroy.</summary>
    public const int StartHealth = 200;

    private const int Gravity = 40;
    private const int MaxFallSpeed = 1000;

    /// <summary>Ticks until lava has burned it up.</summary>
    private const int TimeInLava = 5 * World.TicksPerSecond;

    private int _fallSpeed;
    private int _ticksInLava;

    /// <summary>Lets the drawing code recognise the same crate from tick to tick.</summary>
    public int Id { get; } = id;

    public CrateKind Kind { get; } = kind;

    /// <summary>The weapon inside, or null in the other kinds.</summary>
    public Weapon? Weapon { get; } = weapon;

    /// <summary>The middle of the crate's bottom edge.</summary>
    public Vector Position { get; private set; } = position;

    public Vector Center => Position with { Y = Position.Y - Size / 2 };

    /// <summary>It only loses health in worlds where crates can be destroyed.</summary>
    public int Health { get; private set; } = StartHealth;

    internal bool IsDestroyed => Health == 0;

    /// <summary>Whether lava has burned it up, which happens in all worlds.</summary>
    internal bool HasBurned => _ticksInLava >= TimeInLava;

    internal bool IsInLava(Terrain terrain) => Buoyancy.DepthIn(Cell.Lava, terrain, Position, Size) > 0;

    /// <summary>Falls one tick, unless the crate stands on something. In water and lava it floats.</summary>
    internal void Step(Terrain terrain)
    {
        _ticksInLava = IsInLava(terrain) ? _ticksInLava + 1 : 0;

        // MaxFallSpeed is one cell per tick, so the crate cannot skip past the ground.
        _fallSpeed = Buoyancy.FallSpeed(terrain, Position, Size, _fallSpeed, Gravity, MaxFallSpeed);
        var target = Position with { Y = Position.Y + _fallSpeed };

        if (terrain.HasRoom(target, Size, Size))
        {
            Position = target;
        }
        else
        {
            Position = _fallSpeed > 0 ? Position with { Y = Units.SnapUp(Position.Y) } : Position;
            _fallSpeed = 0;
        }
    }

    /// <summary>Sand that runs in under the crate pushes it up.</summary>
    internal void RiseInSand(Terrain terrain) => Position = terrain.LiftBySand(Position, Size, Size);

    internal void TakeDamage(int damage) => Health = Math.Max(0, Health - damage);

    internal bool Contains(Vector point) =>
        Math.Abs(point.X - Position.X) <= Size / 2 && point.Y <= Position.Y && point.Y >= Position.Y - Size;

    internal bool Touches(Worm worm) =>
        Math.Abs(worm.Position.X - Position.X) < (Worm.Width + Size) / 2
        && worm.Position.Y > Position.Y - Size
        && worm.Position.Y - Worm.Height < Position.Y;

    internal void AddTo(ref Checksum checksum)
    {
        checksum.Add(Id);
        checksum.Add((int)Kind);
        checksum.Add(Weapon == null ? -1 : Weapon.All.IndexOf(Weapon));
        checksum.Add(Position.X);
        checksum.Add(Position.Y);
        checksum.Add(_fallSpeed);
        checksum.Add(_ticksInLava);
        checksum.Add(Health);
    }
}
