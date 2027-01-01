using System;
using Godot;

namespace Liero.Game;

/// <summary>One shape of a model, that can tell which points are inside it.</summary>
public sealed class SolidPart
{
    private const float AlmostStraight = 0.99f;

    private readonly Transform3D _toShape;
    private readonly Func<Vector3, bool> _has;

    /// <param name="node">The part.</param>
    /// <param name="place">Where it is in the model.</param>
    /// <param name="cubeSize">A part that is thinner than a cube gets as thick as one, or it would disappear.</param>
    public SolidPart(MeshInstance3D node, Transform3D place, float cubeSize)
    {
        var bounds = node.Mesh.GetAabb();
        var size = place.Basis.Scale * bounds.Size;
        var growth = new Vector3(
            Mathf.Max(1, cubeSize / size.X), Mathf.Max(1, cubeSize / size.Y), Mathf.Max(1, cubeSize / size.Z));
        place = new Transform3D(place.Basis * Basis.FromScale(growth), MiddleOfCubes(place, size, cubeSize));

        _toShape = place.AffineInverse();
        _has = ShapeOf(node.Mesh);
        Box = place * bounds;
        IsThin = growth != Vector3.One;
        Material = node.Mesh.SurfaceGetMaterial(0);
        IsDark = node.IsInGroup(WormModel.DarkGroup);
    }

    public Aabb Box { get; }

    public bool IsThin { get; }

    /// <summary>Null when it has the player's color.</summary>
    public Material? Material { get; }

    public bool IsDark { get; }

    public bool Contains(Vector3 point) => _has(_toShape * point);

    /// <summary>Moves a thin part that stands straight, so it fills one row of cubes instead of a little of two.</summary>
    private static Vector3 MiddleOfCubes(Transform3D place, Vector3 size, float cubeSize)
    {
        var axes = place.Basis.Orthonormalized();
        var middle = place.Origin;
        for (var axis = 0; axis < 3; axis++)
        {
            if (size[axis] < cubeSize && Mathf.Abs(axes[axis][axis]) > AlmostStraight)
            {
                middle[axis] = (Mathf.Floor(middle[axis] / cubeSize) + 0.5f) * cubeSize;
            }
        }

        return middle;
    }

    // The measurements are read once, because asking Godot for them takes long.
    private static Func<Vector3, bool> ShapeOf(Mesh mesh) => mesh switch
    {
        SphereMesh sphere => Sphere(sphere.Radius, sphere.Height, sphere.IsHemisphere),
        CylinderMesh cylinder => Cylinder(cylinder.BottomRadius, cylinder.TopRadius, cylinder.Height),
        CapsuleMesh capsule => Capsule(capsule.Radius, capsule.Height / 2 - capsule.Radius),
        TorusMesh torus => Ring((torus.OuterRadius + torus.InnerRadius) / 2, (torus.OuterRadius - torus.InnerRadius) / 2),
        PrismMesh prism => Prism(prism.Size / 2),
        _ => mesh.GetAabb().HasPoint,
    };

    private static Func<Vector3, bool> Sphere(float radius, float height, bool isHalf)
    {
        var top = isHalf ? height : height / 2;
        return point => (!isHalf || point.Y >= 0)
            && new Vector3(point.X / radius, point.Y / top, point.Z / radius).LengthSquared() <= 1;
    }

    private static Func<Vector3, bool> Cylinder(float bottom, float top, float height) =>
        point => Mathf.Abs(point.Y) <= height / 2
            && new Vector2(point.X, point.Z).Length() <= Mathf.Lerp(bottom, top, point.Y / height + 0.5f);

    private static Func<Vector3, bool> Capsule(float radius, float straight) =>
        point => new Vector3(point.X, Mathf.Max(0, Mathf.Abs(point.Y) - straight), point.Z).Length() <= radius;

    private static Func<Vector3, bool> Ring(float radius, float thickness) =>
        point => new Vector2(new Vector2(point.X, point.Z).Length() - radius, point.Y).Length() <= thickness;

    private static Func<Vector3, bool> Prism(Vector3 half) =>
        point => Mathf.Abs(point.Z) <= half.Z
            && Mathf.Abs(point.Y) <= half.Y
            && Mathf.Abs(point.X) <= half.X * (half.Y - point.Y) / (2 * half.Y);
}
