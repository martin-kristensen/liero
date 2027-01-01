using System.Linq;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>A small, simple picture of a map, with one pixel per cell.</summary>
public sealed class TerrainPicture
{
    private const int BytesPerCell = 3;

    private static readonly Color AirColor = new(0.1f, 0.09f, 0.12f);
    private static readonly Color DirtColor = new(0.5f, 0.33f, 0.2f);
    private static readonly Color RockColor = new(0.55f, 0.58f, 0.64f);
    private static readonly Color SandColor = new(0.87f, 0.72f, 0.42f);

    private static readonly (Cell Cell, Color Color)[] CellColors =
        [(Cell.Air, AirColor), (Cell.Dirt, DirtColor), (Cell.Rock, RockColor), (Cell.Sand, SandColor)];

    private Terrain? _terrain;
    private byte[] _pixels = [];
    private int[,] _drawnRevisions = new int[0, 0];
    private Image _image = null!;

    public ImageTexture Texture { get; private set; } = null!;

    public static Image CreateImage(Terrain terrain)
    {
        var picture = new TerrainPicture();
        picture.Show(terrain);
        return picture._image;
    }

    /// <summary>Turns a picture back into a map. Each pixel becomes the kind of ground with the most similar color.</summary>
    public static Terrain ReadImage(Image image)
    {
        image.Convert(Image.Format.Rgb8);
        var pixels = image.GetData();
        var terrain = new Terrain(image.GetWidth(), image.GetHeight());
        for (var y = 0; y < terrain.Height; y++)
        {
            for (var x = 0; x < terrain.Width; x++)
            {
                var pixel = (y * terrain.Width + x) * BytesPerCell;
                terrain[x, y] = MostSimilar(pixels[pixel], pixels[pixel + 1], pixels[pixel + 2]);
            }
        }

        return terrain;
    }

    /// <summary>Only changed chunks are painted again.</summary>
    public void Show(Terrain terrain)
    {
        var isNew = _terrain != terrain;
        if (isNew)
        {
            _terrain = terrain;
            _pixels = new byte[terrain.Width * terrain.Height * BytesPerCell];
            _drawnRevisions = new int[terrain.ChunksWide, terrain.ChunksHigh];
        }

        var hasChanged = isNew;
        for (var chunkY = 0; chunkY < terrain.ChunksHigh; chunkY++)
        {
            for (var chunkX = 0; chunkX < terrain.ChunksWide; chunkX++)
            {
                var revision = terrain.ChunkRevision(chunkX, chunkY);
                if (isNew || _drawnRevisions[chunkX, chunkY] != revision)
                {
                    _drawnRevisions[chunkX, chunkY] = revision;
                    PaintChunk(terrain, chunkX, chunkY);
                    hasChanged = true;
                }
            }
        }

        if (isNew)
        {
            _image = Image.CreateFromData(terrain.Width, terrain.Height, false, Image.Format.Rgb8, _pixels);
            Texture = ImageTexture.CreateFromImage(_image);
        }
        else if (hasChanged)
        {
            _image.SetData(terrain.Width, terrain.Height, false, Image.Format.Rgb8, _pixels);
            Texture.Update(_image);
        }
    }

    private static Cell MostSimilar(int red, int green, int blue)
    {
        int Difference(Color color) =>
            Mathf.Abs(color.R8 - red) + Mathf.Abs(color.G8 - green) + Mathf.Abs(color.B8 - blue);

        return CellColors.MinBy(pair => Difference(pair.Color)).Cell;
    }

    private void PaintChunk(Terrain terrain, int chunkX, int chunkY)
    {
        var startX = chunkX * Terrain.ChunkSize;
        var startY = chunkY * Terrain.ChunkSize;
        for (var y = startY; y < Mathf.Min(startY + Terrain.ChunkSize, terrain.Height); y++)
        {
            for (var x = startX; x < Mathf.Min(startX + Terrain.ChunkSize, terrain.Width); x++)
            {
                var color = terrain[x, y] switch
                {
                    Cell.Dirt => DirtColor,
                    Cell.Rock => RockColor,
                    Cell.Sand => SandColor,
                    _ => AirColor,
                };
                var pixel = (y * terrain.Width + x) * BytesPerCell;
                _pixels[pixel] = (byte)color.R8;
                _pixels[pixel + 1] = (byte)color.G8;
                _pixels[pixel + 2] = (byte)color.B8;
            }
        }
    }
}
