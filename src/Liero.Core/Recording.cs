namespace Liero.Core;

/// <summary>
/// A round that can be played again. The same world with the same buttons always gives the same round, crates and all,
/// so it only remembers the buttons.
/// </summary>
/// <param name="createWorld">Makes the world as it is when the round starts. It must be a new one each time.</param>
public sealed class Recording(Func<World> createWorld)
{
    private readonly List<PlayerInput[]> _inputs = [];
    private readonly List<(int Tick, int Player, AimSpeed Speed)> _aimSpeeds = [];

    /// <summary>The round itself. To be in the recording, everything that changes it must go through here.</summary>
    public World World { get; } = createWorld();

    /// <summary>In ticks.</summary>
    public int Length => _inputs.Count;

    public void Step(params ReadOnlySpan<PlayerInput> inputs)
    {
        if (World.Winner == null)
        {
            _inputs.Add(inputs.ToArray());
        }

        World.Step(inputs);
    }

    /// <summary>See <see cref="World.SetAimSpeed"/>.</summary>
    public void SetAimSpeed(int player, AimSpeed speed)
    {
        if (World.Winner == null)
        {
            _aimSpeeds.Add((World.Tick, player, speed));
            World.SetAimSpeed(player, speed);
        }
    }

    /// <summary>Plays the round again from the start, in a new world, and stops when this many ticks have passed.</summary>
    public World PlayUntil(int tick)
    {
        var world = createWorld();
        while (world.Tick < Math.Min(tick, Length))
        {
            PlayTick(world);
        }

        return world;
    }

    /// <summary>Moves a world from <see cref="PlayUntil"/> one tick further. It stands still after the last one.</summary>
    public void PlayTick(World world)
    {
        foreach (var (_, player, speed) in _aimSpeeds.Where(change => change.Tick == world.Tick))
        {
            world.SetAimSpeed(player, speed);
        }

        world.Step(world.Tick < Length ? _inputs[world.Tick] : new PlayerInput[world.Worms.Count]);
    }
}
