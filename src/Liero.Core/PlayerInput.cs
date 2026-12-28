namespace Liero.Core;

/// <summary>
/// The buttons one player holds during one tick. This is all the simulation ever learns about a
/// player, and it fits in one byte, so it is also all that has to be sent in an online game.
/// </summary>
[Flags]
public enum PlayerInput : byte
{
    None = 0,
    Left = 1,
    Right = 2,
    AimUp = 4,
    AimDown = 8,
    Jump = 16,
    Fire = 32,
    NextWeapon = 64,
}
