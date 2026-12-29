using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>
/// The maps players have built. Each is a picture file with one pixel per cell, so the file is also its own
/// thumbnail. The name of the file is the name of the map.
/// </summary>
public static class SavedMaps
{
    public const int LongestName = 24;

    private const string Folder = "user://maps";
    private const string Extension = ".png";
    private const string NotInFileNames = "<>:\"/\\|?*";

    public static IReadOnlyList<string> GetNames() =>
        !DirAccess.DirExistsAbsolute(Folder)
            ? []
            : DirAccess.GetFilesAt(Folder)
                .Where(file => file.EndsWith(Extension, StringComparison.OrdinalIgnoreCase))
                .Select(file => file[..^Extension.Length])
                .OrderBy(name => name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();

    /// <summary>Windows sees no difference between big and small letters in the name of a file.</summary>
    public static bool Exists(string name) => GetNames().Contains(name, StringComparer.OrdinalIgnoreCase);

    /// <summary>Removes what cannot be in the name of a file.</summary>
    public static string CleanName(string name) =>
        string.Concat(name.Where(letter => !char.IsControl(letter) && !NotInFileNames.Contains(letter))).Trim().TrimEnd('.');

    /// <summary>Returns false if it could not be saved, for example because the disk is full.</summary>
    public static bool Save(string name, Terrain terrain)
    {
        DirAccess.MakeDirRecursiveAbsolute(Folder);
        return TerrainPicture.CreateImage(terrain).SavePng(PathOf(name)) == Error.Ok;
    }

    /// <summary>Returns null if the file is gone, or is not a picture of a map in one of the sizes.</summary>
    public static Terrain? Load(string name)
    {
        if (LoadImage(name) is not { } image
            || !MapSize.All.Any(size => size.Width == image.GetWidth() && size.Height == image.GetHeight()))
        {
            return null;
        }

        // A map that was drawn in another program may not have the frame.
        var terrain = TerrainPicture.ReadImage(image);
        MapGenerator.AddBorder(terrain);
        return terrain;
    }

    public static Texture2D? LoadThumbnail(string name, Vector2I size)
    {
        if (LoadImage(name) is not { } image)
        {
            return null;
        }

        image.Resize(size.X, size.Y, Image.Interpolation.Lanczos);
        return ImageTexture.CreateFromImage(image);
    }

    /// <summary>Moves it to the recycle bin, so a mistake can be undone.</summary>
    public static bool Delete(string name) =>
        OS.MoveToTrash(ProjectSettings.GlobalizePath(PathOf(name))) == Error.Ok;

    private static Image? LoadImage(string name)
    {
        var image = new Image();
        return FileAccess.FileExists(PathOf(name)) && image.Load(PathOf(name)) == Error.Ok ? image : null;
    }

    private static string PathOf(string name) => $"{Folder}/{name}{Extension}";
}
