namespace Liero.Core;

/// <summary>Something fired by a worm: a bullet, a rocket, a bouncing grenade, a waiting mine or a spike ball.</summary>
public sealed class Projectile
{
    /// <summary>Slower bounces make no sound, so a grenade that has come to rest is quiet.</summary>
    private const int MinSpeedToHearBounce = 500;

    private readonly int _fuse;
    private Worm? _hitWorm;
    private Crate? _hitCrate;
    private int _age;
    private int _ticksStuck;
    private bool _isStuck;
    private bool _isSetOff;
    private int _bounces;
    private int _ticksSinceGround;
    private bool _hasLeftOwner;

    internal Projectile(int id, Worm owner, Weapon weapon, Shot shot, Vector position, Vector velocity, int fuse)
    {
        Id = id;
        Owner = owner;
        Weapon = weapon;
        Shot = shot;
        Position = position;
        LastOpenPosition = position;
        Velocity = velocity;
        _fuse = fuse;
    }

    /// <summary>Lets the drawing code recognise the same projectile from tick to tick.</summary>
    public int Id { get; }

    public Worm Owner { get; }

    public Weapon Weapon { get; }

    public Vector Position { get; private set; }

    public Vector Velocity { get; private set; }

    /// <summary>The last place it was outside the ground. A shot that hits rock ends inside it.</summary>
    internal Vector LastOpenPosition { get; private set; }

    /// <summary>The shot it came from.</summary>
    internal Shot Shot { get; }

    /// <summary>Whether it is a mine that reacts to worms.</summary>
    public bool IsArmed => _isStuck && _ticksStuck >= Weapon.ArmDelay;

    /// <summary>Ticks until its time is up, or null if nothing has started the clock.</summary>
    public int? TicksLeft =>
        _fuse > 0 ? _fuse - _age
        : Weapon.RestTime > 0 && _bounces > 0 ? Weapon.RestTime - _ticksSinceGround
        : null;

    /// <summary>Whether it must disappear without exploding.</summary>
    internal bool HasFadedAway => Weapon.FadesAway && TicksLeft <= 0;

    /// <summary>Makes it explode on its next step.</summary>
    internal void SetOff() => _isSetOff = true;

    /// <summary>Moves or waits for one tick. Returns true if it must explode.</summary>
    /// <param name="crates">The crates that can be hit.</param>
    internal bool Step(Terrain terrain, IReadOnlyList<Worm> worms, IReadOnlyList<Crate> crates, List<GameEvent> events)
    {
        _age++;
        if (_isSetOff || (!Weapon.FadesAway && TicksLeft <= 0))
        {
            return true;
        }

        if (_bounces > 0)
        {
            _ticksSinceGround++;
        }

        if (_isStuck && TouchesGround(terrain))
        {
            return Wait(worms, events);
        }

        _isStuck = false;
        return Fly(terrain, worms, crates, events);
    }

    /// <summary>A mine lies still. It arms itself, and then explodes when a worm comes near.</summary>
    private bool Wait(IReadOnlyList<Worm> worms, List<GameEvent> events)
    {
        _ticksStuck++;
        if (_ticksStuck == Weapon.ArmDelay)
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

        Velocity = Velocity with { Y = Velocity.Y + Weapon.Gravity };
        var start = Position;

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

            if (hitsGround && Weapon.TriggerRadius > 0)
            {
                Velocity = default;
                _isStuck = true;
                _ticksStuck = 0;
                return false;
            }

            var previous = Position;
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

    /// <summary>How much an explosion at the current position hurts this worm.</summary>
    internal int DamageTo(Worm worm) => BlastDamageAt(worm.Center) + (worm == _hitWorm ? Weapon.HitDamage : 0);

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
        checksum.Add(_hasLeftOwner ? 1 : 0);
    }

    private int BlastDamageAt(Vector place)
    {
        var radius = Weapon.BlastRadius * Units.PerCell;
        var distance = Position.DistanceTo(place);
        return distance >= radius ? 0 : Weapon.BlastDamage * (radius - distance) / radius;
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
        foreach (var worm in worms)
        {
            if ((worm != Owner || CanHitOwner) && worm.IsAlive && worm.Contains(Position))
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
