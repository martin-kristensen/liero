using Godot;

namespace Liero.Game;

/// <summary>What a player looks like. It is only for show: the rules see the same worm, whatever it looks like.</summary>
/// <param name="ModelFile">A scene with a <see cref="WormModel"/>.</param>
public sealed record Character(string Name, string ModelFile)
{
    public static readonly Character[] All =
    [
        new("Worm", "worm_model.tscn"),
        new("Snail", "snail_model.tscn"),
        new("Mole", "mole_model.tscn"),
        new("Dragon", "dragon_model.tscn"),
        new("Penguin", "penguin_model.tscn"),
        new("Robot", "robot_model.tscn"),
        new("Frog", "frog_model.tscn"),
        new("Chicken", "chicken_model.tscn"),
        new("Dog", "dog_model.tscn"),
        new("Hedgehog", "hedgehog_model.tscn"),
        new("Skeleton", "skeleton_model.tscn"),
        new("Cat", "cat_model.tscn"),
    ];

    public WormModel CreateModel() => GD.Load<PackedScene>($"res://{ModelFile}").Instantiate<WormModel>();
}
