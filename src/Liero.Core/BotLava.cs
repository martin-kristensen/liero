namespace Liero.Core;

/// <summary>Keeps a bot out of lava, and gets it out again if it falls in.</summary>
internal sealed class BotLava(World world)
{
    // How far ahead it looks for lava when it walks, in cells.
    private const int ClosestStep = 3;
    private const int FurthestStep = 9;
    private const int StepBetween = 3;

    /// <summary>How far to each side it looks for a place to get out, in cells.</summary>
    private const int LongestWay = 70;

    /// <summary>How far up and down it looks for what is below a place, in cells.</summary>
    private const int LookUp = 12;
    private const int LookDown = 80;

    /// <summary>A rope that holds on lower than this does not pull it out.</summary>
    private const int LeastRopeGain = 8 * Units.PerCell;

    /// <summary>Up, and a good way to the side.</summary>
    private const int RopeAim = 600;
    private const int RopeTolerance = 30;

    // It is stuck when it has hardly moved for a while.
    private const int TicksToTry = 60;
    private const int StuckDistance = 10 * Units.PerCell;

    // It stops in front of lava for a moment, in case there is another way. If it still wants to go there, it jumps.
    private const int Patience = 40;
    private const int TimeToCross = 2 * World.TicksPerSecond;

    /// <summary>The side it is getting out to, or none when it is safe.</summary>
    private PlayerInput _wayOut;
    private int _ticksToTry;
    private int _triedFrom;
    private int _ticksStopped;
    private int _ticksToCross;

    /// <summary>The buttons that get it out and to a safe place, or null if it does not have to.</summary>
    public PlayerInput? Escape(Worm worm, PlayerInput previous)
    {
        var isInLava = worm.IsInLava(world.Terrain);
        if (!isInLava && (_wayOut == PlayerInput.None || IsSafe(worm)))
        {
            _wayOut = PlayerInput.None;
            return null;
        }

        if (_wayOut == PlayerInput.None)
        {
            _wayOut = DirectionOut(worm);
            _ticksToTry = TicksToTry;
        }

        if (Math.Abs(worm.Position.X - _triedFrom) > StuckDistance)
        {
            _triedFrom = worm.Position.X;
            _ticksToTry = TicksToTry;
        }

        // When it gets no further, there is a wall, so it tries the other way.
        var isNewTry = --_ticksToTry <= 0;
        if (isNewTry)
        {
            _wayOut = _wayOut == PlayerInput.Right ? PlayerInput.Left : PlayerInput.Right;
            _ticksToTry = TicksToTry;
        }

        var input = _wayOut | PlayerInput.Dig | BotLegs.AimAt(worm, RopeAim, RopeTolerance);
        var jump = BotLegs.Press(PlayerInput.Jump, previous);
        if (worm.Rope is { IsAttached: true } rope)
        {
            var isUseful = !isNewTry && worm.Center.Y - rope.Position.Y > LeastRopeGain;
            return input | (isUseful ? PlayerInput.Climb : jump);
        }

        // Jumping is the quickest way out. In the air, the same button throws a rope, if there is something to hold on to.
        var canJump = isInLava ? worm.CanJump(world.Terrain) : worm.IsOnGround(world.Terrain);
        return canJump || (isInLava && worm.Rope == null && HasHook(worm)) ? input | jump : input;
    }

    /// <summary>
    /// Takes away the buttons that would walk it into lava, and steers away from it in the air. On a rope it swings over.
    /// </summary>
    public PlayerInput StayOut(Worm worm, PlayerInput input, PlayerInput previous)
    {
        if (worm.Rope is { IsAttached: true })
        {
            return input;
        }

        if (_ticksToCross > 0)
        {
            _ticksToCross--;
            return worm.IsOnGround(world.Terrain) ? input | BotLegs.Press(PlayerInput.Jump, previous) : input;
        }

        var safe = StayOut(worm, input);
        _ticksStopped = safe == input ? Math.Max(0, _ticksStopped - 1) : _ticksStopped + 1;
        if (_ticksStopped > Patience)
        {
            _ticksStopped = 0;
            _ticksToCross = TimeToCross;
        }

        return safe;
    }

    private PlayerInput StayOut(Worm worm, PlayerInput input)
    {
        const PlayerInput Sideways = PlayerInput.Left | PlayerInput.Right;
        if (!worm.IsOnGround(world.Terrain) && IsLavaBelow(worm.Position, side: 0, lookUp: 1))
        {
            return (input & ~Sideways) | DirectionOut(worm);
        }

        var (left, right) = (IsLavaBeside(worm, -1), IsLavaBeside(worm, 1));
        return left == right ? input : input & ~(right ? PlayerInput.Right : PlayerInput.Left);
    }

    private bool HasHook(Worm worm)
    {
        if (Math.Abs(worm.Aim - RopeAim) > RopeTolerance)
        {
            return false;
        }

        var angle = worm.FacesRight ? worm.Aim : 1800 - worm.Aim;
        for (var distance = Worm.Height / Units.PerCell; distance < Rope.StartReach / Units.PerCell; distance++)
        {
            var way = Vector.FromAngle(angle, distance * Units.PerCell);
            if (world.Terrain.IsSolid(Units.ToCell(worm.Center.X + way.X), Units.ToCell(worm.Center.Y + way.Y)))
            {
                return true;
            }
        }

        return false;
    }

    private bool IsSafe(Worm worm) =>
        worm.IsOnGround(world.Terrain) && !IsLavaBelow(worm.Position, side: 0, lookUp: 1);

    private PlayerInput DirectionOut(Worm worm)
    {
        for (var cells = 1; cells <= LongestWay; cells++)
        {
            foreach (var side in (ReadOnlySpan<int>)[cells, -cells])
            {
                if (!IsLavaBelow(worm.Position, side, LookUp))
                {
                    return side > 0 ? PlayerInput.Right : PlayerInput.Left;
                }
            }
        }

        return PlayerInput.Right;
    }

    private bool IsLavaBeside(Worm worm, int side)
    {
        for (var step = ClosestStep; step <= FurthestStep; step += StepBetween)
        {
            if (IsLavaBelow(worm.Position, side * step, lookUp: 1))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether lava comes before solid ground when going down from a little above this place.</summary>
    private bool IsLavaBelow(Vector feet, int side, int lookUp)
    {
        var x = Units.ToCell(feet.X) + side;
        var top = Units.ToCell(feet.Y) - lookUp;
        for (var y = top; y < top + LookDown && !world.Terrain.IsSolid(x, y); y++)
        {
            if (world.Terrain[x, y] == Cell.Lava)
            {
                return true;
            }
        }

        return false;
    }
}
