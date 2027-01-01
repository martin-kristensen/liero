using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>
/// Pictures of the 3D models of characters and weapons, for the menu and the player panels. Each is taken once and then
/// kept as an ordinary image. A few studios take turns: with one for each picture, the graphics card runs out of room
/// and some pictures stay empty. Godot starts this together with the game.
/// </summary>
public partial class Pictures : Node
{
    public const int WeaponWidth = 150;

    private const int StudioCount = 3;

    // Drawn larger than they are shown, so they stay sharp on a big screen.
    private const int Sharpness = 3;

    private static readonly Vector2I CharacterSize = new Vector2I(56, 62) * Sharpness;
    private static readonly Vector2I WeaponSize = new Vector2I(WeaponWidth, 56) * Sharpness;

    /// <summary>How much of the 3D world fits from top to bottom. All weapons are at the same scale.</summary>
    private const float CharacterViewHeight = 1.15f;
    private const float WeaponViewHeight = 0.5f;

    private readonly Dictionary<object, ImageTexture> _pictures = [];
    private readonly Queue<PictureOrder> _orders = [];
    private readonly List<PictureStudio> _studios = [];

    private static Pictures _instance = null!;

    public override void _Ready()
    {
        _instance = this;
        ProcessMode = ProcessModeEnum.Always;
        for (var i = 0; i < StudioCount; i++)
        {
            var studio = new PictureStudio();
            _studios.Add(studio);
            AddChild(studio);
        }
    }

    /// <summary>The picture is empty at first, and shows up a moment later.</summary>
    public static Texture2D Of(Character character, Color color) => _instance.Find(
        (character, color),
        picture => new PictureOrder(picture, CharacterSize, CharacterViewHeight, character.CreateModel, model =>
        {
            var worm = (WormModel)model;
            worm.FaceRight();
            worm.SetColor(color);
            return new Vector3(0, 0.52f, 0);
        }));

    /// <inheritdoc cref="Of(Character, Color)"/>
    public static Texture2D Of(Weapon weapon) => _instance.Find(
        weapon,
        picture => new PictureOrder(picture, WeaponSize, WeaponViewHeight, CreateGuns, model =>
        {
            var guns = (GunView)model;
            guns.ShowOnly(weapon);
            guns.GetNode<Node3D>("Shovel").Visible = false;
            return MiddleOf(guns.ModelOf(weapon));
        }));

    public override void _Process(double delta)
    {
        foreach (var studio in _studios)
        {
            if (studio.IsFree && _orders.TryDequeue(out var order))
            {
                studio.Take(order);
            }
        }
    }

    private ImageTexture Find(object subject, Func<ImageTexture, PictureOrder> createOrder)
    {
        if (!_pictures.TryGetValue(subject, out var picture))
        {
            picture = new ImageTexture();
            var order = createOrder(picture);
            picture.SetImage(Image.CreateEmpty(order.Size.X, order.Size.Y, false, Image.Format.Rgba8));
            _pictures.Add(subject, picture);
            _orders.Enqueue(order);
        }

        return picture;
    }

    private static GunView CreateGuns() => GD.Load<PackedScene>("res://guns.tscn").Instantiate<GunView>();

    private static Vector3 MiddleOf(Node3D model) =>
        model.GetChildren().Cast<MeshInstance3D>()
            .Select(part => part.GlobalTransform * part.GetAabb())
            .Aggregate((all, part) => all.Merge(part))
            .GetCenter();
}
