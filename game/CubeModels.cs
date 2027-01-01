using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Liero.Game;

/// <summary>Loads models and rebuilds them from cubes. Takes a moment the first time, and is quick after that.</summary>
public static class CubeModels
{
    /// <summary>Half of a cell in the map.</summary>
    private const float CharacterCube = WorldSpace.CellSize / 2;

    /// <summary>Weapons are so small that they would fall apart in the cubes of the characters.</summary>
    private const float WeaponCube = WorldSpace.CellSize / 3;

    /// <summary>
    /// Each segment of a character is a tiny bit bigger than the one before, or the sides flicker where two of them have
    /// cubes in the same place.
    /// </summary>
    private const float SegmentGrowth = 0.0004f;

    private static readonly Dictionary<string, PackedScene> Finished = [];

    /// <param name="modelFile">Every segment in it moves on its own, so each gets its own cubes.</param>
    public static WormModel CreateCharacter(string modelFile) =>
        Load(modelFile, CharacterCube, model => model.GetChildren().Cast<Node3D>(), SegmentGrowth)
            .Instantiate<WormModel>();

    public static GunView CreateGuns() =>
        Load("guns.tscn", WeaponCube, guns => guns.GetChildren().Cast<Node3D>()).Instantiate<GunView>();

    /// <summary>For something that is fired or thrown.</summary>
    public static PackedScene LoadProjectile(string modelFile) => Load(modelFile, WeaponCube, model => [model]);

    /// <param name="findSegments">Finds the parts of the model that each get their own cubes.</param>
    private static PackedScene Load(
        string modelFile, float cubeSize, Func<Node3D, IEnumerable<Node3D>> findSegments, float growth = 0)
    {
        if (!Finished.TryGetValue(modelFile, out var finished))
        {
            var model = GD.Load<PackedScene>($"res://{modelFile}").Instantiate<Node3D>();
            var maker = new CubeMaker(cubeSize);
            foreach (var segment in findSegments(model).ToList())
            {
                var place = segment == model ? Transform3D.Identity : segment.Transform;
                maker.Rebuild(segment, place, growth * segment.GetIndex());
            }

            foreach (var part in model.FindChildren("*", owned: false))
            {
                part.Owner = model;
            }

            finished = new PackedScene();
            finished.Pack(model);
            model.Free();
            Finished[modelFile] = finished;
        }

        return finished;
    }
}
