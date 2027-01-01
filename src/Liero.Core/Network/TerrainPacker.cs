using System.IO.Compression;
using System.Runtime.InteropServices;

namespace Liero.Core.Network;

/// <summary>Makes a map small enough to send.</summary>
public static class TerrainPacker
{
    public static byte[] Pack(Terrain terrain)
    {
        using var stream = new MemoryStream();
        stream.WriteByte((byte)IndexOf(terrain.Width, terrain.Height));
        using (var brotli = new BrotliStream(stream, CompressionLevel.Optimal, leaveOpen: true))
        {
            brotli.Write(MemoryMarshal.AsBytes(terrain.Cells));
        }

        return stream.ToArray();
    }

    /// <summary>Returns null if it is not a map. It comes from another computer, so it can be anything.</summary>
    public static Terrain? Unpack(byte[] packed)
    {
        if (packed.Length == 0 || packed[0] >= MapSize.All.Length)
        {
            return null;
        }

        var size = MapSize.All[packed[0]];
        var cells = new byte[size.Width * size.Height];
        try
        {
            using var brotli = new BrotliStream(new MemoryStream(packed, 1, packed.Length - 1), CompressionMode.Decompress);
            brotli.ReadExactly(cells);
        }
        catch (Exception error) when (error is IOException or InvalidOperationException or InvalidDataException)
        {
            return null;
        }

        var terrain = new Terrain(size.Width, size.Height);
        for (var i = 0; i < cells.Length; i++)
        {
            if (cells[i] > (byte)Cell.Water)
            {
                return null;
            }

            terrain[i % size.Width, i / size.Width] = (Cell)cells[i];
        }

        return terrain;
    }

    private static int IndexOf(int width, int height)
    {
        for (var i = 0; i < MapSize.All.Length; i++)
        {
            if (MapSize.All[i].Width == width && MapSize.All[i].Height == height)
            {
                return i;
            }
        }

        throw new ArgumentException($"No map is {width} by {height} cells.");
    }
}
