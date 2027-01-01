using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Liero.Game;

/// <summary>
/// Rebuilds the smooth body of a model from small cubes, so it fits the blocky map. Parts in the group "detail", like
/// eyes and teeth, stay as they are, because they are smaller than the cubes.
/// </summary>
public static class CubeBody
{
    /// <summary>Half of a cell in the map.</summary>
    private const float CubeSize = WorldSpace.CellSize / 2;

    private const string DetailGroup = "detail";

    /// <summary>How many points to look at along each side of a cube.</summary>
    private const int PointsPerSide = 3;

    // How much of a cube must be inside the smooth body.
    private const float NormalFill = 0.45f;
    private const float ThinFill = 0.24f;
    private const float FillAtDetail = 0.8f;

    /// <summary>How far to look for the color, in cubes.</summary>
    private const float ColorReach = 2;

    private const float Roundness = 0.5f;
    private const float LightestShade = 1f;
    private const float DarkestShade = 0.9f;

    private static readonly Vector3I[] Sides =
        [Vector3I.Left, Vector3I.Right, Vector3I.Up, Vector3I.Down, Vector3I.Forward, Vector3I.Back];

    private static readonly Vector3I[] Nearby =
    [
        .. from x in Enumerable.Range(-2, 5)
           from y in Enumerable.Range(-2, 5)
           from z in Enumerable.Range(-2, 5)
           select new Vector3I(x, y, z),
    ];

    private static readonly Vector3[] Points =
    [
        .. from x in Enumerable.Range(0, PointsPerSide)
           from y in Enumerable.Range(0, PointsPerSide)
           from z in Enumerable.Range(0, PointsPerSide)
           select (new Vector3(x, y, z) + Vector3.One / 2) / PointsPerSide,
    ];

    private static readonly Dictionary<string, PackedScene> Finished = [];

    /// <summary>Takes a moment the first time, and is quick after that.</summary>
    public static WormModel CreateModel(string modelFile)
    {
        if (!Finished.TryGetValue(modelFile, out var finished))
        {
            var model = GD.Load<PackedScene>($"res://{modelFile}").Instantiate<WormModel>();
            foreach (var segment in model.GetChildren().Cast<Node3D>())
            {
                Rebuild(segment, model);
            }

            finished = new PackedScene();
            finished.Pack(model);
            model.Free();
            Finished[modelFile] = finished;
        }

        return finished.Instantiate<WormModel>();
    }

    /// <summary>Every segment moves on its own, so each gets its own cubes.</summary>
    private static void Rebuild(Node3D segment, WormModel model)
    {
        var parts = new List<SolidPart>();
        var details = new List<Aabb>();
        Collect(segment, segment.Transform, parts, details);
        RemoveSmoothParts(segment);

        var cubes = Fill(parts, details);
        var looks = cubes
            .Where(cube => Sides.Any(side => !cubes.Contains(cube + side)))
            .Select(cube => (Cube: cube, Part: OutermostPart(cube, OutwardsFrom(cube, cubes), parts)))
            .ToLookup(shown => (shown.Part.Material, shown.Part.IsDark), shown => shown.Cube);
        var toSegment = segment.Transform.AffineInverse();

        // A tiny bit bigger than the one before, or the sides flicker where two segments have cubes in the same place.
        var growth = 0.0004f * segment.GetIndex();
        foreach (var look in looks)
        {
            var mesh = BuildMesh(look, cubes, look.Key.Material, growth);
            var node = new MeshInstance3D { Mesh = mesh, Transform = toSegment };
            segment.AddChild(node);
            node.Owner = model;
            if (look.Key.IsDark)
            {
                node.AddToGroup(WormModel.DarkGroup, persistent: true);
            }
        }
    }

    private static void Collect(Node3D node, Transform3D place, List<SolidPart> parts, List<Aabb> details)
    {
        var isDetail = node.IsInGroup(DetailGroup);
        if (node is MeshInstance3D { Mesh: not null } part)
        {
            if (isDetail)
            {
                details.Add(place * part.Mesh.GetAabb());
            }
            else
            {
                parts.Add(new SolidPart(part, place, CubeSize));
            }
        }

        foreach (var child in node.GetChildren().Cast<Node3D>())
        {
            if (isDetail)
            {
                child.AddToGroup(DetailGroup);
            }

            Collect(child, place * child.Transform, parts, details);
        }
    }

    private static void RemoveSmoothParts(Node3D segment)
    {
        foreach (var child in segment.GetChildren().Where(child => !child.IsInGroup(DetailGroup)))
        {
            segment.RemoveChild(child);
            child.Free();
        }

        if (segment is MeshInstance3D part)
        {
            part.Mesh = null;
        }
    }

    /// <summary>Finds the cubes that are inside the smooth parts.</summary>
    private static HashSet<Vector3I> Fill(List<SolidPart> parts, List<Aabb> details)
    {
        var filled = new HashSet<Vector3I>();
        foreach (var part in parts)
        {
            var (first, last) = (CubeAt(part.Box.Position), CubeAt(part.Box.End));
            for (var x = first.X; x <= last.X; x++)
            {
                for (var y = first.Y; y <= last.Y; y++)
                {
                    for (var z = first.Z; z <= last.Z; z++)
                    {
                        var cube = new Vector3I(x, y, z);
                        if (!filled.Contains(cube) && IsFilled(cube, part, parts, details))
                        {
                            filled.Add(cube);
                        }
                    }
                }
            }
        }

        return filled;
    }

    private static Vector3I CubeAt(Vector3 point) => (Vector3I)(point / CubeSize).Floor();

    private static bool IsFilled(Vector3I cube, SolidPart part, List<SolidPart> parts, List<Aabb> details)
    {
        var space = new Aabb((Vector3)cube * CubeSize, Vector3.One * CubeSize);
        float ShareInside(Func<Vector3, bool> contains) =>
            (float)Points.Count(point => contains(space.Position + point * CubeSize)) / Points.Length;

        if (part.IsThin && ShareInside(part.Contains) >= ThinFill)
        {
            return true;
        }

        var near = parts.Where(other => other.Box.Intersects(space)).ToList();
        var share = ShareInside(point => near.Any(other => other.Contains(point)));

        // Only where the body really is, next to a detail, so the cubes do not cover it.
        return share >= NormalFill && (share >= FillAtDetail || !details.Any(detail => detail.Intersects(space)));
    }

    /// <summary>Goes from the cube straight out through the smooth body, to find what can be seen there.</summary>
    private static SolidPart OutermostPart(Vector3I cube, Vector3 outwards, List<SolidPart> parts)
    {
        var middle = ((Vector3)cube + Vector3.One / 2) * CubeSize;
        for (var distance = ColorReach; distance >= -ColorReach; distance -= 0.1f)
        {
            var point = middle + outwards * distance * CubeSize;
            if (parts.LastOrDefault(part => part.Contains(point)) is { } part)
            {
                return part;
            }
        }

        return parts.MinBy(part => part.Box.GetCenter().DistanceSquaredTo(middle))!;
    }

    /// <summary>The direction away from the cubes nearby.</summary>
    private static Vector3 OutwardsFrom(Vector3I cube, HashSet<Vector3I> cubes)
    {
        var sum = Nearby.Where(step => !cubes.Contains(cube + step)).Aggregate(Vector3.Zero, (sum, step) => sum + step);
        return sum.Normalized();
    }

    private static ArrayMesh BuildMesh(
        IEnumerable<Vector3I> shown, HashSet<Vector3I> all, Material? material, float growth)
    {
        var mesh = new MeshBuilder();
        foreach (var cube in shown)
        {
            // The same every time.
            var random = new Random(HashOf(cube));
            var shade = Mathf.Lerp(DarkestShade, LightestShade, random.NextSingle());
            var outwards = OutwardsFrom(cube, all);
            foreach (var side in Sides.Where(side => !all.Contains(cube + side)))
            {
                AddSide(mesh, cube, side, outwards, new Color(shade, shade, shade), growth);
            }
        }

        // Not the one from the model, because the details use it too.
        if (material?.Duplicate() is StandardMaterial3D shaded)
        {
            shaded.VertexColorUseAsAlbedo = true;
            material = shaded;
        }

        return mesh.Build(material)!;
    }

    private static int HashOf(Vector3I cube) => cube.X * 7919 + cube.Y * 104729 + cube.Z * 1299709;

    private static void AddSide(MeshBuilder mesh, Vector3I cube, Vector3I side, Vector3 outwards, Color color, float growth)
    {
        var normal = (Vector3)side;
        var middle = ((Vector3)cube + Vector3.One / 2 + normal / 2) * CubeSize + normal * growth;
        var up = side.Y == 0 ? Vector3.Up : Vector3.Forward;
        var right = up.Cross(normal) * CubeSize;
        var down = -up * CubeSize;

        // Lit partly like the round body, or every step would be a dark speck.
        mesh.AddQuad(middle - (right + down) / 2, right, down, normal.Lerp(outwards, Roundness).Normalized(), color);
    }
}
