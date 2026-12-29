using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>
/// Reads one player's buttons. The standard keys are set in Project > Project Settings > Input Map, where the
/// first player's actions start with "p1_". Players change them in the menu, see <see cref="KeyBinds"/>.
/// </summary>
public sealed class PlayerControls(int playerNumber)
{
    private readonly (StringName Action, PlayerInput Input)[] _buttons =
    [
        ($"p{playerNumber}_left", PlayerInput.Left),
        ($"p{playerNumber}_right", PlayerInput.Right),
        ($"p{playerNumber}_aim_up", PlayerInput.AimUp),
        ($"p{playerNumber}_aim_down", PlayerInput.AimDown),
        ($"p{playerNumber}_jump", PlayerInput.Jump),
        ($"p{playerNumber}_fire", PlayerInput.Fire),
        ($"p{playerNumber}_next_weapon", PlayerInput.NextWeapon),
        ($"p{playerNumber}_reload", PlayerInput.Reload),
        ($"p{playerNumber}_climb", PlayerInput.Climb),
        ($"p{playerNumber}_dig", PlayerInput.Dig),
    ];

    public PlayerInput Read()
    {
        var held = PlayerInput.None;
        foreach (var (action, input) in _buttons)
        {
            if (Input.IsActionPressed(action))
            {
                held |= input;
            }
        }

        return held;
    }
}
