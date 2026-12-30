using System.Collections.Generic;
using System.Linq;

namespace Liero.Game;

/// <summary>The people on this computer in a network game. They are the first ones of the players in the menu.</summary>
public static class LocalPeople
{
    public static PlayerSettings[] Players => GameSettings.AllPlayers[..GameSettings.NetworkPeople];

    public static Person[] Create() => [.. Players.Select(Person.From)];

    /// <summary>Makes sure that each of them has something to play with. There may not be enough for all.</summary>
    public static void GiveControllers()
    {
        var connected = Controller.AllConnected.ToList();
        GameSettings.NetworkPeople = System.Math.Clamp(
            GameSettings.NetworkPeople, 1, System.Math.Min(connected.Count, GameSettings.MostPlayers));
        List<Controller> used = [];
        foreach (var player in Players)
        {
            var controller = player.Controller is { IsConnected: true } own && !used.Contains(own)
                ? own
                : connected.First(other => !used.Contains(other) && !Players.Any(someone => someone.Controller == other));
            used.Add(controller);
            Give(player, controller);
        }

        KeyBinds.Apply();
    }

    /// <summary>Gives a player the next controller that nobody else here plays with, if there is one.</summary>
    public static void ChangeController(PlayerSettings player)
    {
        var free = Controller.AllConnected
            .Where(controller => Players.All(other => other == player || other.Controller != controller))
            .ToList();
        if (free.Count > 0)
        {
            Give(player, free[(free.IndexOf(player.Controller!) + 1) % free.Count]);
            KeyBinds.Apply();
        }
    }

    /// <summary>If someone who is not here has it in their settings, the two swap.</summary>
    private static void Give(PlayerSettings player, Controller controller)
    {
        foreach (var other in GameSettings.AllPlayers.Where(other => other != player && other.Controller == controller))
        {
            other.Controller = player.Controller;
        }

        player.Controller = controller;
    }
}
