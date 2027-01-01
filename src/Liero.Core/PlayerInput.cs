namespace Liero.Core;

/// <summary>
/// The buttons one player holds during one tick. This is all the simulation ever learns about a
/// player, and it fits in two bytes, so it is also all that has to be sent in an online game.
/// </summary>
[Flags]
public enum PlayerInput : ushort
{
    None = 0,
    Left = 1,
    Right = 2,

    /// <summary>Aims up, or climbs up while Climb is held.</summary>
    AimUp = 4,

    /// <summary>Aims down, or climbs down or dives while Climb is held.</summary>
    AimDown = 8,

    Jump = 16,
    Fire = 32,
    NextWeapon = 64,
    Reload = 128,

    /// <summary>Held to climb the rope with AimUp and AimDown, and to dive with AimDown.</summary>
    Climb = 256,
    Dig = 512,
}
