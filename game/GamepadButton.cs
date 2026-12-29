using System;
using Godot;

namespace Liero.Game;

/// <summary>
/// The gamepad buttons that players can choose between. The D-pad and the left stick always run and aim, and
/// Start and Back always start a new round and pause.
/// </summary>
public enum GamepadButton
{
    A,
    B,
    X,
    Y,
    LeftShoulder,
    RightShoulder,
    LeftTrigger,
    RightTrigger,
    LeftStick,
    RightStick,
}

public static class GamepadButtons
{
    /// <summary>How far a trigger has to be pressed when choosing it, so a light touch does not count.</summary>
    private const float TriggerPressed = 0.6f;

    public static string NameOf(GamepadButton button) => button switch
    {
        GamepadButton.LeftShoulder => "Left shoulder",
        GamepadButton.RightShoulder => "Right shoulder",
        GamepadButton.LeftTrigger => "Left trigger",
        GamepadButton.RightTrigger => "Right trigger",
        GamepadButton.LeftStick => "Left stick press",
        GamepadButton.RightStick => "Right stick press",
        _ => button.ToString(),
    };

    /// <summary>The input that means the button is pressed. Godot sees the triggers as sticks.</summary>
    public static InputEvent EventFor(GamepadButton button, int gamepad) => button switch
    {
        GamepadButton.LeftTrigger => TriggerEvent(JoyAxis.TriggerLeft, gamepad),
        GamepadButton.RightTrigger => TriggerEvent(JoyAxis.TriggerRight, gamepad),
        _ => new InputEventJoypadButton { Device = gamepad, ButtonIndex = Enum.Parse<JoyButton>(button.ToString()) },
    };

    /// <summary>Which button was pressed, or null if it is something players cannot choose.</summary>
    public static GamepadButton? From(InputEvent input) => input switch
    {
        InputEventJoypadMotion { Axis: JoyAxis.TriggerLeft, AxisValue: > TriggerPressed } => GamepadButton.LeftTrigger,
        InputEventJoypadMotion { Axis: JoyAxis.TriggerRight, AxisValue: > TriggerPressed } => GamepadButton.RightTrigger,
        InputEventJoypadButton button => FromName(button.ButtonIndex.ToString()),
        _ => null,
    };

    public static GamepadButton? FromName(string name) =>
        Enum.TryParse<GamepadButton>(name, out var button) && Enum.IsDefined(button) ? button : null;

    private static InputEventJoypadMotion TriggerEvent(JoyAxis axis, int gamepad) =>
        new() { Device = gamepad, Axis = axis, AxisValue = 1 };
}
