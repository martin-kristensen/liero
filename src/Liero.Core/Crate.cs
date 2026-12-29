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
    private const int Gravity = 40;
    private const int MaxFallSpeed = 1000;

    private int _fallSpeed;

    /// <summary>Lets the drawing code recognise the same crate from tick to tick.</summary>
    public int Id { get; } = id;

    public CrateKind Kind { get; } = kind;

    /// <summary>The weapon inside, or null in the other kinds.</summary>
    public Weapon? Weapon { get; } = weapon;

    /// <summary>The middle of the crate's bottom edge.</summary>
    public Vector Position { get; private set; } = position;

    /// <summary>Falls one tick, unless the crate stands on something.</summary>
    internal void Step(Terrain terrain)
    {
        // MaxFallSpeed is one cell per tick, so the crate cannot skip past the ground.
        _fallSpeed = Math.Min(_fallSpeed + Gravity, MaxFallSpeed);
        var target = Position with { Y = Position.Y + _fallSpeed };

        if (terrain.HasRoom(target, Size, Size))
        {
            Position = target;
        }
        else
        {
            Position = Position with { Y = Units.SnapUp(Position.Y) };
            _fallSpeed = 0;
        }
    }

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
    }
}
