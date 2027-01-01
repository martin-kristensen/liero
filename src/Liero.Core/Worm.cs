using System.Collections.Immutable;

namespace Liero.Core;

/// <summary>A player's worm. Change the constants here to change how it feels to play.</summary>
/// <param name="damageTakenPercent">Makes the fight fair between good and new players. 100 is normal.</param>
public sealed class Worm(
    Vector position,
    ImmutableArray<Weapon> startingWeapons,
    int startingLevel = 1,
    bool switchesToPickups = true,
    int damageTakenPercent = 100)
{
    public const int StartHealth = 100;
    public const int Width = 6 * Units.PerCell;
    public const int Height = 10 * Units.PerCell;

    // Speeds are per tick, and there are 60 ticks per second.
    private const int RunSpeed = 1000;
    private const int RunAcceleration = 100;
    private const int JumpSpeed = 1900;
    private const int Gravity = 80;
    private const int MaxFallSpeed = 3000;
    private const int MaxSpeed = 4000;

    // Landing faster than this hurts. It is a fall of five times its own height, higher than any jump.
    private const int SafeLandingSpeed = 2900;
    private const int SpeedPerFallDamage = 100;
    private const int AirDrag = 10;

    // Pushes add up, but only to this speed. A hard one also lifts the worm, so its feet do not stop it at once.
    private const int MaxPushSpeed = 2600;
    private const int HardPush = 500;
    private const int LiftPercent = 30;

    /// <summary>A worm that lands too hard this long after a push was killed by the one who pushed it.</summary>
    private const int PushMemory = 3 * World.TicksPerSecond;

    /// <summary>A worm that dies in lava this long after a hit was killed by the one who hit it.</summary>
    private const int HitMemory = 5 * World.TicksPerSecond;

    // Pushing along while swinging on a rope builds up more speed than running, so a worm can fling itself off.
    private const int SwingSpeed = 2600;
    private const int SwingAcceleration = 30;
    private const int MaxAim = 900;
    private const int MaxStepHeight = 3;

    // In water. The worm floats with its head above the surface, and can only jump from there.
    private const int FloatingDepth = 7;
    private const int SwimmingDepth = 5;
    private const int SwimSpeedPercent = 60;

    // In lava. It carries most of the worm's weight, so the worm sinks, but slowly enough to jump out.
    private const int LavaLiftPercent = 95;
    private const int WadeSpeedPercent = 50;

    /// <summary>Hitting the surface slower than this is silent.</summary>
    private const int MinSpeedToSplash = 700;

    /// <summary>How many cells a worm on a rope can slide aside in one tick to get past a bump.</summary>
    private const int MaxSlide = 3;

    // Digging makes a round hole a little ahead of the worm, where it aims.
    private const int DigReach = 4 * Units.PerCell;

    /// <summary>How close to the middle of the hole another worm must be to be hit by the shovel.</summary>
    private const int StabReach = 9 * Units.PerCell;

    /// <summary>Ticks between two clicks when the player holds the fire button on an empty weapon.</summary>
    private const int ClickDelay = 12;

    internal const int RespawnDelay = 120;

    /// <summary>Ticks without being hurt before the shield starts to come back.</summary>
    internal const int ShieldDelay = 4 * World.TicksPerSecond;

    /// <summary>Ticks for each point the shield gets back.</summary>
    private const int ShieldRefillTime = World.TicksPerSecond / 5;

    // What each level of a power-up adds.
    private const int HealthPerLevel = 25;
    private const int ShieldPerLevel = 15;
    private const int DamagePercentPerLevel = 15;
    private const int CooldownPercentPerLevel = 15;
    private const int JumpSpeedPerLevel = 300;
    private const int RunSpeedPerLevel = 250;
    private const int RopeReachPerLevel = 60 * Units.PerCell;
    private const int RopeSpeedPerLevel = 1000;

    private readonly List<CarriedWeapon> _weapons = [.. startingWeapons.Select(weapon => new CarriedWeapon(weapon))];
    private readonly List<Weapon> _finished = [];
    private readonly int[] _levels = [.. PowerUp.All.Select(_ => startingLevel)];
    private readonly ImmutableArray<Weapon> _allStartingWeapons = startingWeapons;
    private ImmutableArray<Weapon> _startingWeapons = startingWeapons;
    private PlayerInput _previousInput;
    private int _weaponIndex;
    private int _fallSpeed;
    private int _landingSpeed;
    private int _damageLeftOver;
    private int _takenLeftOver;
    private int _ticksSinceHurt;
    private Weapon? _lastWeapon = startingWeapons.FirstOrDefault();
    private int _clickCountdown;
    private Vector _push;
    private int _ticksSincePushed;
    private int _ticksSinceHit;
    private int _aimDirection;
    private int _ticksAiming;

    /// <summary>The middle of the worm's feet.</summary>
    public Vector Position { get; private set; } = position;

    public Vector Velocity { get; private set; }

    public bool FacesRight { get; private set; } = true;

    /// <summary>Tenths of a degree above (positive) or below (negative) straight ahead.</summary>
    public int Aim { get; private set; }

    internal AimSpeed AimSpeed { get; set; } = AimSpeed.Normal;

    /// <summary>Ticks left until the worm can fire again.</summary>
    public int FireCooldown { get; private set; }

    /// <summary>Ticks left until the worm can dig again.</summary>
    public int DigCooldown { get; private set; }

    /// <summary>All weapons the worm carries, in the order it switches between them.</summary>
    internal IReadOnlyList<CarriedWeapon> Weapons => _weapons;

    /// <summary>The weapon in the worm's hands, with its ammo, or null if it has no weapons.</summary>
    public CarriedWeapon? HeldWeapon => _weapons.Count == 0 ? null : _weapons[_weaponIndex];

    public Weapon? Weapon => HeldWeapon?.Weapon;

    public bool Carries(Weapon weapon) => _weapons.Exists(carried => carried.Weapon == weapon);

    public int Health { get; private set; } = StartHealth + (startingLevel - 1) * HealthPerLevel;

    public int MaxHealth => StartHealth + Bonus(PowerUp.MoreHealth, HealthPerLevel);

    /// <summary>What is left of the shield. It takes damage before the health does.</summary>
    public int Shield { get; private set; } = (startingLevel - 1) * ShieldPerLevel;

    public int MaxShield => Bonus(PowerUp.Shield, ShieldPerLevel);

    /// <summary>How much damage it takes to kill the worm now.</summary>
    internal int Toughness => Health + Shield;

    public bool IsAlive => Health > 0;

    /// <summary>How much its weapons hurt now, compared to a worm without power-ups.</summary>
    internal int DamagePercent => 100 + Bonus(PowerUp.MoreDamage, DamagePercentPerLevel);

    internal int DamageTakenPercent { get; } = damageTakenPercent;

    public bool IsBurning => Burn != null;

    public bool IsPoisoned => Poison != null;

    /// <summary>How much the landing in this tick hurts, in worlds where falling does.</summary>
    internal int FallDamage => DamageFrom(_landingSpeed);

    /// <summary>How much it would hurt to fall this much further without a rope.</summary>
    internal int FallDamageAfter(int distance)
    {
        var speed = _fallSpeed;
        while (distance > 0)
        {
            speed += Gravity;
            distance -= Math.Clamp(speed, 1, MaxFallSpeed);
        }

        return DamageFrom(speed);
    }

    private static int DamageFrom(int landingSpeed) =>
        Math.Max(0, landingSpeed - SafeLandingSpeed) / SpeedPerFallDamage;

    /// <summary>
    /// Whether the fire button does nothing until the player lets go of it. A new weapon in its hands must not go off
    /// just because the button was held for the last one, since it may be dangerous up close.
    /// </summary>
    internal bool MustReleaseFire { get; private set; }

    /// <summary>The fire it is in, if any.</summary>
    internal LastingHurt? Burn { get; set; }

    internal LastingHurt? Poison { get; set; }

    /// <summary>The rope the worm has thrown, if any.</summary>
    public Rope? Rope { get; private set; }

    /// <summary>Ticks left until a dead worm comes back.</summary>
    public int RespawnCountdown { get; private set; }

    /// <summary>Worms this player has killed, minus the times it killed itself. Never below zero.</summary>
    public int Kills { get; internal set; }

    public Team Team { get; internal init; } = new();

    /// <summary>In capture the flag, how many flags this player has brought home.</summary>
    public int FlagsCaptured { get; internal set; }

    /// <summary>In a gun game, how many weapons this player has got a kill with.</summary>
    public int WeaponsFinished => _finished.Count;

    /// <summary>In a gun game, how many weapons this player needs a kill with to win.</summary>
    public int WeaponsToFinish => _allStartingWeapons.Length;

    public WormStats Stats { get; } = new();

    public Vector Center => Position with { Y = Position.Y - Height / 2 };

    /// <summary>
    /// Adds this weapon, or loads it fully if the worm already has it. Then switches to it, unless the player does not
    /// want that. A worm without weapons always takes it in its hands.
    /// </summary>
    public void PickUp(Weapon weapon)
    {
        var index = _weapons.FindIndex(carried => carried.Weapon == weapon);
        if (index >= 0)
        {
            _weapons[index] = new CarriedWeapon(weapon);
        }
        else
        {
            index = _weapons.Count;
            _weapons.Add(new CarriedWeapon(weapon));
        }

        if (switchesToPickups || _weapons.Count == 1)
        {
            _weaponIndex = index;
        }
    }

    /// <summary>
    /// Takes a weapon away in a gun game. Returns false if it was already gone, such as when a mine kills a worm long
    /// after it was thrown.
    /// </summary>
    internal bool Finish(Weapon weapon)
    {
        if (!_startingWeapons.Contains(weapon))
        {
            return false;
        }

        _finished.Add(weapon);
        _startingWeapons = _startingWeapons.Remove(weapon);
        var index = _weapons.FindIndex(carried => carried.Weapon == weapon);
        _weapons.RemoveAt(index);

        // Keeps what it holds, or takes the next one if that was the finished weapon.
        if (index < _weaponIndex)
        {
            _weaponIndex--;
        }
        else if (_weaponIndex == _weapons.Count)
        {
            _weaponIndex = 0;
        }

        return true;
    }

    internal bool IsTeammateOf(Worm other) => other != this && other.Team == Team;

    /// <summary>
    /// Brings back the weapon it finished last in a gun game, in its old place. Returns null if it has not finished any.
    /// A living worm keeps what it holds.
    /// </summary>
    internal Weapon? BringBackLastFinished()
    {
        if (_finished.Count == 0)
        {
            return null;
        }

        var weapon = _finished[^1];
        _finished.RemoveAt(_finished.Count - 1);
        _startingWeapons = _allStartingWeapons.RemoveAll(_finished.Contains);
        var index = _startingWeapons.IndexOf(weapon);
        _weapons.Insert(index, new CarriedWeapon(weapon));
        if (index <= _weaponIndex && _weapons.Count > 1)
        {
            _weaponIndex++;
        }

        return weapon;
    }

    /// <summary>Moves the worm one tick. Returns the weapon it fires, if any, or the shovel when it digs.</summary>
    internal Weapon? Step(PlayerInput input, Terrain terrain, List<GameEvent> events)
    {
        _landingSpeed = 0;
        if (!IsAlive)
        {
            RespawnCountdown--;
            _previousInput = input;
            return null;
        }

        RefillShield(events);
        if (++_ticksSinceHit > HitMemory)
        {
            HitBy = null;
        }

        var direction = (input.HasFlag(PlayerInput.Right) ? 1 : 0) - (input.HasFlag(PlayerInput.Left) ? 1 : 0);
        var upOrDown = (input.HasFlag(PlayerInput.AimUp) ? 1 : 0) - (input.HasFlag(PlayerInput.AimDown) ? 1 : 0);
        var pressed = input & ~_previousInput;
        var jumpPressed = pressed.HasFlag(PlayerInput.Jump);
        _previousInput = input;

        if (direction != 0)
        {
            FacesRight = direction > 0;
        }

        if (pressed.HasFlag(PlayerInput.NextWeapon) && _weapons.Count > 0)
        {
            _weaponIndex = (_weaponIndex + 1) % _weapons.Count;
        }

        if (input.HasFlag(PlayerInput.Climb))
        {
            Rope?.Climb(upOrDown, Center);
            MoveAim(0);
        }
        else
        {
            MoveAim(upOrDown);
        }

        UseRope(pressed, holdsUp: input.HasFlag(PlayerInput.AimUp), terrain, events);
        var dives = upOrDown < 0 && input.HasFlag(PlayerInput.Climb);
        Move(direction, jumpPressed, dives, terrain, events);

        // Without a weapon, the fire button digs too.
        MustReleaseFire = (MustReleaseFire || Weapon != _lastWeapon)
            && input.HasFlag(PlayerInput.Fire)
            && !pressed.HasFlag(PlayerInput.Fire);
        _lastWeapon = Weapon;
        var fires = input.HasFlag(PlayerInput.Fire) && !MustReleaseFire;
        var digs = input.HasFlag(PlayerInput.Dig) || (fires && HeldWeapon == null);
        var stabs = Dig(digs, terrain, events);
        var fired = TryFire(fires && !digs);
        if (fires && !digs && fired == null && HeldWeapon is { IsReady: false } empty)
        {
            Click(empty.Weapon, pressed.HasFlag(PlayerInput.Fire), events);
        }
        else
        {
            // A weapon that fires many shots in a row clicks when the next shot would have come.
            _clickCountdown = fired is { MagazineSize: > 1 } ? fired.FireDelay : ClickDelay;
        }

        if (pressed.HasFlag(PlayerInput.Reload) && HeldWeapon is { } held && held.TryReload(CooldownOf(held.Weapon)))
        {
            events.Add(new GameEvent(GameEventKind.Reloading, Center, held.Weapon));
        }

        return stabs ? Core.Weapon.Shovel : fired;
    }

    /// <summary>The direction and speed of a shot fired now.</summary>
    internal Vector ShotVelocity(int spread, int speed) => Vector.FromAngle(AimAngle + spread, speed);

    internal bool Contains(Vector point) =>
        Math.Abs(point.X - Position.X) <= Width / 2 && point.Y <= Position.Y && point.Y >= Position.Y - Height;

    /// <summary>Whether a stab with the shovel, the way this worm aims, reaches something with its middle here.</summary>
    internal bool CanStab(Vector center) => ShovelPosition.DistanceTo(center) <= StabReach;

    /// <summary>
    /// Makes damage it deals stronger. What is lost by rounding is saved for the next time, or weak hits such as flames
    /// would never get any stronger.
    /// </summary>
    internal int Strengthen(int damage, int percent)
    {
        var total = damage * percent + _damageLeftOver;
        _damageLeftOver = total % 100;
        return total / 100;
    }

    /// <summary>
    /// How much of this damage gets to this worm, which depends on the player's settings. What is lost by rounding is
    /// saved for the next time, or weak hits would do nothing at all.
    /// </summary>
    internal int DamageToTake(int damage)
    {
        var total = damage * DamageTakenPercent + _takenLeftOver;
        _takenLeftOver = total % 100;
        return total / 100;
    }

    /// <summary>For bots that wonder what a shot would do. Changes nothing.</summary>
    internal int GuessDamageToTake(int damage) => damage * DamageTakenPercent / 100;

    /// <summary>The worm that pushed it a moment ago, or null.</summary>
    internal Worm? PushedBy { get; private set; }

    /// <summary>The enemy that hurt it a moment ago, or null.</summary>
    internal Worm? HitBy { get; private set; }

    internal void RememberHit(Worm attacker)
    {
        HitBy = attacker;
        _ticksSinceHit = 0;
    }

    /// <summary>Remembers a push until the end of the tick, so all pellets of a shot count as one.</summary>
    internal void Push(Vector push, Worm pusher)
    {
        if (push == default)
        {
            return;
        }

        _push = new Vector(_push.X + push.X, _push.Y + push.Y);
        PushedBy = pusher;
        _ticksSincePushed = 0;
    }

    /// <summary>The kick of its own gun, which does not lift it.</summary>
    internal void KickBack(int speed) => AddSpeed(Vector.FromAngle(AimAngle + 1800, speed));

    internal void TakePush()
    {
        if (++_ticksSincePushed > PushMemory)
        {
            PushedBy = null;
        }

        var strength = _push.DistanceTo(default);
        var lift = strength >= HardPush ? strength * LiftPercent / 100 : 0;
        AddSpeed(_push with { Y = _push.Y - lift });
        _push = default;
    }

    private void AddSpeed(Vector push) =>
        Velocity = new Vector(AddPush(Velocity.X, push.X), AddPush(Velocity.Y, push.Y));

    /// <summary>A worm that already moves faster keeps its speed.</summary>
    private static int AddPush(int speed, int push) =>
        push >= 0
            ? Math.Max(speed, Math.Min(speed + push, MaxPushSpeed))
            : Math.Min(speed, Math.Max(speed + push, -MaxPushSpeed));

    /// <summary>Returns how much of the damage the shield took.</summary>
    internal int TakeDamage(int damage)
    {
        var shielded = Math.Min(damage, Shield);
        Shield -= shielded;
        _ticksSinceHurt = 0;
        Health = Math.Max(0, Health - (damage - shielded));
        if (!IsAlive)
        {
            RespawnCountdown = RespawnDelay;
            Rope = null;
            Burn = null;
            Poison = null;
            PushedBy = null;
            HitBy = null;
            _push = default;
        }

        return shielded;
    }

    private void RefillShield(List<GameEvent> events)
    {
        if (Shield == MaxShield || ++_ticksSinceHurt < ShieldDelay)
        {
            return;
        }

        if (_ticksSinceHurt == ShieldDelay)
        {
            events.Add(new GameEvent(GameEventKind.ShieldRefilling, Center, Worm: this));
        }

        if ((_ticksSinceHurt - ShieldDelay) % ShieldRefillTime == ShieldRefillTime - 1)
        {
            Shield++;
        }
    }

    /// <summary>Gives health back, but never above the maximum. Returns how much it became.</summary>
    internal int Heal(int amount)
    {
        var healed = Math.Min(amount, MaxHealth - Health);
        Health += healed;
        return healed;
    }

    /// <summary>The worm's level of this power-up, from 1 to <see cref="PowerUp.MaxLevel"/>.</summary>
    public int LevelOf(PowerUp powerUp) => _levels[PowerUp.All.IndexOf(powerUp)];

    /// <summary>At the highest level, more health is still good for healing.</summary>
    internal bool CanUse(PowerUp powerUp) =>
        LevelOf(powerUp) < PowerUp.MaxLevel || (powerUp == PowerUp.MoreHealth && Health < MaxHealth);

    internal void Take(PowerUp powerUp)
    {
        _levels[PowerUp.All.IndexOf(powerUp)] = Math.Min(LevelOf(powerUp) + 1, PowerUp.MaxLevel);
        if (powerUp == PowerUp.MoreHealth)
        {
            Health = MaxHealth;
        }
        else if (powerUp == PowerUp.Shield)
        {
            Shield = MaxShield;
        }
    }

    /// <summary>Brings a dead worm back. Returns the weapon it lost, if the rule is that it loses one.</summary>
    internal Weapon? Respawn(Vector position, SeededRandom random, WeaponsOnDeath rule)
    {
        var held = Weapon;
        var found = _weapons.Select(carried => carried.Weapon).Except(_startingWeapons).ToList();
        Respawn(position);
        if (rule == WeaponsOnDeath.LoseAll)
        {
            return null;
        }

        Weapon? lost = null;
        if (rule == WeaponsOnDeath.LoseOne && found.Count > 0)
        {
            lost = found[random.Next(0, found.Count)];
            found.Remove(lost);
        }

        _weapons.AddRange(found.Select(weapon => new CarriedWeapon(weapon)));
        _weaponIndex = Math.Max(0, _weapons.FindIndex(carried => carried.Weapon == held));
        return lost;
    }

    /// <summary>With only the weapons it starts with.</summary>
    internal void Respawn(Vector position)
    {
        Position = position;
        Velocity = default;
        _fallSpeed = 0;
        Aim = 0;
        FireCooldown = 0;
        DigCooldown = 0;

        // Each death costs all power-ups.
        Array.Fill(_levels, 1);
        Health = MaxHealth;
        Shield = MaxShield;

        _weapons.Clear();
        _weapons.AddRange(_startingWeapons.Select(weapon => new CarriedWeapon(weapon)));
        _weaponIndex = 0;
    }

    internal void AddTo(ref Checksum checksum)
    {
        checksum.Add(Position.X);
        checksum.Add(Position.Y);
        checksum.Add(Velocity.X);
        checksum.Add(Velocity.Y);
        checksum.Add(FacesRight ? 1 : 0);
        checksum.Add(_fallSpeed);
        checksum.Add(_ticksSincePushed);
        checksum.Add(_ticksSinceHit);
        checksum.Add(_damageLeftOver);
        checksum.Add(_takenLeftOver);
        checksum.Add(Aim);
        checksum.Add(AimSpeed.Top);
        checksum.Add(_aimDirection);
        checksum.Add(_ticksAiming);
        checksum.Add(FireCooldown);
        checksum.Add(DigCooldown);
        checksum.Add((int)_previousInput);
        checksum.Add(_weaponIndex);
        foreach (var weapon in _weapons)
        {
            weapon.AddTo(ref checksum);
        }

        checksum.Add(Health);
        checksum.Add(Shield);
        checksum.Add(_ticksSinceHurt);
        foreach (var level in _levels)
        {
            checksum.Add(level);
        }

        checksum.Add(Burn?.TicksLeft ?? 0);
        checksum.Add(Poison?.TicksLeft ?? 0);
        checksum.Add(RespawnCountdown);
        checksum.Add(Kills);
        checksum.Add(FlagsCaptured);
        checksum.Add(MustReleaseFire ? 1 : 0);
        checksum.Add(_lastWeapon == null ? -1 : Core.Weapon.All.IndexOf(_lastWeapon));

        // The order they were finished in also decides what is left.
        foreach (var weapon in _finished)
        {
            checksum.Add(Core.Weapon.All.IndexOf(weapon));
        }

        Rope?.AddTo(ref checksum);
    }

    private void MoveAim(int direction)
    {
        _ticksAiming = direction == _aimDirection ? _ticksAiming + 1 : 0;
        _aimDirection = direction;
        Aim = Math.Clamp(Aim + direction * AimSpeed.After(_ticksAiming), -MaxAim, MaxAim);
    }

    /// <summary>The aim as a full circle angle, which also depends on the way the worm faces.</summary>
    internal int AimAngle => FacesRight ? Aim : 1800 - Aim;

    /// <summary>A little ahead of the worm, where it aims.</summary>
    private Vector ShovelPosition
    {
        get
        {
            var reach = Vector.FromAngle(AimAngle, DigReach);
            return new Vector(Center.X + reach.X, Center.Y + reach.Y);
        }
    }

    /// <summary>
    /// Jumping in the air throws a rope, and jumping again lets go of it. After a miss, jumping throws a
    /// new one right away. Holding up while letting go adds a jump.
    /// </summary>
    private void UseRope(PlayerInput pressed, bool holdsUp, Terrain terrain, List<GameEvent> events)
    {
        var jumpPressed = pressed.HasFlag(PlayerInput.Jump);
        if (jumpPressed && Rope is null or { HasMissed: true } && !CanJump(terrain))
        {
            ThrowRope();
            events.Add(new GameEvent(GameEventKind.RopeThrown, Center));
        }
        else if (jumpPressed)
        {
            if (holdsUp && Rope?.IsAttached == true && !IsOnGround(terrain))
            {
                // On top of the speed upwards from a swing, but a fall does not make it weaker.
                Velocity = Velocity with { Y = Math.Min(Velocity.Y, 0) - CurrentJumpSpeed };
                events.Add(new GameEvent(GameEventKind.Jumped, Position, Worm: this));
            }

            Rope = null;
        }

        var wasAttached = Rope?.IsAttached == true;
        if (Rope?.Step(terrain, Center) == false)
        {
            Rope = null;
        }

        if (!wasAttached && Rope?.IsAttached == true)
        {
            events.Add(new GameEvent(GameEventKind.RopeAttached, Rope.Position));
        }
    }

    /// <summary>The hook keeps the worm's own speed, so a throw straight up from a running worm goes forwards too.</summary>
    internal void ThrowRope()
    {
        // A longer rope is thrown harder too, or it would never get all the way out.
        var speed = Vector.FromAngle(AimAngle, Rope.ThrowSpeed + Bonus(PowerUp.LongerRope, RopeSpeedPerLevel));
        Rope = new Rope(
            Center,
            new Vector(speed.X + Velocity.X, speed.Y + Velocity.Y),
            Rope.StartReach + Bonus(PowerUp.LongerRope, RopeReachPerLevel));
    }

    private void Move(int direction, bool jumpPressed, bool dives, Terrain terrain, List<GameEvent> events)
    {
        var onGround = IsOnGround(terrain);
        var depth = DepthIn(terrain);
        var jumps = jumpPressed && CanJump(terrain);
        if (jumps)
        {
            events.Add(new GameEvent(GameEventKind.Jumped, Position, Worm: this));
        }

        var pull = Rope?.PullOn(Center, Velocity) ?? default;

        var isInLava = Buoyancy.DepthIn(Cell.Lava, terrain, Position, Height) > 0 && IsInLava(terrain);
        var runSpeed = CurrentRunSpeed * (isInLava ? WadeSpeedPercent : depth >= SwimmingDepth ? SwimSpeedPercent : 100) / 100;
        var lift = isInLava ? Math.Min(Gravity * depth / FloatingDepth, Gravity * LavaLiftPercent / 100)
            : dives && depth >= SwimmingDepth ? 0
            : Gravity * depth / FloatingDepth;
        var speedX = (onGround ? RunOnGround(direction, runSpeed) : SteerInAir(direction, runSpeed)) + pull.X;
        var speedY = (jumps ? -CurrentJumpSpeed : Velocity.Y + Gravity - lift) + pull.Y;
        if (onGround && speedY > 0)
        {
            speedY = 0;
        }

        Velocity = new Vector(
            Math.Clamp(Buoyancy.Slow(speedX, depth, Height), -MaxSpeed, MaxSpeed),
            Math.Clamp(Buoyancy.Slow(speedY, depth, Height), -MaxSpeed, MaxFallSpeed));

        // A long fall does not get any faster, so that it can be controlled, but the landing still gets harder.
        var isFallingFreely = Velocity.Y == MaxFallSpeed && Rope?.IsAttached != true;
        _fallSpeed = isFallingFreely ? Math.Max(_fallSpeed, MaxFallSpeed) + Gravity : Velocity.Y;

        var distance = Velocity;
        var slide = !onGround && Rope?.IsAttached == true ? MaxSlide : 0;
        var climbs = onGround || (depth is > 0 and < Height / Units.PerCell);
        MoveSideways(distance.X, climbs ? MaxStepHeight : 0, ref slide, terrain);

        if (onGround && distance.Y == 0)
        {
            FollowGroundDown(terrain);
        }

        MoveUpOrDown(distance.Y, ref slide, terrain);
        if (depth == 0 && distance.Y > MinSpeedToSplash && DepthIn(terrain) > 0)
        {
            var kind = IsInLava(terrain) ? GameEventKind.SplashedInLava : GameEventKind.Splashed;
            events.Add(new GameEvent(kind, Position, Worm: this, Amount: distance.Y / 100));
        }
    }

    /// <summary>Whether lava touches any part of it, and not only single drops.</summary>
    internal bool IsInLava(Terrain terrain)
    {
        var bottom = Units.ToCell(Position.Y - 1);
        for (var x = Units.ToCell(Position.X - Width / 2); x <= Units.ToCell(Position.X + Width / 2 - 1); x++)
        {
            for (var y = bottom; y > bottom - Height / Units.PerCell; y--)
            {
                if (terrain.HasHotLava(x, y))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>How many cells of it are under water or lava, from its feet up.</summary>
    private int DepthIn(Terrain terrain) => Buoyancy.DepthOf(terrain, Position, Height);

    internal bool IsSwimming(Terrain terrain) => DepthIn(terrain) >= SwimmingDepth;

    /// <summary>From the ground, or from the surface of water or lava.</summary>
    internal bool CanJump(Terrain terrain) =>
        IsOnGround(terrain) || DepthIn(terrain) is >= SwimmingDepth and < Height / Units.PerCell;

    private int CurrentRunSpeed => RunSpeed + Bonus(PowerUp.FasterRunning, RunSpeedPerLevel);

    private int CurrentJumpSpeed => JumpSpeed + Bonus(PowerUp.HigherJumps, JumpSpeedPerLevel);

    private int CooldownOf(Weapon weapon) =>
        weapon.Cooldown * (100 - Bonus(PowerUp.FasterReload, CooldownPercentPerLevel)) / 100;

    /// <summary>What the worm has gained from a power-up. Level 1 is where everyone starts, and gives nothing extra.</summary>
    private int Bonus(PowerUp powerUp, int perLevel) => (LevelOf(powerUp) - 1) * perLevel;

    private int RunOnGround(int direction, int runSpeed) =>
        MoveTowards(Velocity.X, direction * runSpeed, RunAcceleration);

    /// <summary>In the air the worm keeps its speed, so it can swing on a rope and fly off it.</summary>
    private int SteerInAir(int direction, int runSpeed)
    {
        var isSwinging = Rope?.IsAttached == true;
        if (isSwinging && direction != 0 && Velocity.X * direction >= runSpeed)
        {
            return Velocity.X * direction >= SwingSpeed
                ? Velocity.X
                : MoveTowards(Velocity.X, direction * SwingSpeed, SwingAcceleration);
        }

        var alreadyFaster = direction != 0 && Velocity.X * direction >= runSpeed;
        return direction == 0 || alreadyFaster
            ? MoveTowards(Velocity.X, 0, AirDrag)
            : MoveTowards(Velocity.X, direction * runSpeed, RunAcceleration);
    }

    private static int MoveTowards(int value, int target, int maxChange) =>
        value + Math.Clamp(target - value, -maxChange, maxChange);

    private void MoveSideways(int distance, int maxClimb, ref int slide, Terrain terrain)
    {
        // Move at most one cell at a time, so a fast worm cannot skip through a thin wall.
        while (distance != 0)
        {
            var step = Math.Clamp(distance, -Units.PerCell, Units.PerCell);
            if (!TryStepSideways(step, maxClimb, terrain)
                && !TrySlidePast(new Vector(step, 0), new Vector(0, -Units.PerCell), ref slide, terrain))
            {
                // Blocked: stand right up against the wall.
                var x = step > 0
                    ? Units.SnapUp(Position.X + Width / 2) - Width / 2
                    : Units.SnapDown(Position.X - Width / 2) + Width / 2;
                Position = Position with { X = x };
                Velocity = Velocity with { X = 0 };
                return;
            }

            distance -= step;
        }
    }

    private bool TryStepSideways(int distance, int maxClimb, Terrain terrain)
    {
        for (var climb = 0; climb <= maxClimb; climb++)
        {
            var target = new Vector(Position.X + distance, Position.Y - climb * Units.PerCell);
            if (HasRoom(target, terrain))
            {
                Position = target;
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Takes a step past a small bump by moving a few cells to the side of it, first one way and then the
    /// other. What it uses is taken from the slide that is left this tick.
    /// </summary>
    private bool TrySlidePast(Vector step, Vector aside, ref int slide, Terrain terrain)
    {
        for (var cells = 1; cells <= slide; cells++)
        {
            foreach (var offset in (int[])[cells, -cells])
            {
                var target = new Vector(
                    Position.X + step.X + aside.X * offset,
                    Position.Y + step.Y + aside.Y * offset);
                if (HasRoom(target, terrain))
                {
                    Position = target;
                    slide -= cells;
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Keeps the feet on the ground when running down a slope.</summary>
    private void FollowGroundDown(Terrain terrain)
    {
        for (var step = 0; step <= MaxStepHeight; step++)
        {
            var lowered = Position with { Y = Position.Y + step * Units.PerCell };
            if (!HasRoom(lowered with { Y = lowered.Y + 1 }, terrain))
            {
                Position = lowered;
                return;
            }
        }
    }

    private void MoveUpOrDown(int distance, ref int slide, Terrain terrain)
    {
        // Move at most one cell at a time, so a fast fall cannot skip through a thin floor.
        while (distance != 0)
        {
            var step = Math.Clamp(distance, -Units.PerCell, Units.PerCell);
            var target = Position with { Y = Position.Y + step };

            // Only when moving up, so a worm that lands on a ledge stays there.
            var sideways = new Vector(Velocity.X < 0 ? -Units.PerCell : Units.PerCell, 0);
            if (step < 0 && !HasRoom(target, terrain)
                && TrySlidePast(new Vector(0, step), sideways, ref slide, terrain))
            {
                distance -= step;
                continue;
            }

            if (!HasRoom(target, terrain))
            {
                var y = step > 0
                    ? Units.SnapUp(Position.Y)
                    : Units.SnapDown(Position.Y - Height) + Height;
                Position = Position with { Y = y };
                Velocity = Velocity with { Y = 0 };
                _landingSpeed = step > 0 ? _fallSpeed : 0;
                return;
            }

            Position = target;
            distance -= step;
        }
    }

    /// <summary>Returns true when the shovel strikes, whether or not there is any dirt.</summary>
    private bool Dig(bool digPressed, Terrain terrain, List<GameEvent> events)
    {
        if (DigCooldown > 0)
        {
            DigCooldown--;
        }

        if (!digPressed || DigCooldown > 0)
        {
            return false;
        }

        DigCooldown = Core.Weapon.Shovel.FireDelay;
        var hole = ShovelPosition;

        // Leaves the ground it stands on unless it aims down, so a tunnel straight ahead stays level.
        var floorY = Aim < 0 ? int.MaxValue : Units.ToCell(Position.Y);
        var removed = terrain.Blast(Units.ToCell(hole.X), Units.ToCell(hole.Y), Core.Weapon.Shovel.BlastRadius, floorY);
        if (removed > 0)
        {
            Stats.DirtRemoved += removed;
            events.Add(new GameEvent(GameEventKind.Dug, hole, Amount: removed));
        }

        return true;
    }

    private Weapon? TryFire(bool firePressed)
    {
        HeldWeapon?.Step();

        if (FireCooldown > 0)
        {
            FireCooldown--;
        }

        if (!firePressed || FireCooldown > 0 || HeldWeapon is not { IsReady: true } held)
        {
            return null;
        }

        FireCooldown = held.Weapon.FireDelay;
        held.UseShot(CooldownOf(held.Weapon));
        return held.Weapon;
    }

    /// <summary>Clicks at once when the button goes down, and then again and again while it is held.</summary>
    private void Click(Weapon weapon, bool firePressed, List<GameEvent> events)
    {
        _clickCountdown--;
        if (firePressed || _clickCountdown == 0)
        {
            events.Add(new GameEvent(GameEventKind.TriedToFire, Center, weapon));
            _clickCountdown = ClickDelay;
        }
    }

    internal bool IsOnGround(Terrain terrain) =>
        Velocity.Y >= 0 && !HasRoom(Position with { Y = Position.Y + 1 }, terrain);

    /// <summary>Sand that runs in under the worm pushes it up.</summary>
    internal void RiseInSand(Terrain terrain) => Position = terrain.LiftBySand(Position, Width, Height);

    private static bool HasRoom(Vector feet, Terrain terrain) => terrain.HasRoom(feet, Width, Height);
}
