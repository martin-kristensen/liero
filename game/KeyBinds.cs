using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Godot;

namespace Liero.Game;

/// <summary>
/// The key and the gamepad button for each thing a player can do. They are kept in Godot's input map, which starts
/// out with the standard ones from the project settings.
/// </summary>
public static class KeyBinds
{
    /// <summary>The names in the input map, without the "p1_" or "p2_" in front.</summary>
    public static readonly ImmutableArray<string> Actions =
        ["left", "right", "aim_up", "aim_down", "jump", "climb", "fire", "dig", "reload", "next_weapon"];

    /// <summary>The ones where the gamepad button can change. The stick and the D-pad do the others.</summary>
    public static readonly ImmutableArray<string> GamepadActions =
        [.. Actions.Except(["left", "right", "aim_up", "aim_down"])];

    private static readonly ImmutableArray<(int Player, string Action)> AllActions =
        [.. from player in new[] { 0, 1 } from action in Actions select (player, action)];

    private static readonly Dictionary<(int Player, string Action), Key> StandardKeys =
        AllActions.ToDictionary(item => item, item => KeyOf(item.Player, item.Action));

    private static readonly Dictionary<(int Player, string Action), GamepadButton> StandardButtons =
        AllActions.Where(item => GamepadActions.Contains(item.Action))
            .ToDictionary(item => item, item => ButtonOf(item.Player, item.Action));

    public static Key KeyOf(int player, string action) => KeyEventOf(player, action).PhysicalKeycode;

    public static GamepadButton ButtonOf(int player, string action) =>
        GamepadButtons.From(ButtonEventOf(player, action))!.Value;

    /// <summary>What is printed on the key, which depends on the keyboard's language.</summary>
    public static string NameOf(int player, string action) =>
        OS.GetKeycodeString(DisplayServer.KeyboardGetKeycodeFromPhysical(KeyOf(player, action)));

    /// <summary>What to use on the gamepad.</summary>
    public static string GamepadNameOf(int player, string action) => GamepadActions.Contains(action)
        ? GamepadButtons.NameOf(ButtonOf(player, action))
        : "Left stick or D-pad";

    /// <summary>If the key is already used by anyone, the two swap keys, so nothing is left without one.</summary>
    public static void Change(int player, string action, Key key)
    {
        foreach (var user in AllActions.Where(item => KeyOf(item.Player, item.Action) == key))
        {
            SetKey(user.Player, user.Action, KeyOf(player, action));
        }

        SetKey(player, action, key);
    }

    /// <summary>Swaps like the keys do, but only with the same player, since each has a gamepad of their own.</summary>
    public static void Change(int player, string action, GamepadButton button)
    {
        foreach (var user in GamepadActions.Where(other => ButtonOf(player, other) == button))
        {
            SetButton(player, user, ButtonOf(player, action));
        }

        SetButton(player, action, button);
    }

    public static void UseStandardControls()
    {
        foreach (var ((player, action), key) in StandardKeys)
        {
            SetKey(player, action, key);
        }

        foreach (var ((player, action), button) in StandardButtons)
        {
            SetButton(player, action, button);
        }
    }

    /// <summary>For keys from the settings file. Does not look at whether others use the key.</summary>
    public static void Load(int player, string action, Key key)
    {
        if (key != Key.None)
        {
            SetKey(player, action, key);
        }
    }

    /// <summary>For buttons from the settings file. Does not look at whether something else uses the button.</summary>
    public static void Load(int player, string action, GamepadButton button) => SetButton(player, action, button);

    private static string NameInInputMap(int player, string action) => $"p{player + 1}_{action}";

    private static InputEventKey KeyEventOf(int player, string action) =>
        InputMap.ActionGetEvents(NameInInputMap(player, action)).OfType<InputEventKey>().First();

    private static InputEvent ButtonEventOf(int player, string action) =>
        InputMap.ActionGetEvents(NameInInputMap(player, action))
            .First(input => input is InputEventJoypadButton or InputEventJoypadMotion);

    private static void SetKey(int player, string action, Key key) =>
        Replace(player, action, KeyEventOf(player, action), new InputEventKey { Device = -1, PhysicalKeycode = key });

    private static void SetButton(int player, string action, GamepadButton button) =>
        Replace(player, action, ButtonEventOf(player, action), GamepadButtons.EventFor(button, player));

    /// <summary>Only replaces the one input. The others for the same action stay.</summary>
    private static void Replace(int player, string action, InputEvent old, InputEvent replacement)
    {
        var name = NameInInputMap(player, action);
        InputMap.ActionEraseEvent(name, old);
        InputMap.ActionAddEvent(name, replacement);
    }
}
