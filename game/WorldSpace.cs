using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>Translates positions in the simulation to positions in Godot's 3D world.</summary>
public static class WorldSpace
{
    /// <summary>The width of one terrain cell in Godot units.</summary>
    public const float CellSize = 0.1f;

    /// <summary>In the simulation Y points down, in Godot 3D it points up, hence the minus.</summary>
    public static Vector3 ToGodot(Vector position) =>
        new Vector3(position.X, -position.Y, 0) * (CellSize / Units.PerCell);
}
