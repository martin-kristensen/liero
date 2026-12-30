using Godot;

namespace Liero.Game;

/// <summary>Where a match goes back to: the menu, the map editor or the lobby of a network game.</summary>
public static class WayBack
{
    public static string Text => Network.Instance.Side switch
    {
        null => MapTrial.ReturnText,
        { IsHost: true } => "End for everyone",
        _ => "Leave the game",
    };

    public static void Go(SceneTree tree)
    {
        switch (Network.Instance.Side)
        {
            case null:
                tree.Paused = false;
                tree.ChangeSceneToFile(MapTrial.ReturnScene);
                break;
            case { IsHost: true } host:
                host.EndMatch();
                break;
            default:
                Network.Instance.Leave();
                break;
        }
    }
}
