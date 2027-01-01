namespace Liero.Core;

/// <summary>
/// The flag of one team. It stands on its platform until an enemy takes it. When that worm dies, the flag falls to the
/// ground, and goes home when a worm of its team touches it or after a while.
/// </summary>
public sealed class Flag(Team team, Vector home)
{
    public const int Width = 6 * Units.PerCell;
    public const int Height = 12 * Units.PerCell;

    public const int PlatformWidth = 15 * Units.PerCell;

    /// <summary>So a flag cannot be lost in a deep hole.</summary>
    public const int ReturnDelay = 30 * World.TicksPerSecond;

    private const int Gravity = 40;
    private const int MaxFallSpeed = 1000;

    /// <summary>Smaller than the flag, so it can always fall where a worm died.</summary>
    private const int FootSize = 4 * Units.PerCell;

    private int _fallSpeed;

    public Team Team { get; } = team;

    /// <summary>The middle of the platform, where the flag stands.</summary>
    public Vector Home { get; } = home;

    /// <summary>The bottom of the pole.</summary>
    public Vector Position { get; private set; } = home;

    /// <summary>The worm that has taken it, or null.</summary>
    public Worm? Carrier { get; private set; }

    public bool IsHome { get; private set; } = true;

    /// <summary>Ticks until a flag on the ground goes home by itself.</summary>
    public int TicksToReturn { get; private set; }

    internal bool IsTouchedBy(Worm worm) => Touches(worm, Position, Width);

    internal bool IsPlatformTouchedBy(Worm worm) => Touches(worm, Home, PlatformWidth);

    /// <summary>Whether dirt in this cell would bury the flag or its platform.</summary>
    internal bool Covers(int x, int y) =>
        Units.BoxCovers(Home, PlatformWidth, Height, x, y)
        || (Carrier == null && Units.BoxCovers(Position, Width, Height, x, y));

    /// <summary>Whether it has fallen into lava, where nobody could get it. A single drop is not enough.</summary>
    internal bool IsInLava(Terrain terrain) =>
        Carrier == null && !IsHome && Buoyancy.DepthIn(Cell.Lava, terrain, Position, FootSize) > 1;

    internal void GiveTo(Worm worm)
    {
        Carrier = worm;
        IsHome = false;
        Position = worm.Position;
    }

    internal void Drop()
    {
        Carrier = null;
        TicksToReturn = ReturnDelay;
        _fallSpeed = 0;
    }

    internal void GoHome()
    {
        Carrier = null;
        IsHome = true;
        TicksToReturn = 0;
        Position = Home;
    }

    /// <summary>Follows the worm that carries it, or falls when it lies on the ground.</summary>
    internal void Step(Terrain terrain)
    {
        if (Carrier != null)
        {
            Position = Carrier.Position;
        }
        else if (!IsHome)
        {
            TicksToReturn--;
            Fall(terrain);
        }
    }

    /// <summary>Sand that runs in under a flag on the ground pushes it up.</summary>
    internal void RiseInSand(Terrain terrain)
    {
        if (Carrier == null && !IsHome)
        {
            Position = terrain.LiftBySand(Position, FootSize, FootSize);
        }
    }

    private void Fall(Terrain terrain)
    {
        // Like a crate, one cell per tick at most, so it cannot skip past the ground.
        _fallSpeed = Buoyancy.FallSpeed(terrain, Position, FootSize, _fallSpeed, Gravity, MaxFallSpeed);
        var target = Position with { Y = Position.Y + _fallSpeed };
        if (terrain.HasRoom(target, FootSize, FootSize))
        {
            Position = target;
        }
        else
        {
            Position = _fallSpeed > 0 ? Position with { Y = Units.SnapUp(Position.Y) } : Position;
            _fallSpeed = 0;
        }
    }

    private static bool Touches(Worm worm, Vector place, int width) =>
        Math.Abs(worm.Position.X - place.X) < (Worm.Width + width) / 2
        && worm.Position.Y > place.Y - Height
        && worm.Position.Y - Worm.Height < place.Y;

    internal void AddTo(ref Checksum checksum)
    {
        checksum.Add(Home.X);
        checksum.Add(Home.Y);
        checksum.Add(Position.X);
        checksum.Add(Position.Y);
        checksum.Add(IsHome ? 1 : 0);
        checksum.Add(TicksToReturn);
        checksum.Add(_fallSpeed);
    }
}
