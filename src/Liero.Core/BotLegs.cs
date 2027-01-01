namespace Liero.Core;

/// <summary>Gets a bot from one place to another: it runs, jumps, digs, shoots its way up and climbs a rope.</summary>
internal sealed class BotLegs(Terrain terrain, SeededRandom random)
{
    /// <summary>Ticks between looking for a new way.</summary>
    private const int LookDelay = 20;

    /// <summary>It looks for a new way at once when the goal moves this far.</summary>
    private const int NewGoalDistance = 25 * Units.PerCell;

    /// <summary>How many squares ahead it looks.</summary>
    private const int WayLength = 14;

    /// <summary>How many squares ahead it moves towards.</summary>
    private const int StepsAhead = 2;

    private const int CloseEnough = 2 * Units.PerCell;

    /// <summary>It jumps when it has to get this far up, and needs a rope when it is further than a jump.</summary>
    private const int StepUp = 5 * Units.PerCell;

    /// <summary>It dives when it has to get this far down in water.</summary>
    private const int DiveDepth = 3 * Units.PerCell;

    private const int HighestJump = 18 * Units.PerCell;

    private const int DigTolerance = 150;
    private const int RopeTolerance = 30;
    private const int ShootTolerance = 20;

    /// <summary>It gives up a rope when it has not come any higher for this long.</summary>
    private const int MaxRopeWait = 40;

    /// <summary>A worm needs this much room above it to jump.</summary>
    private const int HeadRoom = 6 * Units.PerCell;

    /// <summary>It shoots a shaft when the highest place on its way is at most this far to the side.</summary>
    private const int ShaftWidth = 25 * Units.PerCell;

    /// <summary>It gives up a shaft after this long, and tries in another way for a while.</summary>
    private const int MaxShaftTicks = 420;
    private const int ShaftPause = 300;

    /// <summary>The hook stops being useful this close to it.</summary>
    private const int NearHook = 11 * Units.PerCell;
    private const int LeastRopeGain = 15 * Units.PerCell;

    // It is stuck when it has hardly moved for a while. Then it tries something else for a moment.
    private const int StuckTicks = 75;
    private const int StuckDistance = 7 * Units.PerCell;
    private const int BreakFreeTicks = 45;

    private readonly BotMap _map = new(terrain);
    private int _ticksToLook;
    private Vector _goal;
    private Vector _lastPlace;
    private int _ticksAtPlace;
    private int _breakFreeTicks;
    private PlayerInput _breakFreeInput;
    private int? _ropeAngle;
    private int _ropeWait;
    private int _ropeTop;
    private int? _shaftTop;
    private int _shaftTicks;

    /// <summary>The weapon it would like to have in its hands to shoot dirt with, or null when it does not need one.</summary>
    public Weapon? WantedWeapon { get; private set; }

    /// <summary>The buttons for the next tick on the way to the goal.</summary>
    public PlayerInput GoTo(Worm worm, Vector goal, PlayerInput previous)
    {
        WantedWeapon = null;
        if (--_ticksToLook <= 0 || goal.DistanceTo(_goal) > NewGoalDistance)
        {
            _ticksToLook = LookDelay;
            _goal = goal;
            _map.FindWays(goal, worm.Center);
        }

        if (_breakFreeTicks > 0)
        {
            _breakFreeTicks--;
            return _breakFreeInput | (worm.CanJump(terrain) ? Press(PlayerInput.Jump, previous) : PlayerInput.None);
        }

        if (IsStuck(worm))
        {
            TryToBreakFree();
        }

        var way = _map.WayFrom(worm.Center, WayLength);
        var next = way.Count == 0 ? goal : way[Math.Min(StepsAhead, way.Count) - 1];
        if (_ropeAngle != null || worm.Rope != null)
        {
            return UseRope(worm, next, way.Count == 0 ? goal.Y : way.Min(place => place.Y), previous);
        }

        if (ShootShaft(worm, way, goal) is { } shoot)
        {
            return shoot;
        }

        var input = RunTowards(worm, next);
        var needsDigging = way.Take(StepsAhead + 1).Any(_map.NeedsDigging);
        if (next.Y - worm.Center.Y > DiveDepth && worm.IsSwimming(terrain))
        {
            // It can not aim while it dives, so to dig in the bottom it aims first.
            var dig = needsDigging ? DigTowards(worm, next) : PlayerInput.Dig;
            return dig.HasFlag(PlayerInput.Dig)
                ? input | PlayerInput.Climb | PlayerInput.AimDown | (needsDigging ? PlayerInput.Dig : PlayerInput.None)
                : input | dig;
        }

        if (needsDigging)
        {
            input |= DigTowards(worm, next);
        }

        var canJump = worm.CanJump(terrain);
        if (canJump && !needsDigging && way.Count > 0)
        {
            var top = way.Min(place => place.Y);
            if (worm.Center.Y - top > HighestJump && FindHook(worm, top) is { } angle)
            {
                StartRope(angle);
                return PlayerInput.None;
            }
        }

        if (canJump && worm.Center.Y - next.Y > StepUp)
        {
            input |= Press(PlayerInput.Jump, previous);
        }

        return input;
    }

    /// <summary>For a bot that has stopped to fight, so it does not think that it is stuck, or hang in its rope.</summary>
    public PlayerInput Stop(Worm worm, PlayerInput previous)
    {
        _ticksAtPlace = 0;
        _breakFreeTicks = 0;
        _ropeAngle = null;
        _shaftTop = null;
        WantedWeapon = null;
        return worm.Rope == null ? PlayerInput.None : Press(PlayerInput.Jump, previous);
    }

    /// <summary>Turns the aim one step. Returns nothing when it is close enough.</summary>
    public static PlayerInput AimAt(Worm worm, int aim, int tolerance = 0) =>
        aim - worm.Aim > tolerance ? PlayerInput.AimUp
        : worm.Aim - aim > tolerance ? PlayerInput.AimDown
        : PlayerInput.None;

    /// <summary>For buttons that only work when they go down, so it lets go of them in between.</summary>
    public static PlayerInput Press(PlayerInput button, PlayerInput previous) =>
        previous.HasFlag(button) ? PlayerInput.None : button;

    private static PlayerInput RunTowards(Worm worm, Vector place) =>
        place.X - worm.Center.X > CloseEnough ? PlayerInput.Right
        : worm.Center.X - place.X > CloseEnough ? PlayerInput.Left
        : PlayerInput.None;

    private static PlayerInput DigTowards(Worm worm, Vector place)
    {
        var aim = (place - worm.Center).Steepness();
        var isAimed = Math.Abs(aim - worm.Aim) <= DigTolerance;
        return AimAt(worm, aim, tolerance: 15) | (isAimed ? PlayerInput.Dig : PlayerInput.None);
    }

    /// <summary>
    /// Stands still and shoots straight up until there is room for the rope and the worm. Returns null when there is
    /// nothing to shoot, or no good weapon for it.
    /// </summary>
    private PlayerInput? ShootShaft(Worm worm, List<Vector> way, Vector goal)
    {
        _shaftTicks--;
        if (!worm.IsOnGround(terrain) || way.Count == 0 || (_shaftTop == null && _shaftTicks > 0))
        {
            return null;
        }

        if (_shaftTop == null)
        {
            var highest = way.MinBy(place => place.Y);
            if (Math.Abs(highest.X - worm.Center.X) > ShaftWidth)
            {
                return null;
            }

            _shaftTop = highest.Y;
            _shaftTicks = MaxShaftTicks;
        }

        var ceiling = BotDigging.FindCeiling(terrain, worm, _shaftTop.Value);
        if (ceiling is not { } dirt || _shaftTicks <= 0)
        {
            var hasTried = _shaftTicks < MaxShaftTicks;
            if (ceiling == null && hasTried)
            {
                StartRope(900);
            }

            _shaftTicks = hasTried ? ShaftPause : 0;
            _shaftTop = null;
            return _ropeAngle == null ? null : PlayerInput.None;
        }

        if (worm.HeldWeapon is not { } held || !BotDigging.IsGoodFor(held.Weapon, worm, dirt, goal))
        {
            WantedWeapon = BotDigging.BestWeapon(worm, dirt, goal);
            if (WantedWeapon != null)
            {
                // Aims while it switches.
                return AimAt(worm, 900);
            }

            _shaftTop = null;
            _shaftTicks = 0;
            return null;
        }

        _ticksAtPlace = 0;
        WantedWeapon = held.Weapon;
        var up = dirt - worm.Center;
        var aim = up.Steepness();
        var turn = up.X == 0 || up.X > 0 == worm.FacesRight ? PlayerInput.None
            : up.X > 0 ? PlayerInput.Right : PlayerInput.Left;
        return turn | AimAt(worm, aim, tolerance: 7)
            | (Math.Abs(worm.Aim - aim) < ShootTolerance ? PlayerInput.Fire : PlayerInput.None);
    }

    private bool IsStuck(Worm worm)
    {
        if (worm.Position.DistanceTo(_lastPlace) > StuckDistance)
        {
            _lastPlace = worm.Position;
            _ticksAtPlace = 0;
        }

        return ++_ticksAtPlace > StuckTicks && _ropeAngle == null;
    }

    private void TryToBreakFree()
    {
        _ticksAtPlace = 0;
        _breakFreeTicks = BreakFreeTicks;
        _breakFreeInput = PlayerInput.Dig
            | (random.Next(0, 2) == 0 ? PlayerInput.Left : PlayerInput.Right)
            | (random.Next(0, 3) == 0 ? PlayerInput.AimDown : PlayerInput.AimUp);
    }

    private void StartRope(int angle)
    {
        _ropeAngle = angle;
        _ropeWait = 0;
        _ropeTop = int.MaxValue;
    }

    /// <summary>Throws a rope at the angle it has chosen, climbs it, and jumps off at the top.</summary>
    private PlayerInput UseRope(Worm worm, Vector next, int top, PlayerInput previous)
    {
        // Turning the aim takes time, but that is no reason to give up.
        if (worm.Center.Y < _ropeTop - Units.PerCell || (worm.Rope == null && previous.HasFlag(PlayerInput.AimUp)))
        {
            _ropeTop = Math.Min(_ropeTop, worm.Center.Y);
            _ropeWait = 0;
        }

        if (worm.Rope is { HasMissed: true })
        {
            return LetGo(worm, previous);
        }

        if (++_ropeWait > MaxRopeWait)
        {
            // Probably under a ledge.
            TryToBreakFree();
            return LetGo(worm, previous);
        }

        if (worm.Rope is { } rope)
        {
            var isDone = rope.IsAttached
                && (rope.Position.DistanceTo(worm.Center) < NearHook || worm.Center.Y < top);
            if (isDone)
            {
                return LetGo(worm, previous) | PlayerInput.AimUp | RunTowards(worm, next);
            }

            // A narrow shaft can need some help, but not where the hook holds on.
            var isTight = rope.Position.DistanceTo(worm.Center) > 2 * NearHook
                && _map.NeedsDigging(worm.Center with { Y = worm.Center.Y - HeadRoom });
            return PlayerInput.Climb | PlayerInput.AimUp | RunTowards(worm, next)
                | (isTight ? PlayerInput.Dig : PlayerInput.None);
        }

        if (_ropeAngle is not { } angle)
        {
            return PlayerInput.None;
        }

        var facesRight = angle <= 900;
        var aim = facesRight ? angle : 1800 - angle;
        var input = AimAt(worm, aim, tolerance: 15);
        if (worm.FacesRight != facesRight)
        {
            return input | (facesRight ? PlayerInput.Right : PlayerInput.Left);
        }

        if (_map.NeedsDigging(worm.Center with { Y = worm.Center.Y - HeadRoom }))
        {
            input |= PlayerInput.Dig;
        }

        // The first press jumps, and the next one, in the air, throws the rope.
        return Math.Abs(aim - worm.Aim) <= RopeTolerance ? input | Press(PlayerInput.Jump, previous) : input;
    }

    private PlayerInput LetGo(Worm worm, PlayerInput previous)
    {
        _ropeAngle = null;
        return worm.Rope == null ? PlayerInput.None : Press(PlayerInput.Jump, previous);
    }

    /// <summary>The angle where the rope gets a hold high up, and as close to straight above as possible.</summary>
    private int? FindHook(Worm worm, int top)
    {
        var center = worm.Center;
        int? best = null;
        var bestHeight = center.Y - LeastRopeGain;
        for (var angle = 450; angle <= 1350; angle += 75)
        {
            for (var distance = 1; distance < Rope.StartReach / Units.PerCell; distance++)
            {
                var way = Vector.FromAngle(angle, distance * Units.PerCell);
                var place = new Vector(center.X + way.X, center.Y + way.Y);
                if (!terrain.IsSolid(Units.ToCell(place.X), Units.ToCell(place.Y)))
                {
                    continue;
                }

                // Higher than it needs to go is no better.
                var height = Math.Max(place.Y, top - NearHook);
                if (height < bestHeight)
                {
                    (best, bestHeight) = (angle, height);
                }

                break;
            }
        }

        return best;
    }
}
