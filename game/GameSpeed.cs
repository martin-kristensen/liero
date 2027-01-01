using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>Makes the whole game faster or slower. Anyone who changes it must set it back to 1.</summary>
public static class GameSpeed
{
    /// <summary>
    /// The physics makes more or fewer ticks each second, so each tick moves the world as far as always, and things still
    /// glide between them.
    /// </summary>
    public static void Set(double speed)
    {
        Engine.TimeScale = speed;
        Engine.PhysicsTicksPerSecond = Mathf.RoundToInt(World.TicksPerSecond * speed);
    }
}
