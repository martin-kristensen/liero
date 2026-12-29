namespace Liero.Core;

/// <summary>A ninja rope. The hook flies in an arc until it hits something solid, then holds its worm.
/// It does not pull the worm in, the worm has to climb.</summary>
/// <param name="velocity">The speed of the throw, with the worm's own speed added.</param>
/// <param name="reach">How long the rope is.</param>
public sealed class Rope(Vector position, Vector velocity, int reach)
{
    public const int ThrowSpeed = 6000;
    public const int StartReach = 180 * Units.PerCell;

    private const int Gravity = 80;

    /// <summary>A hook that has flown this long has lost its force. Straight up, that is at the top of the throw.</summary>
    private const int MaxFlight = 70;

    private const int MinLength = 8 * Units.PerCell;
    private const int ClimbSpeed = 900;

    // The rope is a spring: the further it is stretched, the harder it pulls, up to a limit.
    private const int Stretchiness = 50;
    private const int MaxPull = 400;

    /// <summary>Slows bouncing along the rope (1/10 per tick), but not swinging across it.</summary>
    private const int BounceDamping = 10;

    private readonly int _reach = reach;
    private Vector _velocity = velocity;
    private int _flight;

    /// <summary>Where the hook is.</summary>
    public Vector Position { get; private set; } = position;

    public bool IsAttached { get; private set; }

    /// <summary>Whether the throw missed. The hook then falls down, and is gone when it lands.</summary>
    public bool HasMissed { get; private set; }

    /// <summary>The rope only pulls while the worm is further away from the hook than this.</summary>
    public int Length { get; private set; } = reach;

    /// <summary>Moves the hook one tick. Returns false when the rope is gone.</summary>
    internal bool Step(Terrain terrain, Vector wormCenter)
    {
        if (IsAttached)
        {
            // Blasting away the ground around the hook breaks the rope loose.
            return IsInGround(terrain);
        }

        _velocity = _velocity with { Y = _velocity.Y + Gravity };
        HasMissed |= ++_flight > MaxFlight;

        var start = Position;
        var steps = Math.Max(Math.Abs(_velocity.X), Math.Abs(_velocity.Y)) / Units.PerCell + 1;
        for (var step = 1; step <= steps; step++)
        {
            Position = new Vector(start.X + _velocity.X * step / steps, start.Y + _velocity.Y * step / steps);
            if (IsInGround(terrain))
            {
                IsAttached = !HasMissed;
                Length = Math.Min(_reach, Position.DistanceTo(wormCenter));
                return IsAttached;
            }
        }

        if (Position.DistanceTo(wormCenter) > _reach)
        {
            StopAtTheEnd(wormCenter);
        }

        return true;
    }

    /// <summary>Climbs for one tick: 1 is up towards the hook, -1 is down.</summary>
    internal void Climb(int direction, Vector wormCenter)
    {
        if (!IsAttached)
        {
            return;
        }

        if (direction > 0)
        {
            // Take in any slack at once, so climbing starts right away.
            Length = Math.Min(Length, Position.DistanceTo(wormCenter));
        }

        Length = Math.Clamp(Length - direction * ClimbSpeed, MinLength, _reach);
    }

    /// <summary>How much the rope changes the worm's speed this tick.</summary>
    internal Vector PullOn(Vector wormCenter, Vector wormVelocity)
    {
        var distance = Position.DistanceTo(wormCenter);
        if (!IsAttached || distance <= Length)
        {
            return default;
        }

        long toHookX = Position.X - wormCenter.X;
        long toHookY = Position.Y - wormCenter.Y;
        var speedTowardsHook = (toHookX * wormVelocity.X + toHookY * wormVelocity.Y) / distance;
        var pull = Math.Min((distance - Length) / Stretchiness, MaxPull) - speedTowardsHook / BounceDamping;
        return new Vector((int)(toHookX * pull / distance), (int)(toHookY * pull / distance));
    }

    internal void AddTo(ref Checksum checksum)
    {
        checksum.Add(Position.X);
        checksum.Add(Position.Y);
        checksum.Add(_velocity.X);
        checksum.Add(_velocity.Y);
        checksum.Add(_flight);
        checksum.Add(IsAttached ? 1 : 0);
        checksum.Add(HasMissed ? 1 : 0);
        checksum.Add(Length);
    }

    /// <summary>The rope is all out: it holds the hook back, which then only falls.</summary>
    private void StopAtTheEnd(Vector wormCenter)
    {
        if (!HasMissed)
        {
            HasMissed = true;
            _velocity = default;
        }

        long distance = Position.DistanceTo(wormCenter);
        Position = new Vector(
            wormCenter.X + (int)((Position.X - wormCenter.X) * (long)_reach / distance),
            wormCenter.Y + (int)((Position.Y - wormCenter.Y) * (long)_reach / distance));
    }

    private bool IsInGround(Terrain terrain) =>
        terrain.IsSolid(Units.ToCell(Position.X), Units.ToCell(Position.Y));
}
