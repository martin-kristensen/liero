using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Godot;

namespace Liero.Game;

/// <summary>
/// The keys and gamepad buttons for each thing a player can do. There are two sets of keys, one for each side of the
/// keyboard, and the buttons are the same on all gamepads. <see cref="Apply"/> puts what each player uses in Godot's
/// input map, as "p1_fire" and so on. The standard ones come from the project settings.
/// </summary>
public static class KeyBinds
{
    public const int KeySets = 2;

    private const float DeadZone = 0.4f;

    /// <summary>The names in the input map, without the "p1_" in front.</summary>
    public static readonly ImmutableArray<string> Actions =
        ["left", "right", "aim_up", "aim_down", "jump", "climb", "fire", "dig", "reload", "next_weapon"];

    private static readonly Dictionary<string, (JoyButton Button, JoyAxis Axis, float Way)> Directions = new()
    {
        ["left"] = (JoyButton.DpadLeft, JoyAxis.LeftX, -1),
        ["right"] = (JoyButton.DpadRight, JoyAxis.LeftX, 1),
        ["aim_up"] = (JoyButton.DpadUp, JoyAxis.LeftY, -1),
        ["aim_down"] = (JoyButton.DpadDown, JoyAxis.LeftY, 1),
    };

    /// <summary>The ones where the gamepad button can change. The stick and the D-pad do the others.</summary>
    public static readonly ImmutableArray<string> GamepadActions = [.. Actions.Except(Directions.Keys)];

    private static readonly ImmutableDictionary<(int KeySet, string Action), Key> StandardKeys =
        (from keySet in Enumerable.Range(0, KeySets) from action in Actions select (keySet, action))
        .ToImmutableDictionary(item => item, item => StandardKeyOf(item.keySet, item.action));

    private static readonly ImmutableDictionary<string, GamepadButton> StandardButtons =
        GamepadActions.ToImmutableDictionary(action => action, StandardButtonOf);

    private static readonly Dictionary<(int KeySet, string Action), Key> Keys = new(StandardKeys);

    private static readonly Dictionary<string, GamepadButton> Buttons = new(StandardButtons);

    public static Key KeyOf(int keySet, string action) => Keys[(keySet, action)];

    public static GamepadButton ButtonOf(string action) => Buttons[action];

    /// <summary>What is printed on the key, which depends on the keyboard's language.</summary>
    public static string NameOf(int keySet, string action) =>
        OS.GetKeycodeString(DisplayServer.KeyboardGetKeycodeFromPhysical(KeyOf(keySet, action)));

    /// <summary>What to use on the gamepad.</summary>
    public static string GamepadNameOf(string action) => GamepadActions.Contains(action)
        ? GamepadButtons.NameOf(ButtonOf(action))
        : "Stick or D-pad";

    /// <summary>If the key is already used, the two swap keys, so nothing is left without one.</summary>
    public static void Change(int keySet, string action, Key key)
    {
        foreach (var user in Keys.Where(item => item.Value == key).Select(item => item.Key).ToList())
        {
            Keys[user] = KeyOf(keySet, action);
        }

        Keys[(keySet, action)] = key;
        Apply();
    }

    /// <summary>Swaps like the keys do.</summary>
    public static void Change(string action, GamepadButton button)
    {
        foreach (var user in GamepadActions.Where(other => ButtonOf(other) == button).ToList())
        {
            Buttons[user] = ButtonOf(action);
        }

        Buttons[action] = button;
        Apply();
    }

    public static void UseStandardControls()
    {
        foreach (var (action, button) in StandardButtons)
        {
            Buttons[action] = button;
        }

        foreach (var (place, key) in StandardKeys)
        {
            Keys[place] = key;
        }

        Apply();
    }

    /// <summary>For keys from the settings file. Does not look at whether something else uses the key.</summary>
    public static void Load(int keySet, string action, Key key)
    {
        if (key != Key.None)
        {
            Keys[(keySet, action)] = key;
        }
    }

    /// <summary>For buttons from the settings file. Does not look at whether something else uses the button.</summary>
    public static void Load(string action, GamepadButton button) => Buttons[action] = button;

    /// <summary>Call this when a player has got another controller.</summary>
    public static void Apply()
    {
        for (var player = 0; player < GameSettings.AllPlayers.Length; player++)
        {
            var controller = GameSettings.AllPlayers[player].Controller;
            foreach (var action in Actions)
            {
                var name = $"p{player + 1}_{action}";
                if (InputMap.HasAction(name))
                {
                    InputMap.ActionEraseEvents(name);
                }
                else
                {
                    InputMap.AddAction(name, DeadZone);
                }

                foreach (var input in EventsFor(controller, action))
                {
                    InputMap.ActionAddEvent(name, input);
                }
            }
        }
    }

    private static IEnumerable<InputEvent> EventsFor(Controller? controller, string action)
    {
        if (controller == null)
        {
            return [];
        }

        if (!controller.IsGamepad)
        {
            return [new InputEventKey { Device = -1, PhysicalKeycode = KeyOf(controller.Index, action) }];
        }

        if (!Directions.TryGetValue(action, out var direction))
        {
            return [GamepadButtons.EventFor(ButtonOf(action), controller.Index)];
        }

        return
        [
            new InputEventJoypadButton { Device = controller.Index, ButtonIndex = direction.Button },
            new InputEventJoypadMotion { Device = controller.Index, Axis = direction.Axis, AxisValue = direction.Way },
        ];
    }

    private static Key StandardKeyOf(int keySet, string action) =>
        InputMap.ActionGetEvents($"p{keySet + 1}_{action}").OfType<InputEventKey>().First().PhysicalKeycode;

    private static GamepadButton StandardButtonOf(string action) => GamepadButtons.From(
        InputMap.ActionGetEvents($"p1_{action}")
            .First(input => input is InputEventJoypadButton or InputEventJoypadMotion))!.Value;
}
