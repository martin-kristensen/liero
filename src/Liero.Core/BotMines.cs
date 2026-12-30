namespace Liero.Core;

/// <summary>
/// Keeps a bot from walking into its own mines. It shoots the ones that are in its way. It does not look out for the
/// mines of enemies, or it would be no use to place any.
/// </summary>
internal sealed class BotMines(World world, int player)
{
    /// <summary>How far outside the blast it stops.</summary>
    private const int Margin = 6 * Units.PerCell;

    /// <summary>A mine this far above or below is not in its way.</summary>
    private const int HighestInWay = 16 * Units.PerCell;

    private const int AimTolerance = 15;

    /// <summary>How long it waits when it has nothing to shoot the mine with.</summary>
    private const int Patience = 4 * World.TicksPerSecond;

    private int _ticksWaited;

    /// <summary>Changes the buttons for the next tick when they would walk it into a mine.</summary>
    public PlayerInput Avoid(Worm worm, PlayerInput input, PlayerInput previous)
    {
        const PlayerInput Walking = PlayerInput.Left | PlayerInput.Right;
        if (FindMineInWay(worm, input) is not { } mine)
        {
            _ticksWaited = 0;
            return input;
        }

        var canShootIt = worm.Weapons.Any(carried => IsGoodFor(carried.Weapon));
        if (!canShootIt && ++_ticksWaited > Patience)
        {
            return input;
        }

        var waiting = input & ~Walking;
        if (!canShootIt || input.HasFlag(PlayerInput.Fire))
        {
            return waiting;
        }

        if (worm.HeldWeapon is not { } held || !IsGoodFor(held.Weapon))
        {
            return BotLegs.Press(PlayerInput.NextWeapon, previous);
        }

        var isRight = mine.Position.X > worm.Center.X;
        var (towards, away) = isRight ? (PlayerInput.Right, PlayerInput.Left) : (PlayerInput.Left, PlayerInput.Right);
        if (worm.Center.DistanceTo(mine.Position) <= mine.Weapon.BlastRadius * Units.PerCell)
        {
            return away;
        }

        var aim = (mine.Position - worm.Center).Steepness();
        var isAimed = worm.FacesRight == isRight && Math.Abs(worm.Aim - aim) <= AimTolerance;
        return BotLegs.AimAt(worm, aim, AimTolerance - 1)
            | (worm.FacesRight != isRight ? towards : PlayerInput.None)
            | (isAimed ? PlayerInput.Fire : PlayerInput.None);
    }

    /// <summary>Something that hits what it aims at, and does not hurt the worm itself.</summary>
    private static bool IsGoodFor(Weapon weapon) =>
        weapon is { HitDamage: > 0, BlastDamage: 0, Fuse: 0, Bounce: 0, TurnSpeed: 0 };

    private Projectile? FindMineInWay(Worm worm, PlayerInput input) =>
        world.Projectiles
            .Where(mine => mine.Weapon.TriggerRadius > 0 && IsDangerous(mine) && IsInWay(worm, mine, input))
            .MinBy(mine => mine.Position.DistanceTo(worm.Center));

    /// <summary>Its own, and with friendly fire also those of its teammates.</summary>
    private bool IsDangerous(Projectile mine)
    {
        var self = world.Worms[player];
        return mine.Owner == self || (mine.Owner.IsTeammateOf(self) && world.HasFriendlyFire);
    }

    private bool IsInWay(Worm worm, Projectile mine, PlayerInput input)
    {
        var way = mine.Position - worm.Center;
        var walksThere = input.HasFlag(way.X > 0 ? PlayerInput.Right : PlayerInput.Left);
        return walksThere
            && Math.Abs(way.X) <= mine.Weapon.BlastRadius * Units.PerCell + Margin
            && Math.Abs(way.Y) <= HighestInWay
            && HasClearView(worm.Center, mine.LastOpenPosition);
    }

    private bool HasClearView(Vector from, Vector to)
    {
        var steps = from.DistanceTo(to) / Units.PerCell + 1;
        var way = to - from;
        return Enumerable.Range(0, steps).All(step =>
            !world.Terrain.IsSolid(
                Units.ToCell(from.X + way.X * step / steps), Units.ToCell(from.Y + way.Y * step / steps)));
    }
}
