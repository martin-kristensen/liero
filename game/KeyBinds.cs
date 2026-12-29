using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Godot;

namespace Liero.Game;

/// <summary>
/// The key for each thing a player can do. They are kept in Godot's input map, which starts out with the standard
/// keys from the project settings.
/// </summary>
public static class KeyBinds
{
    /// <summary>The names in the input map, without the "p1_" or "p2_" in front.</summary>
    public static readonly ImmutableArray<string> Actions =
        ["left", "right", "aim_up", "aim_down", "jump", "climb", "fire", "dig", "reload", "next_weapon"];

    private static readonly ImmutableArray<string> AllActions =
        [.. Actions.Select(action => ActionOf(0, action)), .. Actions.Select(action => ActionOf(1, action))];

    private static readonly Dictionary<string, Key> StandardKeys = AllActions.ToDictionary(action => action, KeyOf);

    public static Key KeyOf(int player, string action) => KeyOf(ActionOf(player, action));

    /// <summary>What is printed on the key, which depends on the keyboard's language.</summary>
    public static string NameOf(int player, string action) =>
        OS.GetKeycodeString(DisplayServer.KeyboardGetKeycodeFromPhysical(KeyOf(player, action)));

    /// <summary>If the key is already used by anyone, the two swap keys, so nothing is left without one.</summary>
    public static void Change(int player, string action, Key key)
    {
        var changed = ActionOf(player, action);
        if (AllActions.FirstOrDefault(other => KeyOf(other) == key) is { } user)
        {
            SetKey(user, KeyOf(changed));
        }

        SetKey(changed, key);
    }

    public static void UseStandardKeys()
    {
        foreach (var (action, key) in StandardKeys)
        {
            SetKey(action, key);
        }
    }

    /// <summary>For keys from the settings file. Does not look at whether others use the key.</summary>
    public static void Load(int player, string action, Key key)
    {
        if (key != Key.None)
        {
            SetKey(ActionOf(player, action), key);
        }
    }

    private static string ActionOf(int player, string action) => $"p{player + 1}_{action}";

    private static Key KeyOf(string action) => EventOf(action).PhysicalKeycode;

    private static InputEventKey EventOf(string action) =>
        InputMap.ActionGetEvents(action).OfType<InputEventKey>().First();

    /// <summary>Only replaces the key. The gamepad buttons for the same action stay.</summary>
    private static void SetKey(string action, Key key)
    {
        InputMap.ActionEraseEvent(action, EventOf(action));
        InputMap.ActionAddEvent(action, new InputEventKey { Device = -1, PhysicalKeycode = key });
    }
}
