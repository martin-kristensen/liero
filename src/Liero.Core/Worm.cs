namespace Liero.Core;

/// <summary>A player's worm. Change the constants here to change how it feels to play.</summary>
public sealed class Worm(Vector position)
{
    public const int MaxHealth = 100;
    public const int Width = 6 * Units.PerCell;
    public const int Height = 10 * Units.PerCell;

    // Speeds are per tick, and there are 60 ticks per second.
    private const int RunSpeed = 1000;
    private const int RunAcceleration = 100;
    private const int JumpSpeed = 1900;
    private const int Gravity = 80;
    private const int MaxFallSpeed = 3000;
    private const int AimSpeed = 15;
    private const int MaxAim = 900;
    private const int MaxStepHeight = 3;
    private const int RespawnDelay = 120;

    private PlayerInput _previousInput;
    private int _weaponIndex;

    /// <summary>The middle of the worm's feet.</summary>
    public Vector Position { get; private set; } = position;

    public Vector Velocity { get; private set; }

    public bool FacesRight { get; private set; } = true;

    /// <summary>Tenths of a degree above (positive) or below (negative) straight ahead.</summary>
    public int Aim { get; private set; }

    /// <summary>Ticks left until the worm can fire again.</summary>
    public int FireCooldown { get; private set; }

    public Weapon Weapon => Weapon.All[_weaponIndex];

    public int Health { get; private set; } = MaxHealth;

    public bool IsAlive => Health > 0;

    /// <summary>Ticks left until a dead worm comes back.</summary>
    public int RespawnCountdown { get; private set; }

    /// <summary>Worms this player has killed, minus the times it killed itself.</summary>
    public int Kills { get; internal set; }

    public Vector Center => Position with { Y = Position.Y - Height / 2 };

    /// <summary>Moves the worm one tick. Returns true if it fires.</summary>
    internal bool Step(PlayerInput input, Terrain terrain)
    {
        if (!IsAlive)
        {
            RespawnCountdown--;
            return false;
        }

        var direction = (input.HasFlag(PlayerInput.Right) ? 1 : 0) - (input.HasFlag(PlayerInput.Left) ? 1 : 0);
        var aimDirection = (input.HasFlag(PlayerInput.AimUp) ? 1 : 0) - (input.HasFlag(PlayerInput.AimDown) ? 1 : 0);
        var pressed = input & ~_previousInput;
        var jumpPressed = pressed.HasFlag(PlayerInput.Jump);
        _previousInput = input;

        if (direction != 0)
        {
            FacesRight = direction > 0;
        }

        if (pressed.HasFlag(PlayerInput.NextWeapon))
        {
            _weaponIndex = (_weaponIndex + 1) % Weapon.All.Length;
        }

        Aim = Math.Clamp(Aim + aimDirection * AimSpeed, -MaxAim, MaxAim);

        Move(direction, jumpPressed, terrain);
        return TryFire(input.HasFlag(PlayerInput.Fire));
    }

    /// <summary>The direction and speed of a shot fired now.</summary>
    internal Vector ShotVelocity(int spread) =>
        Vector.FromAngle((FacesRight ? Aim : 1800 - Aim) + spread, Weapon.Speed);

    internal bool Contains(Vector point) =>
        Math.Abs(point.X - Position.X) <= Width / 2 && point.Y <= Position.Y && point.Y >= Position.Y - Height;

    internal void TakeDamage(int damage)
    {
        Health = Math.Max(0, Health - damage);
        if (!IsAlive)
        {
            RespawnCountdown = RespawnDelay;
        }
    }

    internal void Respawn(Vector position)
    {
        Position = position;
        Velocity = default;
        Aim = 0;
        FireCooldown = 0;
        Health = MaxHealth;
    }

    internal void AddTo(ref Checksum checksum)
    {
        checksum.Add(Position.X);
        checksum.Add(Position.Y);
        checksum.Add(Velocity.X);
        checksum.Add(Velocity.Y);
        checksum.Add(FacesRight ? 1 : 0);
        checksum.Add(Aim);
        checksum.Add(FireCooldown);
        checksum.Add((int)_previousInput);
        checksum.Add(_weaponIndex);
        checksum.Add(Health);
        checksum.Add(RespawnCountdown);
        checksum.Add(Kills);
    }

    private void Move(int direction, bool jumpPressed, Terrain terrain)
    {
        var onGround = IsOnGround(terrain);
        var targetSpeed = direction * RunSpeed;
        var speedX = Velocity.X + Math.Clamp(targetSpeed - Velocity.X, -RunAcceleration, RunAcceleration);
        var speedY = Math.Min(Velocity.Y + Gravity, MaxFallSpeed);

        if (onGround)
        {
            speedY = jumpPressed ? -JumpSpeed : 0;
        }

        Velocity = new Vector(speedX, speedY);
        MoveSideways(speedX, onGround, terrain);

        if (onGround && !jumpPressed)
        {
            FollowGroundDown(terrain);
        }

        MoveUpOrDown(speedY, terrain);
    }

    private void MoveSideways(int distance, bool onGround, Terrain terrain)
    {
        // RunSpeed is at most one cell per tick, so the worm cannot skip past a wall.
        var target = Position with { X = Position.X + distance };
        var maxStep = onGround ? MaxStepHeight : 0;

        for (var step = 0; step <= maxStep; step++)
        {
            var raised = target with { Y = target.Y - step * Units.PerCell };
            if (HasRoom(raised, terrain))
            {
                Position = raised;
                return;
            }
        }

        // Blocked: stand right up against the wall.
        var x = distance > 0
            ? Units.SnapUp(Position.X + Width / 2) - Width / 2
            : Units.SnapDown(Position.X - Width / 2) + Width / 2;
        Position = Position with { X = x };
        Velocity = Velocity with { X = 0 };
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

    private void MoveUpOrDown(int distance, Terrain terrain)
    {
        // Move at most one cell at a time, so a fast fall cannot skip through a thin floor.
        while (distance != 0)
        {
            var step = Math.Clamp(distance, -Units.PerCell, Units.PerCell);
            var target = Position with { Y = Position.Y + step };

            if (!HasRoom(target, terrain))
            {
                var y = step > 0
                    ? Units.SnapUp(Position.Y)
                    : Units.SnapDown(Position.Y - Height) + Height;
                Position = Position with { Y = y };
                Velocity = Velocity with { Y = 0 };
                return;
            }

            Position = target;
            distance -= step;
        }
    }

    private bool TryFire(bool firePressed)
    {
        if (FireCooldown > 0)
        {
            FireCooldown--;
        }

        if (!firePressed || FireCooldown > 0)
        {
            return false;
        }

        FireCooldown = Weapon.FireDelay;
        return true;
    }

    private bool IsOnGround(Terrain terrain) =>
        Velocity.Y >= 0 && !HasRoom(Position with { Y = Position.Y + 1 }, terrain);

    private static bool HasRoom(Vector feet, Terrain terrain)
    {
        var left = Units.ToCell(feet.X - Width / 2);
        var right = Units.ToCell(feet.X + Width / 2 - 1);
        var top = Units.ToCell(feet.Y - Height);
        var bottom = Units.ToCell(feet.Y - 1);

        for (var y = top; y <= bottom; y++)
        {
            for (var x = left; x <= right; x++)
            {
                if (terrain.IsSolid(x, y))
                {
                    return false;
                }
            }
        }

        return true;
    }
}
