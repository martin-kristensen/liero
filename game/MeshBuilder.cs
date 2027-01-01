using System.Collections.Generic;
using Godot;

namespace Liero.Game;

/// <summary>Collects rectangles and turns them into one Godot mesh.</summary>
public sealed class MeshBuilder
{
    private readonly List<Vector3> _vertices = [];
    private readonly List<Vector3> _normals = [];
    private readonly List<Color> _colors = [];
    private readonly List<int> _indices = [];

    /// <summary>Starts over, and keeps the memory for the next mesh.</summary>
    public void Clear()
    {
        _vertices.Clear();
        _normals.Clear();
        _colors.Clear();
        _indices.Clear();
    }

    /// <summary>
    /// Adds a rectangle, given its top left corner as seen from the front and its two edges.
    /// The normal is the direction it faces, which decides how the light hits it.
    /// </summary>
    public void AddQuad(Vector3 topLeft, Vector3 right, Vector3 down, Vector3 normal, Color color)
    {
        var first = _vertices.Count;
        _vertices.AddRange([topLeft, topLeft + right, topLeft + right + down, topLeft + down]);
        _normals.AddRange([normal, normal, normal, normal]);
        _colors.AddRange([color, color, color, color]);

        // Two triangles, clockwise. Godot only draws the side where the corners go clockwise.
        _indices.AddRange([first, first + 1, first + 2, first, first + 2, first + 3]);
    }

    /// <summary>
    /// Adds a box, given the top left corner of its front. It has no back or bottom, since they are never seen.
    /// </summary>
    public void AddBox(Vector3 topLeft, Vector3 size, Color color)
    {
        var right = new Vector3(size.X, 0, 0);
        var down = new Vector3(0, -size.Y, 0);
        var back = new Vector3(0, 0, -size.Z);
        AddQuad(topLeft, right, down, Vector3.Back, color);
        AddQuad(topLeft + back, right, -back, Vector3.Up, color);
        AddQuad(topLeft + back, -back, down, Vector3.Left, color);
        AddQuad(topLeft + right, back, down, Vector3.Right, color);
    }

    public ArrayMesh? Build(Material? material)
    {
        if (_vertices.Count == 0)
        {
            return null;
        }

        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = _vertices.ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = _normals.ToArray();
        arrays[(int)Mesh.ArrayType.Color] = _colors.ToArray();
        arrays[(int)Mesh.ArrayType.Index] = _indices.ToArray();

        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        mesh.SurfaceSetMaterial(0, material);
        return mesh;
    }
}
