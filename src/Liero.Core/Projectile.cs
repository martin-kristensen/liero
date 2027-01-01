namespace Liero.Core;

/// <summary>Something fired by a worm: a bullet, a rocket, a bouncing grenade, a waiting mine, a flame or a spike ball.</summary>
public sealed class Projectile
{
    /// <summary>Slower bounces make no sound, so a grenade that has come to rest is quiet.</summary>
    private const int MinSpeedToHearBounce = 500;

    /// <summary>A hop goes about two worm heights up, and a little further ahead.</summary>
    private const int HopSpeed = 650;
    private const int HopLift = 1650;

    /// <summary>Ground this high above the place it hits is a wall, and turns a hop around. Less is only a step.</summary>
    private const int WallHeight = 5 * Units.PerCell;

    /// <summary>For small angles, the sideways part divided by the forward part is the angle in radians.</summary>
    private const int TenthsPerRadian = 573;

    private const int SlowestInLiquidPercent = 33;
    private const int SplashSize = 5;

    private readonly int _fuse;
    private readonly List<Vector> _path = [];
    private readonly HashSet<object> _passed = [];
    private Worm? _hitWorm;
    private Crate? _hitCrate;
    private Worm? _hoppedOff;
    private bool _isSmothered;
    private bool _hasHitWall;
    private bool _hasHitCeiling;
    private int _age;
    private int _ticksStuck;
    private bool _isStuck;
    private bool _isSetOff;
    private int _bounces;
    private int _ticksSinceGround;
    private (int X, int Y) _lastHit;
    private Vector _lastHitPosition;
    private bool _isCaught;
    private bool _hasLeftOwner;
    private int _heading;

    /// <param name="heading">The way it flies in tenths of a degree. Only used by shots that turn.</param>
    internal Projectile(
        int id, Worm owner, Weapon weapon, Shot shot, Vector position, Vector velocity, int fuse, int heading)
    {
        Id = id;
        Owner = owner;
        Weapon = weapon;
        Shot = shot;
        Position = position;
        LastOpenPosition = position;
        Velocity = velocity;
        _fuse = fuse;
        _heading = heading;
    }

    /// <summary>Lets the drawing code recognise the same projectile from tick to tick.</summary>
    public int Id { get; }

    public Worm Owner { get; }

    public Weapon Weapon { get; }

    public Vector Position { get; private set; }

    public Vector Velocity { get; private set; }

    /// <summary>The last place it was outside the ground. A shot that hits rock ends inside it.</summary>
    internal Vector LastOpenPosition { get; private set; }

    /// <summary>For shots that go through things: the places it came past in the last tick, at most one cell apart.</summary>
    internal IReadOnlyList<Vector> Path => _path;

    /// <summary>Whether it went through this worm or crate in the last tick, and had not done so before.</summary>
    internal bool GoesThrough(Worm worm) => worm != Owner && _path.Any(worm.Contains) && _passed.Add(worm);

    /// <inheritdoc cref="GoesThrough(Worm)"/>
    internal bool GoesThrough(Crate crate) => _path.Any(crate.Contains) && _passed.Add(crate);

    /// <summary>The shot it came from.</summary>
    internal Shot Shot { get; }

    /// <summary>Whether it is a mine that reacts to worms.</summary>
    public bool IsArmed => TicksWaited >= Weapon.ArmDelay && (_isStuck || Weapon.Floats);

    private int TicksWaited => Weapon.Floats ? _age : _ticksStuck;

    /// <summary>Ticks until its time is up, or null if nothing has started the clock.</summary>
    public int? TicksLeft =>
        _fuse > 0 ? _fuse - _age
        : Weapon.RestTime > 0 && _bounces > 0 ? Weapon.RestTime - _ticksSinceGround
        : null;

    /// <summary>Ticks between two beeps while it counts down. It beeps faster and faster.</summary>
    public int BeepDelay => TicksLeft switch
    {
        > 120 => 30,
        > 60 => 20,
        > 30 => 10,
        _ => 5,
    };

    /// <summary>Whether it must disappear without exploding.</summary>
    internal bool HasFadedAway => _isSmothered || (Weapon.FadesAway && TicksLeft <= 0);

    /// <summary>Makes it explode on its next step.</summary>
    internal void SetOff() => _isSetOff = true;

    /// <summary>Whether it goes on after this explosion.</summary>
    internal bool CanHopOn => _bounces + 1 < Weapon.Hops;

    /// <summary>Whether a worm with its feet here gets burned by it.</summary>
    internal bool Burns(Vector feet) =>
        Math.Abs(Position.X - feet.X) <= Worm.Width / 2 + Units.PerCell
        && Position.Y <= feet.Y + Units.PerCell
        && Position.Y >= feet.Y - Worm.Height;

    /// <summary>The next step down a slope, or null if it lies still or is in the air.</summary>
    internal Vector? NextStepDown(Terrain terrain)
    {
        if (!LiesOnGround(terrain))
        {
            return null;
        }

        // Half of them try the left side first, so they spread out from a top.
        var first = Id % 2 == 0 ? Units.PerCell : -Units.PerCell;
        foreach (var side in (ReadOnlySpan<int>)[first, -first])
        {
            var beside = Position with { X = Position.X + side };
            var below = beside with { Y = beside.Y + Units.PerCell };
            if (!IsGround(terrain, beside) && !IsGround(terrain, below))
            {
                return below;
            }
        }

        return null;
    }

    /// <summary>One cell to the side, so flames do not lie in a pile. Null if there is a wall, or it is in the air.</summary>
    internal Vector? NextStepAwayFrom(Projectile other, Terrain terrain)
    {
        var way = Position.X != other.Position.X ? Position.X - other.Position.X : Id - other.Id;
        var beside = Position with { X = Position.X + Math.Sign(way) * Units.PerCell };
        return LiesOnGround(terrain) && !IsGround(terrain, beside) ? beside : null;
    }

    internal void MoveTo(Vector position) => Position = LastOpenPosition = position;

    private bool LiesOnGround(Terrain terrain) => IsGround(terrain, Position with { Y = Position.Y + Units.PerCell });

    /// <summary>Leaves the place where it has just exploded.</summary>
    internal void HopOn()
    {
        _bounces++;
        _hoppedOff = _hitWorm;
        Position = LastOpenPosition;
        var goesRight = Velocity.X >= 0 != _hasHitWall;
        Velocity = new Vector(goesRight ? HopSpeed : -HopSpeed, _hasHitCeiling ? 0 : -HopLift);
    }

    /// <summary>Moves or waits for one tick. Returns true if it must explode.</summary>
    /// <param name="crates">The crates that can be hit.</param>
    internal bool Step(Terrain terrain, IReadOnlyList<Worm> worms, IReadOnlyList<Crate> crates, List<GameEvent> events)
    {
        _age++;
        if (_isSetOff || (!Weapon.FadesAway && TicksLeft <= 0))
        {
            return true;
        }

        if (Weapon.BurnTime > 0 && IsInLiquid(terrain, Position))
        {
            _isSmothered = true;
            return false;
        }

        if (Weapon.LiesStill && TicksLeft % BeepDelay == 0)
        {
            events.Add(new GameEvent(GameEventKind.Beeped, Position, Weapon));
        }

        if (_bounces > 0)
        {
            _ticksSinceGround++;
        }

        if (Weapon.IsGroundFire)
        {
            // The dirt gun puts out a fire.
            _isSmothered = IsGround(terrain, Position);
            if (_isSmothered || LiesOnGround(terrain))
            {
                Velocity = default;
                return false;
            }
        }

        if (_isStuck && TouchesGround(terrain))
        {
            return Wait(worms, events);
        }

        _isStuck = false;
        return Fly(terrain, worms, crates, events) || (Weapon.Floats && Watch(worms, events));
    }

    /// <summary>A mine or a bag of explosives lies still.</summary>
    private bool Wait(IReadOnlyList<Worm> worms, List<GameEvent> events)
    {
        _ticksStuck++;
        return Weapon.TriggerRadius > 0 && Watch(worms, events);
    }

    /// <summary>A mine arms itself, and then explodes when a worm comes near.</summary>
    private bool Watch(IReadOnlyList<Worm> worms, List<GameEvent> events)
    {
        if (TicksWaited == Weapon.ArmDelay)
        {
            events.Add(new GameEvent(GameEventKind.MineArmed, Position, Weapon));
        }

        var reach = Weapon.TriggerRadius * Units.PerCell;
        return IsArmed && worms.Any(worm => worm.IsAlive && Position.DistanceTo(worm.Center) <= reach);
    }

    private bool CanBounce => Weapon.Bounce > 0 && (Weapon.MaxBounces == 0 || _bounces < Weapon.MaxBounces);

    /// <summary>
    /// A shot starts inside its owner, so it flies through that worm. It is only dangerous to the owner when it comes
    /// back after a bounce.
    /// </summary>
    private bool CanHitOwner => _bounces > 0 && _hasLeftOwner;

    private bool Fly(Terrain terrain, IReadOnlyList<Worm> worms, IReadOnlyList<Crate> crates, List<GameEvent> events)
    {
        if (_bounces > 0 && Weapon.ExplodesOnHit && IsGround(terrain, Position))
        {
            // The dirt gun buried it.
            return true;
        }

        if (Weapon.TurnSpeed > 0)
        {
            TurnTowardsNearest(worms);
        }

        Velocity = new Vector(
            Velocity.X * (100 - Weapon.Drag) / 100,
            Velocity.Y * (100 - Weapon.Drag) / 100 + Weapon.Gravity);
        var startsInLiquid = IsInLiquid(terrain, Position);
        if (startsInLiquid)
        {
            SlowDownInLiquid();
        }

        var start = Position;
        if (Weapon.Pierces)
        {
            return Drill(terrain);
        }

        var hasSplashed = false;

        // Check the whole path in steps of at most one cell, so a fast shot cannot skip a thin wall.
        var steps = Math.Max(Math.Abs(Velocity.X), Math.Abs(Velocity.Y)) / Units.PerCell + 1;
        for (var step = 1; step <= steps; step++)
        {
            var next = new Vector(start.X + Velocity.X * step / steps, start.Y + Velocity.Y * step / steps);
            var hitsGround = IsGround(terrain, next);

            if (hitsGround && CanBounce)
            {
                BounceOff(terrain, next, events);

                // One that lies still never gets further than this, so look for worms that step on it.
                _hitWorm = Weapon.ExplodesOnHit ? FindHitWorm(worms) : null;
                return _hitWorm != null;
            }

            if (hitsGround && Weapon.IsGroundFire)
            {
                // It falls down along walls.
                Velocity = new Vector(0, Math.Max(0, Velocity.Y));
                return false;
            }

            if (hitsGround && (Weapon.TriggerRadius > 0 || Weapon.LiesStill))
            {
                Velocity = default;
                _isStuck = true;
                _ticksStuck = 0;
                return false;
            }

            if (!startsInLiquid && !hasSplashed && Weapon.BurnTime == 0 && IsInLiquid(terrain, next))
            {
                hasSplashed = true;
                var kind = terrain.IsLava(next) ? GameEventKind.SplashedInLava : GameEventKind.Splashed;
                events.Add(new GameEvent(kind, next, Weapon, Amount: SplashSize));
            }

            var previous = Position;
            _hasHitWall = hitsGround && IsWall(terrain, previous, next);
            _hasHitCeiling = hitsGround && Velocity.Y < 0 && IsGround(terrain, previous with { Y = next.Y });
            Position = next;
            LastOpenPosition = hitsGround ? LastOpenPosition : next;
            _hasLeftOwner |= !Owner.Contains(next);
            _hitWorm = Weapon.ExplodesOnHit ? FindHitWorm(worms) : null;
            _hitCrate = Weapon.ExplodesOnHit && _hitWorm == null ? FindHitCrate(crates, previous) : null;
            if (_hitWorm != null || _hitCrate != null || hitsGround)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsInLiquid(Terrain terrain, Vector position) =>
        terrain.IsWater(position) || terrain.IsLava(position);

    /// <summary>It keeps some speed, so it always gets somewhere.</summary>
    private void SlowDownInLiquid()
    {
        if (Velocity.DistanceTo(default) > Weapon.Speed * SlowestInLiquidPercent / 100)
        {
            // A rocket that turns gets its full speed back in each tick.
            var percent = Weapon.TurnSpeed > 0 ? 50 : 90;
            Velocity = new Vector(Velocity.X * percent / 100, Velocity.Y * percent / 100);
        }
    }

    /// <summary>Flies on through everything but rock.</summary>
    private bool Drill(Terrain terrain)
    {
        _path.Clear();
        var start = Position;
        var steps = Math.Max(Math.Abs(Velocity.X), Math.Abs(Velocity.Y)) / Units.PerCell + 1;
        for (var step = 1; step <= steps; step++)
        {
            Position = new Vector(start.X + Velocity.X * step / steps, start.Y + Velocity.Y * step / steps);
            if (terrain[Units.ToCell(Position.X), Units.ToCell(Position.Y)] == Cell.Rock)
            {
                return true;
            }

            LastOpenPosition = Position;
            _path.Add(Position);
        }

        return false;
    }

    /// <summary>Flies straight on when there is no other worm to look for.</summary>
    private void TurnTowardsNearest(IReadOnlyList<Worm> worms)
    {
        var target = worms
            .Where(worm => worm.Team != Owner.Team && worm.IsAlive)
            .MinBy(worm => Position.DistanceTo(worm.Center));
        if (target == null)
        {
            return;
        }

        var ahead = Vector.FromAngle(_heading, 1000);
        var way = target.Center - Position;

        // How far the target is to the side, and how far ahead. Together they say how much to turn.
        var side = (long)ahead.Y * way.X - (long)ahead.X * way.Y;
        var forwards = (long)ahead.X * way.X + (long)ahead.Y * way.Y;
        var turn = forwards <= 0
            ? Weapon.TurnSpeed
            : (int)Math.Min(Weapon.TurnSpeed, Math.Abs(side) * TenthsPerRadian / forwards);
        _heading += side >= 0 ? turn : -turn;
        Velocity = Vector.FromAngle(_heading, Weapon.Speed);
    }

    /// <summary>Whether it hit this worm directly.</summary>
    internal bool Hit(Worm worm) => worm == _hitWorm;

    /// <summary>How much an explosion at the current position hurts this worm.</summary>
    internal int DamageTo(Worm worm) => BlastDamageAt(worm.Center) + (worm == _hitWorm ? Weapon.HitDamage : 0);

    /// <summary>The speed this worm gets when it explodes or hits here.</summary>
    internal Vector PushOn(Worm worm) =>
        Weapon.BlastDamage > 0 ? (worm.Center - Position).WithLength(ShareAt(Weapon.KnockBack, worm.Center))
        : Hit(worm) ? Velocity.WithLength(Weapon.KnockBack)
        : default;

    internal int DamageTo(Crate crate) => BlastDamageAt(crate.Center) + (crate == _hitCrate ? Weapon.HitDamage : 0);

    internal void AddTo(ref Checksum checksum)
    {
        checksum.Add(Id);
        checksum.Add(Position.X);
        checksum.Add(Position.Y);
        checksum.Add(Velocity.X);
        checksum.Add(Velocity.Y);
        checksum.Add(_age);
        checksum.Add(_fuse);
        checksum.Add(_ticksStuck);
        checksum.Add(_isStuck ? 1 : 0);
        checksum.Add(_isSetOff ? 1 : 0);
        checksum.Add(_bounces);
        checksum.Add(_ticksSinceGround);
        checksum.Add(_lastHit.X);
        checksum.Add(_lastHit.Y);
        checksum.Add(_lastHitPosition.X);
        checksum.Add(_lastHitPosition.Y);
        checksum.Add(_isCaught ? 1 : 0);
        checksum.Add(_hasLeftOwner ? 1 : 0);
        checksum.Add(_heading);
        checksum.Add(_passed.Count);
        checksum.Add(_hoppedOff != null ? 1 : 0);
    }

    private int BlastDamageAt(Vector place) => ShareAt(Weapon.BlastDamage, place);

    /// <summary>All of it in the middle of the explosion, and nothing at the edge.</summary>
    private int ShareAt(int amount, Vector place)
    {
        var radius = Weapon.BlastRadius * Units.PerCell;
        var distance = Position.DistanceTo(place);
        return distance >= radius ? 0 : (int)((long)amount * (radius - distance) / radius);
    }

    /// <summary>Turns around the part of the speed that points into the ground, and slows down.</summary>
    private void BounceOff(Terrain terrain, Vector next, List<GameEvent> events)
    {
        var hitsSide = IsGround(terrain, Position with { X = next.X });
        var hitsFloorOrCeiling = IsGround(terrain, Position with { Y = next.Y });
        if (!hitsSide && !hitsFloorOrCeiling)
        {
            // Straight into a corner.
            hitsSide = hitsFloorOrCeiling = true;
        }

        var hit = (X: hitsSide ? Math.Sign(Velocity.X) : 0, Y: hitsFloorOrCeiling ? Math.Sign(Velocity.Y) : 0);
        var isCaught = Position.DistanceTo(_lastHitPosition) < Units.PerCell
            && (_isCaught || IsOpposite(hit.X, _lastHit.X) || IsOpposite(hit.Y, _lastHit.Y));
        if (isCaught && !_isCaught)
        {
            // In a hole too narrow to fly in, so it turns around once and leaves the way it came.
            hitsSide = hitsFloorOrCeiling = true;
        }

        _isCaught = isCaught;
        _lastHit = hit;
        _lastHitPosition = Position;
        _bounces++;
        var impact = Math.Max(hitsSide ? Math.Abs(Velocity.X) : 0, hitsFloorOrCeiling ? Math.Abs(Velocity.Y) : 0);
        if (impact >= MinSpeedToHearBounce)
        {
            events.Add(new GameEvent(GameEventKind.Bounced, Position, Weapon));
        }

        // Rubbing along the ground slows it down too, but less than the bounce itself.
        var alongGround = (100 + Weapon.Bounce) / 2;
        Velocity = new Vector(
            Velocity.X * (hitsSide ? -Weapon.Bounce : alongGround) / 100,
            Velocity.Y * (hitsFloorOrCeiling ? -Weapon.Bounce : alongGround) / 100);
    }

    private static bool IsOpposite(int way, int other) => way * other < 0;

    private static bool IsWall(Terrain terrain, Vector previous, Vector next)
    {
        var side = previous with { X = next.X };
        return IsGround(terrain, side) && IsGround(terrain, side with { Y = side.Y - WallHeight });
    }

    /// <summary>Whether there is ground in any of the cells around it. If not, a mine falls.</summary>
    private bool TouchesGround(Terrain terrain)
    {
        for (var y = -1; y <= 1; y++)
        {
            for (var x = -1; x <= 1; x++)
            {
                if (terrain.IsSolid(Units.ToCell(Position.X) + x, Units.ToCell(Position.Y) + y))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool IsGround(Terrain terrain, Vector position) =>
        terrain.IsSolid(Units.ToCell(position.X), Units.ToCell(position.Y));

    private Worm? FindHitWorm(IReadOnlyList<Worm> worms)
    {
        // It starts its hop inside the worm it has just hit.
        if (_hoppedOff?.Contains(Position) == false)
        {
            _hoppedOff = null;
        }

        foreach (var worm in worms)
        {
            if ((worm != Owner || CanHitOwner) && worm != _hoppedOff && worm.IsAlive && worm.Contains(Position))
            {
                return worm;
            }
        }

        return null;
    }

    /// <summary>
    /// Only from the outside. A worm can stand in front of a crate it has no use for, and then its shots start inside.
    /// </summary>
    private Crate? FindHitCrate(IReadOnlyList<Crate> crates, Vector previous) =>
        crates.FirstOrDefault(crate => crate.Contains(Position) && !crate.Contains(previous));
}
