using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Godot;

namespace Liero.Game;

/// <summary>The replays players have saved, with a file for each. The name of the file is when it was saved.</summary>
public static class SavedReplays
{
    private const string Folder = "user://replays";
    private const string Extension = ".replay";

    /// <summary>The newest one comes first. Files that are not replays are left out.</summary>
    public static IReadOnlyList<(string Name, SavedReplay Replay)> GetAll() =>
        !DirAccess.DirExistsAbsolute(Folder)
            ? []
            : (from file in DirAccess.GetFilesAt(Folder)
               where file.EndsWith(Extension, StringComparison.OrdinalIgnoreCase)
               let name = file[..^Extension.Length]
               let replay = Load(name)
               where replay != null
               orderby replay.Date descending
               select (name, replay)).ToList();

    /// <summary>Returns false if it could not be saved, for example because the disk is full.</summary>
    public static bool Save(SavedReplay replay)
    {
        DirAccess.MakeDirRecursiveAbsolute(Folder);
        var name = replay.Date.ToString("yyyy-MM-dd HH.mm.ss", CultureInfo.InvariantCulture);
        using var file = FileAccess.Open(PathOf(name), FileAccess.ModeFlags.Write);
        return file != null && file.StoreBuffer(JsonSerializer.SerializeToUtf8Bytes(replay));
    }

    /// <summary>Moves it to the recycle bin, so a mistake can be undone.</summary>
    public static bool Delete(string name) =>
        OS.MoveToTrash(ProjectSettings.GlobalizePath(PathOf(name))) == Error.Ok;

    private static SavedReplay? Load(string name)
    {
        try
        {
            var replay = JsonSerializer.Deserialize<SavedReplay>(FileAccess.GetFileAsBytes(PathOf(name)));
            return replay is { IsComplete: true } ? replay : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string PathOf(string name) => $"{Folder}/{name}{Extension}";
}
