namespace Liero.Core;

/// <summary>A ninja rope. The hook flies until it hits something solid, then holds its worm.
/// It does not pull the worm in, the worm has to climb.</summary>
public sealed class Rope(Vector position, Vector velocity)
{
    public const int ThrowSpeed = 5000;
    private const int MaxReach = 120 * Units.PerCell;

    private const int MinLength = 8 * Units.PerCell;
    private const int ClimbSpeed = 900;

    // The rope is a spring: the further it is stretched, the harder it pulls, up to a limit.
    private const int Stretchiness = 50;
    private const int MaxPull = 200;

    /// <summary>Slows bouncing along the rope (1/10 per tick), but not swinging across it.</summary>
    private const int BounceDamping = 10;

    /// <summary>Where the hook is.</summary>
    public Vector Position { get; private set; } = position;

    public bool IsAttached { get; private set; }

    /// <summary>The rope only pulls while the worm is further away from the hook than this.</summary>
    public int Length { get; private set; } = MaxReach;

    /// <summary>Moves the hook one tick. Returns false when the rope is gone.</summary>
    internal bool Step(Terrain terrain, Vector wormCenter)
    {
        if (IsAttached)
        {
            // Blasting away the ground around the hook breaks the rope loose.
            return IsInGround(terrain);
        }

        var start = Position;
        var steps = ThrowSpeed / Units.PerCell;
        for (var step = 1; step <= steps; step++)
        {
            Position = new Vector(start.X + velocity.X * step / steps, start.Y + velocity.Y * step / steps);
            if (IsInGround(terrain))
            {
                IsAttached = true;
                Length = Position.DistanceTo(wormCenter);
                return true;
            }
        }

        return Position.DistanceTo(wormCenter) <= MaxReach;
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

        Length = Math.Clamp(Length - direction * ClimbSpeed, MinLength, MaxReach);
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
        checksum.Add(velocity.X);
        checksum.Add(velocity.Y);
        checksum.Add(IsAttached ? 1 : 0);
        checksum.Add(Length);
    }

    private bool IsInGround(Terrain terrain) =>
        terrain.IsSolid(Units.ToCell(Position.X), Units.ToCell(Position.Y));
}
