using System.Collections.Generic;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>Draws the grains of sand that are in the air. They pass behind the worms, so nobody gets hidden by them.</summary>
public partial class FallingSandView : MultiMeshInstance3D
{
    private const float NearestDepth = 0.9f;
    private const float FurthestDepth = 1.5f;

    /// <summary>Room for more grains is made in steps of this.</summary>
    private const int Step = 1024;

    private Sand? _sand;
    private bool _hasMoved;

    public FallingSandView()
    {
        // Another grain can be the first in the list in the next tick, so there is nothing to glide between.
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        Multimesh = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseColors = true,
            Mesh = new BoxMesh
            {
                Size = new Vector3(WorldSpace.CellSize, WorldSpace.CellSize, FurthestDepth - NearestDepth),
                Material = TerrainView.Material,
            },
        };
    }

    public void ShowSand(Sand sand)
    {
        _sand = sand;
        _hasMoved = true;
    }

    /// <summary>At most once for each picture, also when the world moves many ticks until then.</summary>
    public override void _Process(double delta)
    {
        if (_hasMoved && _sand != null)
        {
            _hasMoved = false;
            Draw(_sand.Falling);
        }
    }

    private void Draw(IReadOnlyList<(int X, int Y)> grains)
    {
        if (Multimesh.InstanceCount < grains.Count)
        {
            Multimesh.InstanceCount = (grains.Count / Step + 1) * Step;
        }

        Multimesh.VisibleInstanceCount = grains.Count;
        for (var i = 0; i < grains.Count; i++)
        {
            var (x, y) = grains[i];
            var middle = new Vector3(x + 0.5f, -y - 0.5f, 0) * WorldSpace.CellSize;
            middle.Z = -(NearestDepth + FurthestDepth) / 2;
            Multimesh.SetInstanceTransform(i, new Transform3D(Basis.Identity, middle));
            Multimesh.SetInstanceColor(i, TerrainColors.SandColor(x, y));
        }
    }
}
