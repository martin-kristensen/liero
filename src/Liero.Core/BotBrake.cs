namespace Liero.Core;

/// <summary>Throws a bot's rope when it is about to hit the ground too hard. Only used in worlds where falls hurt.</summary>
internal sealed class BotBrake(World world)
{
    /// <summary>It only brakes for a fall that takes more than this.</summary>
    /// <summary>Water that is this many cells deep takes the speed away.</summary>
    private const int DeepWater = 12;

    private const int DamageToAccept = 2;

    /// <summary>Slower than this there is plenty of time left.</summary>
    private const int FastFall = 1500;

    // A rope slightly upwards to the side finds a wall in most caves.
    private const int BestAim = 450;
    private const int AimTolerance = 250;

    /// <summary>Changes the buttons for the next tick, if it has to.</summary>
    public PlayerInput Brake(Worm worm, PlayerInput input, PlayerInput previous)
    {
        if (!world.FallsHurt || worm.Velocity.Y < FastFall || worm.IsOnGround(world.Terrain))
        {
            return input;
        }

        // Hang on until the rope has taken the speed away.
        if (worm.Rope is { HasMissed: false })
        {
            return input & ~PlayerInput.Jump;
        }

        if (worm.FallDamageAfter(DistanceToGround(worm)) <= DamageToAccept)
        {
            return input;
        }

        const PlayerInput UsesAim = PlayerInput.AimUp | PlayerInput.AimDown | PlayerInput.Climb | PlayerInput.Jump;
        var isAimed = Math.Abs(worm.Aim - BestAim) <= AimTolerance;
        return (input & ~UsesAim)
            | BotLegs.AimAt(worm, BestAim, AimTolerance)
            | (isAimed ? BotLegs.Press(PlayerInput.Jump, previous) : PlayerInput.None);
    }

    private int DistanceToGround(Worm worm)
    {
        var x = Units.ToCell(worm.Position.X);
        var feet = Units.ToCell(worm.Position.Y);
        var ground = feet;
        while (!world.Terrain.IsSolid(x, ground))
        {
            if (world.Terrain[x, ground] == Cell.Water && world.Terrain[x, ground + DeepWater] == Cell.Water)
            {
                // A soft landing.
                return 0;
            }

            ground++;
        }

        return (ground - feet) * Units.PerCell;
    }
}
