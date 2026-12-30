using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Godot;

namespace Liero.Game;

/// <summary>Something to play with: a gamepad, or the keys on one side of the keyboard.</summary>
/// <param name="Index">For a gamepad, the number Godot gives it. For keys, which set in <see cref="KeyBinds"/>.</param>
public sealed record Controller(bool IsGamepad, int Index)
{
    public static readonly Controller LeftKeys = new(IsGamepad: false, 0);
    public static readonly Controller RightKeys = new(IsGamepad: false, 1);

    public static readonly ImmutableArray<Controller> Keys = [LeftKeys, RightKeys];

    public static IEnumerable<Controller> AllConnected => Keys.Concat(Input.GetConnectedJoypads().Select(Gamepad));

    public bool IsConnected => !IsGamepad || Input.GetConnectedJoypads().Contains(Index);

    public string Name => IsGamepad ? $"Gamepad {Index + 1}" : this == LeftKeys ? "Left keys" : "Right keys";

    public static Controller Gamepad(int index) => new(IsGamepad: true, index);

    /// <summary>What was saved as <see cref="Name"/>, or null if it was something else.</summary>
    public static Controller? FromName(string name) =>
        Keys.FirstOrDefault(keys => keys.Name == name)
        ?? (name.StartsWith("Gamepad ") && int.TryParse(name["Gamepad ".Length..], out var number) && number > 0
            ? Gamepad(number - 1)
            : null);

    /// <summary>The key or button that does something in the game.</summary>
    public string NameOf(string action) => IsGamepad ? KeyBinds.GamepadNameOf(action) : KeyBinds.NameOf(Index, action);
}
