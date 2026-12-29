using Liero.Core;

namespace Liero.Game;

/// <summary>
/// Remembers the map editor while a player tries the map in a game, so everything is still there afterwards,
/// including what can be undone.
/// </summary>
public static class MapTrial
{
    private const string EditorScene = "res://map_editor.tscn";
    private const string MenuScene = "res://menu.tscn";

    private static EditedMap? _map;

    public static bool IsOn => _map != null;

    /// <summary>The window was closed during the game, so the editor asks what to do with unsaved changes.</summary>
    public static bool WantsToQuit { get; set; }

    /// <summary>Where a game goes back to.</summary>
    public static string ReturnScene => IsOn ? EditorScene : MenuScene;

    public static string ReturnText => IsOn ? "Back to the editor" : "Main menu";

    public static void Start(EditedMap map) => _map = map;

    /// <summary>Gives the editor its map back, or null if nothing was tried.</summary>
    public static EditedMap? Finish()
    {
        var map = _map;
        _map = null;
        return map;
    }

    /// <summary>A copy, so the game does not blow holes in the map in the editor.</summary>
    public static Terrain? CopyMap() => _map?.Builder.Terrain.Copy();
}

/// <param name="Name">The name in the text field.</param>
/// <param name="OpenedName">The saved map it came from, if any.</param>
public sealed record EditedMap(MapBuilder Builder, string Name, string? OpenedName);
